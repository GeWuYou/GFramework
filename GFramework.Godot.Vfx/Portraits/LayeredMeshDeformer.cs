// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     纯托管分层立绘确定性网格形变核心：无 Godot 运行时依赖，负责参考网格生成、多模式柔性形变、
///     眨眼/脉冲曲线采样、局部高斯呼吸位移以及网格翻转与边长拉伸审计。
/// </summary>
public static class LayeredMeshDeformer
{
    private const double TwoPi = Math.PI * 2.0d;
    private const float DegToRad = MathF.PI / 180f;
    private const float MinSafeStretch = 0.65f;
    private const float MaxSafeStretch = 1.35f;
    private const float FloatHoverAmplitude = 0.004f;
    private const float SplineSlopeEpsilon = 0.001f;
    private const int MaxSupportedAuditPhases = 512;

    /// <summary>
    ///     根据图层包围盒与细分行列数生成归一化静态参考网格与正向绕序三角形拓扑。
    /// </summary>
    /// <param name="bounds">归一化图层包围盒。</param>
    /// <param name="cols">网格列数（范围 <c>[2, 32]</c>）。</param>
    /// <param name="rows">网格行数（范围 <c>[2, 32]</c>）。</param>
    /// <returns>构建完成的 <see cref="PortraitRestGrid" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException">包围盒非法或行列数越界时抛出。</exception>
    public static PortraitRestGrid BuildRestGrid(PortraitBounds bounds, int cols, int rows)
    {
        bounds.Validate(nameof(bounds));
        if (cols < PortraitRigSpec.MinGridSubdivisions || cols > PortraitRigSpec.MaxGridSubdivisions)
        {
            throw new ArgumentOutOfRangeException(nameof(cols), "Grid columns must lie within [2, 32].");
        }

        if (rows < PortraitRigSpec.MinGridSubdivisions || rows > PortraitRigSpec.MaxGridSubdivisions)
        {
            throw new ArgumentOutOfRangeException(nameof(rows), "Grid rows must lie within [2, 32].");
        }

        var stride = cols + 1;
        var vertexCount = stride * (rows + 1);
        var restPositions = new Vector2[vertexCount];
        var uvs = new Vector2[vertexCount];
        var spanX = bounds.X1 - bounds.X0;
        var spanY = bounds.Y1 - bounds.Y0;

        for (var r = 0; r <= rows; r++)
        {
            var ny = bounds.Y0 + (spanY * r / rows);
            for (var c = 0; c <= cols; c++)
            {
                var nx = bounds.X0 + (spanX * c / cols);
                var idx = (r * stride) + c;
                var point = new Vector2(nx, ny);
                restPositions[idx] = point;
                uvs[idx] = point;
            }
        }

        var indices = BuildTriangleIndices(cols, rows);
        return new PortraitRestGrid(restPositions, uvs, indices, cols, rows);
    }

    /// <summary>
    ///     解析图层在骨架上下文中的有效形变规范：若眨眼层声明了 <see cref="PortraitBlinkSpec.HeadLayerId" />，
    ///     自动继承对应头部图层的锚点与运动参数，确保闭眼叠层始终紧锁移动中的面部。
    /// </summary>
    /// <param name="rig">所属立绘骨架规范。</param>
    /// <param name="layer">目标图层规范。</param>
    /// <returns>可直接用于顶点形变求值的有效 <see cref="PortraitLayerSpec" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rig" /> 或 <paramref name="layer" /> 为空时抛出。</exception>
    public static PortraitLayerSpec ResolveEffectiveDeformLayer(PortraitRigSpec rig, PortraitLayerSpec layer)
    {
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(layer);

        if (layer.Kind != PortraitLayerKind.Blink ||
            layer.Blink is not { HeadLayerId: { Length: > 0 } headLayerId })
        {
            return layer;
        }

        PortraitLayerSpec? headLayer = null;
        for (var i = 0; i < rig.Layers.Count; i++)
        {
            if (string.Equals(rig.Layers[i].Id, headLayerId, StringComparison.Ordinal))
            {
                headLayer = rig.Layers[i];
                break;
            }
        }

        if (headLayer is null || ReferenceEquals(headLayer, layer))
        {
            return layer;
        }

        var hasOwnActiveSway = layer.Sway is { Amplitude: > 0f, Mode: not PortraitDeformMode.Rigid };
        return new PortraitLayerSpec
        {
            Id = layer.Id,
            TexturePath = layer.TexturePath,
            Kind = layer.Kind,
            Role = layer.Role,
            Opacity = layer.Opacity,
            ZDepth = layer.ZDepth,
            Bounds = layer.Bounds,
            Pin = layer.Pin ?? headLayer.Pin,
            Sway = hasOwnActiveSway ? layer.Sway : headLayer.Sway,
            Motion = layer.Motion ?? headLayer.Motion,
            ParentPivot = layer.ParentPivot ?? headLayer.ParentPivot,
            ChestBounce = layer.ChestBounce ?? headLayer.ChestBounce,
            Blink = layer.Blink,
            Pulse = layer.Pulse,
            Glint = layer.Glint,
        };
    }

    /// <summary>
    ///     在给定循环相位下求值单个归一化参考点经图层所有形变组件叠加后的归一化坐标。
    /// </summary>
    /// <param name="layer">目标图层规范。</param>
    /// <param name="nx">参考点归一化 X 坐标。</param>
    /// <param name="ny">参考点归一化 Y 坐标。</param>
    /// <param name="phase">动画循环相位（自动归一化至 <c>[0, 1)</c>，保证 <c>0</c> 与 <c>1</c> 无缝衔接）。</param>
    /// <param name="aspectRatio">画布宽高比（<c>CanvasWidth / CanvasHeight</c>，默认 <c>1.0</c>，用于防止非正方形画布旋转剪切变形）。</param>
    /// <returns>形变后的归一化二维坐标。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layer" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">坐标、相位或宽高比非法时抛出。</exception>
    public static Vector2 EvaluatePoint(
        PortraitLayerSpec layer,
        float nx,
        float ny,
        double phase,
        float aspectRatio = 1f)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (!float.IsFinite(nx) || !float.IsFinite(ny))
        {
            throw new ArgumentOutOfRangeException(nameof(nx), "Normalized coordinates must be finite.");
        }

        if (!double.IsFinite(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), "Phase must be a finite number.");
        }

        if (!float.IsFinite(aspectRatio) || aspectRatio <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(aspectRatio), "Aspect ratio must be finite and > 0.");
        }

        var p = WrapPhase(phase);
        var frame = ResolvePinFrame(layer, nx, ny);
        var pos = new Vector2(nx, ny);

        if (layer.Sway is { Amplitude: > 0f, Mode: not PortraitDeformMode.Rigid } sway)
        {
            pos = ApplySway(pos, sway, in frame, p);
        }

        if (layer.Motion is { } motion)
        {
            pos = ApplyMotion(pos, motion, in frame, p, aspectRatio);
        }

        if (layer.ParentPivot is { } parentPivot)
        {
            pos = ApplyParentPivot(pos, parentPivot, p, aspectRatio);
        }

        if (layer.ChestBounce is { } chestBounce)
        {
            pos = ApplyChestBounce(pos, nx, ny, chestBounce, p);
        }

        return pos;
    }

    /// <summary>
    ///     批量求值整个静态参考网格在指定相位下的形变顶点坐标，写入目标缓冲区。
    /// </summary>
    /// <param name="layer">目标图层规范。</param>
    /// <param name="restGrid">图层静态参考网格。</param>
    /// <param name="phase">动画循环相位。</param>
    /// <param name="destination">接收形变顶点的目标切片（长度不得小于参考顶点数）。</param>
    /// <param name="aspectRatio">画布宽高比（<c>CanvasWidth / CanvasHeight</c>，默认 <c>1.0</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="layer" /> 或 <paramref name="restGrid" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="destination" /> 长度不足时抛出。</exception>
    public static void EvaluateVertices(
        PortraitLayerSpec layer,
        PortraitRestGrid restGrid,
        double phase,
        Span<Vector2> destination,
        float aspectRatio = 1f)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(restGrid);
        var rest = restGrid.RestPositions;
        if (destination.Length < rest.Length)
        {
            throw new ArgumentException("Destination span is shorter than rest grid vertex count.", nameof(destination));
        }

        for (var i = 0; i < rest.Length; i++)
        {
            destination[i] = EvaluatePoint(layer, rest[i].X, rest[i].Y, phase, aspectRatio);
        }
    }

    /// <summary>
    ///     求值眨眼叠层在给定循环相位下的闭眼透明度（<c>[0, 1]</c>）：峰值位于 <see cref="PortraitBlinkSpec.BlinkPhase" />，窗口外严格为 <c>0</c>。
    /// </summary>
    /// <param name="blink">眨眼规范。</param>
    /// <param name="phase">当前循环相位。</param>
    /// <param name="loopDurationSeconds">主循环时长（秒，必须为正有限数）。</param>
    /// <returns>平滑钟形曲线采样透明度。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="blink" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">相位或循环时长非法时抛出。</exception>
    public static float EvaluateBlinkAlpha(PortraitBlinkSpec blink, double phase, double loopDurationSeconds)
    {
        ArgumentNullException.ThrowIfNull(blink);
        if (!double.IsFinite(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), "Phase must be a finite number.");
        }

        if (!double.IsFinite(loopDurationSeconds) || loopDurationSeconds <= 0.0d)
        {
            throw new ArgumentOutOfRangeException(nameof(loopDurationSeconds), "Loop duration must be finite and > 0.");
        }

        var halfWidth = (blink.BlinkDurationSec / loopDurationSeconds) * 0.5d;
        if (halfWidth <= 0.0d)
        {
            return 0f;
        }

        var delta = CircularPhaseDistance(WrapPhase(phase), WrapPhase(blink.BlinkPhase));
        if (delta >= halfWidth)
        {
            return 0f;
        }

        var normalized = delta / halfWidth;
        var alpha = 0.5d * (1.0d + Math.Cos(Math.PI * normalized));
        return Math.Clamp((float)alpha, 0f, 1f);
    }

    /// <summary>
    ///     求值透明度脉冲在给定循环相位下的当前不透明度（落在 <c>[MinOpacity, MaxOpacity]</c> 之间）。
    /// </summary>
    /// <param name="pulse">脉冲规范。</param>
    /// <param name="phase">当前循环相位。</param>
    /// <returns>脉冲调制后的透明度值。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pulse" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">相位非有限数时抛出。</exception>
    public static float EvaluatePulseOpacity(PortraitPulseSpec pulse, double phase)
    {
        ArgumentNullException.ThrowIfNull(pulse);
        if (!double.IsFinite(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), "Phase must be a finite number.");
        }

        var angle = TwoPi * ((WrapPhase(phase) * pulse.PeriodMult) + pulse.PhaseOffset);
        var t = 0.5f * (1f - MathF.Cos((float)angle));
        return pulse.MinOpacity + ((pulse.MaxOpacity - pulse.MinOpacity) * Math.Clamp(t, 0f, 1f));
    }

    /// <summary>
    ///     对图层在完整循环的多个相位上执行网格拓扑与拉伸审计，检测三角形翻转与超限拉伸；
    ///     自动依据图层最高活跃谐波倍频扩增采样点数以避免高频形变周期混叠漏检，并在进入循环前拒绝超过 <c>512</c> 采样上限的请求。
    /// </summary>
    /// <param name="layer">待审计图层规范；其活跃形变最高谐波倍频对应的所需采样数（<c>maxHarmonicMultiplier * 8</c>）不得超过 <c>512</c>。</param>
    /// <param name="phases">基础均匀采样相位数（范围 <c>[1, 512]</c>，默认 <c>12</c>）。</param>
    /// <param name="cols">审计网格列数（范围 <c>[2, 32]</c>，默认 <c>12</c>）。</param>
    /// <param name="rows">审计网格行数（范围 <c>[2, 32]</c>，默认 <c>12</c>）。</param>
    /// <param name="aspectRatio">画布宽高比（<c>CanvasWidth / CanvasHeight</c>，默认 <c>1.0</c>）。</param>
    /// <returns>包含翻转计数、最小/最大边长拉伸比与综合合法结论的 <see cref="PortraitMeshAuditResult" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layer" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">相位数超出 <c>[1, 512]</c>、图层活跃谐波所需采样数超过 <c>512</c>、网格行列数或宽高比越界时抛出。</exception>
    public static PortraitMeshAuditResult AuditMeshIntegrity(
        PortraitLayerSpec layer,
        int phases = 12,
        int cols = 12,
        int rows = 12,
        float aspectRatio = 1f)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (phases < 1 || phases > MaxSupportedAuditPhases)
        {
            throw new ArgumentOutOfRangeException(
                nameof(phases),
                string.Create(CultureInfo.InvariantCulture, $"Audit phases count must lie within [1, {MaxSupportedAuditPhases}]."));
        }

        if (!float.IsFinite(aspectRatio) || aspectRatio <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(aspectRatio), "Aspect ratio must be finite and > 0.");
        }

        var requiredPhases = ComputeMaxHarmonicMultiplier(layer) * 8L;
        if (requiredPhases > MaxSupportedAuditPhases)
        {
            throw new ArgumentOutOfRangeException(
                nameof(layer),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Layer harmonic frequency requires {requiredPhases} audit phases, exceeding the maximum supported limit of {MaxSupportedAuditPhases}."));
        }

        var restGrid = BuildRestGrid(layer.Bounds, cols, rows);
        var deformed = new Vector2[restGrid.RestPositions.Length];
        var flippedTriangles = 0;
        var minStretch = float.PositiveInfinity;
        var maxStretch = 0f;
        var effectivePhases = Math.Max(phases, (int)requiredPhases);

        for (var step = 0; step < effectivePhases; step++)
        {
            var phase = (double)step / effectivePhases;
            EvaluateVertices(layer, restGrid, phase, deformed, aspectRatio);
            AuditPhaseTriangles(restGrid, deformed, aspectRatio, ref flippedTriangles, ref minStretch, ref maxStretch);
        }

        if (float.IsPositiveInfinity(minStretch))
        {
            minStretch = 1f;
            maxStretch = 1f;
        }

        var isValid = flippedTriangles == 0 && minStretch >= MinSafeStretch && maxStretch <= MaxSafeStretch;
        return new PortraitMeshAuditResult(flippedTriangles, minStretch, maxStretch, isValid);
    }

    /// <summary>
    ///     计算指定归一化参考点在给定相位下相对于静态位置的欧氏像素位移量。
    /// </summary>
    /// <param name="layer">目标图层规范。</param>
    /// <param name="nx">参考点归一化 X 坐标。</param>
    /// <param name="ny">参考点归一化 Y 坐标。</param>
    /// <param name="phase">当前循环相位。</param>
    /// <param name="canvasWidth">画布像素宽度（必须为正数）。</param>
    /// <param name="canvasHeight">画布像素高度（必须为正数）。</param>
    /// <returns>欧氏像素位移距离（像素）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layer" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">画布尺寸非正或坐标/相位非有限数时抛出。</exception>
    public static float EvaluatePointDisplacementPx(
        PortraitLayerSpec layer,
        float nx,
        float ny,
        double phase,
        int canvasWidth,
        int canvasHeight)
    {
        if (canvasWidth <= 0 || canvasHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(canvasWidth), "CanvasWidth and CanvasHeight must be positive.");
        }

        var aspectRatio = (float)canvasWidth / canvasHeight;
        var deformed = EvaluatePoint(layer, nx, ny, phase, aspectRatio);
        var dxPx = (deformed.X - nx) * canvasWidth;
        var dyPx = (deformed.Y - ny) * canvasHeight;
        return MathF.Sqrt((dxPx * dxPx) + (dyPx * dyPx));
    }

    private static int[] BuildTriangleIndices(int cols, int rows)
    {
        var stride = cols + 1;
        var indices = new int[cols * rows * 6];
        var cursor = 0;

        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < cols; c++)
            {
                var tl = (r * stride) + c;
                var tr = tl + 1;
                var bl = tl + stride;
                var br = bl + 1;

                indices[cursor++] = tl;
                indices[cursor++] = tr;
                indices[cursor++] = br;
                indices[cursor++] = tl;
                indices[cursor++] = br;
                indices[cursor++] = bl;
            }
        }

        return indices;
    }

    private static PinFrame ResolvePinFrame(PortraitLayerSpec layer, float nx, float ny)
    {
        if (layer.Pin is { } pin)
        {
            var dx = nx - pin.X0;
            var dy = ny - pin.Y0;
            var dist = MathF.Sqrt((dx * dx) + (dy * dy));
            var weight = Smoothstep(pin.FixedRadius, pin.InfluenceRadius, dist);

            var axisX = pin.X1 - pin.X0;
            var axisY = pin.Y1 - pin.Y0;
            var axisLen = MathF.Sqrt((axisX * axisX) + (axisY * axisY));
            var unitAxis = axisLen > 1e-6f ? new Vector2(axisX / axisLen, axisY / axisLen) : new Vector2(0f, 1f);
            var effectiveLen = MathF.Max(axisLen, 0.1f);
            var perp = new Vector2(-unitAxis.Y, unitAxis.X);
            var along = (dx * unitAxis.X) + (dy * unitAxis.Y);
            var across = (dx * perp.X) + (dy * perp.Y);

            return new PinFrame(new Vector2(pin.X0, pin.Y0), unitAxis, perp, effectiveLen, dist, along, across, weight);
        }

        var bounds = layer.Bounds;
        var root = new Vector2((bounds.X0 + bounds.X1) * 0.5f, bounds.Y0);
        var fallbackAxis = new Vector2(0f, 1f);
        var fallbackPerp = new Vector2(-1f, 0f);
        var fallbackLen = MathF.Max(bounds.Y1 - bounds.Y0, 0.1f);
        var fdx = nx - root.X;
        var fdy = ny - root.Y;
        var fDist = MathF.Sqrt((fdx * fdx) + (fdy * fdy));

        return new PinFrame(root, fallbackAxis, fallbackPerp, fallbackLen, fDist, fdy, -fdx, 1f);
    }

    private static Vector2 ApplySway(Vector2 pos, PortraitSwaySpec sway, in PinFrame frame, double wrappedPhase)
    {
        var baseAngle = TwoPi * ((wrappedPhase * sway.PeriodMult) + sway.PhaseOffset);
        return sway.Mode switch
        {
            PortraitDeformMode.Linear => ApplyLinearSway(pos, sway, in frame, baseAngle),
            PortraitDeformMode.StrandFlow => ApplyStrandFlowSway(pos, sway, in frame, baseAngle),
            PortraitDeformMode.SplineFlow => ApplySplineFlowSway(pos, sway, in frame, baseAngle),
            _ => pos,
        };
    }

    private static Vector2 ApplyLinearSway(Vector2 pos, PortraitSwaySpec sway, in PinFrame frame, double baseAngle)
    {
        var rad = sway.DirectionDeg * DegToRad;
        var dir = new Vector2(MathF.Cos(rad), MathF.Sin(rad));
        var perp = new Vector2(-dir.Y, dir.X);
        var rel = pos - frame.Root;
        var proj = Vector2.Dot(rel, dir);
        var spatial = proj * sway.WaveFreq * (float)TwoPi;
        var wave = SampleHarmonicWave(baseAngle, spatial, sway.Irregularity, 1.7f, 0.8f);
        var disp = sway.Amplitude * frame.PinWeight * wave;
        return pos + (perp * disp);
    }

    private static Vector2 ApplyStrandFlowSway(Vector2 pos, PortraitSwaySpec sway, in PinFrame frame, double baseAngle)
    {
        var reach = Math.Clamp(frame.Along / frame.AxisLength, 0f, 1.5f);
        var strandPhase = frame.Across * sway.StrandSpread * MathF.PI;
        var spatial = (reach * sway.WaveFreq * MathF.PI) - strandPhase;
        var wave = SampleHarmonicWave(baseAngle, spatial, sway.Irregularity, 1.5f, 1.1f);
        var lateral = sway.Amplitude * frame.PinWeight * wave;
        var effLen = MathF.Max(frame.Distance, MathF.Max(frame.AxisLength * 0.25f, 0.1f));
        var pullback = -MathF.Min((lateral * lateral) / (2f * effLen), 0.35f * MathF.Abs(lateral));
        return pos + (frame.Perp * lateral) + (frame.Axis * pullback);
    }

    private static Vector2 ApplySplineFlowSway(Vector2 pos, PortraitSwaySpec sway, in PinFrame frame, double baseAngle)
    {
        if (frame.PinWeight <= 0f)
        {
            return pos;
        }

        var w = EvaluateSplineCenterline(frame.Along, frame.AxisLength, sway, baseAngle);
        var wPlus = EvaluateSplineCenterline(frame.Along + SplineSlopeEpsilon, frame.AxisLength, sway, baseAngle);
        var wMinus = EvaluateSplineCenterline(frame.Along - SplineSlopeEpsilon, frame.AxisLength, sway, baseAngle);
        var slope = (wPlus - wMinus) / (2f * SplineSlopeEpsilon);

        var weightedW = w * frame.PinWeight;
        var theta = MathF.Atan(slope * frame.PinWeight);
        var boundedAcross = MathF.Tanh(frame.Across * 3f) / 3f;

        var lateralOffset = weightedW + (boundedAcross * (MathF.Cos(theta) - 1f));
        var axialOffset = -((weightedW * weightedW) / (2f * frame.AxisLength)) - (boundedAcross * MathF.Sin(theta));
        return pos + (frame.Perp * lateralOffset) + (frame.Axis * axialOffset);
    }

    private static float EvaluateSplineCenterline(float along, float axisLength, PortraitSwaySpec sway, double baseAngle)
    {
        if (along <= 0f)
        {
            return 0f;
        }

        var s = along / axisLength;
        var cantilever = (s * s) / (1f + (0.35f * s * s));
        var spatial = s * sway.WaveFreq * MathF.PI;
        var wave = SampleHarmonicWave(baseAngle, spatial, sway.Irregularity, 1.6f, 0.6f);
        return sway.Amplitude * cantilever * wave;
    }

    private static float SampleHarmonicWave(
        double baseAngle,
        float spatialPhase,
        float irregularity,
        float harmonicSpatialScale,
        float harmonicOffset)
    {
        var primary = MathF.Sin((float)baseAngle - spatialPhase);
        if (irregularity <= 0f)
        {
            return primary;
        }

        var secondaryWeight = irregularity * 0.35f;
        var secondary = MathF.Sin((float)(baseAngle * 2.0d) - (spatialPhase * harmonicSpatialScale) + harmonicOffset);
        return (primary + (secondaryWeight * secondary)) / (1f + secondaryWeight);
    }

    private static Vector2 ApplyMotion(
        Vector2 pos,
        PortraitMotionSpec motion,
        in PinFrame frame,
        double wrappedPhase,
        float aspectRatio)
    {
        var angle = TwoPi * ((wrappedPhase * motion.PeriodMult) + motion.PhaseOffset);
        var wave = MathF.Sin((float)angle);
        var result = pos;

        if (motion.PendulumDeg != 0f)
        {
            var rotRad = motion.PendulumDeg * DegToRad * wave * frame.PinWeight;
            result = RotateAround(result, frame.Root, rotRad, aspectRatio);
        }

        if (motion.FloatEnabled)
        {
            result = new Vector2(result.X, result.Y + (FloatHoverAmplitude * wave * frame.PinWeight));
        }

        return result;
    }

    private static Vector2 ApplyParentPivot(
        Vector2 pos,
        PortraitParentPivotSpec parentPivot,
        double wrappedPhase,
        float aspectRatio)
    {
        if (parentPivot.PendulumDeg == 0f)
        {
            return pos;
        }

        var angle = TwoPi * ((wrappedPhase * parentPivot.PeriodMult) + parentPivot.PhaseOffset);
        var rotRad = parentPivot.PendulumDeg * DegToRad * MathF.Sin((float)angle);
        return RotateAround(pos, new Vector2(parentPivot.X, parentPivot.Y), rotRad, aspectRatio);
    }

    private static Vector2 ApplyChestBounce(
        Vector2 pos,
        float restX,
        float restY,
        PortraitChestBounceSpec chest,
        double wrappedPhase)
    {
        var normDx = (restX - chest.Cx) / chest.Rx;
        var normDy = (restY - chest.Cy) / chest.Ry;
        var gaussian = MathF.Exp(-((normDx * normDx) + (normDy * normDy)));
        if (gaussian <= 1e-12f)
        {
            return pos;
        }

        var angle = TwoPi * (wrappedPhase * chest.PeriodMult);
        var sin1 = MathF.Sin((float)angle);
        var sin2 = MathF.Sin((float)(angle * 2.0d));
        var verticalDelta = -((chest.BreathLift * sin1) + (chest.JiggleAmp * sin2)) * gaussian;

        var outX = pos.X;
        var outY = pos.Y + verticalDelta;

        if (chest.BreathSwell != 0f)
        {
            var swell = chest.BreathSwell * sin1 * gaussian;
            outX += (restX - chest.Cx) * swell;
            outY += (restY - chest.Cy) * swell;
        }

        return new Vector2(outX, outY);
    }

    private static long ComputeMaxHarmonicMultiplier(PortraitLayerSpec layer)
    {
        var maxMultiplier = 1L;
        if (layer.Sway is { Amplitude: > 0f, Mode: not PortraitDeformMode.Rigid } sway)
        {
            var swayHarmonic = sway.Irregularity > 0f ? 2L : 1L;
            maxMultiplier = Math.Max(maxMultiplier, sway.PeriodMult * swayHarmonic);
        }

        if (layer.Motion is { } motion && (motion.PendulumDeg != 0f || motion.FloatEnabled))
        {
            maxMultiplier = Math.Max(maxMultiplier, motion.PeriodMult);
        }

        if (layer.ParentPivot is { PendulumDeg: not 0f } parentPivot)
        {
            maxMultiplier = Math.Max(maxMultiplier, parentPivot.PeriodMult);
        }

        if (layer.ChestBounce is { } chestBounce &&
            (chestBounce.BreathLift != 0f || chestBounce.JiggleAmp != 0f || chestBounce.BreathSwell != 0f))
        {
            var chestHarmonic = chestBounce.JiggleAmp != 0f ? 2L : 1L;
            maxMultiplier = Math.Max(maxMultiplier, chestBounce.PeriodMult * chestHarmonic);
        }

        return maxMultiplier;
    }

    private static void AuditPhaseTriangles(
        PortraitRestGrid restGrid,
        Vector2[] deformed,
        float aspectRatio,
        ref int flippedTriangles,
        ref float minStretch,
        ref float maxStretch)
    {
        var rest = restGrid.RestPositions;
        var indices = restGrid.Indices;

        for (var i = 0; i < indices.Length; i += 3)
        {
            var i0 = indices[i];
            var i1 = indices[i + 1];
            var i2 = indices[i + 2];

            var a = ScaleAspect(deformed[i0], aspectRatio);
            var b = ScaleAspect(deformed[i1], aspectRatio);
            var c = ScaleAspect(deformed[i2], aspectRatio);
            var signedArea2 = ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
            if (signedArea2 <= 0f || !float.IsFinite(signedArea2))
            {
                flippedTriangles++;
            }

            var ra = ScaleAspect(rest[i0], aspectRatio);
            var rb = ScaleAspect(rest[i1], aspectRatio);
            var rc = ScaleAspect(rest[i2], aspectRatio);
            AccumulateEdgeStretch(ra, rb, a, b, ref minStretch, ref maxStretch);
            AccumulateEdgeStretch(rb, rc, b, c, ref minStretch, ref maxStretch);
            AccumulateEdgeStretch(rc, ra, c, a, ref minStretch, ref maxStretch);
        }
    }

    private static Vector2 ScaleAspect(Vector2 point, float aspectRatio)
    {
        return new Vector2(point.X * aspectRatio, point.Y);
    }

    private static void AccumulateEdgeStretch(
        Vector2 restA,
        Vector2 restB,
        Vector2 defA,
        Vector2 defB,
        ref float minStretch,
        ref float maxStretch)
    {
        var restLen = Vector2.Distance(restA, restB);
        if (restLen <= 1e-7f)
        {
            return;
        }

        var ratio = Vector2.Distance(defA, defB) / restLen;
        if (ratio < minStretch)
        {
            minStretch = ratio;
        }

        if (ratio > maxStretch)
        {
            maxStretch = ratio;
        }
    }

    private static Vector2 RotateAround(Vector2 point, Vector2 pivot, float radians, float aspectRatio)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        var rx = (point.X - pivot.X) * aspectRatio;
        var ry = point.Y - pivot.Y;
        return new Vector2(
            pivot.X + (((rx * cos) - (ry * sin)) / aspectRatio),
            pivot.Y + (rx * sin) + (ry * cos));
    }

    private static float Smoothstep(float edge0, float edge1, float value)
    {
        if (edge1 <= edge0)
        {
            return value >= edge1 ? 1f : 0f;
        }

        var t = Math.Clamp((value - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    private static double WrapPhase(double phase)
    {
        var wrapped = phase - Math.Floor(phase);
        return wrapped >= 1.0d ? 0.0d : wrapped;
    }

    private static double CircularPhaseDistance(double a, double b)
    {
        var delta = Math.Abs(a - b);
        return delta > 0.5d ? 1.0d - delta : delta;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct PinFrame(
        Vector2 Root,
        Vector2 Axis,
        Vector2 Perp,
        float AxisLength,
        float Distance,
        float Along,
        float Across,
        float PinWeight);
}
