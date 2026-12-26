// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     在相邻簇共享边界上扫描连续双侧可通行区段，并按最大入口宽度切分生成双向入口对。
/// </summary>
internal static class HpaBorderPortalExtractor
{
    /// <summary>
    ///     提取垂直边界（左侧簇 <c>(cx, cy)</c> 与右侧簇 <c>(cx + 1, cy)</c>）上的入口对。
    /// </summary>
    /// <param name="costs">行优先网格代价数组。</param>
    /// <param name="width">网格宽度。</param>
    /// <param name="height">网格高度。</param>
    /// <param name="clusterSize">簇边长。</param>
    /// <param name="maxEntranceWidth">单个连续开口切分的最大宽度。</param>
    /// <param name="leftClusterX">左侧簇列号。</param>
    /// <param name="clusterY">簇行号。</param>
    /// <param name="output">接收新入口对的输出列表（调用前会被清空）。</param>
    /// <param name="previousScratch">调用方复用的旧入口快照缓冲列表，避免每次边界提取分配临时数组。</param>
    /// <returns>若新入口对序列与调用前原有内容存在差异则返回 <see langword="true" />。</returns>
    public static bool ExtractVerticalBorder(
        byte[] costs,
        int width,
        int height,
        int clusterSize,
        int maxEntranceWidth,
        int leftClusterX,
        int clusterY,
        List<HpaPortalPair> output,
        List<HpaPortalPair> previousScratch)
    {
        previousScratch.Clear();
        previousScratch.AddRange(output);
        output.Clear();

        var xLeft = ((leftClusterX + 1) * clusterSize) - 1;
        var xRight = xLeft + 1;
        var yStart = clusterY * clusterSize;
        var yEnd = Math.Min(yStart + clusterSize, height);

        ScanRun(
            costs,
            width,
            fixedA: xLeft,
            fixedB: xRight,
            isVertical: true,
            lineStart: yStart,
            lineEnd: yEnd,
            maxEntranceWidth,
            output);

        var changed = !SequenceEquals(previousScratch, output);
        previousScratch.Clear();
        return changed;
    }

    /// <summary>
    ///     提取水平边界（上侧簇 <c>(cx, cy)</c> 与下侧簇 <c>(cx, cy + 1)</c>）上的入口对。
    /// </summary>
    /// <param name="costs">行优先网格代价数组。</param>
    /// <param name="width">网格宽度。</param>
    /// <param name="clusterSize">簇边长。</param>
    /// <param name="maxEntranceWidth">单个连续开口切分的最大宽度。</param>
    /// <param name="clusterX">簇列号。</param>
    /// <param name="topClusterY">上侧簇行号。</param>
    /// <param name="output">接收新入口对的输出列表（调用前会被清空）。</param>
    /// <param name="previousScratch">调用方复用的旧入口快照缓冲列表，避免每次边界提取分配临时数组。</param>
    /// <returns>若新入口对序列与调用前原有内容存在差异则返回 <see langword="true" />。</returns>
    public static bool ExtractHorizontalBorder(
        byte[] costs,
        int width,
        int clusterSize,
        int maxEntranceWidth,
        int clusterX,
        int topClusterY,
        List<HpaPortalPair> output,
        List<HpaPortalPair> previousScratch)
    {
        previousScratch.Clear();
        previousScratch.AddRange(output);
        output.Clear();

        var yTop = ((topClusterY + 1) * clusterSize) - 1;
        var yBottom = yTop + 1;
        var xStart = clusterX * clusterSize;
        var xEnd = Math.Min(xStart + clusterSize, width);

        ScanRun(
            costs,
            width,
            fixedA: yTop,
            fixedB: yBottom,
            isVertical: false,
            lineStart: xStart,
            lineEnd: xEnd,
            maxEntranceWidth,
            output);

        var changed = !SequenceEquals(previousScratch, output);
        previousScratch.Clear();
        return changed;
    }

    private static void ScanRun(
        byte[] costs,
        int width,
        int fixedA,
        int fixedB,
        bool isVertical,
        int lineStart,
        int lineEnd,
        int maxEntranceWidth,
        List<HpaPortalPair> output)
    {
        var pos = lineStart;
        while (pos < lineEnd)
        {
            if (GetBorderPairCost(costs, width, fixedA, fixedB, pos, isVertical) == 0)
            {
                pos++;
                continue;
            }

            var runStart = pos;
            while (pos < lineEnd && GetBorderPairCost(costs, width, fixedA, fixedB, pos, isVertical) > 0)
            {
                pos++;
            }

            var runEnd = pos - 1;
            EmitRunPortals(costs, width, fixedA, fixedB, isVertical, runStart, runEnd, maxEntranceWidth, output);
        }
    }

    private static void EmitRunPortals(
        byte[] costs,
        int width,
        int fixedA,
        int fixedB,
        bool isVertical,
        int runStart,
        int runEnd,
        int maxEntranceWidth,
        List<HpaPortalPair> output)
    {
        var segStart = runStart;
        while (segStart <= runEnd)
        {
            // 先按剩余区段长度限幅再相加，防止 maxEntranceWidth == int.MaxValue 时发生整数溢出。
            var segEnd = segStart + Math.Min(maxEntranceWidth, runEnd - segStart + 1) - 1;
            var bestPos = SelectBestPortalPosition(costs, width, fixedA, fixedB, isVertical, segStart, segEnd);

            if (isVertical)
            {
                output.Add(new HpaPortalPair(fixedA, bestPos, fixedB, bestPos));
            }
            else
            {
                output.Add(new HpaPortalPair(bestPos, fixedA, bestPos, fixedB));
            }

            segStart = segEnd + 1;
        }
    }

    private static int SelectBestPortalPosition(
        byte[] costs,
        int width,
        int fixedA,
        int fixedB,
        bool isVertical,
        int segStart,
        int segEnd)
    {
        // 在双侧代价之和最小的位置放置入口；平局时选择最接近段中点的位置以保证稳定对称。
        var midDoubled = segStart + segEnd;
        var bestPos = segStart;
        var bestCost = int.MaxValue;
        var bestCenterDist = int.MaxValue;

        for (var p = segStart; p <= segEnd; p++)
        {
            var costSum = GetBorderPairCost(costs, width, fixedA, fixedB, p, isVertical);
            var centerDist = Math.Abs((p * 2) - midDoubled);
            if (costSum < bestCost || (costSum == bestCost && centerDist < bestCenterDist))
            {
                bestCost = costSum;
                bestCenterDist = centerDist;
                bestPos = p;
            }
        }

        return bestPos;
    }

    private static int GetBorderPairCost(
        byte[] costs,
        int width,
        int fixedA,
        int fixedB,
        int along,
        bool isVertical)
    {
        var costA = isVertical ? costs[(along * width) + fixedA] : costs[(fixedA * width) + along];
        if (costA == 0)
        {
            return 0;
        }

        var costB = isVertical ? costs[(along * width) + fixedB] : costs[(fixedB * width) + along];
        if (costB == 0)
        {
            return 0;
        }

        return costA + costB;
    }

    private static bool SequenceEquals(List<HpaPortalPair> previous, List<HpaPortalPair> current)
    {
        if (previous.Count != current.Count)
        {
            return false;
        }

        for (var i = 0; i < previous.Count; i++)
        {
            if (previous[i] != current[i])
            {
                return false;
            }
        }

        return true;
    }
}
