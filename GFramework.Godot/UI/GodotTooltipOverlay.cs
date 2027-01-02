// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="CanvasLayer" /> 的非阻塞悬停提示覆盖层：
///     支持悬停延迟与连续切项短延迟、内置 <c>Viewport.GuiGetHoveredControl()</c> 祖先链自动悬停侦测（<see cref="AttachAutoHover(Control, Func{string}, Func{string?}?, bool)" />）、
///     主题自动传播、可选 BBCode 富文本正文、可配置最小/最大宽度约束以及整像素防越界定位。
/// </summary>
public partial class GodotTooltipOverlay : CanvasLayer
{
    private readonly Dictionary<Control, AutoHoverEntry> _autoHoverEntries = [];
    private readonly NativeTooltipPopupSuppressor<PopupPanel> _nativePopupSuppressor = new();
    private readonly List<Node> _hookedTooltipHosts = [];
    private PanelContainer? _panel;
    private Label? _titleLabel;
    private Label? _bodyLabel;
    private RichTextLabel? _richBodyLabel;
    private Theme? _overlayTheme;
    private bool _watchGlobalTooltipText;
    private Control? _activeAutoHoverTarget;
    private AutoHoverDispatchState? _lastAutoHoverDispatch;

    /// <summary>初始化悬停提示覆盖层（默认层级 <c>100</c>，常驻处理模式）。</summary>
    public GodotTooltipOverlay()
    {
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>获取底层纯托管悬停状态机。</summary>
    public TooltipHoverStateMachine StateMachine { get; } = new();

    /// <summary>获取内部提示面板节点；在 <see cref="_Ready" /> 前或已释放时返回 <see langword="null" />。</summary>
    public PanelContainer? Panel => _panel is not null && GodotObject.IsInstanceValid(_panel) ? _panel : null;

    /// <summary>获取当前提示覆盖层是否处于可见展示状态。</summary>
    public bool IsTooltipVisible => StateMachine.IsVisible && Panel is { Visible: true };

    /// <summary>获取或设置首次悬停延迟（秒，默认 <c>0.35</c>）。</summary>
    public double HoverDelaySeconds
    {
        get => StateMachine.HoverDelaySeconds;
        set => StateMachine.HoverDelaySeconds = value;
    }

    /// <summary>获取或设置连续切项短延迟（秒，默认 <c>0.08</c>）。</summary>
    public double SwitchDelaySeconds
    {
        get => StateMachine.SwitchDelaySeconds;
        set => StateMachine.SwitchDelaySeconds = value;
    }

    /// <summary>
    ///     获取或设置提示面板最小宽度（像素，默认 <c>0f</c> 表示短提示按内容自然收缩，不再强加 <c>240px</c> 下限）。
    /// </summary>
    public float MinWidth
    {
        get;
        set;
    }

    /// <summary>获取或设置提示面板最大排版宽度（像素，默认 <c>320f</c>）。</summary>
    public float MaxWidth { get; set; } = 320f;

    /// <summary>获取或设置提示框距视口边缘的最小留白（像素，默认 <c>8f</c>）。</summary>
    public float ViewportMargin { get; set; } = 8f;

    /// <summary>获取或设置提示框与锚点控件之间的间距（像素，默认 <c>6f</c>）。</summary>
    public float AnchorGap { get; set; } = 6f;

    /// <summary>
    ///     获取或设置可选的 HUD 避让矩形注册表；非空时在提示框完成整像素定位后自动避开已注册的常驻 HUD 区域（默认 <see langword="null" />）。
    /// </summary>
    public HudAvoidRectRegistry? AvoidRegistry
    {
        get;
        set;
    }

    /// <summary>获取或设置面板主题类型变体名称。</summary>
    public string? PanelThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置标题标签主题类型变体名称。</summary>
    public string? TitleThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置正文标签主题类型变体名称。</summary>
    public string? BodyThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置显式应用于提示覆盖层面板的 <see cref="Theme" />；设置后将立即同步至内部面板。
    /// </summary>
    public Theme? OverlayTheme
    {
        get => _overlayTheme;
        set
        {
            _overlayTheme = value;
            ApplyThemeToPanel(value);
        }
    }

    /// <summary>
    ///     获取或设置当未显式指定 <see cref="OverlayTheme" /> 时，是否自动从当前锚点控件祖先链继承有效 <see cref="Theme" />（默认 <see langword="true" />）。
    /// </summary>
    public bool InheritThemeFromAnchor { get; set; } = true;

    /// <summary>获取或设置是否默认使用支持 BBCode 的 <see cref="RichTextLabel" /> 渲染提示正文（默认 <see langword="false" />）。</summary>
    public bool UseRichTextBody
    {
        get;
        set;
    }

    /// <summary>获取或设置是否在存在 <see cref="AttachAutoHover(Control, Func{string}, Func{string?}?, bool)" /> 注册项时自动轮询 <c>Viewport.GuiGetHoveredControl()</c>（默认 <see langword="true" />）。</summary>
    public bool AutoWatchHoveredControl { get; set; } = true;

    /// <summary>
    ///     获取或设置是否启用全局 <see cref="Control.TooltipText" /> 自动悬停侦测（默认 <see langword="false" />，显式开启后
    ///     自动沿悬停控件祖先链查找首个非空 <c>TooltipText</c> 并在本主题化覆盖层中渲染，同时以非破坏方式抑制引擎原生
    ///     <c>TooltipPanel</c> 双弹窗而不改写控件 <c>TooltipText</c>）。
    /// </summary>
    public bool WatchGlobalTooltipText
    {
        get => _watchGlobalTooltipText;
        set
        {
            if (_watchGlobalTooltipText == value)
            {
                return;
            }

            _watchGlobalTooltipText = value;
            if (!IsInsideTree())
            {
                return;
            }

            if (value)
            {
                AttachNativeTooltipPopupSuppression();
            }
            else
            {
                DetachNativeTooltipPopupSuppression();
            }
        }
    }

    /// <summary>
    ///     获取或设置自动悬停提示是否跟随鼠标光标定位（默认 <see langword="false" />，使用锚点控件矩形）。
    /// </summary>
    public bool FollowCursor
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置启用 <see cref="FollowCursor" /> 时相对鼠标位置的虚拟锚点尺寸偏移（默认 <c>(14, 18)</c>）。
    /// </summary>
    public Vector2 CursorOffset { get; set; } = new(14f, 18f);

    /// <summary>
    ///     获取或设置当用户按下鼠标按键或键盘按键时是否自动隐藏当前可见提示（默认 <see langword="true" />）。
    /// </summary>
    public bool DismissOnInput { get; set; } = true;

    /// <summary>
    ///     获取或设置在视口拖拽操作（<c>Viewport.GuiIsDragging()</c>）或鼠标按住期间是否自动隐藏提示（默认 <see langword="true" />）。
    /// </summary>
    public bool DismissWhileDragging { get; set; } = true;

    /// <summary>
    ///     计算跟随光标模式下的虚拟锚点矩形（纯托管数学函数）。
    /// </summary>
    /// <param name="cursorPosition">当前视口鼠标坐标。</param>
    /// <param name="cursorOffset">虚拟光标占位偏移（非有限或负值将被夹取至不小于 0）。</param>
    /// <returns>供定位器使用的光标锚点矩形。</returns>
    public static Rect2 ComputeCursorAnchorRect(Vector2 cursorPosition, Vector2 cursorOffset)
    {
        var safeX = float.IsFinite(cursorPosition.X) ? cursorPosition.X : 0f;
        var safeY = float.IsFinite(cursorPosition.Y) ? cursorPosition.Y : 0f;
        var offX = float.IsFinite(cursorOffset.X) ? MathF.Max(0f, cursorOffset.X) : 0f;
        var offY = float.IsFinite(cursorOffset.Y) ? MathF.Max(0f, cursorOffset.Y) : 0f;
        return new Rect2(safeX, safeY, offX, offY);
    }

    /// <summary>获取或设置可选鼠标按键状态探针（供单元测试替换原生 <c>Input.GetMouseButtonMask</c>）。</summary>
    internal Func<MouseButtonMask>? MouseButtonMaskProbe
    {
        get;
        set;
    }

    /// <summary>
    ///     判定当前是否因拖拽或鼠标按键按住而应抑制并隐藏悬停提示（纯托管可测试辅助）：
    ///     同时覆盖 Godot 原生拖拽（<c>GuiIsDragging</c>）与按住滑块/按钮等鼠标按键保持态，防止释放前立即重显。
    /// </summary>
    /// <param name="dismissWhileDragging">是否启用拖拽及鼠标按住期隐藏。</param>
    /// <param name="isGuiDragging">视口当前是否处于 Godot 拖拽态。</param>
    /// <param name="pressedMouseButtons">当前按住的鼠标按键掩码。</param>
    /// <returns>应当隐藏提示并跳过本帧悬停侦测返回 <see langword="true" />。</returns>
    internal static bool ShouldSuppressHoverForDragOrMouseHold(
        bool dismissWhileDragging,
        bool isGuiDragging,
        MouseButtonMask pressedMouseButtons) =>
        dismissWhileDragging && (isGuiDragging || pressedMouseButtons != default);

    /// <summary>
    ///     判定在收到按键/鼠标点击输入事件时是否应主动收起当前提示（纯托管可测试辅助）。
    /// </summary>
    /// <param name="dismissOnInput">是否启用了点击/按键自动收起。</param>
    /// <param name="isVisible">提示当前是否处于可见状态。</param>
    /// <param name="isDismissingEvent">输入事件是否为鼠标按下或非回声按键按下。</param>
    /// <returns>应当立即隐藏提示返回 <see langword="true" />。</returns>
    internal static bool ShouldDismissTooltipOnInput(bool dismissOnInput, bool isVisible, bool isDismissingEvent) =>
        dismissOnInput && isVisible && isDismissingEvent;

    /// <summary>
    ///     从悬停节点向上遍历祖先链，查找首个具备非空提示文案的节点（纯托管可测试辅助，供全局 <c>TooltipText</c> 侦测使用）。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="hovered">当前悬停叶子节点。</param>
    /// <param name="getParent">获取父节点的委托。</param>
    /// <param name="tryGetTooltipText">提取节点有效非空提示文案的委托。</param>
    /// <returns>命中的节点及其文案；未命中返回 <c>(null, string.Empty)</c>。</returns>
    internal static (TNode? Target, string Text) FindGlobalTooltipTarget<TNode>(
        TNode? hovered,
        Func<TNode, TNode?> getParent,
        Func<TNode, string?> tryGetTooltipText)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(getParent);
        ArgumentNullException.ThrowIfNull(tryGetTooltipText);
        for (var cursor = hovered; cursor is not null; cursor = getParent(cursor))
        {
            var text = tryGetTooltipText(cursor);
            if (!string.IsNullOrWhiteSpace(text))
            {
                return (cursor, text);
            }
        }

        return (null, string.Empty);
    }

    /// <summary>
    ///     计算规范化后的提示框最小宽度与最大宽度边界（纯托管数学函数），
    ///     允许短提示在 <paramref name="minWidth" /> 为 0 时自然贴合文本宽度而不强行撑宽至 240px。
    /// </summary>
    /// <param name="minWidth">配置的最小宽度（像素，非正数表示不强制最小宽）。</param>
    /// <param name="maxWidth">配置的最大宽度（像素）。</param>
    /// <returns>规范化后的 <c>(EffectiveMinWidth, EffectiveMaxWidth)</c>。</returns>
    public static (float MinWidth, float MaxWidth) ComputeTooltipWidthBounds(float minWidth, float maxWidth)
    {
        var safeMax = float.IsFinite(maxWidth) ? MathF.Max(120f, maxWidth) : 320f;
        var safeMin = float.IsFinite(minWidth) && minWidth > 0f ? MathF.Min(minWidth, safeMax) : 0f;
        return (safeMin, safeMax);
    }

    /// <summary>
    ///     从当前悬停控件向上遍历祖先链，返回首个已注册自动悬停提示的目标节点（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="hovered">当前命中悬停的叶子控件。</param>
    /// <param name="getParent">获取父节点的委托。</param>
    /// <param name="isRegistered">判定节点是否已注册自动悬停的谓词。</param>
    /// <returns>最近的已注册祖先（含自身），未命中时返回 <see langword="null" />。</returns>
    public static TNode? FindMatchingAutoHoverTarget<TNode>(
        TNode? hovered,
        Func<TNode, TNode?> getParent,
        Func<TNode, bool> isRegistered)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(getParent);
        ArgumentNullException.ThrowIfNull(isRegistered);
        for (var cursor = hovered; cursor is not null; cursor = getParent(cursor))
        {
            if (isRegistered(cursor))
            {
                return cursor;
            }
        }

        return null;
    }

    /// <summary>
    ///     比较上一帧与当前帧的自动悬停目标、文案、富文本模式及锚点矩形，判定是否需要重新派发提示更新（纯托管可测试辅助）。
    ///     当目标与内容均未变化且锚点矩形漂移不大于 <c>0.5px</c> 时返回 <see langword="false" />，消除每帧重复主题遍历与布局测量。
    /// </summary>
    /// <param name="previous">上一帧记录的派发快照；首次派发或已清理时为 <see langword="null" />。</param>
    /// <param name="target">当前命中的悬停目标对象。</param>
    /// <param name="body">当前计算得到的正文。</param>
    /// <param name="title">当前计算得到的标题。</param>
    /// <param name="useRichText">当前是否使用 BBCode 富文本模式。</param>
    /// <param name="anchorRect">当前锚点控件的全局矩形。</param>
    /// <returns>存在实际变更且应当调用展示更新时返回 <see langword="true" />。</returns>
    internal static bool ShouldDispatchAutoHoverUpdate(
        AutoHoverDispatchState? previous,
        object target,
        string body,
        string? title,
        bool useRichText,
        Rect2 anchorRect)
    {
        if (previous is not { } last)
        {
            return true;
        }

        if (!ReferenceEquals(last.Target, target) ||
            last.UseRichText != useRichText ||
            !string.Equals(last.Body, body, StringComparison.Ordinal) ||
            !string.Equals(last.Title, title, StringComparison.Ordinal))
        {
            return true;
        }

        return MathF.Abs(last.AnchorRect.Position.X - anchorRect.Position.X) > 0.5f ||
               MathF.Abs(last.AnchorRect.Position.Y - anchorRect.Position.Y) > 0.5f ||
               MathF.Abs(last.AnchorRect.Size.X - anchorRect.Size.X) > 0.5f ||
               MathF.Abs(last.AnchorRect.Size.Y - anchorRect.Size.Y) > 0.5f;
    }

    /// <summary>
    ///     为指定控件注册内置自动悬停提示（基于 <c>Viewport.GuiGetHoveredControl()</c> 祖先链匹配），
    ///     并在控件触发 <see cref="Node.TreeExiting" /> 或释放返回的 <see cref="IDisposable" /> 句柄时自动解绑，防止信号与引用泄漏。
    /// </summary>
    /// <param name="control">要监听悬停的目标控件。</param>
    /// <param name="body">提示正文（普通文本或 BBCode）。</param>
    /// <param name="title">可选提示标题。</param>
    /// <param name="useRichText">是否强制以 BBCode 富文本模式渲染正文。</param>
    /// <returns>可用于提前解绑的可释放句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Attaches to live Godot Control TreeExiting signal.")]
    public IDisposable AttachAutoHover(Control control, string body, string? title = null, bool useRichText = false)
    {
        ArgumentNullException.ThrowIfNull(control);
        return AttachAutoHover(
            control,
            () => body,
            title is null ? null : () => title,
            useRichText);
    }

    /// <summary>
    ///     为指定控件注册动态文案自动悬停提示，在控件离开场景树或释放返回句柄时自动解绑。
    /// </summary>
    /// <param name="control">要监听悬停的目标控件。</param>
    /// <param name="bodyProvider">每次悬停或刷新时计算提示正文的委托。</param>
    /// <param name="titleProvider">可选计算提示标题的委托。</param>
    /// <param name="useRichText">是否强制以 BBCode 富文本模式渲染正文。</param>
    /// <returns>可用于提前解绑的可释放句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Attaches to live Godot Control TreeExiting signal.")]
    public IDisposable AttachAutoHover(
        Control control,
        Func<string> bodyProvider,
        Func<string?>? titleProvider = null,
        bool useRichText = false)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(bodyProvider);
        if (!GodotObject.IsInstanceValid(control) || control.IsQueuedForDeletion())
        {
            return EmptyDisposable.Instance;
        }

        DetachAutoHover(control);
        void OnTreeExiting() => DetachAutoHover(control);
        var entry = new AutoHoverEntry(control, bodyProvider, titleProvider, useRichText, OnTreeExiting);
        _autoHoverEntries[control] = entry;
        control.TreeExiting += OnTreeExiting;
        return new AutoHoverRegistrationHandle(this, control);
    }

    /// <summary>解除指定控件的自动悬停注册并清理其 <see cref="Node.TreeExiting" /> 监听。</summary>
    /// <param name="control">已注册的目标控件。</param>
    /// <returns>成功移除已有注册返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Control TreeExiting signal.")]
    public bool DetachAutoHover(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!_autoHoverEntries.Remove(control, out var entry))
        {
            return false;
        }

        if (GodotObject.IsInstanceValid(entry.Control))
        {
            entry.Control.TreeExiting -= entry.OnTreeExiting;
        }

        if (ReferenceEquals(_activeAutoHoverTarget, control))
        {
            _activeAutoHoverTarget = null;
            _lastAutoHoverDispatch = null;
            HideTooltip(control);
        }

        return true;
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree runtime.")]
    public override void _EnterTree()
    {
        base._EnterTree();
        if (_watchGlobalTooltipText)
        {
            AttachNativeTooltipPopupSuppression();
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, CanvasLayer, and Control runtime.")]
    public override void _Ready()
    {
        Name = "GodotTooltipOverlay";
        _panel = CreateTooltipPanel();

        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        _panel.AddChild(box);

        _titleLabel = CreateTooltipLabel("TooltipTitle", TitleThemeTypeVariation, visible: false);
        _bodyLabel = CreateTooltipLabel("TooltipBody", BodyThemeTypeVariation, visible: true);
        _richBodyLabel = CreateTooltipRichBodyLabel();

        box.AddChild(_titleLabel);
        box.AddChild(_bodyLabel);
        box.AddChild(_richBodyLabel);
        AddChild(_panel);
    }

    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot PanelContainer.")]
    private PanelContainer CreateTooltipPanel()
    {
        var panel = new PanelContainer
        {
            Name = "TooltipPanel",
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (_overlayTheme is not null)
        {
            panel.Theme = _overlayTheme;
        }

        if (!string.IsNullOrWhiteSpace(PanelThemeTypeVariation))
        {
            panel.ThemeTypeVariation = PanelThemeTypeVariation;
        }
        else
        {
            panel.AddThemeStyleboxOverride(
                "panel",
                GodotStyleBoxFactory.CreateCard(GodotThemeTokens.CreateDefaultDark()));
        }

        return panel;
    }

    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Label.")]
    private static Label CreateTooltipLabel(string name, string? themeVariation, bool visible)
    {
        var label = new Label
        {
            Name = name,
            Visible = visible,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (!string.IsNullOrWhiteSpace(themeVariation))
        {
            label.ThemeTypeVariation = themeVariation;
        }

        return label;
    }

    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot RichTextLabel.")]
    private RichTextLabel CreateTooltipRichBodyLabel()
    {
        var rich = new RichTextLabel
        {
            Name = "TooltipRichBody",
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            Visible = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (!string.IsNullOrWhiteSpace(BodyThemeTypeVariation))
        {
            rich.ThemeTypeVariation = BodyThemeTypeVariation;
        }

        return rich;
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent runtime.")]
    public override void _Input(InputEvent @event)
    {
        var isDismissingEvent = @event is InputEventMouseButton { Pressed: true }
            or InputEventKey { Pressed: true, Echo: false };
        if (ShouldDismissTooltipOnInput(DismissOnInput, StateMachine.IsVisible, isDismissingEvent))
        {
            HideActiveAutoHoverTooltip();
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport runtime.")]
    public override void _Process(double delta)
    {
        var viewport = GetViewport();
        var isGuiDragging = viewport is not null && GodotObject.IsInstanceValid(viewport) && viewport.GuiIsDragging();
        var pressedButtons = MouseButtonMaskProbe?.Invoke() ?? global::Godot.Input.GetMouseButtonMask();
        if (ShouldSuppressHoverForDragOrMouseHold(DismissWhileDragging, isGuiDragging, pressedButtons))
        {
            HideActiveAutoHoverTooltip();
        }
        else if ((AutoWatchHoveredControl && _autoHoverEntries.Count > 0) || WatchGlobalTooltipText)
        {
            UpdateAutoHoverWatch();
        }

        if (StateMachine.Update(delta))
        {
            SyncVisualState();
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree runtime.")]
    public override void _ExitTree()
    {
        DetachNativeTooltipPopupSuppression();
        DetachAllAutoHover();
        base._ExitTree();
    }

    /// <summary>请求为指定控件展示悬停提示。</summary>
    /// <param name="anchor">锚点控件。</param>
    /// <param name="body">正文内容。</param>
    /// <param name="title">可选标题。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void ShowForControl(Control anchor, string body, string? title = null) =>
        ShowForControl(anchor, body, title, UseRichTextBody);

    /// <summary>请求为指定控件展示悬停提示（可显式指定 BBCode 富文本模式）。</summary>
    /// <param name="anchor">锚点控件。</param>
    /// <param name="body">正文内容（普通文本或 BBCode）。</param>
    /// <param name="title">可选标题。</param>
    /// <param name="useRichText">是否启用 BBCode 富文本正文渲染。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void ShowForControl(Control anchor, string body, string? title, bool useRichText)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        if (!GodotObject.IsInstanceValid(anchor) || anchor.IsQueuedForDeletion() || !anchor.IsInsideTree())
        {
            return;
        }

        if (_overlayTheme is null && InheritThemeFromAnchor)
        {
            ApplyThemeToPanel(ResolveEffectiveTheme(anchor));
        }

        ShowAtRect(anchor, body, anchor.GetGlobalRect(), title, useRichText);
    }

    /// <summary>请求在指定全局矩形旁展示悬停提示。</summary>
    /// <param name="targetKey">悬停目标键。</param>
    /// <param name="body">正文内容。</param>
    /// <param name="anchorRect">锚点全局矩形。</param>
    /// <param name="title">可选标题。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title = null) =>
        ShowAtRect(targetKey, body, anchorRect, title, UseRichTextBody);

    /// <summary>请求在指定全局矩形旁展示悬停提示（可显式指定 BBCode 富文本模式）。</summary>
    /// <param name="targetKey">悬停目标键。</param>
    /// <param name="body">正文内容（普通文本或 BBCode）。</param>
    /// <param name="anchorRect">锚点全局矩形。</param>
    /// <param name="title">可选标题。</param>
    /// <param name="useRichText">是否启用 BBCode 富文本正文渲染。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title, bool useRichText)
    {
        if (StateMachine.RequestShow(targetKey, body, anchorRect, title, useRichText))
        {
            SyncVisualState();
        }
    }

    /// <summary>隐藏悬停提示；提供 <paramref name="targetKey" /> 时仅当目标匹配才隐藏。</summary>
    /// <param name="targetKey">可选目标键。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void HideTooltip(object? targetKey = null)
    {
        if (targetKey is null || ReferenceEquals(_lastAutoHoverDispatch?.Target, targetKey))
        {
            _lastAutoHoverDispatch = null;
        }

        if (StateMachine.RequestHide(targetKey))
        {
            SyncVisualState();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Viewport and Control runtime.")]
    private void UpdateAutoHoverWatch()
    {
        var viewport = GetViewport();
        var hovered = viewport?.GuiGetHoveredControl();
        if (hovered is not null &&
            GodotObject.IsInstanceValid(hovered) &&
            TryResolveHoveredTooltip(hovered, out var matched, out var body, out var title, out var useRich))
        {
            DispatchAutoHoverTooltip(viewport, matched, body, title, useRich);
            return;
        }

        if (_activeAutoHoverTarget is not null)
        {
            var previous = _activeAutoHoverTarget;
            _activeAutoHoverTarget = null;
            _lastAutoHoverDispatch = null;
            HideTooltip(previous);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    private bool TryResolveHoveredTooltip(
        Control hovered,
        out Control matched,
        out string body,
        out string? title,
        out bool useRich)
    {
        if (AutoWatchHoveredControl && _autoHoverEntries.Count > 0)
        {
            var autoMatched = FindMatchingAutoHoverTarget<Node>(
                hovered,
                static node => GodotObject.IsInstanceValid(node) ? node.GetParent() : null,
                node => node is Control candidate &&
                        GodotObject.IsInstanceValid(candidate) &&
                        candidate.IsVisibleInTree() &&
                        _autoHoverEntries.ContainsKey(candidate)) as Control;
            if (autoMatched is not null && _autoHoverEntries.TryGetValue(autoMatched, out var entry))
            {
                matched = autoMatched;
                body = entry.BodyProvider() ?? string.Empty;
                title = entry.TitleProvider?.Invoke();
                useRich = entry.UseRichText || UseRichTextBody;
                return true;
            }
        }

        if (WatchGlobalTooltipText)
        {
            var (globalTarget, globalText) = FindGlobalTooltipTarget<Node>(
                hovered,
                static node => GodotObject.IsInstanceValid(node) ? node.GetParent() : null,
                static node => node is Control candidate &&
                        GodotObject.IsInstanceValid(candidate) &&
                        candidate.IsVisibleInTree()
                    ? candidate.TooltipText
                    : null);
            if (globalTarget is Control globalControl)
            {
                matched = globalControl;
                body = globalText;
                title = null;
                useRich = UseRichTextBody;
                return true;
            }
        }

        matched = null!;
        body = string.Empty;
        title = null;
        useRich = UseRichTextBody;
        return false;
    }

    [ExcludeFromCodeCoverage(Justification = "Hooks live Godot Viewport/Window ChildEnteredTree to suppress native TooltipPanel popups.")]
    private void AttachNativeTooltipPopupSuppression()
    {
        DetachNativeTooltipPopupSuppression();
        var existingCandidates = new List<PopupPanel>();
        TryRegisterTooltipHost(GetViewport(), existingCandidates);
        TryRegisterTooltipHost(GetWindow(), existingCandidates);

        _nativePopupSuppressor.Activate(
            existingCandidates,
            IsNativeTooltipPanelAndVisible,
            static popup => popup.Hide(),
            static (popup, onVisibilityChanged) => popup.VisibilityChanged += onVisibilityChanged,
            static (popup, onVisibilityChanged) =>
            {
                if (GodotObject.IsInstanceValid(popup))
                {
                    popup.VisibilityChanged -= onVisibilityChanged;
                }
            },
            static (popup, onExit) => popup.TreeExiting += onExit,
            static (popup, onExit) =>
            {
                if (GodotObject.IsInstanceValid(popup))
                {
                    popup.TreeExiting -= onExit;
                }
            });
    }

    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Viewport/Window ChildEnteredTree hooks.")]
    private void DetachNativeTooltipPopupSuppression()
    {
        for (var i = 0; i < _hookedTooltipHosts.Count; i++)
        {
            var host = _hookedTooltipHosts[i];
            if (GodotObject.IsInstanceValid(host))
            {
                host.ChildEnteredTree -= OnTooltipHostChildEnteredTree;
            }
        }

        _hookedTooltipHosts.Clear();
        _nativePopupSuppressor.Deactivate();
    }

    [ExcludeFromCodeCoverage(Justification = "Registers a live Godot Viewport/Window host for internal PopupPanel monitoring.")]
    private void TryRegisterTooltipHost(Node? host, List<PopupPanel> existingCandidates)
    {
        if (host is null || !GodotObject.IsInstanceValid(host))
        {
            return;
        }

        for (var i = 0; i < _hookedTooltipHosts.Count; i++)
        {
            if (ReferenceEquals(_hookedTooltipHosts[i], host))
            {
                return;
            }
        }

        host.ChildEnteredTree += OnTooltipHostChildEnteredTree;
        _hookedTooltipHosts.Add(host);

        var totalChildren = host.GetChildCount(includeInternal: true);
        for (var i = 0; i < totalChildren; i++)
        {
            var child = host.GetChild(i, includeInternal: true);
            if (child is PopupPanel popup && IsInternalChild(host, popup))
            {
                existingCandidates.Add(popup);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot Viewport/Window ChildEnteredTree signal.")]
    private void OnTooltipHostChildEnteredTree(Node child)
    {
        if (!_watchGlobalTooltipText || child is not PopupPanel popup)
        {
            return;
        }

        var parent = popup.GetParent();
        if (parent is null || !GodotObject.IsInstanceValid(parent) || !IsInternalChild(parent, popup))
        {
            return;
        }

        _nativePopupSuppressor.TrackCandidate(
            popup,
            IsNativeTooltipPanelAndVisible,
            static target => target.Hide(),
            static (target, onVisibilityChanged) => target.VisibilityChanged += onVisibilityChanged,
            static (target, onVisibilityChanged) =>
            {
                if (GodotObject.IsInstanceValid(target))
                {
                    target.VisibilityChanged -= onVisibilityChanged;
                }
            },
            static (target, onExit) => target.TreeExiting += onExit,
            static (target, onExit) =>
            {
                if (GodotObject.IsInstanceValid(target))
                {
                    target.TreeExiting -= onExit;
                }
            });
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Node child list.")]
    private static bool IsInternalChild(Node parent, Node child)
    {
        var regularCount = parent.GetChildCount(includeInternal: false);
        for (var i = 0; i < regularCount; i++)
        {
            if (ReferenceEquals(parent.GetChild(i, includeInternal: false), child))
            {
                return false;
            }
        }

        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot PopupPanel visibility and ThemeTypeVariation.")]
    private static bool IsNativeTooltipPanelAndVisible(PopupPanel popup) =>
        GodotObject.IsInstanceValid(popup) &&
        !popup.IsQueuedForDeletion() &&
        popup.Visible &&
        string.Equals(popup.ThemeTypeVariation?.ToString(), "TooltipPanel", StringComparison.Ordinal);

    /// <summary>
    ///     纯托管原生提示弹窗抑制器：在 <see cref="WatchGlobalTooltipText" /> 启用期间监听视口内新增的引擎内部
    ///     <c>TooltipPanel</c> 弹窗并在其显现时立即隐藏，全程不修改任何 <see cref="Control.TooltipText" /> 属性，
    ///     确保运行期动态更新与清空 <c>TooltipText</c> 均实时生效且关闭监听或离树后完整解绑无泄漏。
    /// </summary>
    /// <typeparam name="TPopup">弹窗节点抽象引用类型。</typeparam>
    internal sealed class NativeTooltipPopupSuppressor<TPopup>
        where TPopup : class
    {
        private readonly Dictionary<TPopup, TrackedPopup> _trackedPopups = new(ReferenceEqualityComparer.Instance);
        private bool _isActive;

        /// <summary>获取抑制器当前是否处于激活拦截状态。</summary>
        public bool IsActive => _isActive;

        /// <summary>获取当前已挂接监听的候选弹窗数量。</summary>
        public int TrackedCount => _trackedPopups.Count;

        /// <summary>激活抑制器并扫描视口中已存在的内部候选弹窗。</summary>
        public void Activate(
            IEnumerable<TPopup> existingCandidates,
            Func<TPopup, bool> isNativeTooltipAndVisible,
            Action<TPopup> hidePopup,
            Action<TPopup, Action> subscribeVisibility,
            Action<TPopup, Action> unsubscribeVisibility,
            Action<TPopup, Action> subscribeExit,
            Action<TPopup, Action> unsubscribeExit)
        {
            ArgumentNullException.ThrowIfNull(existingCandidates);
            _isActive = true;
            foreach (var candidate in existingCandidates)
            {
                TrackCandidate(
                    candidate,
                    isNativeTooltipAndVisible,
                    hidePopup,
                    subscribeVisibility,
                    unsubscribeVisibility,
                    subscribeExit,
                    unsubscribeExit);
            }
        }

        /// <summary>挂接单个新进入视口的内部候选弹窗，若已可见则立即隐藏，离树时自动注销。</summary>
        public void TrackCandidate(
            TPopup popup,
            Func<TPopup, bool> isNativeTooltipAndVisible,
            Action<TPopup> hidePopup,
            Action<TPopup, Action> subscribeVisibility,
            Action<TPopup, Action> unsubscribeVisibility,
            Action<TPopup, Action> subscribeExit,
            Action<TPopup, Action> unsubscribeExit)
        {
            ArgumentNullException.ThrowIfNull(popup);
            ArgumentNullException.ThrowIfNull(isNativeTooltipAndVisible);
            ArgumentNullException.ThrowIfNull(hidePopup);
            ArgumentNullException.ThrowIfNull(subscribeVisibility);
            ArgumentNullException.ThrowIfNull(unsubscribeVisibility);
            ArgumentNullException.ThrowIfNull(subscribeExit);
            ArgumentNullException.ThrowIfNull(unsubscribeExit);

            if (!_isActive || _trackedPopups.ContainsKey(popup))
            {
                return;
            }

            var entry = new TrackedPopup(
                OnVisibilityChanged,
                OnTreeExiting,
                unsubscribeVisibility,
                unsubscribeExit);
            RegisterTrackedPopup(popup, entry, subscribeVisibility, unsubscribeVisibility, subscribeExit);

            if (isNativeTooltipAndVisible(popup))
            {
                hidePopup(popup);
            }

            return;

            void OnVisibilityChanged()
            {
                if (_isActive && isNativeTooltipAndVisible(popup))
                {
                    hidePopup(popup);
                }
            }

            void OnTreeExiting()
            {
                if (_trackedPopups.Remove(popup, out var removed))
                {
                    removed.UnsubscribeVisibility(popup, removed.OnVisibilityChanged);
                    removed.UnsubscribeExit(popup, removed.OnTreeExiting);
                }
            }
        }

        private void RegisterTrackedPopup(
            TPopup popup,
            TrackedPopup entry,
            Action<TPopup, Action> subscribeVisibility,
            Action<TPopup, Action> unsubscribeVisibility,
            Action<TPopup, Action> subscribeExit)
        {
            _trackedPopups[popup] = entry;
            var visibilitySubscribed = false;
            try
            {
                subscribeVisibility(popup, entry.OnVisibilityChanged);
                visibilitySubscribed = true;
                subscribeExit(popup, entry.OnTreeExiting);
            }
            catch
            {
                _trackedPopups.Remove(popup);
                if (visibilitySubscribed)
                {
                    unsubscribeVisibility(popup, entry.OnVisibilityChanged);
                }

                throw;
            }
        }

        /// <summary>停用抑制器并解绑全部已追踪弹窗的信号监听。</summary>
        public void Deactivate()
        {
            _isActive = false;
            if (_trackedPopups.Count == 0)
            {
                return;
            }

            var snapshot = _trackedPopups.ToArray();
            _trackedPopups.Clear();
            for (var i = 0; i < snapshot.Length; i++)
            {
                var (popup, entry) = snapshot[i];
                entry.UnsubscribeVisibility(popup, entry.OnVisibilityChanged);
                entry.UnsubscribeExit(popup, entry.OnTreeExiting);
            }
        }

        private sealed record TrackedPopup(
            Action OnVisibilityChanged,
            Action OnTreeExiting,
            Action<TPopup, Action> UnsubscribeVisibility,
            Action<TPopup, Action> UnsubscribeExit);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Viewport and Control runtime.")]
    private void DispatchAutoHoverTooltip(
        Viewport? viewport,
        Control matched,
        string body,
        string? title,
        bool useRich)
    {
        var anchorRect = FollowCursor && viewport is not null && GodotObject.IsInstanceValid(viewport)
            ? ComputeCursorAnchorRect(viewport.GetMousePosition(), CursorOffset)
            : matched.GetGlobalRect();
        var targetChanged = !ReferenceEquals(_activeAutoHoverTarget, matched);

        if (!ShouldDispatchAutoHoverUpdate(_lastAutoHoverDispatch, matched, body, title, useRich, anchorRect))
        {
            return;
        }

        _activeAutoHoverTarget = matched;
        _lastAutoHoverDispatch = new AutoHoverDispatchState(matched, body, title, useRich, anchorRect);
        if (targetChanged && _overlayTheme is null && InheritThemeFromAnchor)
        {
            ApplyThemeToPanel(ResolveEffectiveTheme(matched));
        }

        ShowAtRect(matched, body, anchorRect, title, useRich);
    }

    [ExcludeFromCodeCoverage(Justification = "Hides active hover or global tooltip state.")]
    private void HideActiveAutoHoverTooltip()
    {
        _activeAutoHoverTarget = null;
        _lastAutoHoverDispatch = null;
        HideTooltip();
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    private void DetachAllAutoHover()
    {
        if (_autoHoverEntries.Count == 0)
        {
            return;
        }

        foreach (var entry in _autoHoverEntries.Values)
        {
            if (GodotObject.IsInstanceValid(entry.Control))
            {
                entry.Control.TreeExiting -= entry.OnTreeExiting;
            }
        }

        _autoHoverEntries.Clear();
        _activeAutoHoverTarget = null;
        _lastAutoHoverDispatch = null;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control Theme propagation.")]
    private void ApplyThemeToPanel(Theme? theme)
    {
        if (_panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            _panel.Theme = theme;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot Control ancestors for Theme resolution.")]
    private static Theme? ResolveEffectiveTheme(Control anchor)
    {
        for (Node? cursor = anchor; cursor is not null && GodotObject.IsInstanceValid(cursor); cursor = cursor.GetParent())
        {
            if (cursor is Control { Theme: { } theme })
            {
                return theme;
            }
        }

        return null;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport layout runtime.")]
    private void SyncVisualState()
    {
        if (_panel is null || !GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        if (!StateMachine.IsVisible)
        {
            _panel.Visible = false;
            return;
        }

        var (safeMinWidth, safeMaxWidth) = ComputeTooltipWidthBounds(MinWidth, MaxWidth);
        var useRich = UseRichTextBody || StateMachine.ActiveIsRichText;
        var hasTitle = !string.IsNullOrWhiteSpace(StateMachine.ActiveTitle);
        var hasBody = !string.IsNullOrWhiteSpace(StateMachine.ActiveBody);

        if (_titleLabel is not null && GodotObject.IsInstanceValid(_titleLabel))
        {
            _titleLabel.Text = StateMachine.ActiveTitle;
            _titleLabel.Visible = hasTitle;
            _titleLabel.CustomMinimumSize = new Vector2(safeMinWidth, 0f);
        }

        if (_bodyLabel is not null && GodotObject.IsInstanceValid(_bodyLabel))
        {
            _bodyLabel.Text = useRich ? string.Empty : StateMachine.ActiveBody;
            _bodyLabel.Visible = !useRich && hasBody;
            _bodyLabel.CustomMinimumSize = new Vector2(safeMinWidth, 0f);
        }

        if (_richBodyLabel is not null && GodotObject.IsInstanceValid(_richBodyLabel))
        {
            _richBodyLabel.Text = useRich ? StateMachine.ActiveBody : string.Empty;
            _richBodyLabel.Visible = useRich && hasBody;
            _richBodyLabel.CustomMinimumSize = new Vector2(safeMinWidth, 0f);
        }

        _panel.Visible = true;
        _panel.CustomMinimumSize = new Vector2(safeMinWidth, 0f);
        GodotUiLayoutMeasure.SyncWrappedLabelWidths(_panel, safeMaxWidth);
        var minSize = _panel.GetCombinedMinimumSize();
        var contentSize = new Vector2(
            Math.Clamp(MathF.Max(minSize.X, safeMinWidth), 1f, safeMaxWidth),
            MathF.Max(minSize.Y, 1f));
        var viewportRect = GodotUiLayoutMeasure.ResolveLogicalViewportRect(_panel);
        if (viewportRect.Size.X <= 1f || viewportRect.Size.Y <= 1f)
        {
            viewportRect = GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        }

        var placed = ComputePlacedRect(
            StateMachine.ActiveAnchor,
            contentSize,
            viewportRect,
            ViewportMargin,
            AnchorGap,
            AvoidRegistry);
        _panel.Position = placed.Position;
        _panel.Size = placed.Size;
    }

    /// <summary>
    ///     计算提示框经过视口整像素对齐与可选 <see cref="HudAvoidRectRegistry" /> HUD 避让后的最终矩形（纯托管可测试辅助）。
    /// </summary>
    /// <param name="anchorRect">锚点控件全局矩形。</param>
    /// <param name="contentSize">提示框测量尺寸。</param>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="viewportMargin">距视口边缘的安全留白（像素）。</param>
    /// <param name="anchorGap">与锚点之间的间距（像素）。</param>
    /// <param name="avoidRegistry">可选 HUD 避让矩形注册表；为空时直接返回整像素对齐结果。</param>
    /// <returns>最终应应用的提示框全局矩形。</returns>
    internal static Rect2 ComputePlacedRect(
        Rect2 anchorRect,
        Vector2 contentSize,
        Rect2 viewportRect,
        float viewportMargin,
        float anchorGap,
        HudAvoidRectRegistry? avoidRegistry)
    {
        var placed = TooltipHoverStateMachine.ComputeSnappedRect(
            anchorRect,
            contentSize,
            viewportRect,
            viewportMargin,
            anchorGap);
        if (avoidRegistry is null)
        {
            return placed;
        }

        var safeMargin = float.IsFinite(viewportMargin) ? MathF.Max(0f, viewportMargin) : 8f;
        return avoidRegistry.ResolveAvoidedRect(placed, viewportRect, safeMargin);
    }

    /// <summary>记录自动悬停轮询最近一次派发的提示目标与内容快照，用于跨帧变更去重。</summary>
    /// <param name="Target">悬停目标对象引用。</param>
    /// <param name="Body">最近一次派发的正文内容。</param>
    /// <param name="Title">最近一次派发的标题内容。</param>
    /// <param name="UseRichText">最近一次派发是否启用富文本渲染。</param>
    /// <param name="AnchorRect">最近一次派发时的锚点全局矩形。</param>
    internal readonly record struct AutoHoverDispatchState(
        object Target,
        string Body,
        string? Title,
        bool UseRichText,
        Rect2 AnchorRect);

    private sealed record AutoHoverEntry(
        Control Control,
        Func<string> BodyProvider,
        Func<string?>? TitleProvider,
        bool UseRichText,
        Action OnTreeExiting);

    private sealed class AutoHoverRegistrationHandle(GodotTooltipOverlay owner, Control control) : IDisposable
    {
        private bool _disposed;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (GodotObject.IsInstanceValid(owner) && GodotObject.IsInstanceValid(control))
            {
                _ = owner.DetachAutoHover(control);
            }
        }
    }

    private sealed class EmptyDisposable : IDisposable
    {
        /// <summary>获取共享空可释放实例。</summary>
        public static readonly EmptyDisposable Instance = new();

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
