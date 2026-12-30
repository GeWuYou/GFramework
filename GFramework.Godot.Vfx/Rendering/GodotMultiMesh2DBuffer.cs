// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     可复用、自动按 2 的幂扩容并支持保底缩容的 2D <see cref="MultiMesh" /> 批量绘制缓冲区：
///     通过每帧 <see cref="BeginFrame" /> -&gt; <see cref="Push" /> -&gt; <see cref="Flush" /> 流程，
///     将全部实例打包为连续 <c>float[]</c> 后通过单次 <see cref="MultiMesh.Buffer" /> 赋值批量提交至 GPU，
///     消除逐实例原生互调开销，并支持自定义裁剪包围盒（<see cref="CustomAabb" />）。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Mutates live Godot MultiMesh native GPU buffers.")]
public sealed class GodotMultiMesh2DBuffer
{
    private const int Transform2DFloatCount = 8;
    private const int ColorFloatCount = 4;
    private const int CustomDataFloatCount = 4;
    private const int DefaultShrinkHysteresisFrames = 60;

    private readonly MultiMesh _multiMesh;
    private readonly bool _useColors;
    private readonly bool _useCustomData;
    private readonly int _stride;
    private float[] _buffer;
    private int _capacity;
    private int _count;
    private int _shrinkFloorCapacity;
    private int _shrinkHysteresisFrames = DefaultShrinkHysteresisFrames;
    private int _lowWaterFrames;
    private Aabb? _customAabb;

    /// <summary>初始化 2D 批量实例缓冲区并配置关联的 <see cref="MultiMesh" />。</summary>
    /// <param name="multiMesh">目标 <see cref="MultiMesh" /> 资源。</param>
    /// <param name="initialCapacity">初始实例容量（同时作为默认缩容下限，默认 <c>64</c>）。</param>
    /// <param name="useColors">是否启用每实例颜色缓冲。</param>
    /// <param name="useCustomData">是否启用每实例自定义 4 通道着色器数据缓冲。</param>
    public GodotMultiMesh2DBuffer(
        MultiMesh multiMesh,
        int initialCapacity = 64,
        bool useColors = true,
        bool useCustomData = false)
    {
        ArgumentNullException.ThrowIfNull(multiMesh);
        ArgumentOutOfRangeException.ThrowIfLessThan(initialCapacity, 1);

        _multiMesh = multiMesh;
        _useColors = useColors;
        _useCustomData = useCustomData;
        _stride = ComputeFloatsPerInstance(useColors, useCustomData);
        _capacity = initialCapacity;
        _shrinkFloorCapacity = initialCapacity;
        _buffer = new float[checked(initialCapacity * _stride)];

        ConfigureMultiMeshLayout(
            count => _multiMesh.InstanceCount = count,
            format => _multiMesh.TransformFormat = format,
            colors => _multiMesh.UseColors = colors,
            customData => _multiMesh.UseCustomData = customData,
            visibleCount => _multiMesh.VisibleInstanceCount = visibleCount,
            initialCapacity,
            useColors,
            useCustomData);
    }

    /// <summary>
    ///     按 Godot 4 原生约束顺序配置 <see cref="MultiMesh" /> 布局：先将 <c>InstanceCount</c> 清零，
    ///     再依次设置 <c>TransformFormat</c>、<c>UseColors</c>、<c>UseCustomData</c>，最后分配目标容量并隐藏全部实例（纯托管可测试辅助）。
    /// </summary>
    /// <param name="setInstanceCount">写入 <c>InstanceCount</c> 的回调。</param>
    /// <param name="setTransformFormat">写入 <c>TransformFormat</c> 的回调。</param>
    /// <param name="setUseColors">写入 <c>UseColors</c> 的回调。</param>
    /// <param name="setUseCustomData">写入 <c>UseCustomData</c> 的回调。</param>
    /// <param name="setVisibleInstanceCount">写入 <c>VisibleInstanceCount</c> 的回调。</param>
    /// <param name="initialCapacity">初始实例容量。</param>
    /// <param name="useColors">是否启用每实例颜色。</param>
    /// <param name="useCustomData">是否启用每实例自定义数据。</param>
    internal static void ConfigureMultiMeshLayout(
        Action<int> setInstanceCount,
        Action<MultiMesh.TransformFormatEnum> setTransformFormat,
        Action<bool> setUseColors,
        Action<bool> setUseCustomData,
        Action<int> setVisibleInstanceCount,
        int initialCapacity,
        bool useColors,
        bool useCustomData)
    {
        ArgumentNullException.ThrowIfNull(setInstanceCount);
        ArgumentNullException.ThrowIfNull(setTransformFormat);
        ArgumentNullException.ThrowIfNull(setUseColors);
        ArgumentNullException.ThrowIfNull(setUseCustomData);
        ArgumentNullException.ThrowIfNull(setVisibleInstanceCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(initialCapacity, 1);

        // Godot 4 要求仅在 InstanceCount == 0 时才能修改 TransformFormat、UseColors 与 UseCustomData，
        // 复用已有 MultiMesh 时必须先清零实例数再配置格式。
        setInstanceCount(0);
        setTransformFormat(MultiMesh.TransformFormatEnum.Transform2D);
        setUseColors(useColors);
        setUseCustomData(useCustomData);
        setInstanceCount(initialCapacity);
        setVisibleInstanceCount(0);
    }

    /// <summary>获取当前帧已压入的实例数量。</summary>
    public int Count => _count;

    /// <summary>获取当前缓冲区容量（实例数）。</summary>
    public int Capacity => _capacity;

    /// <summary>获取单个实例在打包浮点缓冲中占用的 <see cref="float" /> 数量（8、12 或 16）。</summary>
    public int FloatsPerInstance => _stride;

    /// <summary>获取或设置自动缩容与 <see cref="TrimExcess" /> 保留的最小实例容量下限（至少为 1）。</summary>
    public int ShrinkFloorCapacity
    {
        get => _shrinkFloorCapacity;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _shrinkFloorCapacity = value;
        }
    }

    /// <summary>获取或设置连续低水位多少帧后自动减半缩容（默认 <c>60</c> 帧；设为 <c>0</c> 禁用自动缩容）。</summary>
    public int ShrinkHysteresisFrames
    {
        get => _shrinkHysteresisFrames;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _shrinkHysteresisFrames = value;
            if (value == 0)
            {
                _lowWaterFrames = 0;
            }
        }
    }

    /// <summary>
    ///     获取或设置可选的自定义渲染裁剪包围盒（<see cref="MultiMesh.CustomAabb" />）；
    ///     设置后将在 <see cref="Flush" /> 时同步到 <see cref="MultiMesh" />，防止屏幕外原点实例被错误视锥裁剪。
    /// </summary>
    public Aabb? CustomAabb
    {
        get => _customAabb;
        set
        {
            _customAabb = value;
            if (GodotObject.IsInstanceValid(_multiMesh))
            {
                _multiMesh.CustomAabb = value ?? default;
            }
        }
    }

    /// <summary>获取当前帧已写入的连续浮点暂存视图（长度等于 <c>Count * FloatsPerInstance</c>）。</summary>
    public ReadOnlySpan<float> StagingBuffer => _buffer.AsSpan(0, _count * _stride);

    /// <summary>重置当前帧写入游标，准备写入新一帧实例数据。</summary>
    public void BeginFrame() => _count = 0;

    /// <summary>向当前帧缓冲区追加一个 2D 实例变换与可选颜色及自定义数据。</summary>
    /// <param name="transform">2D 局部变换矩阵。</param>
    /// <param name="color">可选实例调制颜色（仅在启用 <c>useColors</c> 时写入）。</param>
    /// <param name="customData">可选实例自定义着色器数据（仅在启用 <c>useCustomData</c> 时写入）。</param>
    public void Push(Transform2D transform, Color? color = null, Color? customData = null)
    {
        if (_count >= _capacity)
        {
            ResizeCapacity(ComputeNextCapacity(_capacity, _count + 1));
        }

        var idx = _count++;
        PackInstance2D(
            _buffer,
            idx,
            transform,
            _useColors,
            color ?? Colors.White,
            _useCustomData,
            customData ?? Colors.Transparent);
    }

    /// <summary>
    ///     通过单次 <see cref="MultiMesh.Buffer" /> 批量上传将本帧压入的全部实例提交至 GPU，
    ///     更新 <see cref="MultiMesh.VisibleInstanceCount" />，并按需应用 <see cref="CustomAabb" /> 与低水位保底缩容。
    /// </summary>
    public void Flush()
    {
        if (!GodotObject.IsInstanceValid(_multiMesh))
        {
            return;
        }

        EvaluateAutoShrink();

        if (_multiMesh.InstanceCount != _capacity)
        {
            _multiMesh.InstanceCount = _capacity;
        }

        if (_count > 0)
        {
            _multiMesh.Buffer = _buffer;
        }

        if (_customAabb.HasValue)
        {
            _multiMesh.CustomAabb = _customAabb.Value;
        }

        _multiMesh.VisibleInstanceCount = _count;
    }

    /// <summary>立即将缓冲区容量收缩至不低于当前实例数与 <see cref="ShrinkFloorCapacity" /> 的最小 2 的幂容量。</summary>
    public void TrimExcess()
    {
        var target = ComputeNextShrinkCapacity(_capacity, _count, _shrinkFloorCapacity);
        if (target < _capacity)
        {
            ResizeCapacity(target);
            _lowWaterFrames = 0;
        }
    }

    /// <summary>计算 2D MultiMesh 单个实例在 <see cref="MultiMesh.Buffer" /> 中的浮点步长（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="useColors">是否启用每实例颜色。</param>
    /// <param name="useCustomData">是否启用每实例自定义数据。</param>
    /// <returns>每实例占用的 <see cref="float" /> 个数（8、12 或 16）。</returns>
    public static int ComputeFloatsPerInstance(bool useColors, bool useCustomData)
    {
        return Transform2DFloatCount +
               (useColors ? ColorFloatCount : 0) +
               (useCustomData ? CustomDataFloatCount : 0);
    }

    /// <summary>
    ///     按 Godot 4 <see cref="MultiMesh.TransformFormatEnum.Transform2D" /> 原生内存布局将单个实例打包至目标浮点切片
    ///     （纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="destination">目标连续浮点缓冲区。</param>
    /// <param name="instanceIndex">实例下标。</param>
    /// <param name="transform">2D 变换矩阵。</param>
    /// <param name="useColors">是否写入 4 浮点 RGBA 颜色。</param>
    /// <param name="color">实例颜色。</param>
    /// <param name="useCustomData">是否写入 4 浮点自定义着色器数据。</param>
    /// <param name="customData">实例自定义数据。</param>
    public static void PackInstance2D(
        Span<float> destination,
        int instanceIndex,
        Transform2D transform,
        bool useColors,
        Color color,
        bool useCustomData,
        Color customData)
    {
        var stride = ComputeFloatsPerInstance(useColors, useCustomData);
        var offset = checked(instanceIndex * stride);
        if (offset < 0 || offset + stride > destination.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(instanceIndex), instanceIndex, "Destination buffer is too small for the specified instance index.");
        }

        // Godot 4 MultiMesh.Buffer 2D 变换采用 2x4 行主序仿射矩阵布局：
        // Row 0: [X.X, Y.X, 0, Origin.X]
        // Row 1: [X.Y, Y.Y, 0, Origin.Y]
        destination[offset] = transform.X.X;
        destination[offset + 1] = transform.Y.X;
        destination[offset + 2] = 0f;
        destination[offset + 3] = transform.Origin.X;
        destination[offset + 4] = transform.X.Y;
        destination[offset + 5] = transform.Y.Y;
        destination[offset + 6] = 0f;
        destination[offset + 7] = transform.Origin.Y;

        var cursor = offset + Transform2DFloatCount;
        if (useColors)
        {
            destination[cursor] = color.R;
            destination[cursor + 1] = color.G;
            destination[cursor + 2] = color.B;
            destination[cursor + 3] = color.A;
            cursor += ColorFloatCount;
        }

        if (useCustomData)
        {
            destination[cursor] = customData.R;
            destination[cursor + 1] = customData.G;
            destination[cursor + 2] = customData.B;
            destination[cursor + 3] = customData.A;
        }
    }

    /// <summary>计算按 2 的幂向上增长的目标容量（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="currentCapacity">当前容量。</param>
    /// <param name="requiredCount">所需最小容量。</param>
    /// <returns>不小于 <paramref name="requiredCount" /> 的目标容量。</returns>
    public static int ComputeNextCapacity(int currentCapacity, int requiredCount)
    {
        var capacity = Math.Max(1, currentCapacity);
        while (capacity < requiredCount)
        {
            capacity = capacity > (int.MaxValue / 2) ? int.MaxValue : capacity * 2;
        }

        return capacity;
    }

    /// <summary>
    ///     根据当前容量、所需实例数与保底容量计算缩容后的目标容量（始终不小于 <paramref name="shrinkFloor" />，纯托管静态方法）。
    /// </summary>
    /// <param name="currentCapacity">当前缓冲区容量。</param>
    /// <param name="requiredCount">当前活跃实例数。</param>
    /// <param name="shrinkFloor">允许缩容的最小容量下限。</param>
    /// <returns>缩容后的目标容量；无需缩容时返回 <paramref name="currentCapacity" />。</returns>
    public static int ComputeNextShrinkCapacity(int currentCapacity, int requiredCount, int shrinkFloor)
    {
        var floor = Math.Max(1, shrinkFloor);
        var capacity = Math.Max(floor, currentCapacity);
        var minRequired = Math.Max(floor, Math.Max(0, requiredCount));
        while (capacity > floor && (capacity / 2) >= minRequired)
        {
            capacity /= 2;
        }

        return capacity;
    }

    /// <summary>从已打包的 2D 实例浮点缓冲区计算覆盖所有实例原点的 3D <see cref="Aabb" />（纯托管静态方法）。</summary>
    /// <param name="buffer">连续实例浮点缓冲区。</param>
    /// <param name="count">有效实例数。</param>
    /// <param name="stride">每实例浮点步长（至少为 8）。</param>
    /// <param name="padding">四周附加包围盒外扩半径（像素）。</param>
    /// <returns>覆盖所有实例原点的 <see cref="Aabb" />；无实例时返回空包围盒。</returns>
    public static Aabb ComputeBounds2D(ReadOnlySpan<float> buffer, int count, int stride, float padding = 0f)
    {
        if (count <= 0 || stride < Transform2DFloatCount || buffer.Length < count * stride)
        {
            return default;
        }

        var pad = float.IsFinite(padding) && padding > 0f ? padding : 0f;
        var minX = float.PositiveInfinity;
        var minY = float.PositiveInfinity;
        var maxX = float.NegativeInfinity;
        var maxY = float.NegativeInfinity;

        for (var i = 0; i < count; i++)
        {
            var offset = i * stride;
            var x = buffer[offset + 3];
            var y = buffer[offset + 7];
            if (x < minX)
            {
                minX = x;
            }

            if (x > maxX)
            {
                maxX = x;
            }

            if (y < minY)
            {
                minY = y;
            }

            if (y > maxY)
            {
                maxY = y;
            }
        }

        return new Aabb(
            new Vector3(minX - pad, minY - pad, -1f),
            new Vector3(MathF.Max(1f, (maxX - minX) + (pad * 2f)), MathF.Max(1f, (maxY - minY) + (pad * 2f)), 2f));
    }

    private void EvaluateAutoShrink()
    {
        if (_shrinkHysteresisFrames <= 0 || _capacity <= _shrinkFloorCapacity)
        {
            _lowWaterFrames = 0;
            return;
        }

        if (_count <= _capacity / 4)
        {
            _lowWaterFrames++;
            if (_lowWaterFrames >= _shrinkHysteresisFrames)
            {
                var next = Math.Max(_shrinkFloorCapacity, _capacity / 2);
                if (next < _capacity && next >= _count)
                {
                    ResizeCapacity(next);
                }

                _lowWaterFrames = 0;
            }
        }
        else
        {
            _lowWaterFrames = 0;
        }
    }

    private void ResizeCapacity(int nextCapacity)
    {
        var nextFloatLength = checked(nextCapacity * _stride);
        Array.Resize(ref _buffer, nextFloatLength);
        _capacity = nextCapacity;
    }
}
