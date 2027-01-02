// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     纯 C# 停靠卡片与 HUD 避让布局求解器（无引擎依赖）：
///     在逻辑视口安全区内计算首选停靠位置，并针对任意常驻 HUD 避让矩形集合进行确定性位移探测，
///     在无真实重叠优先、满足 <see cref="DockedCardLayoutRequest.ObstacleGap" /> 间距次之、距首选落点最近兜底的准则下选出稳定落点。
/// </summary>
public static class DockedCardLayoutSolver
{
    private const float OverlapEpsilon = 0.5f;

    /// <summary>根据请求计算停靠卡片的安全视口落点与 HUD 避让结果。</summary>
    /// <param name="request">布局求解请求。</param>
    /// <returns>包含最终矩形、剩余真实重叠面积与是否发生避让偏移的 <see cref="DockedCardLayoutResult" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request" /> 为 <see langword="null" /> 时抛出。</exception>
    public static DockedCardLayoutResult Solve(DockedCardLayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var safeBounds = ComputeSafeBounds(request.ViewportRect, request.SafeInsets);
        var cardSize = SanitizeCardSize(request.CardSize, safeBounds, request.ClampSizeToViewport);
        var gap = SanitizeNonNegative(request.ObstacleGap, fallback: 8f);
        var obstacles = CollectValidObstacles(request.AvoidRects);
        var expandedObstacles = BuildExpandedRects(obstacles, gap);
        var activeTarget = request.Anchor == DockedCardAnchor.AnchorTarget &&
                           request.TargetRect is { IsEmpty: false } target
            ? target
            : (UiLayoutRect?)null;
        var expandedTarget = activeTarget is { } t ? Inflate(t, gap) : (UiLayoutRect?)null;

        var context = new SolveContext(safeBounds, gap, obstacles, expandedObstacles, activeTarget, expandedTarget);
        var initial = ComputePreferredRect(request.Anchor, cardSize, context);
        var initialScore = EvaluateScore(initial, initial, context);
        if (obstacles.Count == 0 ||
            (initialScore.ActualPenalty <= OverlapEpsilon && initialScore.GapPenalty <= OverlapEpsilon))
        {
            return new DockedCardLayoutResult(initial, initialScore.ObstacleOverlap, WasShifted: false);
        }

        var bestState = SearchBestAvoidedCandidate(initial, initialScore, context);
        var shifted = MathF.Abs(bestState.Best.X - initial.X) > OverlapEpsilon ||
                      MathF.Abs(bestState.Best.Y - initial.Y) > OverlapEpsilon;
        return new DockedCardLayoutResult(bestState.Best, bestState.BestScore.ObstacleOverlap, shifted);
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

    private static List<UiLayoutRect> BuildExpandedRects(List<UiLayoutRect> obstacles, float gap)
    {
        if (obstacles.Count == 0)
        {
            return [];
        }

        var list = new List<UiLayoutRect>(obstacles.Count);
        for (var i = 0; i < obstacles.Count; i++)
        {
            list.Add(Inflate(obstacles[i], gap));
        }

        return list;
    }

    private static UiLayoutRect Inflate(UiLayoutRect rect, float gap) =>
        gap <= 0f
            ? rect
            : new UiLayoutRect(rect.X - gap, rect.Y - gap, rect.Width + (gap * 2f), rect.Height + (gap * 2f));

    private static UiLayoutRect ComputePreferredRect(
        DockedCardAnchor anchor,
        UiLayoutSize cardSize,
        SolveContext context)
    {
        if (context.ActiveTarget is { } target)
        {
            return PickBestTargetAdjacentRect(target, cardSize, context);
        }

        var raw = ComputeEdgeAnchorRect(anchor, cardSize, context.SafeBounds);
        return ClampToSafeBounds(raw, context.SafeBounds);
    }

    private static UiLayoutRect PickBestTargetAdjacentRect(
        UiLayoutRect target,
        UiLayoutSize cardSize,
        SolveContext context)
    {
        var gap = context.Gap;
        ReadOnlySpan<UiLayoutRect> sides =
        [
            ClampToSafeBounds(new UiLayoutRect(target.Right + gap, target.Y, cardSize.Width, cardSize.Height), context.SafeBounds),
            ClampToSafeBounds(new UiLayoutRect(target.X - cardSize.Width - gap, target.Y, cardSize.Width, cardSize.Height), context.SafeBounds),
            ClampToSafeBounds(new UiLayoutRect(target.X, target.Bottom + gap, cardSize.Width, cardSize.Height), context.SafeBounds),
            ClampToSafeBounds(new UiLayoutRect(target.X, target.Y - cardSize.Height - gap, cardSize.Width, cardSize.Height), context.SafeBounds),
        ];

        var best = sides[0];
        var bestScore = EvaluateScore(best, best, context);
        for (var i = 1; i < sides.Length; i++)
        {
            var candidate = sides[i];
            var score = EvaluateScore(candidate, candidate, context);
            if (IsBetterScore(score, bestScore))
            {
                best = candidate;
                bestScore = score;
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

    private static CandidateSearchState SearchBestAvoidedCandidate(
        UiLayoutRect initial,
        CandidateScore initialScore,
        SolveContext context)
    {
        var state = new CandidateSearchState(initial, initial, initialScore);
        ProbeObstacleAdjacentCandidates(ref state, initial, context);
        if (state.BestScore.ActualPenalty > OverlapEpsilon || state.BestScore.GapPenalty > OverlapEpsilon)
        {
            ProbeCombinedAxisCandidates(ref state, initial, context);
        }

        if (state.BestScore.ActualPenalty > OverlapEpsilon || state.BestScore.GapPenalty > OverlapEpsilon)
        {
            ProbeFallbackAnchors(ref state, initial, context);
        }

        return state;
    }

    private static void ProbeObstacleAdjacentCandidates(
        ref CandidateSearchState state,
        UiLayoutRect initial,
        SolveContext context)
    {
        var gap = context.Gap;
        for (var i = 0; i < context.Obstacles.Count; i++)
        {
            if (!initial.Intersects(context.ExpandedObstacles[i]))
            {
                continue;
            }

            var obs = context.Obstacles[i];
            EvaluateCandidate(ref state, new UiLayoutRect(initial.X, obs.Y - initial.Height - gap, initial.Width, initial.Height), context);
            EvaluateCandidate(ref state, new UiLayoutRect(initial.X, obs.Bottom + gap, initial.Width, initial.Height), context);
            EvaluateCandidate(ref state, new UiLayoutRect(obs.X - initial.Width - gap, initial.Y, initial.Width, initial.Height), context);
            EvaluateCandidate(ref state, new UiLayoutRect(obs.Right + gap, initial.Y, initial.Width, initial.Height), context);
        }
    }

    private static void ProbeCombinedAxisCandidates(
        ref CandidateSearchState state,
        UiLayoutRect initial,
        SolveContext context)
    {
        var xs = CollectAxisPositions(initial.X, initial.Width, context.SafeBounds.X, context.SafeBounds.Right, isHorizontal: true, context);
        var ys = CollectAxisPositions(initial.Y, initial.Height, context.SafeBounds.Y, context.SafeBounds.Bottom, isHorizontal: false, context);

        for (var xi = 0; xi < xs.Count; xi++)
        {
            var x = xs[xi];
            for (var yi = 0; yi < ys.Count; yi++)
            {
                EvaluateCandidate(ref state, new UiLayoutRect(x, ys[yi], initial.Width, initial.Height), context);
            }
        }
    }

    private static List<float> CollectAxisPositions(
        float initialCoord,
        float cardExtent,
        float safeStart,
        float safeEnd,
        bool isHorizontal,
        SolveContext context)
    {
        var maxCoord = MathF.Max(safeStart, safeEnd - cardExtent);
        var coords = new List<float>((context.Obstacles.Count * 2) + 6);
        AddClampedUnique(coords, initialCoord, safeStart, maxCoord);
        AddClampedUnique(coords, safeStart, safeStart, maxCoord);
        AddClampedUnique(coords, maxCoord, safeStart, maxCoord);

        var gap = context.Gap;
        for (var i = 0; i < context.Obstacles.Count; i++)
        {
            var obs = context.Obstacles[i];
            var start = isHorizontal ? obs.X : obs.Y;
            var end = isHorizontal ? obs.Right : obs.Bottom;
            AddClampedUnique(coords, start - cardExtent - gap, safeStart, maxCoord);
            AddClampedUnique(coords, end + gap, safeStart, maxCoord);
        }

        if (context.ActiveTarget is { } target)
        {
            var start = isHorizontal ? target.X : target.Y;
            var end = isHorizontal ? target.Right : target.Bottom;
            AddClampedUnique(coords, start - cardExtent - gap, safeStart, maxCoord);
            AddClampedUnique(coords, end + gap, safeStart, maxCoord);
        }

        return coords;
    }

    private static void AddClampedUnique(List<float> coords, float value, float min, float max)
    {
        var clamped = Math.Clamp(value, min, max);
        for (var i = 0; i < coords.Count; i++)
        {
            if (MathF.Abs(coords[i] - clamped) <= OverlapEpsilon)
            {
                return;
            }
        }

        coords.Add(clamped);
    }

    private static void ProbeFallbackAnchors(
        ref CandidateSearchState state,
        UiLayoutRect initial,
        SolveContext context)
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
            EvaluateCandidate(ref state, ComputeEdgeAnchorRect(fallbacks[i], cardSize, context.SafeBounds), context);
        }
    }

    private static void EvaluateCandidate(
        ref CandidateSearchState state,
        UiLayoutRect rawCandidate,
        SolveContext context)
    {
        var clamped = ClampToSafeBounds(rawCandidate, context.SafeBounds);
        var score = EvaluateScore(clamped, state.Initial, context);
        if (IsBetterScore(score, state.BestScore))
        {
            state = new CandidateSearchState(state.Initial, clamped, score);
        }
    }

    private static CandidateScore EvaluateScore(
        UiLayoutRect candidate,
        UiLayoutRect initial,
        SolveContext context)
    {
        var obstacleOverlap = ComputeTotalOverlap(candidate, context.Obstacles);
        var targetOverlap = context.ActiveTarget is { } target ? candidate.IntersectionArea(target) : 0f;
        var gapPenalty = ComputeTotalOverlap(candidate, context.ExpandedObstacles) +
                         (context.ExpandedTarget is { } expandedTarget ? candidate.IntersectionArea(expandedTarget) : 0f);
        var dx = candidate.X - initial.X;
        var dy = candidate.Y - initial.Y;
        var distSq = (dx * dx) + (dy * dy);
        return new CandidateScore(obstacleOverlap, obstacleOverlap + targetOverlap, gapPenalty, distSq);
    }

    private static bool IsBetterScore(CandidateScore candidate, CandidateScore currentBest)
    {
        if (candidate.ActualPenalty < currentBest.ActualPenalty - OverlapEpsilon)
        {
            return true;
        }

        if (candidate.ActualPenalty > currentBest.ActualPenalty + OverlapEpsilon)
        {
            return false;
        }

        if (candidate.GapPenalty < currentBest.GapPenalty - OverlapEpsilon)
        {
            return true;
        }

        if (candidate.GapPenalty > currentBest.GapPenalty + OverlapEpsilon)
        {
            return false;
        }

        return candidate.DistSq < currentBest.DistSq - OverlapEpsilon;
    }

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

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct CandidateScore(
        float ObstacleOverlap,
        float ActualPenalty,
        float GapPenalty,
        float DistSq);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct CandidateSearchState(
        UiLayoutRect Initial,
        UiLayoutRect Best,
        CandidateScore BestScore);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct SolveContext(
        UiLayoutRect SafeBounds,
        float Gap,
        List<UiLayoutRect> Obstacles,
        List<UiLayoutRect> ExpandedObstacles,
        UiLayoutRect? ActiveTarget,
        UiLayoutRect? ExpandedTarget);
}
