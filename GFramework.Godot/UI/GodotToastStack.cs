// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="ToastQueueController" /> 与 <see cref="GodotThemeTokens" /> 的非阻塞轻提示栈覆盖层（<see cref="CanvasLayer" />），
///     支持自定义卡片工厂、挂载至外部 <see cref="Control" /> 容器以及避让 HUD 的四边走廊留白（<see cref="CorridorInsets" />）。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, CanvasLayer, and Control runtime.")]
public partial class GodotToastStack : CanvasLayer
{
    private readonly ToastQueueController _controller;
    private readonly Dictionary<long, Control> _cards = [];
    private GodotThemeTokens _tokens = GodotThemeTokens.CreateDefaultDark();
    private SafeAreaInsets _corridorInsets = new(Left: 18, Top: 18, Right: 18, Bottom: 18);
    private Control? _hostControl;
    private MarginContainer? _marginContainer;
    private VBoxContainer? _stackContainer;
    private bool _subscribed;

    /// <summary>使用默认容量与默认时长初始化轻提示栈。</summary>
    public GodotToastStack()
        : this(maxVisible: 4, defaultDurationSeconds: 3.0)
    {
    }

    /// <summary>使用指定最大可见条数与默认展示时长初始化轻提示栈。</summary>
    /// <param name="maxVisible">最大同时显示条数。</param>
    /// <param name="defaultDurationSeconds">默认展示时长（秒）。</param>
    public GodotToastStack(int maxVisible, double defaultDurationSeconds = 3.0)
    {
        _controller = new ToastQueueController(maxVisible, defaultDurationSeconds);
        Layer = 90;
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>获取底层纯托管队列控制器。</summary>
    public ToastQueueController Controller => _controller;

    /// <summary>获取或设置可选自定义轻提示卡片工厂；为空时使用默认主题卡片。</summary>
    public Func<ToastMessage, GodotThemeTokens, Control>? CardFactory
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的外部 <see cref="Control" /> 挂载宿主；
    ///     设置后提示栈容器将挂载到该 <see cref="Control" /> 下，而非直接挂载在本 <see cref="CanvasLayer" /> 下。
    /// </summary>
    public Control? HostControl
    {
        get => _hostControl;
        set
        {
            _hostControl = value;
            AttachMarginContainerToHost();
        }
    }

    /// <summary>获取或设置用于避让顶栏/边栏 HUD 的四边走廊安全边距（像素）。</summary>
    public SafeAreaInsets CorridorInsets
    {
        get => _corridorInsets;
        set
        {
            _corridorInsets = value;
            ApplyCorridorInsets();
        }
    }

    /// <summary>配置主题令牌并刷新后续提示卡片外观。</summary>
    /// <param name="tokens">主题令牌。</param>
    public void SetTokens(GodotThemeTokens tokens)
    {
        _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        RebuildCards();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "GodotToastStack";
        _marginContainer = new MarginContainer
        {
            Name = "ToastCorridorMargin",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _marginContainer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        ApplyCorridorInsets();
        AttachMarginContainerToHost();

        _stackContainer = new VBoxContainer
        {
            Name = "ToastStackList",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(300f, 0f),
        };
        _stackContainer.AddThemeConstantOverride(CachedNames.Separation, 8);
        _marginContainer.AddChild(_stackContainer);
        RebuildCards();
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        if (!_subscribed)
        {
            _controller.Changed += OnControllerChanged;
            _subscribed = true;
        }

        RebuildCards();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        _controller.Update(delta);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (_subscribed)
        {
            _controller.Changed -= OnControllerChanged;
            _subscribed = false;
        }

        if (_marginContainer is not null &&
            GodotObject.IsInstanceValid(_marginContainer) &&
            _marginContainer.GetParent() is { } parent &&
            parent != this)
        {
            parent.RemoveChild(_marginContainer);
            _marginContainer.QueueFree();
            _marginContainer = null;
            _stackContainer = null;
        }
    }

    /// <summary>为旧版本二进制调用方保留的四参数显示轻提示重载。</summary>
    /// <param name="text">展示文本。</param>
    /// <param name="severity">语义级别。</param>
    /// <param name="durationSeconds">可选展示时长（秒）。</param>
    /// <param name="deduplicationKey">可选去重键。</param>
    /// <returns>创建或刷新的消息对象。</returns>
    public ToastMessage? Show(
        string text,
        ToastSeverity severity,
        double? durationSeconds,
        string? deduplicationKey) =>
        _controller.Enqueue(text, severity, durationSeconds, deduplicationKey, ToastPriority.Normal);

    /// <summary>显示一条轻提示消息。</summary>
    /// <param name="text">展示文本。</param>
    /// <param name="severity">语义级别。</param>
    /// <param name="durationSeconds">可选展示时长（秒）。</param>
    /// <param name="deduplicationKey">可选去重键。</param>
    /// <param name="priority">消息优先级（默认 <see cref="ToastPriority.Normal" />）。</param>
    /// <returns>创建或刷新的消息对象。</returns>
    public ToastMessage? Show(
        string text,
        ToastSeverity severity = ToastSeverity.Info,
        double? durationSeconds = null,
        string? deduplicationKey = null,
        ToastPriority priority = ToastPriority.Normal)
    {
        return _controller.Enqueue(text, severity, durationSeconds, deduplicationKey, priority);
    }

    /// <summary>暂停或恢复指定轻提示的自动过期倒计时。</summary>
    /// <param name="id">目标消息 ID。</param>
    /// <param name="paused">是否暂停过期。</param>
    /// <returns>找到对应活跃消息返回 <see langword="true" />。</returns>
    public bool PauseExpiration(long id, bool paused) => _controller.PauseExpiration(id, paused);

    /// <summary>按消息 ID 关闭指定轻提示并刷新卡片。</summary>
    /// <param name="id">目标消息 ID。</param>
    /// <returns>找到并关闭返回 <see langword="true" />。</returns>
    public bool Dismiss(long id) => _controller.Dismiss(id);

    /// <summary>清空全部当前显示的轻提示。</summary>
    public void ClearAll()
    {
        _controller.Clear();
    }

    private void OnControllerChanged(object? sender, EventArgs e) => RebuildCards();

    private void AttachMarginContainerToHost()
    {
        if (_marginContainer is null || !GodotObject.IsInstanceValid(_marginContainer))
        {
            return;
        }

        Node targetParent = _hostControl is not null && GodotObject.IsInstanceValid(_hostControl)
            ? _hostControl
            : this;
        var currentParent = _marginContainer.GetParent();
        if (ReferenceEquals(currentParent, targetParent))
        {
            return;
        }

        currentParent?.RemoveChild(_marginContainer);
        targetParent.AddChild(_marginContainer);
    }

    private void ApplyCorridorInsets()
    {
        if (_marginContainer is null || !GodotObject.IsInstanceValid(_marginContainer))
        {
            return;
        }

        _marginContainer.AddThemeConstantOverride(CachedNames.MarginLeft, Math.Max(0, _corridorInsets.Left));
        _marginContainer.AddThemeConstantOverride(CachedNames.MarginTop, Math.Max(0, _corridorInsets.Top));
        _marginContainer.AddThemeConstantOverride(CachedNames.MarginRight, Math.Max(0, _corridorInsets.Right));
        _marginContainer.AddThemeConstantOverride(CachedNames.MarginBottom, Math.Max(0, _corridorInsets.Bottom));
    }

    private void RebuildCards()
    {
        if (_stackContainer is null || !GodotObject.IsInstanceValid(_stackContainer))
        {
            return;
        }

        foreach (var card in _cards.Values)
        {
            if (GodotObject.IsInstanceValid(card))
            {
                // 先从容器移除再释放，确保容器子节点计数与布局高度在本帧立即更新。
                if (card.GetParent() == _stackContainer)
                {
                    _stackContainer.RemoveChild(card);
                }

                card.QueueFree();
            }
        }

        _cards.Clear();
        foreach (var message in _controller.ActiveMessages)
        {
            var card = CardFactory?.Invoke(message, _tokens) ?? CreateToastCard(message);
            _stackContainer.AddChild(card);
            _cards[message.Id] = card;
        }
    }

    private PanelContainer CreateToastCard(ToastMessage message)
    {
        var border = message.Severity switch
        {
            ToastSeverity.Success => _tokens.Success,
            ToastSeverity.Warning => _tokens.Warning,
            ToastSeverity.Error => _tokens.Danger,
            _ => _tokens.Accent,
        };
        var panel = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(280f, 0f),
        };
        panel.AddThemeStyleboxOverride(
            CachedNames.Panel,
            GodotStyleBoxFactory.CreateFlat(_tokens.SurfaceElevated, border, _tokens.BorderWidth + 1, _tokens.RadiusMd, _tokens.PaddingMd, _tokens.PaddingSm));

        var displayText = message.RepeatCount > 1
            ? string.Create(CultureInfo.InvariantCulture, $"{message.Text} (x{message.RepeatCount})")
            : message.Text;
        var label = new Label
        {
            Text = displayText,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeColorOverride(CachedNames.FontColor, _tokens.TextPrimary);
        panel.AddChild(label);
        return panel;
    }

    private static class CachedNames
    {
        /// <summary>左侧边距主题常量名。</summary>
        public static readonly StringName MarginLeft = new("margin_left");

        /// <summary>顶部边距主题常量名。</summary>
        public static readonly StringName MarginTop = new("margin_top");

        /// <summary>右侧边距主题常量名。</summary>
        public static readonly StringName MarginRight = new("margin_right");

        /// <summary>底部边距主题常量名。</summary>
        public static readonly StringName MarginBottom = new("margin_bottom");

        /// <summary>卡片间距主题常量名。</summary>
        public static readonly StringName Separation = new("separation");

        /// <summary>面板样式盒主题名。</summary>
        public static readonly StringName Panel = new("panel");

        /// <summary>字体颜色主题名。</summary>
        public static readonly StringName FontColor = new("font_color");
    }
}
