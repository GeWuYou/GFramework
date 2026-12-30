// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace GFramework.Godot.Typography;

/// <summary>
///     泛型 UI 语义字号与实时档位缩放协调器：
///     统一驱动活跃 <see cref="Theme" /> 的默认控件字号、弹窗与窗口标题栏（<c>Window.title_font</c> / <c>title_font_size</c>）、
///     已注册 <see cref="Control" />（含 <see cref="LabelSettings" /> 安全克隆）与 <see cref="Window" /> 的语义角色或自定义基准像素字号，
///     可与 <see cref="GodotLocaleFontStack" /> 联动同步，并通过可卸载的弱引用委托彻底避免 <see cref="Node.TreeExiting" /> 句柄与闭包泄漏。
/// </summary>
/// <typeparam name="TRole">语义字号角色枚举类型（例如正文、标题、数字 HUD、弹窗标题）。</typeparam>
/// <typeparam name="TPreset">全局文字缩放档位枚举类型（例如标准、大号、特大号）。</typeparam>
public sealed partial class GodotTextScaleCoordinator<TRole, TPreset> : IDisposable
    where TRole : struct, Enum
    where TPreset : struct, Enum
{
    private readonly Func<TRole, TPreset, int> _sizeResolver;
    private readonly Func<TPreset, TPreset> _presetNormalizer;
    private readonly Func<TRole, Font?>? _roleFontResolver;
    private readonly Func<Font?>? _defaultFontResolver;
    private readonly TRole _defaultBodyRole;
    private readonly TPreset _baselinePreset;
    private readonly IReadOnlyList<StringName> _regularFontThemeTypes;
    private readonly IReadOnlyList<(StringName ThemeType, TRole Role)> _scaledThemeTypes;
    private readonly ConditionalWeakTable<Control, TrackedNodeEntry<Control>> _controlEntries = [];
    private readonly Dictionary<ulong, TrackedNodeEntry<Control>> _trackedControls = [];
    private readonly ConditionalWeakTable<Window, TrackedNodeEntry<Window>> _windowEntries = [];
    private readonly Dictionary<ulong, TrackedNodeEntry<Window>> _trackedWindows = [];
    private IReadOnlyList<string> _windowTitleThemeTypeNames = [];
    private IReadOnlyList<StringName>? _resolvedWindowTitleThemeTypes;
    private TRole? _windowTitleRole;
    private GodotLocaleFontStack? _fontStack;
    private bool _syncSceneTreeOnFontStackChange = true;
    private bool _disposed;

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

    /// <summary>获取当前档位相对于初始基准档位的正文缩放倍率。</summary>
    public float CurrentScaleFactor => ResolveScaleFactor(CurrentPreset);

    /// <summary>获取已配置的窗口/确认弹窗标题同步语义角色；未启用时为 <see langword="null" />。</summary>
    public TRole? WindowTitleRole => _windowTitleRole;

    /// <summary>获取当前配置为同步 <c>title_font</c> / <c>title_font_size</c> 的主题类型名称列表（纯托管字符串，无原生互操作）。</summary>
    public IReadOnlyList<string> WindowTitleThemeTypes => _windowTitleThemeTypeNames;

    /// <summary>获取当前已追踪的控件数量。</summary>
    public int TrackedControlCount => _trackedControls.Count;

    /// <summary>获取当前已追踪的窗口数量。</summary>
    public int TrackedWindowCount => _trackedWindows.Count;

    /// <summary>获取当前关联的语言字体回退栈；未绑定时为 <see langword="null" />。</summary>
    public GodotLocaleFontStack? BoundFontStack => _fontStack;

    /// <summary>当全局文字档位发生实际变更后触发。</summary>
    public event EventHandler? TextSizeChanged;

    /// <summary>当已绑定的 <see cref="GodotLocaleFontStack" /> 完成语言切换同步并通知本协调器时触发。</summary>
    public event EventHandler<GodotLocaleSyncedEventArgs>? FontStackSynced;

    /// <summary>计算指定档位相对于初始基准档位的正文缩放倍率。</summary>
    /// <param name="preset">目标字号档位。</param>
    /// <returns>正有限缩放倍率。</returns>
    public float ResolveScaleFactor(TPreset preset)
    {
        var baselineBody = Math.Max(1, ResolveSize(_defaultBodyRole, _baselinePreset));
        var targetBody = Math.Max(1, ResolveSize(_defaultBodyRole, preset));
        return targetBody / (float)baselineBody;
    }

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
    ///     按当前档位相对于初始基准档位的缩放倍率，为任意正整数基准像素字号解析并钳制目标像素字号。
    /// </summary>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="minSize">允许的最小像素字号（默认 <c>10</c>）。</param>
    /// <param name="maxSize">允许的最大像素字号（默认 <c>96</c>）。</param>
    /// <returns>缩放并钳制后的整数像素字号。</returns>
    public int ResolveSize(int baseFontSize, int minSize = 10, int maxSize = 96) =>
        ResolveSize(baseFontSize, CurrentPreset, minSize, maxSize);

    /// <summary>
    ///     按指定档位相对于初始基准档位的缩放倍率，为任意正整数基准像素字号解析并钳制目标像素字号。
    /// </summary>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="preset">目标字号档位。</param>
    /// <param name="minSize">允许的最小像素字号（默认 <c>10</c>）。</param>
    /// <param name="maxSize">允许的最大像素字号（默认 <c>96</c>）。</param>
    /// <returns>缩放并钳制后的整数像素字号。</returns>
    public int ResolveSize(int baseFontSize, TPreset preset, int minSize = 10, int maxSize = 96)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(baseFontSize, 1);
        return GodotLocaleFontStack.ComputeScaledFontSize(baseFontSize, ResolveScaleFactor(preset), minSize, maxSize);
    }

    /// <summary>
    ///     解析窗口/确认弹窗标题栏在指定或当前档位下的像素字号；未配置 <see cref="WindowTitleRole" /> 时回退至默认正文角色。
    /// </summary>
    /// <param name="preset">可选目标档位；为空时使用 <see cref="CurrentPreset" />。</param>
    /// <returns>窗口标题栏像素字号。</returns>
    public int ResolveWindowTitleSize(TPreset? preset = null) =>
        ResolveSize(_windowTitleRole ?? _defaultBodyRole, preset ?? CurrentPreset);

    /// <summary>
    ///     根据当前档位相对于初始基准档位的正文缩放倍率，为画布绘制（如 <c>CanvasItem.DrawString</c>）解析并钳制像素字号。
    /// </summary>
    /// <param name="baseSize">基准像素字号。</param>
    /// <param name="minSize">允许的最小像素字号。</param>
    /// <param name="maxSize">允许的最大像素字号。</param>
    /// <returns>按当前文字档位缩放并钳制至 <c>[minSize, maxSize]</c> 的像素字号。</returns>
    public int ResolveCanvasSize(int baseSize, int minSize, int maxSize) =>
        GodotTextScaleCoordinator.ResolveCanvasSize(baseSize, CurrentScaleFactor, minSize, maxSize);

    /// <summary>
    ///     配置窗口与确认弹窗（<c>Window</c> / <c>AcceptDialog</c> / <c>ConfirmationDialog</c>）标题栏字体与字号同步策略。
    /// </summary>
    /// <param name="windowTitleRole">用于窗口标题栏的语义字号与字体角色。</param>
    /// <param name="windowTitleThemeTypes">可选自定义主题类型名称集合；为空时使用框架默认窗口与弹窗类型集合。</param>
    public void ConfigureWindowTitleSync(
        TRole windowTitleRole,
        IReadOnlyList<string>? windowTitleThemeTypes = null)
    {
        _windowTitleRole = windowTitleRole;
        _windowTitleThemeTypeNames = windowTitleThemeTypes is { Count: > 0 }
            ? windowTitleThemeTypes
            : GodotTextScaleCoordinator.DefaultWindowTitleTypes;
        _resolvedWindowTitleThemeTypes = null;
    }

    /// <summary>
    ///     使用预构造的 <see cref="StringName" /> 集合配置窗口与确认弹窗标题栏字体与字号同步策略。
    /// </summary>
    /// <param name="windowTitleRole">用于窗口标题栏的语义字号与字体角色。</param>
    /// <param name="windowTitleThemeTypes">需要同步标题字体与字号的主题类型 <see cref="StringName" /> 集合。</param>
    [ExcludeFromCodeCoverage(Justification = "Consumes live Godot StringName instances.")]
    public void ConfigureWindowTitleSync(
        TRole windowTitleRole,
        IReadOnlyList<StringName> windowTitleThemeTypes)
    {
        ArgumentNullException.ThrowIfNull(windowTitleThemeTypes);
        _windowTitleRole = windowTitleRole;
        _resolvedWindowTitleThemeTypes = windowTitleThemeTypes;
        var names = new string[windowTitleThemeTypes.Count];
        for (var i = 0; i < windowTitleThemeTypes.Count; i++)
        {
            names[i] = windowTitleThemeTypes[i].ToString();
        }

        _windowTitleThemeTypeNames = names;
    }

    /// <summary>
    ///     将本文字缩放协调器与 <see cref="GodotLocaleFontStack" /> 双向联动：
    ///     立即把当前档位缩放倍率同步至字体栈，此后档位变化时自动推进字体栈缩放，
    ///     且语言字体栈完成 <see cref="GodotLocaleFontStack.LocaleSynced" /> 时自动触发场景树刷新与 <see cref="FontStackSynced" />。
    /// </summary>
    /// <param name="fontStack">语言感知字体回退栈。</param>
    /// <param name="applyToSceneTree">语言同步或档位同步时是否立即刷新 Godot 场景树与控件（纯单元测试可传 <see langword="false" />）。</param>
    public void BindFontStack(GodotLocaleFontStack fontStack, bool applyToSceneTree = true)
    {
        ArgumentNullException.ThrowIfNull(fontStack);
        UnbindFontStack();
        _fontStack = fontStack;
        _syncSceneTreeOnFontStackChange = applyToSceneTree;
        _fontStack.LocaleSynced += OnFontStackLocaleSynced;
        _fontStack.SetTextScale(CurrentScaleFactor, applyToControls: applyToSceneTree);
    }

    /// <summary>解除与 <see cref="GodotLocaleFontStack" /> 的事件联动。</summary>
    public void UnbindFontStack()
    {
        _fontStack?.LocaleSynced -= OnFontStackLocaleSynced;
        _fontStack = null;
    }

    /// <summary>
    ///     切换全局文字缩放档位，同步更新已绑定的 <see cref="GodotLocaleFontStack" />、所有活跃主题与已追踪控件/窗口，
    ///     并在档位变化时触发 <see cref="TextSizeChanged" />。
    /// </summary>
    /// <param name="preset">目标字号档位。</param>
    /// <param name="applyToSceneTree">是否同步刷新当前场景树中的活跃主题与控件（纯单元测试可传 <see langword="false" />）。</param>
    public void SetPreset(TPreset preset, bool applyToSceneTree = true)
    {
        var normalized = _presetNormalizer(preset);
        var changed = !EqualityComparer<TPreset>.Default.Equals(CurrentPreset, normalized);
        CurrentPreset = normalized;

        _fontStack?.SetTextScale(CurrentScaleFactor, applyToControls: applyToSceneTree);

        if (applyToSceneTree)
        {
            RefreshSceneTree();
        }

        if (changed)
        {
            TextSizeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnbindFontStack();
        DetachAllTrackedNodes();
        TextSizeChanged = null;
        FontStackSynced = null;
    }

    private void OnFontStackLocaleSynced(object? sender, GodotLocaleSyncedEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        if (_syncSceneTreeOnFontStackChange)
        {
            RefreshSceneTree();
        }

        FontStackSynced?.Invoke(this, e);
    }
}

/// <summary>
///     非泛型静态入口与默认工厂，提供开箱即用的内置语义字号表、窗口标题同步默认配置、<see cref="LabelSettings" /> 决策规则以及画布绘制字号钳制工具。
/// </summary>
public static class GodotTextScaleCoordinator
{
    private static readonly string[] DefaultWindowTitleThemeTypeNames =
    [
        "Window",
        "AcceptDialog",
        "ConfirmationDialog",
    ];

    /// <summary>获取默认同步 <c>title_font</c> / <c>title_font_size</c> 的主题控件类型名称字符串列表（纯托管可测）。</summary>
    public static IReadOnlyList<string> DefaultWindowTitleTypes => DefaultWindowTitleThemeTypeNames;

    /// <summary>
    ///     使用内置 <see cref="GodotFontRole" /> 与 <see cref="GodotTextScalePreset" /> 枚举创建默认文字缩放协调器，
    ///     并默认启用 <see cref="GodotFontRole.ConfirmDialogTitle" /> 对应的窗口/弹窗标题栏同步。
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
        var coordinator = new GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset>(
            initialPreset,
            GodotFontRole.Body,
            ResolveDefaultSize,
            NormalizeDefaultPreset,
            roleFontResolver,
            defaultFontResolver,
            regularFontThemeTypes,
            scaledThemeTypes);
        coordinator.ConfigureWindowTitleSync(GodotFontRole.ConfirmDialogTitle);
        return coordinator;
    }

    /// <summary>
    ///     判定为 <see cref="Label" /> 应用字号与字体时是否应克隆其 <see cref="LabelSettings" /> 资源以避免修改共享资源（纯托管静态判定方法）。
    /// </summary>
    /// <param name="hasLabelSettings">目标 <see cref="Label" /> 当前是否绑定了非空 <see cref="LabelSettings" />。</param>
    /// <param name="isAlreadyOwned">该 <see cref="LabelSettings" /> 是否已经是由当前协调器隔离克隆的实例。</param>
    /// <returns>应当执行的 <see cref="GodotLabelSettingsAction" /> 策略。</returns>
    public static GodotLabelSettingsAction DecideLabelSettingsAction(bool hasLabelSettings, bool isAlreadyOwned)
    {
        if (!hasLabelSettings)
        {
            return GodotLabelSettingsAction.UseThemeOverrides;
        }

        return isAlreadyOwned
            ? GodotLabelSettingsAction.MutateOwned
            : GodotLabelSettingsAction.CloneAndMutate;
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
    public static int ResolveCanvasSize(int baseSize, float scale, int minSize, int maxSize) =>
        GodotLocaleFontStack.ComputeScaledFontSize(baseSize, scale, minSize, maxSize);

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
            GodotFontRole.ConfirmDialogTitle => 20,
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
