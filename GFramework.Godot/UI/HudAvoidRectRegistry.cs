// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管 HUD 避让矩形注册表：
///     集中记录顶部资源栏、小地图、底部操作栏等常驻 HUD 占用区域，为悬浮检查卡、Tooltip 与浮动气泡提供
///     确定性的避让定位计算，防止浮层遮挡关键 HUD 信息或溢出视口安全区。
/// </summary>
public sealed class HudAvoidRectRegistry
{
    private readonly Dictionary<string, Func<Rect2?>> _providers = new(StringComparer.Ordinal);

    /// <summary>获取当前已注册的 HUD 避让区域数量。</summary>
    public int Count => _providers.Count;

    /// <summary>注册或替换一个静态 HUD 避让矩形。</summary>
    /// <param name="regionId">稳定区域标识（如 <c>"TopHud"</c>、<c>"Minimap"</c>）。</param>
    /// <param name="rect">区域全局矩形。</param>
    public void SetRect(string regionId, Rect2 rect)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(regionId);
        _providers[regionId] = () => rect;
    }

    /// <summary>注册或替换一个按需采样的动态 HUD 避让矩形提供器（返回 <see langword="null" /> 表示当前不可见无需避让）。</summary>
    /// <param name="regionId">稳定区域标识。</param>
    /// <param name="rectProvider">返回最新全局矩形的委托。</param>
    public void Register(string regionId, Func<Rect2?> rectProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(regionId);
        ArgumentNullException.ThrowIfNull(rectProvider);
        _providers[regionId] = rectProvider;
    }

    /// <summary>移除指定标识的 HUD 避让区域。</summary>
    /// <param name="regionId">区域标识。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    public bool Unregister(string regionId)
    {
        if (string.IsNullOrWhiteSpace(regionId))
        {
            return false;
        }

        return _providers.Remove(regionId);
    }

    /// <summary>清空全部已注册的 HUD 避让区域。</summary>
    public void Clear() => _providers.Clear();

    /// <summary>采集当前全部有效且具正面积的 HUD 避让矩形快照。</summary>
    /// <returns>当前生效的避让矩形列表。</returns>
    public IReadOnlyList<Rect2> CollectActiveRects()
    {
        var rects = new List<Rect2>(_providers.Count);
        foreach (var provider in _providers.Values)
        {
            var rect = provider();
            if (rect is { Size: { X: > 0.5f, Y: > 0.5f } } valid)
            {
                rects.Add(valid);
            }
        }

        return rects;
    }

    /// <summary>
    ///     为候选浮层矩形计算避开已注册 HUD 区域且仍位于视口安全区内的推荐位置；
    ///     若原位置已无冲突则直接返回原位置（经视口夹取），否则在上下左右候选位移中择优选择冲突面积最小的落点。
    /// </summary>
    /// <param name="candidate">初始候选浮层全局矩形。</param>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="margin">与视口边界及避让区域之间的间距（像素，默认 <c>8f</c>）。</param>
    /// <returns>避让并视口夹取后的最终浮层矩形。</returns>
    public Rect2 ResolveAvoidedRect(Rect2 candidate, Rect2 viewportRect, float margin = 8f)
    {
        var safeMargin = float.IsFinite(margin) ? MathF.Max(0f, margin) : 8f;
        var clamped = ClampToViewport(candidate, viewportRect, safeMargin);
        var obstacles = CollectActiveRects();
        if (obstacles.Count == 0 || ComputeTotalOverlapArea(clamped, obstacles) <= 0.5f)
        {
            return clamped;
        }

        var best = clamped;
        var bestOverlap = ComputeTotalOverlapArea(clamped, obstacles);
        for (var i = 0; i < obstacles.Count; i++)
        {
            var obs = obstacles[i];
            if (!clamped.Intersects(obs))
            {
                continue;
            }

            ReadOnlySpan<Vector2> probes =
            [
                new Vector2(clamped.Position.X, obs.Position.Y - clamped.Size.Y - safeMargin),
                new Vector2(clamped.Position.X, obs.End.Y + safeMargin),
                new Vector2(obs.Position.X - clamped.Size.X - safeMargin, clamped.Position.Y),
                new Vector2(obs.End.X + safeMargin, clamped.Position.Y),
            ];

            for (var p = 0; p < probes.Length; p++)
            {
                var shifted = ClampToViewport(new Rect2(probes[p], clamped.Size), viewportRect, safeMargin);
                var overlap = ComputeTotalOverlapArea(shifted, obstacles);
                if (overlap < bestOverlap - 0.5f)
                {
                    best = shifted;
                    bestOverlap = overlap;
                    if (bestOverlap <= 0.5f)
                    {
                        return best;
                    }
                }
            }
        }

        return best;
    }

    private static Rect2 ClampToViewport(Rect2 rect, Rect2 viewport, float margin)
    {
        if (viewport.Size.X <= 0.5f || viewport.Size.Y <= 0.5f)
        {
            return rect;
        }

        var minX = viewport.Position.X + margin;
        var minY = viewport.Position.Y + margin;
        var maxX = MathF.Max(minX, viewport.End.X - margin - rect.Size.X);
        var maxY = MathF.Max(minY, viewport.End.Y - margin - rect.Size.Y);
        var x = Math.Clamp(rect.Position.X, minX, maxX);
        var y = Math.Clamp(rect.Position.Y, minY, maxY);
        return new Rect2(new Vector2(x, y), rect.Size);
    }

    private static float ComputeTotalOverlapArea(Rect2 rect, IReadOnlyList<Rect2> obstacles)
    {
        var total = 0f;
        for (var i = 0; i < obstacles.Count; i++)
        {
            var intersection = rect.Intersection(obstacles[i]);
            if (intersection.Size.X > 0f && intersection.Size.Y > 0f)
            {
                total += intersection.Size.X * intersection.Size.Y;
            }
        }

        return total;
    }
}
