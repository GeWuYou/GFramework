// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Godot.UI;

namespace GFramework.Godot.Acceptance;

public static partial class UiBorderAuditProbe
{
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
            activeClipHost: null,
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
        Control? activeClipHost,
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

        if (node is Control ctrl)
        {
            if (!ctrl.IsVisibleInTree())
            {
                return;
            }

            if (activeClipHost is not null &&
                ctrl is Label or RichTextLabel or BaseButton or LineEdit or SpinBox &&
                (exemptMetaKey is null || !ctrl.HasMeta(exemptMetaKey)))
            {
                var issue = EvaluateStationaryClipOverflow(
                    GodotUiReadabilityProbe.GetControlNodePath(ctrl),
                    ctrl.GetGlobalRect(),
                    GodotUiReadabilityProbe.GetControlNodePath(activeClipHost),
                    activeClipHost.GetGlobalRect(),
                    tolerancePx);
                if (issue is not null)
                {
                    issues.Add(issue);
                }
            }

            activeClipHost = ResolveNextStationaryClipHost(ctrl, activeClipHost, exemptHostNames, exemptMetaKey);
        }

        foreach (var child in node.GetChildren())
        {
            InspectStationaryClipRecursive(
                child,
                activeClipHost,
                ignoredSubtrees,
                exemptHostNames,
                exemptMetaKey,
                tolerancePx,
                issues);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control clip state and metadata.")]
    private static Control? ResolveNextStationaryClipHost(
        Control ctrl,
        Control? current,
        HashSet<string>? exemptHostNames,
        StringName? exemptMetaKey)
    {
        if (!ctrl.ClipContents || (exemptMetaKey is not null && ctrl.HasMeta(exemptMetaKey)))
        {
            return current;
        }

        if (IsStationaryClipOverflowExemptControlType(ctrl.GetType()))
        {
            return current;
        }

        if (ctrl is GodotCollapsibleContainer { IsAnimating: true })
        {
            return current;
        }

        if (exemptHostNames is not null && exemptHostNames.Contains(ctrl.Name.ToString()))
        {
            return current;
        }

        return ctrl;
    }
}
