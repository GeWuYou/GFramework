// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Godot.Typography;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     多分辨率 × 全局文字缩放档位 UI 验收矩阵生成器与顺序执行辅助器（纯托管，便于单元测试与自动化验收脚本复用）。
/// </summary>
public static class UiAuditMatrix
{
    /// <summary>获取默认常用桌面 16:9 验收分辨率集合（720p / 1080p / 1440p）。</summary>
    public static IReadOnlyList<Vector2I> DefaultResolutions
    {
        get;
    } =
    [
        new Vector2I(1280, 720),
        new Vector2I(1920, 1080),
        new Vector2I(2560, 1440),
    ];

    /// <summary>获取默认覆盖的全部 <see cref="GodotTextScalePreset" /> 档位集合。</summary>
    public static IReadOnlyList<GodotTextScalePreset> DefaultTextScalePresets
    {
        get;
    } =
    [
        GodotTextScalePreset.Compact,
        GodotTextScalePreset.Standard,
        GodotTextScalePreset.Large,
        GodotTextScalePreset.ExtraLarge,
    ];

    /// <summary>将内置 <see cref="GodotTextScalePreset" /> 映射为默认缩放倍率。</summary>
    /// <param name="preset">文字缩放档位。</param>
    /// <returns>对应的缩放系数。</returns>
    public static float ResolveDefaultScaleFactor(GodotTextScalePreset preset)
    {
        return preset switch
        {
            GodotTextScalePreset.Compact => 0.90f,
            GodotTextScalePreset.Standard => 1.00f,
            GodotTextScalePreset.Large => 1.15f,
            GodotTextScalePreset.ExtraLarge => 1.30f,
            _ => 1.00f,
        };
    }

    /// <summary>将连续缩放系数映射至最接近的内置 <see cref="GodotTextScalePreset" /> 档位。</summary>
    /// <param name="scaleFactor">缩放倍率。</param>
    /// <returns>最接近的档位枚举值。</returns>
    public static GodotTextScalePreset MapScaleFactorToNearestPreset(float scaleFactor)
    {
        if (!float.IsFinite(scaleFactor) || scaleFactor <= 0f)
        {
            return GodotTextScalePreset.Standard;
        }

        if (scaleFactor < 0.95f)
        {
            return GodotTextScalePreset.Compact;
        }

        if (scaleFactor < 1.075f)
        {
            return GodotTextScalePreset.Standard;
        }

        if (scaleFactor < 1.225f)
        {
            return GodotTextScalePreset.Large;
        }

        return GodotTextScalePreset.ExtraLarge;
    }

    /// <summary>
    ///     构造分辨率 × <see cref="GodotTextScalePreset" /> 笛卡尔积矩阵，自动去重并跳过非法分辨率。
    /// </summary>
    /// <param name="resolutions">分辨率集合；为空时使用 <see cref="DefaultResolutions" />。</param>
    /// <param name="textScalePresets">文字缩放档位集合；为空时使用 <see cref="DefaultTextScalePresets" />。</param>
    /// <param name="scaleFactorResolver">可选档位倍率解析器；为空时使用 <see cref="ResolveDefaultScaleFactor" />。</param>
    /// <returns>确定性顺序的矩阵条目只读列表。</returns>
    public static IReadOnlyList<UiAuditMatrixEntry> BuildMatrix(
        IEnumerable<Vector2I>? resolutions = null,
        IEnumerable<GodotTextScalePreset>? textScalePresets = null,
        Func<GodotTextScalePreset, float>? scaleFactorResolver = null)
    {
        var effectiveResolutions = CollectValidResolutions(resolutions ?? DefaultResolutions);
        var effectivePresets = (textScalePresets ?? DefaultTextScalePresets).Distinct().ToList();
        var resolver = scaleFactorResolver ?? ResolveDefaultScaleFactor;

        var entries = new List<UiAuditMatrixEntry>(effectiveResolutions.Count * effectivePresets.Count);
        for (var r = 0; r < effectiveResolutions.Count; r++)
        {
            var res = effectiveResolutions[r];
            for (var p = 0; p < effectivePresets.Count; p++)
            {
                var preset = effectivePresets[p];
                var rawFactor = resolver(preset);
                var factor = float.IsFinite(rawFactor) && rawFactor > 0f
                    ? rawFactor
                    : ResolveDefaultScaleFactor(preset);
                entries.Add(new UiAuditMatrixEntry(
                    res,
                    preset,
                    factor,
                    FormatEntryLabel(res, preset, factor)));
            }
        }

        return entries;
    }

    /// <summary>
    ///     使用显式浮点文字缩放倍率构造分辨率 × 缩放系数笛卡尔积矩阵。
    /// </summary>
    /// <param name="resolutions">分辨率集合；为空时使用 <see cref="DefaultResolutions" />。</param>
    /// <param name="textScaleFactors">有限正数缩放倍率集合。</param>
    /// <returns>确定性顺序的矩阵条目只读列表。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="textScaleFactors" /> 为 <see langword="null" /> 时抛出。</exception>
    public static IReadOnlyList<UiAuditMatrixEntry> BuildMatrix(
        IEnumerable<Vector2I>? resolutions,
        IEnumerable<float> textScaleFactors)
    {
        ArgumentNullException.ThrowIfNull(textScaleFactors);
        var effectiveResolutions = CollectValidResolutions(resolutions ?? DefaultResolutions);
        var validFactors = new List<float>();
        foreach (var factor in textScaleFactors)
        {
            if (float.IsFinite(factor) && factor > 0f && !validFactors.Contains(factor))
            {
                validFactors.Add(factor);
            }
        }

        var entries = new List<UiAuditMatrixEntry>(effectiveResolutions.Count * validFactors.Count);
        for (var r = 0; r < effectiveResolutions.Count; r++)
        {
            var res = effectiveResolutions[r];
            for (var f = 0; f < validFactors.Count; f++)
            {
                var factor = validFactors[f];
                var preset = MapScaleFactorToNearestPreset(factor);
                entries.Add(new UiAuditMatrixEntry(
                    res,
                    preset,
                    factor,
                    FormatEntryLabel(res, preset, factor)));
            }
        }

        return entries;
    }

    /// <summary>
    ///     顺序遍历矩阵中每个分辨率 × 文字缩放组合并执行验收回调（每次迭代前检查取消令牌）。
    /// </summary>
    /// <typeparam name="TResult">单个组合产出的审计结果类型。</typeparam>
    /// <param name="entries">待执行的矩阵条目列表。</param>
    /// <param name="runner">针对单个矩阵条目的异步验收回调。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>按矩阵顺序返回的所有执行结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="entries" /> 或 <paramref name="runner" /> 为 <see langword="null" /> 时抛出。</exception>
    public static async Task<IReadOnlyList<UiAuditMatrixRunResult<TResult>>> RunMatrixAsync<TResult>(
        IReadOnlyList<UiAuditMatrixEntry> entries,
        Func<UiAuditMatrixEntry, CancellationToken, Task<TResult>> runner,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(runner);

        var results = new List<UiAuditMatrixRunResult<TResult>>(entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entry = entries[i];
            // 保留调用方同步上下文（例如 Godot 主线程），确保后续矩阵组合回调仍在 UI 线程执行。
            var result = await runner(entry, cancellationToken).ConfigureAwait(true);
            results.Add(new UiAuditMatrixRunResult<TResult>(entry, result));
        }

        return results;
    }

    private static List<Vector2I> CollectValidResolutions(IEnumerable<Vector2I> resolutions)
    {
        var seen = new HashSet<Vector2I>();
        var list = new List<Vector2I>();
        foreach (var resolution in resolutions)
        {
            if (resolution.X > 0 && resolution.Y > 0 && seen.Add(resolution))
            {
                list.Add(resolution);
            }
        }

        return list;
    }

    private static string FormatEntryLabel(Vector2I resolution, GodotTextScalePreset preset, float factor)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{resolution.X}x{resolution.Y}_{preset}_{factor:0.00}x");
    }
}
