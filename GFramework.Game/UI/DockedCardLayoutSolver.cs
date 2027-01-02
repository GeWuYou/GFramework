// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     纯 C# 停靠卡片与 HUD 避让布局求解器（无引擎依赖）：
///     在逻辑视口安全区内计算首选停靠位置，并针对任意常驻 HUD 避让矩形集合进行确定性位移探测，
///     在无遮挡优先、最小剩余重叠面积次之、距首选落点最近兜底的准则下选出稳定落点。
/// </summary>
public static class DockedCardLayoutSolver
{
    private const float OverlapEpsilon = 0.5f;

    /// <summary>根据请求计算停靠卡片的安全视口落点与 HUD 避让结果。</summary>
    /// <param name="request">布局求解请求。</param>
    /// <returns>包含最终矩形、剩余重叠面积与是否发生避让偏移的 <see cref="DockedCardLayoutResult" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request" /> 为 <see langword="null" /> 时抛出。</exception>
    public static DockedCardLayoutResult Solve(DockedCardLayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var safeBounds = ComputeSafeBounds(request.ViewportRect, request.SafeInsets);
        var cardSize = SanitizeCardSize(request.CardSize, safeBounds, request.ClampSizeToViewport);
        var gap = SanitizeNonNegative(request.ObstacleGap, fallback: 8f);
        var obstacles = CollectValidObstacles(request.AvoidRects);

        var initial = ComputePreferredRect(request.Anchor, request.TargetRect, cardSize, safeBounds, gap, obstacles);
        var initialOverlap = ComputeTotalOverlap(initial, obstacles);
        if (obstacles.Count == 0 || initialOverlap <= OverlapEpsilon)
        {
            return new DockedCardLayoutResult(initial, initialOverlap, WasShifted: false);
        }

        var (best, bestOverlap) = SearchBestAvoidedCandidate(initial, initialOverlap, safeBounds, gap, obstacles);
        var shifted = MathF.Abs(best.X - initial.X) > OverlapEpsilon ||
                      MathF.Abs(best.Y - initial.Y) > OverlapEpsilon;
        return new DockedCardLayoutResult(best, bestOverlap, shifted);
    }

    private static UiLayoutRect ComputeSafeBounds(UiLayoutRect viewport, UiLayoutInsets insets)
    {
        var vx = float.IsFinite(viewport.X) ? viewport.X : 0f;
        var vy = float.IsFinite(viewport.Y) ? viewport.Y : 0f;
        var vw = float.IsFinite(viewport.Width) ? MathF.Max(0f, viewport.Width) : 0f;
        var vh = float.IsFinite(viewport.Height) ? MathF.Max(0f, viewport.Height) : 0f;

        var left = SanitizeNonNegative(insets.Left, fallback: 0f);
        var top = SanitizeNonNegative(insets.Top, fallback: 0f);
        var right = SanitizeNonNegative(insets.Right, fallback: 0f);
        var bottom = SanitizeNonNegative(insets.Bottom, fallback: 0f);

        var safeW = MathF.Max(0f, vw - left - right);
        var safeH = MathF.Max(0f, vh - top - bottom);
        return new UiLayoutRect(vx + left, vy + top, safeW, safeH);
    }

    private static UiLayoutSize SanitizeCardSize(UiLayoutSize size, UiLayoutRect safeBounds, bool clampToViewport)
    {
        var w = float.IsFinite(size.Width) ? MathF.Max(0f, size.Width) : 0f;
        var h = float.IsFinite(size.Height) ? MathF.Max(0f, size.Height) : 0f;
        if (clampToViewport && safeBounds.Width > 0f && safeBounds.Height > 0f)
        {
            w = MathF.Min(w, safeBounds.Width);
            h = MathF.Min(h, safeBounds.Height);
        }

        return new UiLayoutSize(w, h);
    }

    private static List<UiLayoutRect> CollectValidObstacles(IReadOnlyList<UiLayoutRect>? avoidRects)
    {
        if (avoidRects is null || avoidRects.Count == 0)
        {
            return [];
        }

        var list = new List<UiLayoutRect>(avoidRects.Count);
        for (var i = 0; i < avoidRects.Count; i++)
        {
            var rect = avoidRects[i];
            if (!rect.IsEmpty && float.IsFinite(rect.X) && float.IsFinite(rect.Y))
            {
                list.Add(rect);
            }
        }

        return list;
    }

    private static UiLayoutRect ComputePreferredRect(
        DockedCardAnchor anchor,
        UiLayoutRect? targetRect,
        UiLayoutSize cardSize,
        UiLayoutRect safeBounds,
        float gap,
        List<UiLayoutRect> obstacles)
    {
        if (anchor == DockedCardAnchor.AnchorTarget && targetRect is { } target && !target.IsEmpty)
        {
            return PickBestTargetAdjacentRect(target, cardSize, safeBounds, gap, obstacles);
        }

        var raw = ComputeEdgeAnchorRect(anchor, cardSize, safeBounds);
        return ClampToSafeBounds(raw, safeBounds);
    }

    private static UiLayoutRect PickBestTargetAdjacentRect(
        UiLayoutRect target,
        UiLayoutSize cardSize,
        UiLayoutRect safeBounds,
        float gap,
        List<UiLayoutRect> obstacles)
    {
        ReadOnlySpan<UiLayoutRect> sides =
        [
            ClampToSafeBounds(new UiLayoutRect(target.Right + gap, target.Y, cardSize.Width, cardSize.Height), safeBounds),
            ClampToSafeBounds(new UiLayoutRect(target.X - cardSize.Width - gap, target.Y, cardSize.Width, cardSize.Height), safeBounds),
            ClampToSafeBounds(new UiLayoutRect(target.X, target.Bottom + gap, cardSize.Width, cardSize.Height), safeBounds),
            ClampToSafeBounds(new UiLayoutRect(target.X, target.Y - cardSize.Height - gap, cardSize.Width, cardSize.Height), safeBounds),
        ];

        var best = sides[0];
        var bestPenalty = ComputeTotalOverlap(best, obstacles) + best.IntersectionArea(target);
        for (var i = 1; i < sides.Length; i++)
        {
            var candidate = sides[i];
            var penalty = ComputeTotalOverlap(candidate, obstacles) + candidate.IntersectionArea(target);
            if (penalty < bestPenalty - OverlapEpsilon)
            {
                best = candidate;
                bestPenalty = penalty;
            }
        }

        return best;
    }

    private static UiLayoutRect ComputeEdgeAnchorRect(
        DockedCardAnchor anchor,
        UiLayoutSize cardSize,
        UiLayoutRect safeBounds)
    {
        var centerX = safeBounds.X + ((safeBounds.Width - cardSize.Width) * 0.5f);
        var centerY = safeBounds.Y + ((safeBounds.Height - cardSize.Height) * 0.5f);
        var rightX = safeBounds.Right - cardSize.Width;
        var bottomY = safeBounds.Bottom - cardSize.Height;

        return anchor switch
        {
            DockedCardAnchor.TopLeft => new UiLayoutRect(safeBounds.X, safeBounds.Y, cardSize.Width, cardSize.Height),
            DockedCardAnchor.TopCenter => new UiLayoutRect(centerX, safeBounds.Y, cardSize.Width, cardSize.Height),
            DockedCardAnchor.TopRight => new UiLayoutRect(rightX, safeBounds.Y, cardSize.Width, cardSize.Height),
            DockedCardAnchor.MiddleLeft => new UiLayoutRect(safeBounds.X, centerY, cardSize.Width, cardSize.Height),
            DockedCardAnchor.MiddleRight => new UiLayoutRect(rightX, centerY, cardSize.Width, cardSize.Height),
            DockedCardAnchor.BottomLeft => new UiLayoutRect(safeBounds.X, bottomY, cardSize.Width, cardSize.Height),
            DockedCardAnchor.BottomCenter => new UiLayoutRect(centerX, bottomY, cardSize.Width, cardSize.Height),
            _ => new UiLayoutRect(rightX, bottomY, cardSize.Width, cardSize.Height),
        };
    }

    private static (UiLayoutRect Best, float BestOverlap) SearchBestAvoidedCandidate(
        UiLayoutRect initial,
        float initialOverlap,
        UiLayoutRect safeBounds,
        float gap,
        List<UiLayoutRect> obstacles)
    {
        var state = new CandidateSearchState(initial, initial, initialOverlap, BestDistSq: 0f);
        ProbeObstacleAdjacentCandidates(ref state, initial, safeBounds, gap, obstacles);
        if (state.BestOverlap > OverlapEpsilon)
        {
            ProbeFallbackAnchors(ref state, initial, safeBounds, obstacles);
        }

        return (state.Best, state.BestOverlap);
    }

    private static void ProbeObstacleAdjacentCandidates(
        ref CandidateSearchState state,
        UiLayoutRect initial,
        UiLayoutRect safeBounds,
        float gap,
        List<UiLayoutRect> obstacles)
    {
        for (var i = 0; i < obstacles.Count; i++)
        {
            var obs = obstacles[i];
            if (!initial.Intersects(obs))
            {
                continue;
            }

            EvaluateCandidate(ref state, new UiLayoutRect(initial.X, obs.Y - initial.Height - gap, initial.Width, initial.Height), safeBounds, obstacles);
            EvaluateCandidate(ref state, new UiLayoutRect(initial.X, obs.Bottom + gap, initial.Width, initial.Height), safeBounds, obstacles);
            EvaluateCandidate(ref state, new UiLayoutRect(obs.X - initial.Width - gap, initial.Y, initial.Width, initial.Height), safeBounds, obstacles);
            EvaluateCandidate(ref state, new UiLayoutRect(obs.Right + gap, initial.Y, initial.Width, initial.Height), safeBounds, obstacles);
        }
    }

    private static void ProbeFallbackAnchors(
        ref CandidateSearchState state,
        UiLayoutRect initial,
        UiLayoutRect safeBounds,
        List<UiLayoutRect> obstacles)
    {
        var cardSize = new UiLayoutSize(initial.Width, initial.Height);
        ReadOnlySpan<DockedCardAnchor> fallbacks =
        [
            DockedCardAnchor.BottomRight,
            DockedCardAnchor.BottomLeft,
            DockedCardAnchor.TopRight,
            DockedCardAnchor.TopLeft,
            DockedCardAnchor.MiddleRight,
            DockedCardAnchor.MiddleLeft,
        ];
        for (var i = 0; i < fallbacks.Length; i++)
        {
            EvaluateCandidate(ref state, ComputeEdgeAnchorRect(fallbacks[i], cardSize, safeBounds), safeBounds, obstacles);
        }
    }

    private static void EvaluateCandidate(
        ref CandidateSearchState state,
        UiLayoutRect rawCandidate,
        UiLayoutRect safeBounds,
        List<UiLayoutRect> obstacles)
    {
        var clamped = ClampToSafeBounds(rawCandidate, safeBounds);
        var overlap = ComputeTotalOverlap(clamped, obstacles);
        var dx = clamped.X - state.Initial.X;
        var dy = clamped.Y - state.Initial.Y;
        var distSq = (dx * dx) + (dy * dy);

        if (overlap < state.BestOverlap - OverlapEpsilon ||
            (MathF.Abs(overlap - state.BestOverlap) <= OverlapEpsilon && distSq < state.BestDistSq - OverlapEpsilon))
        {
            state = new CandidateSearchState(state.Initial, clamped, overlap, distSq);
        }
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct CandidateSearchState(
        UiLayoutRect Initial,
        UiLayoutRect Best,
        float BestOverlap,
        float BestDistSq);

    private static UiLayoutRect ClampToSafeBounds(UiLayoutRect rect, UiLayoutRect safeBounds)
    {
        if (safeBounds.Width <= 0f || safeBounds.Height <= 0f)
        {
            return rect;
        }

        var maxX = MathF.Max(safeBounds.X, safeBounds.Right - rect.Width);
        var maxY = MathF.Max(safeBounds.Y, safeBounds.Bottom - rect.Height);
        var x = Math.Clamp(rect.X, safeBounds.X, maxX);
        var y = Math.Clamp(rect.Y, safeBounds.Y, maxY);
        return new UiLayoutRect(x, y, rect.Width, rect.Height);
    }

    private static float ComputeTotalOverlap(UiLayoutRect candidate, List<UiLayoutRect> obstacles)
    {
        var total = 0f;
        for (var i = 0; i < obstacles.Count; i++)
        {
            total += candidate.IntersectionArea(obstacles[i]);
        }

        return total;
    }

    private static float SanitizeNonNegative(float value, float fallback) =>
        float.IsFinite(value) ? MathF.Max(0f, value) : fallback;
}
