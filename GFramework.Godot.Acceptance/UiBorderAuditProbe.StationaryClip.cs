// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using GFramework.Godot.UI;

namespace GFramework.Godot.Acceptance;

public static partial class UiBorderAuditProbe
{
    /// <summary>
    ///     描述沿控件树向下传播的有效静止裁剪上下文（由所有外层非豁免 <c>ClipContents = true</c> 祖先矩形交集计算得到）。
    /// </summary>
    /// <param name="HostPath">导致有效裁剪约束的祖先路径（多级共同收紧时以 <c>-&gt;</c> 串联）。</param>
    /// <param name="EffectiveRect">当前子树实际受限的有效全局裁剪矩形。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct StationaryClipContext(string HostPath, Rect2 EffectiveRect);

    /// <summary>
    ///     根据当前控件是否为豁免裁剪边界及其 <c>ClipContents</c> 矩形，推进向下传递给子节点的有效静止裁剪上下文（纯托管可测试辅助）。
    /// </summary>
    /// <param name="current">父级传入的有效裁剪上下文；无裁剪祖先时为 <see langword="null" />。</param>
    /// <param name="nodePath">当前控件的场景路径。</param>
    /// <param name="nodeRect">当前控件的全局矩形。</param>
    /// <param name="clipContents">当前控件是否开启 <c>ClipContents</c>。</param>
    /// <param name="isExemptBoundary">当前控件是否属于滚动/编辑/动画折叠/显式豁免边界（若是则隔离其后代，不再继承外层裁剪约束）。</param>
    /// <returns>应传递给后代节点的有效静止裁剪上下文。</returns>
    internal static StationaryClipContext? StepStationaryClipContext(
        StationaryClipContext? current,
        string nodePath,
        Rect2 nodeRect,
        bool clipContents,
        bool isExemptBoundary)
    {
        if (isExemptBoundary)
        {
            return null;
        }

        if (!clipContents || nodeRect.Size.X <= 1f || nodeRect.Size.Y <= 1f)
        {
            return current;
        }

        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        if (current is not { } outer)
        {
            return new StationaryClipContext(safePath, nodeRect);
        }

        var left = MathF.Max(outer.EffectiveRect.Position.X, nodeRect.Position.X);
        var top = MathF.Max(outer.EffectiveRect.Position.Y, nodeRect.Position.Y);
        var right = MathF.Min(outer.EffectiveRect.End.X, nodeRect.End.X);
        var bottom = MathF.Min(outer.EffectiveRect.End.Y, nodeRect.End.Y);
        if (right - left <= 1f || bottom - top <= 1f)
        {
            // 内层宿主完全落于外层裁剪区之外：保留外层裁剪边界，避免交集退化为 0x0 导致后续越界检查被跳过。
            return outer;
        }

        var intersected = new Rect2(left, top, right - left, bottom - top);
        var hostPath = ResolveIntersectedClipHostPath(outer, safePath, nodeRect, intersected);
        return new StationaryClipContext(hostPath, intersected);
    }

    private static string ResolveIntersectedClipHostPath(
        StationaryClipContext outer,
        string innerPath,
        Rect2 innerRect,
        Rect2 intersected)
    {
        const float eps = 0.01f;
        var outerTightened = intersected.Position.X > innerRect.Position.X + eps ||
                             intersected.Position.Y > innerRect.Position.Y + eps ||
                             intersected.End.X < innerRect.End.X - eps ||
                             intersected.End.Y < innerRect.End.Y - eps;
        var innerTightened = intersected.Position.X > outer.EffectiveRect.Position.X + eps ||
                             intersected.Position.Y > outer.EffectiveRect.Position.Y + eps ||
                             intersected.End.X < outer.EffectiveRect.End.X - eps ||
                             intersected.End.Y < outer.EffectiveRect.End.Y - eps;

        if (!outerTightened)
        {
            return innerPath;
        }

        return !innerTightened ? outer.HostPath : $"{outer.HostPath} -> {innerPath}";
    }
    /// <summary>
    ///     评估单个子控件的全局矩形是否超出其静止态 <c>ClipContents = true</c> 祖先裁剪边界（纯托管可测试辅助）。
    /// </summary>
    /// <param name="childPath">被裁剪子控件的完整场景路径。</param>
    /// <param name="childRect">子控件全局矩形。</param>
    /// <param name="clipHostPath">开启 <c>ClipContents</c> 的静止态祖先容器路径。</param>
    /// <param name="clipHostRect">静止态祖先容器全局矩形。</param>
    /// <param name="tolerancePx">允许的边界容差（像素，默认 <c>2f</c>）。</param>
    /// <returns>存在越界裁切时返回严重级别为 <c>error</c> 的 <see cref="UiReadabilityIssue" />；合规时返回 <see langword="null" />。</returns>
    public static UiReadabilityIssue? EvaluateStationaryClipOverflow(
        string childPath,
        Rect2 childRect,
        string clipHostPath,
        Rect2 clipHostRect,
        float tolerancePx = 2f)
    {
        if (clipHostRect.Size.X <= 1f || clipHostRect.Size.Y <= 1f ||
            childRect.Size.X <= 0f || childRect.Size.Y <= 0f)
        {
            return null;
        }

        var safeTol = float.IsFinite(tolerancePx) && tolerancePx >= 0f ? tolerancePx : 2f;
        if (childRect.Position.X < clipHostRect.Position.X - safeTol ||
            childRect.Position.Y < clipHostRect.Position.Y - safeTol ||
            childRect.End.X > clipHostRect.End.X + safeTol ||
            childRect.End.Y > clipHostRect.End.Y + safeTol)
        {
            var safeChild = string.IsNullOrWhiteSpace(childPath) ? "<unknown>" : childPath;
            var safeHost = string.IsNullOrWhiteSpace(clipHostPath) ? "<unknown>" : clipHostPath;
            return new UiReadabilityIssue(
                "error",
                "stationary_clip_overflow",
                safeChild,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{safeChild}' rect ({childRect.Position.X:F1},{childRect.Position.Y:F1} {childRect.Size.X:F1}x{childRect.Size.Y:F1}) overflows stationary ClipContents ancestor '{safeHost}' rect ({clipHostRect.Position.X:F1},{clipHostRect.Position.Y:F1} {clipHostRect.Size.X:F1}x{clipHostRect.Size.Y:F1})."));
        }

        return null;
    }

    /// <summary>
    ///     判定控件类型是否属于自带滚动或原生内部裁剪语义的内置豁免控件类型（纯托管可测试辅助）。
    /// </summary>
    /// <param name="controlType">候选 <see cref="Control" /> 的运行时类型。</param>
    /// <returns>应豁免静止裁剪宿主检测时返回 <see langword="true" />。</returns>
    internal static bool IsStationaryClipOverflowExemptControlType(Type controlType)
    {
        ArgumentNullException.ThrowIfNull(controlType);
        return typeof(ScrollContainer).IsAssignableFrom(controlType) ||
               typeof(LineEdit).IsAssignableFrom(controlType) ||
               typeof(TextEdit).IsAssignableFrom(controlType) ||
               typeof(RichTextLabel).IsAssignableFrom(controlType) ||
               typeof(SpinBox).IsAssignableFrom(controlType) ||
               typeof(OptionButton).IsAssignableFrom(controlType) ||
               typeof(TabBar).IsAssignableFrom(controlType) ||
               typeof(Tree).IsAssignableFrom(controlType) ||
               typeof(ItemList).IsAssignableFrom(controlType) ||
               typeof(SubViewportContainer).IsAssignableFrom(controlType);
    }

    /// <summary>
    ///     扫描场景子树内全部可见交互与文本控件，检测静止态非滚动 <c>ClipContents = true</c> 祖先导致的静默裁切越界。
    ///     自动跳过内置滚动/编辑控件、正处于过渡动画中的 <see cref="GodotCollapsibleContainer" />、携带豁免元数据或位于名称白名单中的宿主。
    /// </summary>
    /// <param name="root">待检查场景子树根节点。</param>
    /// <param name="options">可选边框与裁剪审计配置；为空时使用 <see cref="UiBorderAuditOptions.CreateDefault" />。</param>
    /// <returns>发现的所有静止态裁剪越界问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Walks live Godot SceneTree Control hierarchy and rects.")]
    public static IReadOnlyList<UiReadabilityIssue> InspectStationaryClipOverflow(
        Node root,
        UiBorderAuditOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        var opt = options ?? UiBorderAuditOptions.CreateDefault();
        var ignored = opt.IgnoredSubtreeNames is { Count: > 0 }
            ? new HashSet<string>(opt.IgnoredSubtreeNames, StringComparer.Ordinal)
            : null;
        var exemptNames = opt.ExemptClipHostNames is { Count: > 0 }
            ? new HashSet<string>(opt.ExemptClipHostNames, StringComparer.Ordinal)
            : null;
        var exemptMetaKey = string.IsNullOrWhiteSpace(opt.ClipExemptMetaKey)
            ? null
            : new StringName(opt.ClipExemptMetaKey.Trim());
        var issues = new List<UiReadabilityIssue>();

        InspectStationaryClipRecursive(
            root,
            activeClip: null,
            ignored,
            exemptNames,
            exemptMetaKey,
            opt.ClipOverflowTolerancePx,
            issues);
        return issues;
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot Control tree and computes global rects.")]
    private static void InspectStationaryClipRecursive(
        Node node,
        StationaryClipContext? activeClip,
        HashSet<string>? ignoredSubtrees,
        HashSet<string>? exemptHostNames,
        StringName? exemptMetaKey,
        float tolerancePx,
        List<UiReadabilityIssue> issues)
    {
        if (ignoredSubtrees is not null && ignoredSubtrees.Contains(node.Name.ToString()))
        {
            return;
        }

        if (node is CanvasLayer or Window or SubViewport)
        {
            activeClip = null;
        }
        else if (node is Control ctrl)
        {
            if (!ctrl.IsVisibleInTree())
            {
                return;
            }

            if (ctrl.TopLevel)
            {
                activeClip = null;
            }

            var ctrlPath = GodotUiReadabilityProbe.GetControlNodePath(ctrl);
            var ctrlRect = ctrl.GetGlobalRect();
            var hasExemptMeta = exemptMetaKey is not null && ctrl.HasMeta(exemptMetaKey);
            if (activeClip is { } clip &&
                ctrl is Label or RichTextLabel or BaseButton or LineEdit or SpinBox &&
                !hasExemptMeta)
            {
                var issue = EvaluateStationaryClipOverflow(
                    ctrlPath,
                    ctrlRect,
                    clip.HostPath,
                    clip.EffectiveRect,
                    tolerancePx);
                if (issue is not null)
                {
                    issues.Add(issue);
                }
            }

            var isExemptBoundary = IsStationaryClipBoundaryExempt(ctrl, hasExemptMeta, exemptHostNames);
            activeClip = StepStationaryClipContext(activeClip, ctrlPath, ctrlRect, ctrl.ClipContents, isExemptBoundary);
        }

        foreach (var child in node.GetChildren())
        {
            InspectStationaryClipRecursive(
                child,
                activeClip,
                ignoredSubtrees,
                exemptHostNames,
                exemptMetaKey,
                tolerancePx,
                issues);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control clip state and metadata.")]
    private static bool IsStationaryClipBoundaryExempt(
        Control ctrl,
        bool hasExemptMeta,
        HashSet<string>? exemptHostNames) =>
        hasExemptMeta ||
        IsStationaryClipOverflowExemptControlType(ctrl.GetType()) ||
        ctrl is GodotCollapsibleContainer { IsAnimating: true } ||
        (ctrl.ClipContents && exemptHostNames is not null && exemptHostNames.Contains(ctrl.Name.ToString()));
}
