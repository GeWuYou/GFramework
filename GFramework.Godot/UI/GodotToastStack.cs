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
    private readonly record struct CardRecord(
        Control Node,
        ToastMessage LastVisualState,
        Label? DefaultLabel,
        bool IsDefaultCard);

    private readonly ToastQueueController _controller;
    private readonly Dictionary<long, CardRecord> _cards = [];
    private readonly Dictionary<long, (CardRecord Card, ToastMessage VisualState)> _proxyScratch = [];
    private readonly HashSet<long> _activeIdsScratch = [];
    private readonly List<long> _staleIdsScratch = [];
    private readonly List<ToastMessage> _visibleScratch = [];
    private StyleBoxFlat?[]? _defaultSeverityStyles;
    private GodotThemeTokens _tokens = GodotThemeTokens.CreateDefaultDark();
    private SafeAreaInsets _corridorInsets = new(Left: 18, Top: 18, Right: 18, Bottom: 18);
    private ToastAlignment _alignment = ToastAlignment.TopRight;
    private Control? _hostControl;
    private MarginContainer? _marginContainer;
    private VBoxContainer? _stackContainer;
    private bool _subscribed;
    private bool _syncingCards;
    private bool _resyncPending;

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

    /// <summary>
    ///     获取或设置可选的主题变体解析委托；返回非空变体名时默认卡片优先应用该 <c>ThemeTypeVariation</c>（遵循主题 SSOT），
    ///     不再注入内联样式盒覆写；返回空或未配置时回退至按 <see cref="GodotThemeTokens" /> 缓存的 4 级 <see cref="StyleBoxFlat" />。
    /// </summary>
    public Func<ToastSeverity, StringName?>? CardThemeVariationResolver
    {
        get;
        set;
    }

    /// <summary>获取或设置可选自定义轻提示卡片工厂；为空时使用默认主题卡片。</summary>
    public Func<ToastMessage, GodotThemeTokens, Control>? CardFactory
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选自定义轻提示卡片原地更新委托；
    ///     当使用 <see cref="CardFactory" /> 创建的自定义卡片因去重键刷新内容时，优先调用此委托原地更新而不销毁重建节点。
    /// </summary>
    public Action<Control, ToastMessage>? CardUpdater
    {
        get;
        set;
    }

    /// <summary>获取或设置同屏最大可见轻提示条数（转发至 <see cref="ToastQueueController.MaxVisible" />，支持运行期动态调整）。</summary>
    public int MaxVisible
    {
        get => _controller.MaxVisible;
        set => _controller.MaxVisible = value;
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

    /// <summary>获取或设置轻提示栈在视口内的停靠对齐预设（默认 <see cref="ToastAlignment.TopRight" />）。</summary>
    public ToastAlignment Alignment
    {
        get => _alignment;
        set
        {
            _alignment = value;
            ApplyAlignmentLayout();
        }
    }

    /// <summary>获取或设置溢出等待队列最大容量（转发至 <see cref="ToastQueueController.MaxQueuedItems" />）。</summary>
    public int MaxQueuedItems
    {
        get => _controller.MaxQueuedItems;
        set => _controller.MaxQueuedItems = value;
    }

    /// <summary>获取或设置走廊最大像素高度预算（转发至 <see cref="ToastQueueController.MaxCorridorHeightPx" />）。</summary>
    public float MaxCorridorHeightPx
    {
        get => _controller.MaxCorridorHeightPx;
        set => _controller.MaxCorridorHeightPx = value;
    }

    /// <summary>获取或设置退出动画占位槽时长（秒，转发至 <see cref="ToastQueueController.ExitHoldDurationSeconds" />）。</summary>
    public double ExitHoldDurationSeconds
    {
        get => _controller.ExitHoldDurationSeconds;
        set => _controller.ExitHoldDurationSeconds = value;
    }

    /// <summary>获取或设置可选的自定义退出动画回调（参数为退出中卡片与归一化剩余进度 <c>0..1</c>）；为空时执行默认平滑淡出。</summary>
    public Action<Control, float>? ExitCardAnimator
    {
        get;
        set;
    }

    /// <summary>
    ///     根据 <see cref="ToastAlignment" /> 解析锚点预设、水平/垂直生长方向与堆栈对齐模式（纯托管可测试辅助）。
    /// </summary>
    /// <param name="alignment">目标对齐预设。</param>
    /// <returns>对应的容器布局预设、水平生长方向、垂直生长方向与堆栈对齐模式。</returns>
    public static (
        Control.LayoutPreset Preset,
        Control.GrowDirection GrowHorizontal,
        Control.GrowDirection GrowVertical,
        BoxContainer.AlignmentMode StackAlignment) ResolveAlignmentLayout(ToastAlignment alignment) => alignment switch
        {
            ToastAlignment.TopLeft => (
                Control.LayoutPreset.TopLeft,
                Control.GrowDirection.End,
                Control.GrowDirection.End,
                BoxContainer.AlignmentMode.Begin),
            ToastAlignment.TopCenter => (
                Control.LayoutPreset.CenterTop,
                Control.GrowDirection.Both,
                Control.GrowDirection.End,
                BoxContainer.AlignmentMode.Begin),
            ToastAlignment.BottomLeft => (
                Control.LayoutPreset.BottomLeft,
                Control.GrowDirection.End,
                Control.GrowDirection.Begin,
                BoxContainer.AlignmentMode.End),
            ToastAlignment.BottomCenter => (
                Control.LayoutPreset.CenterBottom,
                Control.GrowDirection.Both,
                Control.GrowDirection.Begin,
                BoxContainer.AlignmentMode.End),
            ToastAlignment.BottomRight => (
                Control.LayoutPreset.BottomRight,
                Control.GrowDirection.Begin,
                Control.GrowDirection.Begin,
                BoxContainer.AlignmentMode.End),
            _ => (
                Control.LayoutPreset.TopRight,
                Control.GrowDirection.Begin,
                Control.GrowDirection.End,
                BoxContainer.AlignmentMode.Begin),
        };

    /// <summary>配置主题令牌并刷新后续提示卡片外观。</summary>
    /// <param name="tokens">主题令牌。</param>
    public void SetTokens(GodotThemeTokens tokens)
    {
        _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        _defaultSeverityStyles = null;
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
        ApplyAlignmentLayout();
        SyncCards();
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        if (!_subscribed)
        {
            _controller.Changed += OnControllerChanged;
            _subscribed = true;
        }

        SyncCards();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        _controller.Update(delta);
        UpdateExitingCardVisuals();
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

    /// <summary>按去重键主动关闭指定轻提示并刷新卡片。</summary>
    /// <param name="deduplicationKey">目标去重键。</param>
    /// <returns>找到并关闭返回 <see langword="true" />。</returns>
    public bool DismissByDedupeKey(string deduplicationKey) => _controller.DismissByDedupeKey(deduplicationKey);

    /// <summary>清空全部当前显示的轻提示。</summary>
    public void ClearAll()
    {
        _controller.Clear();
    }

    private void OnControllerChanged(object? sender, EventArgs e) => SyncCards();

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

    private void ApplyAlignmentLayout()
    {
        if (_marginContainer is null || !GodotObject.IsInstanceValid(_marginContainer))
        {
            return;
        }

        var (preset, growHorizontal, growVertical, stackAlignment) = ResolveAlignmentLayout(_alignment);
        _marginContainer.SetAnchorsAndOffsetsPreset(preset);
        _marginContainer.GrowHorizontal = growHorizontal;
        _marginContainer.GrowVertical = growVertical;
        if (_stackContainer is not null && GodotObject.IsInstanceValid(_stackContainer))
        {
            _stackContainer.Alignment = stackAlignment;
        }
    }

    private void UpdateExitingCardVisuals()
    {
        var exitingCount = _controller.ExitingCount;
        if (exitingCount == 0)
        {
            return;
        }

        for (var i = 0; i < exitingCount; i++)
        {
            if (!_controller.TryGetExitingProgress(i, out var id, out var normalizedRemaining))
            {
                continue;
            }

            if (!_cards.TryGetValue(id, out var record) || !GodotObject.IsInstanceValid(record.Node))
            {
                continue;
            }

            if (ExitCardAnimator is not null)
            {
                ExitCardAnimator(record.Node, normalizedRemaining);
            }
            else
            {
                var modulate = record.Node.Modulate;
                record.Node.Modulate = new Color(modulate.R, modulate.G, modulate.B, normalizedRemaining);
            }
        }
    }

    /// <summary>
    ///     增量协调活跃轻提示卡片（纯托管可测试辅助）：仅移除已退出消息的卡片、按需更新视觉内容发生变化的卡片，
    ///     绝不在 <see cref="PauseExpiration" /> 仅切换暂停状态时销毁并重建已有卡片，避免悬停卡片自毁。
    /// </summary>
    /// <typeparam name="TCard">卡片实例类型。</typeparam>
    /// <param name="activeMessages">当前活跃消息列表（按展示顺序）。</param>
    /// <param name="existingCards">当前已挂载卡片映射表。</param>
    /// <param name="isCardValid">判定卡片实例是否仍有效的谓词。</param>
    /// <param name="createCard">创建并挂载新卡片的委托。</param>
    /// <param name="tryUpdateInPlace">尝试原地更新已有卡片内容与样式的委托；返回 <see langword="false" /> 时回退为替换该卡片。</param>
    /// <param name="removeCard">从容器移除并释放单个卡片的委托。</param>
    /// <param name="ensureOrder">确保卡片处于指定子索引位置的委托。</param>
    internal static void SyncCardsCore<TCard>(
        IReadOnlyList<ToastMessage> activeMessages,
        IDictionary<long, (TCard Card, ToastMessage VisualState)> existingCards,
        Func<TCard, bool> isCardValid,
        Func<ToastMessage, TCard> createCard,
        Func<TCard, ToastMessage, bool> tryUpdateInPlace,
        Action<TCard> removeCard,
        Action<TCard, int> ensureOrder) =>
        SyncCardsCore(
            activeMessages,
            existingCards,
            isCardValid,
            createCard,
            tryUpdateInPlace,
            removeCard,
            ensureOrder,
            activeIdsScratch: [],
            staleIdsScratch: []);

    /// <summary>
    ///     增量协调活跃轻提示卡片（复用外部暂存集合以消除同步路径临时集合分配）。
    /// </summary>
    /// <typeparam name="TCard">卡片实例类型。</typeparam>
    /// <param name="activeMessages">当前活跃消息列表（按展示顺序）。</param>
    /// <param name="existingCards">当前已挂载卡片映射表。</param>
    /// <param name="isCardValid">判定卡片实例是否仍有效的谓词。</param>
    /// <param name="createCard">创建并挂载新卡片的委托。</param>
    /// <param name="tryUpdateInPlace">尝试原地更新已有卡片内容与样式的委托；返回 <see langword="false" /> 时回退为替换该卡片。</param>
    /// <param name="removeCard">从容器移除并释放单个卡片的委托。</param>
    /// <param name="ensureOrder">确保卡片处于指定子索引位置的委托。</param>
    /// <param name="activeIdsScratch">复用的活跃消息 ID 集合。</param>
    /// <param name="staleIdsScratch">复用的待移除陈旧消息 ID 列表。</param>
    internal static void SyncCardsCore<TCard>(
        IReadOnlyList<ToastMessage> activeMessages,
        IDictionary<long, (TCard Card, ToastMessage VisualState)> existingCards,
        Func<TCard, bool> isCardValid,
        Func<ToastMessage, TCard> createCard,
        Func<TCard, ToastMessage, bool> tryUpdateInPlace,
        Action<TCard> removeCard,
        Action<TCard, int> ensureOrder,
        HashSet<long> activeIdsScratch,
        List<long> staleIdsScratch)
    {
        activeIdsScratch.Clear();
        for (var i = 0; i < activeMessages.Count; i++)
        {
            activeIdsScratch.Add(activeMessages[i].Id);
        }

        staleIdsScratch.Clear();
        foreach (var id in existingCards.Keys)
        {
            if (!activeIdsScratch.Contains(id))
            {
                staleIdsScratch.Add(id);
            }
        }

        for (var i = 0; i < staleIdsScratch.Count; i++)
        {
            var id = staleIdsScratch[i];
            if (existingCards.Remove(id, out var removed))
            {
                removeCard(removed.Card);
            }
        }

        for (var i = 0; i < activeMessages.Count; i++)
        {
            var message = activeMessages[i];
            if (existingCards.TryGetValue(message.Id, out var existing) && isCardValid(existing.Card))
            {
                if (ToastQueueController.HasVisualContentChanged(existing.VisualState, message))
                {
                    if (tryUpdateInPlace(existing.Card, message))
                    {
                        existingCards[message.Id] = (existing.Card, message);
                    }
                    else
                    {
                        removeCard(existing.Card);
                        var replacement = createCard(message);
                        existingCards[message.Id] = (replacement, message);
                    }
                }

                ensureOrder(existingCards[message.Id].Card, i);
                continue;
            }

            if (existingCards.Remove(message.Id, out var invalid))
            {
                removeCard(invalid.Card);
            }

            var created = createCard(message);
            existingCards[message.Id] = (created, message);
            ensureOrder(created, i);
        }
    }

    /// <summary>
    ///     以非重入合批循环执行同步动作（纯托管可测试辅助）：
    ///     当回调期间同步重入触发刷新时仅标记挂起并立即返回，待外层轮次结束后补跑后续轮次，避免破坏复用暂存集合。
    /// </summary>
    /// <param name="isSyncing">标识当前是否正在执行同步的状态引用。</param>
    /// <param name="resyncPending">标识重入期间是否产生待补跑同步的状态引用。</param>
    /// <param name="syncAction">单轮同步执行逻辑。</param>
    /// <param name="maxPasses">单次调用允许的最大连续合批轮次（默认 <c>16</c>）。</param>
    /// <returns>实际执行的同步轮次数；重入调用直接返回 <c>0</c>。</returns>
    internal static int RunCoalescedSync(
        ref bool isSyncing,
        ref bool resyncPending,
        Action syncAction,
        int maxPasses = 16)
    {
        ArgumentNullException.ThrowIfNull(syncAction);
        if (isSyncing)
        {
            resyncPending = true;
            return 0;
        }

        isSyncing = true;
        var passes = 0;
        var limit = Math.Max(1, maxPasses);
        try
        {
            do
            {
                resyncPending = false;
                passes++;
                syncAction();
            }
            while (resyncPending && passes < limit);
        }
        finally
        {
            isSyncing = false;
            resyncPending = false;
        }

        return passes;
    }

    private void SyncCards()
    {
        if (_stackContainer is null || !GodotObject.IsInstanceValid(_stackContainer))
        {
            return;
        }

        _ = RunCoalescedSync(ref _syncingCards, ref _resyncPending, SyncCardsSinglePass);
    }

    private void SyncCardsSinglePass()
    {
        if (_stackContainer is null || !GodotObject.IsInstanceValid(_stackContainer))
        {
            return;
        }

        _proxyScratch.Clear();
        try
        {
            foreach (var (id, record) in _cards)
            {
                _proxyScratch[id] = (record, record.LastVisualState);
            }

            var visibleMessages = BuildVisibleMessageList();
            SyncCardsCore(
                visibleMessages,
                _proxyScratch,
                static record => GodotObject.IsInstanceValid(record.Node),
                CreateAndAttachCardRecord,
                TryUpdateCardRecordInPlace,
                RemoveCardRecord,
                EnsureCardOrder,
                _activeIdsScratch,
                _staleIdsScratch);

            _cards.Clear();
            foreach (var (id, entry) in _proxyScratch)
            {
                _cards[id] = entry.Card with
                {
                    LastVisualState = entry.VisualState,
                };
                if (_controller.MaxCorridorHeightPx > 0f && GodotObject.IsInstanceValid(entry.Card.Node))
                {
                    var measuredHeight = MathF.Max(
                        entry.Card.Node.Size.Y,
                        entry.Card.Node.GetCombinedMinimumSize().Y);
                    if (measuredHeight > 0.5f)
                    {
                        _controller.ReportItemHeight(id, measuredHeight);
                    }
                }
            }
        }
        finally
        {
            _proxyScratch.Clear();
            _visibleScratch.Clear();
        }
    }

    private IReadOnlyList<ToastMessage> BuildVisibleMessageList()
    {
        if (_controller.ExitingCount == 0)
        {
            return _controller.ActiveMessages;
        }

        _visibleScratch.Clear();
        var active = _controller.ActiveMessages;
        for (var i = 0; i < active.Count; i++)
        {
            _visibleScratch.Add(active[i]);
        }

        var exiting = _controller.ExitingMessages;
        for (var i = 0; i < exiting.Count; i++)
        {
            _visibleScratch.Add(exiting[i]);
        }

        return _visibleScratch;
    }

    private void RebuildCards()
    {
        if (_stackContainer is null || !GodotObject.IsInstanceValid(_stackContainer))
        {
            return;
        }

        foreach (var record in _cards.Values)
        {
            RemoveCardRecord(record);
        }

        _cards.Clear();
        foreach (var message in _controller.ActiveMessages)
        {
            var record = CreateAndAttachCardRecord(message);
            _cards[message.Id] = record;
        }
    }

    private CardRecord CreateAndAttachCardRecord(ToastMessage message)
    {
        if (CardFactory is not null)
        {
            var customCard = CardFactory(message, _tokens);
            _stackContainer!.AddChild(customCard);
            return new CardRecord(customCard, message, DefaultLabel: null, IsDefaultCard: false);
        }

        var (panel, label) = CreateDefaultToastCard(message);
        _stackContainer!.AddChild(panel);
        return new CardRecord(panel, message, label, IsDefaultCard: true);
    }

    /// <summary>
    ///     尝试使用可选自定义更新委托原地刷新卡片（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TCard">卡片类型。</typeparam>
    /// <param name="card">目标自定义卡片。</param>
    /// <param name="message">最新轻提示消息快照。</param>
    /// <param name="updater">可选原地更新委托。</param>
    /// <returns>存在更新委托并成功调用返回 <see langword="true" />；否则返回 <see langword="false" /> 交由调用方回退重建。</returns>
    internal static bool TryApplyCustomCardUpdater<TCard>(
        TCard card,
        ToastMessage message,
        Action<TCard, ToastMessage>? updater)
    {
        if (updater is null)
        {
            return false;
        }

        updater(card, message);
        return true;
    }

    private bool TryUpdateCardRecordInPlace(CardRecord record, ToastMessage message)
    {
        if (!record.IsDefaultCard)
        {
            return GodotObject.IsInstanceValid(record.Node) &&
                   TryApplyCustomCardUpdater(record.Node, message, CardUpdater);
        }

        if (record.Node is not PanelContainer panel ||
            record.DefaultLabel is null ||
            !GodotObject.IsInstanceValid(record.DefaultLabel))
        {
            return false;
        }

        ApplyDefaultToastCardContent(panel, record.DefaultLabel, message);
        return true;
    }

    private void RemoveCardRecord(CardRecord record)
    {
        if (!GodotObject.IsInstanceValid(record.Node))
        {
            return;
        }

        // 先从容器移除再释放，确保容器子节点计数与布局高度在本帧立即更新。
        if (_stackContainer is not null && record.Node.GetParent() == _stackContainer)
        {
            _stackContainer.RemoveChild(record.Node);
        }

        record.Node.QueueFree();
    }

    private void EnsureCardOrder(CardRecord record, int targetIndex)
    {
        if (_stackContainer is null ||
            !GodotObject.IsInstanceValid(record.Node) ||
            record.Node.GetParent() != _stackContainer)
        {
            return;
        }

        if (record.Node.GetIndex() != targetIndex)
        {
            _stackContainer.MoveChild(record.Node, targetIndex);
        }
    }

    private (PanelContainer Panel, Label Label) CreateDefaultToastCard(ToastMessage message)
    {
        var panel = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(280f, 0f),
        };
        var label = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(label);
        ApplyDefaultToastCardContent(panel, label, message);
        return (panel, label);
    }

    /// <summary>将轻提示语义级别映射为 4 级默认缓存样式槽索引（纯托管可测试辅助）。</summary>
    /// <param name="severity">语义级别。</param>
    /// <returns>区间 <c>[0, 3]</c> 内的缓存槽索引。</returns>
    internal static int ResolveSeverityStyleIndex(ToastSeverity severity) => severity switch
    {
        ToastSeverity.Success => 1,
        ToastSeverity.Warning => 2,
        ToastSeverity.Error => 3,
        _ => 0,
    };

    private StyleBoxFlat GetOrCreateDefaultSeverityStyle(ToastSeverity severity)
    {
        _defaultSeverityStyles ??= new StyleBoxFlat?[4];
        var index = ResolveSeverityStyleIndex(severity);
        var cached = _defaultSeverityStyles[index];
        if (cached is not null)
        {
            return cached;
        }

        var border = severity switch
        {
            ToastSeverity.Success => _tokens.Success,
            ToastSeverity.Warning => _tokens.Warning,
            ToastSeverity.Error => _tokens.Danger,
            _ => _tokens.Accent,
        };
        var created = GodotStyleBoxFactory.CreateFlat(
            _tokens.SurfaceElevated,
            border,
            _tokens.BorderWidth + 1,
            _tokens.RadiusMd,
            _tokens.PaddingMd,
            _tokens.PaddingSm);
        _defaultSeverityStyles[index] = created;
        return created;
    }

    private void ApplyDefaultToastCardContent(PanelContainer panel, Label label, ToastMessage message)
    {
        label.Text = message.RepeatCount > 1
            ? string.Create(CultureInfo.InvariantCulture, $"{message.Text} (x{message.RepeatCount})")
            : message.Text;

        var variation = CardThemeVariationResolver?.Invoke(message.Severity);
        if (variation is not null && !variation.IsEmpty)
        {
            panel.ThemeTypeVariation = variation;
            if (panel.HasThemeStyleboxOverride(CachedNames.Panel))
            {
                panel.RemoveThemeStyleboxOverride(CachedNames.Panel);
            }

            if (label.HasThemeColorOverride(CachedNames.FontColor))
            {
                label.RemoveThemeColorOverride(CachedNames.FontColor);
            }

            return;
        }

        panel.ThemeTypeVariation = new StringName();
        panel.AddThemeStyleboxOverride(CachedNames.Panel, GetOrCreateDefaultSeverityStyle(message.Severity));
        label.AddThemeColorOverride(CachedNames.FontColor, _tokens.TextPrimary);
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
