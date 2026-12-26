// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     纯托管世界空间飘字数值聚合器：在短时间窗内合并同一目标与分类的连续伤害/治疗跳字，
///     支持同屏条目上限淘汰、上升位移推进与自定义格式化，避免高频 DoT/霰弹满屏堆叠掉帧。
/// </summary>
public sealed class FloatingNumberAggregator
{
    private readonly List<FloatingTextEntry> _entries = [];
    private readonly int _maxEntries;
    private readonly double _mergeWindowSeconds;
    private readonly float _riseSpeedPxPerSecond;
    private long _nextId;

    /// <summary>初始化飘字聚合器。</summary>
    /// <param name="maxEntries">同屏最大飘字数量上限（默认 <c>64</c>）。</param>
    /// <param name="mergeWindowSeconds">同目标同分类数值合并窗口（秒，默认 <c>0.25</c> 秒；设 0 禁用合并）。</param>
    /// <param name="riseSpeedPxPerSecond">飘字每秒向上飘移像素速率（默认 <c>42f</c>）。</param>
    public FloatingNumberAggregator(
        int maxEntries = 64,
        double mergeWindowSeconds = 0.25,
        float riseSpeedPxPerSecond = 42f)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEntries, 1);
        if (!double.IsFinite(mergeWindowSeconds) || mergeWindowSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(mergeWindowSeconds), mergeWindowSeconds, "Merge window must be non-negative.");
        }

        _maxEntries = maxEntries;
        _mergeWindowSeconds = mergeWindowSeconds;
        _riseSpeedPxPerSecond = float.IsFinite(riseSpeedPxPerSecond) ? riseSpeedPxPerSecond : 42f;
    }

    /// <summary>获取当前活跃飘字列表只读视图。</summary>
    public IReadOnlyList<FloatingTextEntry> Entries => _entries;

    /// <summary>推送一条数值飘字；若存在同一 <paramref name="targetId" /> 与 <paramref name="category" /> 且仍在合并窗内，则累加数值并刷新寿命。</summary>
    /// <param name="targetId">目标实体 ID（非 0 时参与合并；0 表示不合并的独立飘字）。</param>
    /// <param name="category">飘字分类标识（如 <c>"damage"</c>、<c>"heal"</c>）。</param>
    /// <param name="amount">数值增量。</param>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="color">文字颜色。</param>
    /// <param name="scale">文字缩放倍率（默认 <c>1.0f</c>）。</param>
    /// <param name="lifetimeSeconds">存活时长（秒，默认 <c>0.85</c> 秒）。</param>
    /// <param name="formatter">可选数值格式化委托；为空时以整数/小数紧凑格式输出。</param>
    /// <returns>新增或合并后的飘字条目。</returns>
    public FloatingTextEntry PushNumber(
        long targetId,
        string category,
        double amount,
        Vector2 worldPosition,
        Color color,
        float scale = 1.0f,
        double lifetimeSeconds = 0.85,
        Func<double, string>? formatter = null)
    {
        var safeCategory = category ?? string.Empty;
        var safeLifetime = double.IsFinite(lifetimeSeconds) && lifetimeSeconds > 0.05 ? lifetimeSeconds : 0.85;
        var safeScale = float.IsFinite(scale) && scale > 0.1f ? scale : 1.0f;

        if (targetId != 0 && _mergeWindowSeconds > 0.0)
        {
            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                var existing = _entries[i];
                if (existing.TargetId == targetId &&
                    existing.AgeSeconds <= _mergeWindowSeconds &&
                    string.Equals(existing.Category, safeCategory, StringComparison.Ordinal))
                {
                    var combined = existing.Amount + amount;
                    var updated = existing with
                    {
                        Amount = combined,
                        DisplayText = FormatAmount(combined, formatter),
                        WorldPosition = worldPosition,
                        Scale = MathF.Max(existing.Scale, safeScale),
                        AgeSeconds = 0.0,
                        LifetimeSeconds = Math.Max(existing.LifetimeSeconds, safeLifetime),
                    };
                    _entries[i] = updated;
                    return updated;
                }
            }
        }

        return AddEntry(targetId, safeCategory, amount, FormatAmount(amount, formatter), worldPosition, color, safeScale, safeLifetime);
    }

    /// <summary>推送一条纯文本状态飘字（不参与数值合并，如“闪避”、“免疫”）。</summary>
    /// <param name="text">展示文本。</param>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="color">文字颜色。</param>
    /// <param name="scale">文字缩放倍率。</param>
    /// <param name="lifetimeSeconds">存活时长（秒）。</param>
    /// <returns>新增的飘字条目。</returns>
    public FloatingTextEntry PushText(
        string text,
        Vector2 worldPosition,
        Color color,
        float scale = 1.0f,
        double lifetimeSeconds = 0.95)
    {
        var safeLifetime = double.IsFinite(lifetimeSeconds) && lifetimeSeconds > 0.05 ? lifetimeSeconds : 0.95;
        var safeScale = float.IsFinite(scale) && scale > 0.1f ? scale : 1.0f;
        return AddEntry(0L, "text", 0.0, text ?? string.Empty, worldPosition, color, safeScale, safeLifetime);
    }

    /// <summary>按帧增量推进全部飘字的上升位移与寿命并回收已过期条目。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="reducedMotion">开启减少动态时停止垂直上升位移，仅保持原位淡出。</param>
    public void Update(double deltaSeconds, bool reducedMotion = false)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0 || _entries.Count == 0)
        {
            return;
        }

        var dy = reducedMotion ? 0f : -_riseSpeedPxPerSecond * (float)deltaSeconds;
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            var nextAge = entry.AgeSeconds + deltaSeconds;
            if (nextAge >= entry.LifetimeSeconds)
            {
                _entries.RemoveAt(i);
            }
            else
            {
                _entries[i] = entry with
                {
                    AgeSeconds = nextAge,
                    WorldPosition = new Vector2(entry.WorldPosition.X, entry.WorldPosition.Y + dy),
                };
            }
        }
    }

    /// <summary>清空全部活跃飘字。</summary>
    public void Clear() => _entries.Clear();

    private FloatingTextEntry AddEntry(
        long targetId,
        string category,
        double amount,
        string displayText,
        Vector2 worldPosition,
        Color color,
        float scale,
        double lifetimeSeconds)
    {
        while (_entries.Count >= _maxEntries)
        {
            _entries.RemoveAt(0);
        }

        var entry = new FloatingTextEntry(
            ++_nextId,
            targetId,
            category,
            amount,
            displayText,
            worldPosition,
            color,
            scale,
            AgeSeconds: 0.0,
            lifetimeSeconds);
        _entries.Add(entry);
        return entry;
    }

    private static string FormatAmount(double value, Func<double, string>? formatter)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }

        var rounded = Math.Round(value, MidpointRounding.AwayFromZero);
        return Math.Abs(value - rounded) < 0.05
            ? rounded.ToString("0", CultureInfo.InvariantCulture)
            : value.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
