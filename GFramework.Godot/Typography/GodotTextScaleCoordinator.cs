// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace GFramework.Godot.Typography;

/// <summary>
///     泛型 UI 语义字号与实时档位缩放协调器：
///     统一驱动活跃 <see cref="Theme" /> 的默认控件字号与已注册 <see cref="Control" /> 实例的语义角色字号/字体覆写，
///     并在控件退出场景树时自动注销追踪以避免句柄泄漏。
/// </summary>
/// <typeparam name="TRole">语义字号角色枚举类型（例如正文、标题、数字 HUD）。</typeparam>
/// <typeparam name="TPreset">全局文字缩放档位枚举类型（例如标准、大号、特大号）。</typeparam>
public sealed class GodotTextScaleCoordinator<TRole, TPreset>
    where TRole : struct, Enum
    where TPreset : struct, Enum
{
    private static readonly StringName FontSizeName = new("font_size");
    private static readonly StringName FontName = new("font");
    private static readonly StringName[] _richTextFontSizeNames =
    [
        new("normal_font_size"),
        new("bold_font_size"),
        new("italics_font_size"),
        new("bold_italics_font_size"),
        new("mono_font_size"),
    ];
    private static readonly StringName _richTextNormalFontName = new("normal_font");

    private readonly Func<TRole, TPreset, int> _sizeResolver;
    private readonly Func<TPreset, TPreset> _presetNormalizer;
    private readonly Func<TRole, Font?>? _roleFontResolver;
    private readonly Func<Font?>? _defaultFontResolver;
    private readonly TRole _defaultBodyRole;
    private readonly TPreset _baselinePreset;
    private readonly IReadOnlyList<StringName> _regularFontThemeTypes;
    private readonly IReadOnlyList<(StringName ThemeType, TRole Role)> _scaledThemeTypes;
    private readonly ConditionalWeakTable<Control, TrackedControlEntry> _controlEntries = [];
    private readonly Dictionary<ulong, TrackedControlEntry> _trackedControls = [];

    /// <summary>
    ///     初始化 UI 文字缩放协调器。
    /// </summary>
    /// <param name="initialPreset">初始字号档位。</param>
    /// <param name="defaultBodyRole">用作 <see cref="Theme.DefaultFontSize" /> 的默认正文角色。</param>
    /// <param name="sizeResolver">根据角色与档位解析像素字号的委托。</param>
    /// <param name="presetNormalizer">可选的档位归一化委托（防反序列化越界值）。</param>
    /// <param name="roleFontResolver">可选的角色专属字体解析器（如展示衬线体或等宽数字体）。</param>
    /// <param name="defaultFontResolver">可选的默认正文字体解析器。</param>
    /// <param name="regularFontThemeTypes">需要同步应用默认字体的主题控件类型名称集合。</param>
    /// <param name="scaledThemeTypes">需要同步应用语义字号的主题控件类型与角色映射集合。</param>
    public GodotTextScaleCoordinator(
        TPreset initialPreset,
        TRole defaultBodyRole,
        Func<TRole, TPreset, int> sizeResolver,
        Func<TPreset, TPreset>? presetNormalizer = null,
        Func<TRole, Font?>? roleFontResolver = null,
        Func<Font?>? defaultFontResolver = null,
        IReadOnlyList<StringName>? regularFontThemeTypes = null,
        IReadOnlyList<(StringName ThemeType, TRole Role)>? scaledThemeTypes = null)
    {
        _sizeResolver = sizeResolver ?? throw new ArgumentNullException(nameof(sizeResolver));
        _presetNormalizer = presetNormalizer ?? (static preset => preset);
        _roleFontResolver = roleFontResolver;
        _defaultFontResolver = defaultFontResolver;
        _defaultBodyRole = defaultBodyRole;
        _regularFontThemeTypes = regularFontThemeTypes ?? [];
        _scaledThemeTypes = scaledThemeTypes ?? [];
        _baselinePreset = _presetNormalizer(initialPreset);
        CurrentPreset = _baselinePreset;
    }

    /// <summary>获取当前生效的全局文字字号档位。</summary>
    public TPreset CurrentPreset
    {
        get;
        private set;
    }

    /// <summary>当全局文字档位发生实际变更后触发。</summary>
    public event EventHandler? TextSizeChanged;

    /// <summary>解析当前档位下指定语义角色的像素字号。</summary>
    /// <param name="role">语义角色。</param>
    /// <returns>解析后的像素字号。</returns>
    public int ResolveSize(TRole role) => ResolveSize(role, CurrentPreset);

    /// <summary>解析指定档位与语义角色的像素字号。</summary>
    /// <param name="role">语义角色。</param>
    /// <param name="preset">字号档位。</param>
    /// <returns>解析后的像素字号。</returns>
    public int ResolveSize(TRole role, TPreset preset) => Math.Max(8, _sizeResolver(role, _presetNormalizer(preset)));

    /// <summary>
    ///     根据当前档位相对于初始基准档位的正文缩放倍率，为画布绘制（如 <c>CanvasItem.DrawString</c>）解析并钳制像素字号。
    /// </summary>
    /// <param name="baseSize">基准像素字号。</param>
    /// <param name="minSize">允许的最小像素字号。</param>
    /// <param name="maxSize">允许的最大像素字号。</param>
    /// <returns>按当前文字档位缩放并钳制至 <c>[minSize, maxSize]</c> 的像素字号。</returns>
    public int ResolveCanvasSize(int baseSize, int minSize, int maxSize)
    {
        var baselineBody = Math.Max(1, ResolveSize(_defaultBodyRole, _baselinePreset));
        var currentBody = Math.Max(1, ResolveSize(_defaultBodyRole, CurrentPreset));
        var scale = currentBody / (float)baselineBody;
        return GodotTextScaleCoordinator.ResolveCanvasSize(baseSize, scale, minSize, maxSize);
    }

    /// <summary>
    ///     为单个控件应用语义字号与可选角色字体，并登记安全的 <see cref="Node.TreeExiting" /> 自动注销追踪。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="role">语义角色。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void Apply(Control control, TRole role)
    {
        ArgumentNullException.ThrowIfNull(control);
        ApplyControlOverrides(control, role, CurrentPreset);

        var id = control.GetInstanceId();
        var entry = _controlEntries.GetValue(control, static c => new TrackedControlEntry(new WeakReference<Control>(c)));
        entry.Role = role;
        _trackedControls[id] = entry;
        if (!entry.SignalsBound)
        {
            entry.SignalsBound = true;
            control.TreeExiting += () => _trackedControls.Remove(id);
            control.TreeEntered += () =>
            {
                if (entry.ControlRef.TryGetTarget(out var live) && GodotObject.IsInstanceValid(live))
                {
                    _trackedControls[id] = entry;
                    ApplyControlOverrides(live, entry.Role, CurrentPreset);
                }
            };
        }
    }

    /// <summary>
    ///     切换全局文字缩放档位，同步更新所有活跃主题与已追踪控件，并在档位变化时触发 <see cref="TextSizeChanged" />。
    /// </summary>
    /// <param name="preset">目标字号档位。</param>
    /// <param name="applyToSceneTree">是否同步刷新当前场景树中的活跃主题与控件（纯单元测试可传 <see langword="false" />）。</param>
    public void SetPreset(TPreset preset, bool applyToSceneTree = true)
    {
        var normalized = _presetNormalizer(preset);
        var changed = !EqualityComparer<TPreset>.Default.Equals(CurrentPreset, normalized);
        CurrentPreset = normalized;

        if (applyToSceneTree)
        {
            RefreshSceneTree();
        }

        if (changed)
        {
            TextSizeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>立即按当前档位刷新活跃主题与所有已追踪控件（例如语言字体栈变更后）。</summary>
    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot ThemeDB and SceneTree.")]
    public void RefreshSceneTree()
    {
        ApplyToActiveThemes(CurrentPreset);
        RefreshTrackedControls(CurrentPreset);
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides.")]
    private void ApplyControlOverrides(Control control, TRole role, TPreset preset)
    {
        var fontSize = ResolveSize(role, preset);
        control.AddThemeFontSizeOverride(FontSizeName, fontSize);
        if (control is RichTextLabel)
        {
            for (var i = 0; i < _richTextFontSizeNames.Length; i++)
            {
                control.AddThemeFontSizeOverride(_richTextFontSizeNames[i], fontSize);
            }
        }

        if (_roleFontResolver?.Invoke(role) is { } font)
        {
            control.AddThemeFontOverride(FontName, font);
            if (control is RichTextLabel)
            {
                control.AddThemeFontOverride(_richTextNormalFontName, font);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot ThemeDB and SceneTree.")]
    private void ApplyToActiveThemes(TPreset preset)
    {
        var themes = CollectActiveThemes();
        var defaultSize = ResolveSize(_defaultBodyRole, preset);
        var regularFont = _defaultFontResolver?.Invoke();
        foreach (var theme in themes)
        {
            if (regularFont is not null)
            {
                theme.DefaultFont = regularFont;
                for (var i = 0; i < _regularFontThemeTypes.Count; i++)
                {
                    theme.SetFont(FontName, _regularFontThemeTypes[i], regularFont);
                }
            }

            theme.DefaultFontSize = defaultSize;
            for (var i = 0; i < _scaledThemeTypes.Count; i++)
            {
                var (themeType, role) = _scaledThemeTypes[i];
                theme.SetFontSize(FontSizeName, themeType, ResolveSize(role, preset));
            }
        }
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

    [ExcludeFromCodeCoverage(Justification = "Mutates tracked Godot Controls.")]
    private void RefreshTrackedControls(TPreset preset)
    {
        if (_trackedControls.Count == 0)
        {
            return;
        }

        List<ulong>? staleIds = null;
        foreach (var (id, entry) in _trackedControls)
        {
            if (!entry.ControlRef.TryGetTarget(out var control) || !GodotObject.IsInstanceValid(control))
            {
                staleIds ??= [];
                staleIds.Add(id);
                continue;
            }

            ApplyControlOverrides(control, entry.Role, preset);
        }

        if (staleIds is null)
        {
            return;
        }

        for (var i = 0; i < staleIds.Count; i++)
        {
            _trackedControls.Remove(staleIds[i]);
        }
    }

    private sealed class TrackedControlEntry(WeakReference<Control> controlRef)
    {
        public WeakReference<Control> ControlRef { get; } = controlRef;

        public TRole Role
        {
            get;
            set;
        }

        public bool SignalsBound
        {
            get;
            set;
        }
    }
}

/// <summary>
///     非泛型静态入口与默认工厂，提供开箱即用的内置语义字号表以及画布绘制字号钳制工具。
/// </summary>
public static class GodotTextScaleCoordinator
{
    /// <summary>
    ///     使用内置 <see cref="GodotFontRole" /> 与 <see cref="GodotTextScalePreset" /> 枚举创建默认文字缩放协调器。
    /// </summary>
    /// <param name="initialPreset">初始字号档位（默认 <see cref="GodotTextScalePreset.Standard" />）。</param>
    /// <param name="roleFontResolver">可选的角色专属字体解析器。</param>
    /// <param name="defaultFontResolver">可选的默认正文字体解析器。</param>
    /// <param name="regularFontThemeTypes">需要同步应用默认字体的主题控件类型名称集合。</param>
    /// <param name="scaledThemeTypes">需要同步应用语义字号的主题控件类型与角色映射集合。</param>
    /// <returns>配置完成的默认协调器实例。</returns>
    public static GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset> CreateDefault(
        GodotTextScalePreset initialPreset = GodotTextScalePreset.Standard,
        Func<GodotFontRole, Font?>? roleFontResolver = null,
        Func<Font?>? defaultFontResolver = null,
        IReadOnlyList<StringName>? regularFontThemeTypes = null,
        IReadOnlyList<(StringName ThemeType, GodotFontRole Role)>? scaledThemeTypes = null)
    {
        return new GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset>(
            initialPreset,
            GodotFontRole.Body,
            ResolveDefaultSize,
            NormalizeDefaultPreset,
            roleFontResolver,
            defaultFontResolver,
            regularFontThemeTypes,
            scaledThemeTypes);
    }

    /// <summary>
    ///     将画布绘制字号安全钳制到合法像素区间 <c>[minSize, maxSize]</c>（当区间反转时自动对齐上界）。
    /// </summary>
    /// <param name="baseSize">基准像素字号。</param>
    /// <param name="minSize">最小像素字号下限。</param>
    /// <param name="maxSize">最大像素字号上限。</param>
    /// <returns>安全钳制后的像素字号。</returns>
    public static int ResolveCanvasSize(int baseSize, int minSize, int maxSize) =>
        ResolveCanvasSize(baseSize, scale: 1f, minSize, maxSize);

    /// <summary>
    ///     将画布绘制字号按指定倍率缩放后安全钳制到 <c>[minSize, maxSize]</c>。
    /// </summary>
    /// <param name="baseSize">基准像素字号。</param>
    /// <param name="scale">文字缩放倍率（非有限或非正值回退为 <c>1f</c>）。</param>
    /// <param name="minSize">最小像素字号下限。</param>
    /// <param name="maxSize">最大像素字号上限。</param>
    /// <returns>缩放并钳制后的像素字号。</returns>
    public static int ResolveCanvasSize(int baseSize, float scale, int minSize, int maxSize)
    {
        var safeMin = Math.Max(1, minSize);
        var safeMax = Math.Max(safeMin, maxSize);
        var safeScale = float.IsFinite(scale) && scale > 0f ? scale : 1f;
        var scaled = (int)MathF.Round(Math.Max(1, baseSize) * safeScale, MidpointRounding.AwayFromZero);
        return Math.Clamp(scaled, safeMin, safeMax);
    }

    /// <summary>规范化默认字号档位枚举值，防止越界反序列化值。</summary>
    /// <param name="preset">待规范化档位。</param>
    /// <returns>合法档位枚举值。</returns>
    public static GodotTextScalePreset NormalizeDefaultPreset(GodotTextScalePreset preset) =>
        Enum.IsDefined(preset) ? preset : GodotTextScalePreset.Standard;

    /// <summary>按内置默认语义阶梯解析指定角色与档位的像素字号。</summary>
    /// <param name="role">内置语义字号角色。</param>
    /// <param name="preset">内置文字缩放档位。</param>
    /// <returns>像素字号。</returns>
    public static int ResolveDefaultSize(GodotFontRole role, GodotTextScalePreset preset)
    {
        var baseSize = role switch
        {
            GodotFontRole.Caption => 13,
            GodotFontRole.Body => 16,
            GodotFontRole.Subtitle => 20,
            GodotFontRole.Title => 26,
            GodotFontRole.Display => 32,
            GodotFontRole.NumericHud => 18,
            _ => 16,
        };

        var scale = NormalizeDefaultPreset(preset) switch
        {
            GodotTextScalePreset.Compact => 0.90f,
            GodotTextScalePreset.Large => 1.15f,
            GodotTextScalePreset.ExtraLarge => 1.30f,
            _ => 1.00f,
        };

        return ResolveCanvasSize(baseSize, scale, minSize: 10, maxSize: 96);
    }
}
