// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace GFramework.Godot.Typography;

/// <summary>
///     <see cref="GodotTextScaleCoordinator{TRole, TPreset}" /> 的 Godot 运行期控件/窗口应用、主题刷新与场景树信号追踪实现。
/// </summary>
public sealed partial class GodotTextScaleCoordinator<TRole, TPreset>
{
    /// <summary>
    ///     为单个控件应用语义字号与可选角色字体，并登记可卸载的 <see cref="Node.TreeExiting" /> / <see cref="Node.TreeEntered" /> 自动追踪。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="role">语义角色。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void Apply(Control control, TRole role)
    {
        ArgumentNullException.ThrowIfNull(control);
        var entry = GetOrCreateControlEntry(control);
        entry.ConfigureRole(role);
        entry.AttachSignals(control);
        ApplyControlOverrides(control, entry, CurrentPreset);
    }

    /// <summary>
    ///     为单个控件应用正交的字号角色与字体角色（字号由 <paramref name="sizeRole" /> 解析，字体由 <paramref name="fontRole" /> 解析），
    ///     并登记可卸载的场景树生命周期追踪。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="sizeRole">用于解析像素字号的语义角色。</param>
    /// <param name="fontRole">用于解析字体的语义角色。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void Apply(Control control, TRole sizeRole, TRole fontRole)
    {
        ArgumentNullException.ThrowIfNull(control);
        var entry = GetOrCreateControlEntry(control);
        entry.ConfigureOrthogonalRoles(sizeRole, fontRole);
        entry.AttachSignals(control);
        ApplyControlOverrides(control, entry, CurrentPreset);
    }

    /// <summary>
    ///     为单个控件应用语义字号角色与自定义字体提供器（保持非均匀字号阶梯在档位切换时精确重算，且与
    ///     <see cref="Apply(Control, int, TRole?, int, int)" /> 保持零重载歧义），并登记可卸载的场景树生命周期追踪。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="sizeRole">用于解析像素字号的语义角色。</param>
    /// <param name="fontProvider">可选动态字体提供器；为空时回退至默认正文字体。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void ApplyWithFontProvider(Control control, TRole sizeRole, Func<Font?>? fontProvider)
    {
        ArgumentNullException.ThrowIfNull(control);
        var entry = GetOrCreateControlEntry(control);
        entry.ConfigureRoleWithCustomFont(sizeRole, fontProvider);
        entry.AttachSignals(control);
        ApplyControlOverrides(control, entry, CurrentPreset);
    }

    /// <summary>
    ///     为单个控件应用任意正整数基准像素字号与自定义字体提供器（无需伪造语义角色枚举，且与
    ///     <see cref="Apply(Control, int, TRole?, int, int)" /> 保持零重载歧义），
    ///     并登记可卸载的场景树生命周期追踪以便后续档位切换或字体栈更新时同步重算。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="fontProvider">可选动态字体提供器；为空时回退至默认正文字体。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void ApplyWithFontProvider(
        Control control,
        int baseFontSize,
        Func<Font?>? fontProvider,
        int minSize = 10,
        int maxSize = 96)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentOutOfRangeException.ThrowIfLessThan(baseFontSize, 1);

        var entry = GetOrCreateControlEntry(control);
        entry.ConfigureCustomBaseSize(baseFontSize, fontRole: null, minSize, maxSize, fontProvider);
        entry.AttachSignals(control);
        ApplyControlOverrides(control, entry, CurrentPreset);
    }

    /// <summary>
    ///     为单个控件应用任意正整数基准像素字号（按当前档位比例缩放并钳制）与可选角色字体，
    ///     并登记可卸载的场景树生命周期追踪，以便后续切换档位时同步重算字号。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="fontRole">可选角色字体键；为空时尝试使用默认正文字体。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void Apply(
        Control control,
        int baseFontSize,
        TRole? fontRole = null,
        int minSize = 10,
        int maxSize = 96)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentOutOfRangeException.ThrowIfLessThan(baseFontSize, 1);

        var entry = GetOrCreateControlEntry(control);
        entry.ConfigureCustomBaseSize(baseFontSize, fontRole, minSize, maxSize);
        entry.AttachSignals(control);
        ApplyControlOverrides(control, entry, CurrentPreset);
    }

    /// <summary>
    ///     为单个控件记录 1.0x 基准像素字号并立即按当前全局缩放倍率应用；
    ///     底层通过 <see cref="ConditionalWeakTable{TKey, TValue}" /> 与弱引用追踪控件，
    ///     在档位切换时自动重算字号并避免泄漏已释放控件。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void ApplyBaseSize(
        Control control,
        int baseFontSize,
        int minSize = 10,
        int maxSize = 96) =>
        Apply(control, baseFontSize, fontRole: null, minSize, maxSize);

    /// <summary>
    ///     为单个控件记录 1.0x 基准像素字号与语义角色字体，并随全局缩放系数自动同步。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="fontRole">用于解析字体的语义角色。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void ApplyBaseSize(
        Control control,
        int baseFontSize,
        TRole fontRole,
        int minSize = 10,
        int maxSize = 96) =>
        Apply(control, baseFontSize, fontRole, minSize, maxSize);

    /// <summary>尝试查询本协调器为指定控件记录的自定义 1.0x 基准像素字号。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">查找到的基准像素字号。</param>
    /// <returns>若控件已通过 <see cref="ApplyBaseSize(Control, int, int, int)" /> 或自定义基准字号重载登记则返回 <see langword="true" />。</returns>
    public bool TryGetBaseSize(Control control, out int baseFontSize)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (_controlEntries.TryGetValue(control, out var entry) && entry.UsesCustomBaseSize)
        {
            baseFontSize = entry.CustomBaseSize;
            return true;
        }

        baseFontSize = 0;
        return false;
    }

    /// <summary>
    ///     为单个 <see cref="Window" />（含 <see cref="AcceptDialog" /> / <see cref="ConfirmationDialog" />）应用标题栏
    ///     <c>title_font</c> 与 <c>title_font_size</c> 覆写，并登记可卸载的场景树生命周期追踪。
    /// </summary>
    /// <param name="window">目标窗口节点。</param>
    /// <param name="role">标题栏语义角色。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Window theme overrides and SceneTree signals.")]
    public void Apply(Window window, TRole role)
    {
        ArgumentNullException.ThrowIfNull(window);
        var entry = GetOrCreateWindowEntry(window);
        entry.ConfigureRole(role);
        entry.AttachSignals(window);
        ApplyWindowOverrides(window, entry, CurrentPreset);
    }

    /// <summary>
    ///     为单个 <see cref="Window" /> 应用任意正整数基准像素标题字号与可选角色标题字体，并登记可卸载的场景树生命周期追踪。
    /// </summary>
    /// <param name="window">目标窗口节点。</param>
    /// <param name="baseFontSize">1.0x 基准标题像素字号（必须大于 0）。</param>
    /// <param name="fontRole">可选角色字体键；为空时尝试使用默认正文字体。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Window theme overrides and SceneTree signals.")]
    public void Apply(
        Window window,
        int baseFontSize,
        TRole? fontRole = null,
        int minSize = 10,
        int maxSize = 96)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentOutOfRangeException.ThrowIfLessThan(baseFontSize, 1);

        var entry = GetOrCreateWindowEntry(window);
        entry.ConfigureCustomBaseSize(baseFontSize, fontRole, minSize, maxSize);
        entry.AttachSignals(window);
        ApplyWindowOverrides(window, entry, CurrentPreset);
    }

    /// <summary>
    ///     显式注销单个控件的文字缩放追踪并解除其 <see cref="Node.TreeExiting" /> / <see cref="Node.TreeEntered" /> 信号处理器。
    /// </summary>
    /// <param name="control">先前已注册的控件。</param>
    /// <returns>成功找到并注销返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Control signals.")]
    public bool Unregister(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!_controlEntries.TryGetValue(control, out var entry))
        {
            return false;
        }

        var removed = _trackedControls.Remove(entry.InstanceId);
        entry.DetachSignals(control);
        return removed;
    }

    /// <summary>
    ///     显式注销单个窗口的标题栏字号追踪并解除其 <see cref="Node.TreeExiting" /> / <see cref="Node.TreeEntered" /> 信号处理器。
    /// </summary>
    /// <param name="window">先前已注册的窗口。</param>
    /// <returns>成功找到并注销返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Window signals.")]
    public bool Unregister(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!_windowEntries.TryGetValue(window, out var entry))
        {
            return false;
        }

        var removed = _trackedWindows.Remove(entry.InstanceId);
        entry.DetachSignals(window);
        return removed;
    }

    /// <summary>立即按当前档位刷新活跃主题与所有已追踪控件和窗口（例如语言字体栈变更后）。</summary>
    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot ThemeDB and SceneTree.")]
    public void RefreshSceneTree()
    {
        ApplyToActiveThemes(CurrentPreset);
        RefreshTrackedEntries(_trackedControls, ApplyControlOverrides, CurrentPreset);
        RefreshTrackedEntries(_trackedWindows, ApplyWindowOverrides, CurrentPreset);
    }

    [ExcludeFromCodeCoverage(Justification = "Registers live Godot Control entry.")]
    private TrackedNodeEntry<Control> GetOrCreateControlEntry(Control control)
    {
        var id = control.GetInstanceId();
        var entry = _controlEntries.GetValue(
            control,
            c => new TrackedNodeEntry<Control>(
                this,
                c,
                id,
                static owner => owner._trackedControls,
                static (owner, node, tracked) => owner.ApplyControlOverrides(node, tracked, owner.CurrentPreset)));
        _trackedControls[id] = entry;
        return entry;
    }

    [ExcludeFromCodeCoverage(Justification = "Registers live Godot Window entry.")]
    private TrackedNodeEntry<Window> GetOrCreateWindowEntry(Window window)
    {
        var id = window.GetInstanceId();
        var entry = _windowEntries.GetValue(
            window,
            w => new TrackedNodeEntry<Window>(
                this,
                w,
                id,
                static owner => owner._trackedWindows,
                static (owner, node, tracked) => owner.ApplyWindowOverrides(node, tracked, owner.CurrentPreset)));
        _trackedWindows[id] = entry;
        return entry;
    }

    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Node signals on disposal.")]
    private void DetachAllTrackedNodes()
    {
        DetachAll(_trackedControls);
        DetachAll(_trackedWindows);
    }

    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Node signals for a tracked dictionary.")]
    private static void DetachAll<TNode>(Dictionary<ulong, TrackedNodeEntry<TNode>> tracked)
        where TNode : Node
    {
        foreach (var entry in tracked.Values)
        {
            if (entry.NodeRef.TryGetTarget(out var node) && GodotObject.IsInstanceValid(node))
            {
                entry.DetachSignals(node);
            }
        }

        tracked.Clear();
    }

    private int ResolveEntryFontSize<TNode>(TrackedNodeEntry<TNode> entry, TPreset preset)
        where TNode : Node
    {
        return entry.UsesCustomBaseSize
            ? ResolveSize(entry.CustomBaseSize, preset, entry.MinSize, entry.MaxSize)
            : ResolveSize(entry.Role, preset);
    }

    private Font? ResolveEntryFont<TNode>(TrackedNodeEntry<TNode> entry)
        where TNode : Node
    {
        if (entry.CustomFontProvider is { } provider)
        {
            return provider() ?? _defaultFontResolver?.Invoke();
        }

        if (entry.UsesCustomBaseSize)
        {
            return entry.OptionalFontRole.HasValue
                ? _roleFontResolver?.Invoke(entry.OptionalFontRole.Value) ?? _defaultFontResolver?.Invoke()
                : _defaultFontResolver?.Invoke();
        }

        var fontRole = entry.OptionalFontRole ?? entry.Role;
        return _roleFontResolver?.Invoke(fontRole);
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and LabelSettings.")]
    private void ApplyControlOverrides(Control control, TrackedNodeEntry<Control> entry, TPreset preset)
    {
        var fontSize = ResolveEntryFontSize(entry, preset);
        var font = ResolveEntryFont(entry);

        if (control is Label { LabelSettings: { } existingSettings } label)
        {
            var isOwned = entry.OwnedLabelSettings is not null &&
                          entry.OwnedLabelSettings.TryGetTarget(out var owned) &&
                          ReferenceEquals(owned, existingSettings);
            var action = GodotTextScaleCoordinator.DecideLabelSettingsAction(hasLabelSettings: true, isOwned);
            var targetSettings = existingSettings;
            if (action == GodotLabelSettingsAction.CloneAndMutate &&
                existingSettings.Duplicate() is LabelSettings cloned)
            {
                label.LabelSettings = cloned;
                entry.OwnedLabelSettings = new WeakReference<LabelSettings>(cloned);
                targetSettings = cloned;
            }

            targetSettings.FontSize = fontSize;
            if (font is not null)
            {
                targetSettings.Font = font;
            }
        }

        control.AddThemeFontSizeOverride(ThemeKeys.FontSizeName, fontSize);
        if (control is RichTextLabel)
        {
            for (var i = 0; i < ThemeKeys.RichTextFontSizeNames.Length; i++)
            {
                control.AddThemeFontSizeOverride(ThemeKeys.RichTextFontSizeNames[i], fontSize);
            }
        }

        if (font is not null)
        {
            control.AddThemeFontOverride(ThemeKeys.FontName, font);
            if (control is RichTextLabel)
            {
                control.AddThemeFontOverride(ThemeKeys.RichTextNormalFontName, font);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Window title theme overrides.")]
    private void ApplyWindowOverrides(Window window, TrackedNodeEntry<Window> entry, TPreset preset)
    {
        var fontSize = ResolveEntryFontSize(entry, preset);
        window.AddThemeFontSizeOverride(ThemeKeys.TitleFontSizeName, fontSize);

        var font = ResolveEntryFont(entry) ?? _defaultFontResolver?.Invoke();
        if (font is not null)
        {
            window.AddThemeFontOverride(ThemeKeys.TitleFontName, font);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot ThemeDB and SceneTree.")]
    private void ApplyToActiveThemes(TPreset preset)
    {
        var themes = CollectActiveThemes();
        var defaultSize = ResolveSize(_defaultBodyRole, preset);
        var regularFont = _defaultFontResolver?.Invoke();
        var syncWindowTitles = _windowTitleRole.HasValue && _windowTitleThemeTypeNames.Count > 0;
        var windowTitleSize = syncWindowTitles ? ResolveSize(_windowTitleRole!.Value, preset) : 0;
        var windowTitleFont = syncWindowTitles
            ? (_roleFontResolver?.Invoke(_windowTitleRole!.Value) ?? regularFont)
            : null;

        foreach (var theme in themes)
        {
            ApplyThemeRegularFonts(theme, regularFont);
            theme.DefaultFontSize = defaultSize;
            ApplyThemeScaledSizes(theme, preset);
            ApplyThemeSpecialProperties(theme, preset, regularFont);

            if (syncWindowTitles)
            {
                ApplyThemeWindowTitles(theme, windowTitleSize, windowTitleFont);
            }

            for (var i = 0; i < _themeSyncHooks.Count; i++)
            {
                _themeSyncHooks[i](theme, preset);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Theme special font_size and font entries.")]
    private void ApplyThemeSpecialProperties(Theme theme, TPreset preset, Font? regularFont)
    {
        for (var i = 0; i < _themeFontSizeProperties.Count; i++)
        {
            var (themeType, propertyName, role) = _themeFontSizeProperties[i];
            theme.SetFontSize(new StringName(propertyName), new StringName(themeType), ResolveSize(role, preset));
        }

        for (var i = 0; i < _themeFontRoles.Count; i++)
        {
            var (themeType, propertyName, fontRole) = _themeFontRoles[i];
            var font = _roleFontResolver?.Invoke(fontRole) ?? regularFont;
            if (font is not null)
            {
                theme.SetFont(new StringName(propertyName), new StringName(themeType), font);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Theme font entries.")]
    private void ApplyThemeRegularFonts(Theme theme, Font? regularFont)
    {
        if (regularFont is null)
        {
            return;
        }

        theme.DefaultFont = regularFont;
        for (var i = 0; i < _regularFontThemeTypes.Count; i++)
        {
            theme.SetFont(ThemeKeys.FontName, _regularFontThemeTypes[i], regularFont);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Theme font_size entries.")]
    private void ApplyThemeScaledSizes(Theme theme, TPreset preset)
    {
        for (var i = 0; i < _scaledThemeTypes.Count; i++)
        {
            var (themeType, role) = _scaledThemeTypes[i];
            theme.SetFontSize(ThemeKeys.FontSizeName, themeType, ResolveSize(role, preset));
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Theme Window title_font and title_font_size entries.")]
    private void ApplyThemeWindowTitles(Theme theme, int windowTitleSize, Font? windowTitleFont)
    {
        var themeTypes = ResolveWindowTitleStringNames();
        for (var i = 0; i < themeTypes.Count; i++)
        {
            var themeType = themeTypes[i];
            theme.SetFontSize(ThemeKeys.TitleFontSizeName, themeType, windowTitleSize);
            if (windowTitleFont is not null)
            {
                theme.SetFont(ThemeKeys.TitleFontName, themeType, windowTitleFont);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Materializes Godot StringName instances on live Godot runtime.")]
    private IReadOnlyList<StringName> ResolveWindowTitleStringNames()
    {
        if (_resolvedWindowTitleThemeTypes is not null)
        {
            return _resolvedWindowTitleThemeTypes;
        }

        var names = new StringName[_windowTitleThemeTypeNames.Count];
        for (var i = 0; i < _windowTitleThemeTypeNames.Count; i++)
        {
            names[i] = new StringName(_windowTitleThemeTypeNames[i]);
        }

        _resolvedWindowTitleThemeTypes = names;
        return names;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot ThemeDB and SceneTree.")]
    private static HashSet<Theme> CollectActiveThemes()
    {
        var themes = new HashSet<Theme>();
        TryAddTheme(themes, ThemeDB.GetProjectTheme());
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            TryAddTheme(themes, tree.Root?.Theme);
            if (tree.CurrentScene is Control currentControl)
            {
                TryAddTheme(themes, currentControl.Theme);
            }

            if (tree.Root is { } root)
            {
                CollectNodeThemes(root, themes);
            }
        }

        return themes;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot SceneTree node themes.")]
    private static void CollectNodeThemes(Node root, HashSet<Theme> themes)
    {
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is Control control)
            {
                TryAddTheme(themes, control.Theme);
            }
            else if (current is Window window)
            {
                TryAddTheme(themes, window.Theme);
            }

            var count = current.GetChildCount();
            for (var i = 0; i < count; i++)
            {
                stack.Push(current.GetChild(i));
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Checks GodotObject validity.")]
    private static void TryAddTheme(HashSet<Theme> target, Theme? theme)
    {
        if (theme is not null && GodotObject.IsInstanceValid(theme))
        {
            target.Add(theme);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates tracked Godot Nodes.")]
    private static void RefreshTrackedEntries<TNode>(
        Dictionary<ulong, TrackedNodeEntry<TNode>> tracked,
        Action<TNode, TrackedNodeEntry<TNode>, TPreset> apply,
        TPreset preset)
        where TNode : Node
    {
        if (tracked.Count == 0)
        {
            return;
        }

        List<ulong>? staleIds = null;
        foreach (var (id, entry) in tracked)
        {
            if (!entry.NodeRef.TryGetTarget(out var node) || !GodotObject.IsInstanceValid(node))
            {
                staleIds ??= [];
                staleIds.Add(id);
                continue;
            }

            apply(node, entry, preset);
        }

        if (staleIds is null)
        {
            return;
        }

        for (var i = 0; i < staleIds.Count; i++)
        {
            tracked.Remove(staleIds[i]);
        }
    }

    private static class ThemeKeys
    {
        public static readonly StringName FontSizeName = new("font_size");
        public static readonly StringName FontName = new("font");
        public static readonly StringName TitleFontName = new("title_font");
        public static readonly StringName TitleFontSizeName = new("title_font_size");
        public static readonly StringName RichTextNormalFontName = new("normal_font");
        public static readonly StringName[] RichTextFontSizeNames =
        [
            new("normal_font_size"),
            new("bold_font_size"),
            new("italics_font_size"),
            new("bold_italics_font_size"),
            new("mono_font_size"),
        ];
    }

    private sealed class TrackedNodeEntry<TNode>
        where TNode : Node
    {
        private readonly WeakReference<GodotTextScaleCoordinator<TRole, TPreset>> _ownerRef;
        private readonly Func<GodotTextScaleCoordinator<TRole, TPreset>, Dictionary<ulong, TrackedNodeEntry<TNode>>> _registrySelector;
        private readonly Action<GodotTextScaleCoordinator<TRole, TPreset>, TNode, TrackedNodeEntry<TNode>> _applyAction;
        private readonly Action _onTreeExiting;
        private readonly Action _onTreeEntered;
        private bool _signalsBound;

        public TrackedNodeEntry(
            GodotTextScaleCoordinator<TRole, TPreset> owner,
            TNode node,
            ulong instanceId,
            Func<GodotTextScaleCoordinator<TRole, TPreset>, Dictionary<ulong, TrackedNodeEntry<TNode>>> registrySelector,
            Action<GodotTextScaleCoordinator<TRole, TPreset>, TNode, TrackedNodeEntry<TNode>> applyAction)
        {
            _ownerRef = new WeakReference<GodotTextScaleCoordinator<TRole, TPreset>>(owner);
            NodeRef = new WeakReference<TNode>(node);
            InstanceId = instanceId;
            _registrySelector = registrySelector;
            _applyAction = applyAction;
            _onTreeExiting = HandleTreeExiting;
            _onTreeEntered = HandleTreeEntered;
        }

        public WeakReference<TNode> NodeRef
        {
            get;
        }

        public ulong InstanceId
        {
            get;
        }

        public TRole Role
        {
            get; private set;
        }

        public bool UsesCustomBaseSize
        {
            get; private set;
        }

        public int CustomBaseSize
        {
            get; private set;
        }

        public TRole? OptionalFontRole
        {
            get; private set;
        }

        public Func<Font?>? CustomFontProvider
        {
            get; private set;
        }

        public int MinSize { get; private set; } = 10;

        public int MaxSize { get; private set; } = 96;

        public WeakReference<LabelSettings>? OwnedLabelSettings
        {
            get; set;
        }

        public void ConfigureRole(TRole role)
        {
            UsesCustomBaseSize = false;
            Role = role;
            OptionalFontRole = null;
            CustomFontProvider = null;
        }

        public void ConfigureOrthogonalRoles(TRole sizeRole, TRole fontRole)
        {
            UsesCustomBaseSize = false;
            Role = sizeRole;
            OptionalFontRole = fontRole;
            CustomFontProvider = null;
        }

        public void ConfigureRoleWithCustomFont(TRole sizeRole, Func<Font?>? customFontProvider)
        {
            UsesCustomBaseSize = false;
            Role = sizeRole;
            OptionalFontRole = null;
            CustomFontProvider = customFontProvider;
        }

        public void ConfigureCustomBaseSize(
            int baseFontSize,
            TRole? fontRole,
            int minSize,
            int maxSize,
            Func<Font?>? customFontProvider = null)
        {
            UsesCustomBaseSize = true;
            CustomBaseSize = baseFontSize;
            OptionalFontRole = fontRole;
            CustomFontProvider = customFontProvider;
            MinSize = minSize;
            MaxSize = maxSize;
        }

        [ExcludeFromCodeCoverage(Justification = "Attaches live Godot Node signals.")]
        public void AttachSignals(TNode node)
        {
            if (_signalsBound)
            {
                return;
            }

            _signalsBound = true;
            node.TreeExiting += _onTreeExiting;
            node.TreeEntered += _onTreeEntered;
        }

        [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Node signals.")]
        public void DetachSignals(TNode node)
        {
            if (!_signalsBound)
            {
                return;
            }

            _signalsBound = false;
            node.TreeExiting -= _onTreeExiting;
            node.TreeEntered -= _onTreeEntered;
        }

        [ExcludeFromCodeCoverage(Justification = "Handles live Godot Node TreeExiting signal.")]
        private void HandleTreeExiting()
        {
            var hasOwner = _ownerRef.TryGetTarget(out var owner) && !owner._disposed;
            if (hasOwner)
            {
                _registrySelector(owner!).Remove(InstanceId);
            }

            if (NodeRef.TryGetTarget(out var node) && GodotObject.IsInstanceValid(node) &&
                (!hasOwner || node.IsQueuedForDeletion()))
            {
                DetachSignals(node);
            }
        }

        [ExcludeFromCodeCoverage(Justification = "Handles live Godot Node TreeEntered signal.")]
        private void HandleTreeEntered()
        {
            if (!NodeRef.TryGetTarget(out var node) || !GodotObject.IsInstanceValid(node))
            {
                return;
            }

            if (!_ownerRef.TryGetTarget(out var owner) || owner._disposed)
            {
                DetachSignals(node);
                return;
            }

            _registrySelector(owner)[InstanceId] = this;
            _applyAction(owner, node, this);
        }
    }
}
