// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Typography;

namespace GFramework.Godot.UI;

/// <summary>
///     原生 <see cref="Container" /> 可折叠内容宿主：仅在展开/收起补间期间临时开启 <c>ClipContents</c> 并按补间高度驱动最小尺寸；
///     展开静止态立即关闭 <c>ClipContents</c> 并经由 <c>_GetMinimumSize()</c> 原生透传子内容真实高度，
///     在 <c>NotificationSortChildren</c> 中按宿主宽度同步自动换行并铺满子控件，彻底消除静止裁切与 <c>AnchorRight</c> 破坏。
/// </summary>
public partial class GodotCollapsibleContainer : Container
{
    private readonly UiSubscriptionScope _textScaleScope = new();
    private UiSubscriptionScope? _localizationScope;
    private Control? _content;
    private Tween? _tween;
    private Color _restingModulate = Colors.White;
    private bool _hasRestingModulate;
    private bool _expanded = true;
    private bool _contentDirty = true;
    private bool _isSorting;
    private bool _textScaleBound;
    private bool _contentSignalBound;
    private float _animatedHeight = -1f;
    private float _animatedOffsetY;
    private float _lastSortedWidth;
    private float _lastMeasuredHeight;
    private int _animGeneration;

    /// <summary>无参构造（遵循 Godot 节点生命周期，请通过 <see cref="MountContent" /> 挂载唯一子内容）。</summary>
    public GodotCollapsibleContainer()
    {
    }

    /// <summary>补间步进高度或落位状态变化时触发（供外层浮板实时同步停靠边界）。</summary>
    public event EventHandler? AnimatedHeightChanged;

    /// <summary>展开静止态下子内容测量高度发生显著变化时触发。</summary>
    public event EventHandler? ExpandedHeightChanged;

    /// <summary>获取当前挂载的内容子控件；未挂载时为 <see langword="null" />。</summary>
    public Control? Content => _content;

    /// <summary>获取当前容器逻辑上是否处于展开态。</summary>
    public bool IsExpanded => _expanded;

    /// <summary>获取当前是否正处于折叠/展开过渡补间中（仅此期间开启 <c>ClipContents</c>）。</summary>
    public bool IsAnimating => _animatedHeight >= 0f;

    /// <summary>获取或设置在按目标宽度测量子内容前触发的可选预热回调（如自定义排版防断行预处理）。</summary>
    public Action<float>? BeforeMeasureContent
    {
        get;
        set;
    }

    /// <summary>
    ///     根据容器可见性、展开状态、补间高度与子内容最小高度解析容器应上报的最小高度（纯托管可测核心）。
    /// </summary>
    /// <param name="hasContent">是否持有有效子内容控件。</param>
    /// <param name="isVisible">容器自身是否可见。</param>
    /// <param name="contentVisible">子内容控件是否可见。</param>
    /// <param name="isExpanded">当前逻辑展开状态。</param>
    /// <param name="animatedHeight">补间进行中的当前高度；静止态为负值。</param>
    /// <param name="contentCombinedMinHeight">子内容控件的组合最小高度。</param>
    /// <returns>非负有限最小高度（像素）。</returns>
    internal static float ResolveMinimumHeight(
        bool hasContent,
        bool isVisible,
        bool contentVisible,
        bool isExpanded,
        float animatedHeight,
        float contentCombinedMinHeight)
    {
        if (!hasContent)
        {
            return 0f;
        }

        if (float.IsFinite(animatedHeight) && animatedHeight >= 0f)
        {
            return animatedHeight;
        }

        if (!isExpanded || !isVisible || !contentVisible)
        {
            return 0f;
        }

        var safeMin = float.IsFinite(contentCombinedMinHeight) ? contentCombinedMinHeight : 0f;
        return MathF.Max(1f, safeMin);
    }

    /// <summary>
    ///     计算 <c>NotificationSortChildren</c> 阶段放置子内容控件的目标矩形（纯托管可测核心）。
    /// </summary>
    /// <param name="width">容器当前可用宽度。</param>
    /// <param name="contentHeight">测量得到的子内容高度。</param>
    /// <param name="animatedHeight">当前补间高度；非负时表示处于补间中。</param>
    /// <param name="animatedOffsetY">补间期间子内容的垂直滑动偏移。</param>
    /// <returns>传递给 <c>FitChildInRect</c> 的子控件布局矩形。</returns>
    internal static Rect2 ResolveChildFitRect(
        float width,
        float contentHeight,
        float animatedHeight,
        float animatedOffsetY)
    {
        var safeWidth = float.IsFinite(width) ? MathF.Max(0f, width) : 0f;
        var safeHeight = float.IsFinite(contentHeight) ? MathF.Max(1f, contentHeight) : 1f;
        var y = float.IsFinite(animatedHeight) && animatedHeight >= 0f && float.IsFinite(animatedOffsetY)
            ? animatedOffsetY
            : 0f;
        return new Rect2(0f, y, safeWidth, safeHeight);
    }

    /// <summary>
    ///     解析展开或收起过渡的起始高度：隐藏态强制归零，中途反向优先沿用当前补间高度，静止态优先取当前布局高度（纯托管可测核心）。
    /// </summary>
    /// <param name="isVisible">过渡前容器是否可见。</param>
    /// <param name="animatedHeight">当前补间高度；静止态为负值。</param>
    /// <param name="currentSizeHeight">容器当前实际布局高度。</param>
    /// <param name="contentCombinedMinHeight">子内容控件当前组合最小高度。</param>
    /// <returns>非负有限起始高度（像素）。</returns>
    internal static float ResolveExpandOrCollapseStartHeight(
        bool isVisible,
        float animatedHeight,
        float currentSizeHeight,
        float contentCombinedMinHeight)
    {
        if (!isVisible)
        {
            return 0f;
        }

        if (float.IsFinite(animatedHeight) && animatedHeight >= 0f)
        {
            return animatedHeight;
        }

        if (float.IsFinite(currentSizeHeight) && currentSizeHeight > 1f)
        {
            return currentSizeHeight;
        }

        var safeMin = float.IsFinite(contentCombinedMinHeight) ? contentCombinedMinHeight : 0f;
        return MathF.Max(0f, safeMin);
    }

    /// <summary>
    ///     判定本次折叠/展开切换是否应启动补间动画（纯托管可测核心）。
    /// </summary>
    /// <param name="animate">调用方是否请求动画。</param>
    /// <param name="reducedMotion">调用方是否显式处于减少动态模式。</param>
    /// <param name="globalReducedMotion">全局减少动态偏好开关。</param>
    /// <param name="isInsideTree">容器当前是否已入场景树。</param>
    /// <param name="startHeight">起始高度（像素）。</param>
    /// <param name="targetHeight">目标高度（像素）。</param>
    /// <returns>应播放补间动画时返回 <see langword="true" />；应直接落位时返回 <see langword="false" />。</returns>
    internal static bool ShouldAnimateTransition(
        bool animate,
        bool reducedMotion,
        bool globalReducedMotion,
        bool isInsideTree,
        float startHeight,
        float targetHeight)
    {
        if (!animate || reducedMotion || globalReducedMotion || !isInsideTree)
        {
            return false;
        }

        if (!float.IsFinite(startHeight) || !float.IsFinite(targetHeight))
        {
            return false;
        }

        return MathF.Abs(targetHeight - startHeight) >= 1f;
    }

    /// <summary>
    ///     解析退树或取消补间后应落位的容器可见性、子内容可见性与静止调制色（纯托管可测核心），
    ///     防止节点在折叠/展开补间中途退树后再重新入树时保留半透明或零高度可见残影。
    /// </summary>
    /// <param name="isExpanded">容器当前逻辑展开状态。</param>
    /// <param name="restingModulate">容器记录的子内容静止调制色。</param>
    /// <returns>落位后的容器可见性、子内容可见性与子内容调制色。</returns>
    internal static (bool HostVisible, bool ContentVisible, Color ContentModulate) ResolveSettledVisualState(
        bool isExpanded,
        Color restingModulate) =>
        (isExpanded, isExpanded, restingModulate);

    /// <summary>
    ///     挂载唯一子内容控件并初始化静默展开/折叠状态；若先前已挂载其他内容子节点会先将其从本容器分离（调用方保留旧节点释放权）。
    /// </summary>
    /// <param name="content">待承载的内容控件。</param>
    /// <param name="initiallyExpanded">初始是否展开（默认 <see langword="true" />）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="content" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control hierarchy and signals.")]
    public void MountContent(Control content, bool initiallyExpanded = true)
    {
        ArgumentNullException.ThrowIfNull(content);
        UnbindContentSignal();
        KillActiveTween();
        var previous = _content;
        if (previous is not null &&
            !ReferenceEquals(previous, content) &&
            GodotObject.IsInstanceValid(previous) &&
            previous.GetParent() == this)
        {
            RemoveChild(previous);
        }

        _content = content;
        _restingModulate = GodotUiMotion.ComputeRestingModulate(content.Modulate);
        _hasRestingModulate = true;
        _expanded = initiallyExpanded;
        _animatedHeight = -1f;
        _animatedOffsetY = 0f;
        _contentDirty = true;

        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Pass;
        ClipContents = false;
        Visible = initiallyExpanded;

        content.Visible = initiallyExpanded;
        content.Modulate = _restingModulate;
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        BindContentSignal();
        if (content.GetParent() != this)
        {
            AddChild(content);
        }

        UpdateMinimumSize();
    }

    /// <summary>
    ///     绑定本地化服务以在语言切换时自动重测子内容换行宽度与高度（随进/退树生命周期自动管理订阅，重复调用会安全替换旧绑定）。
    /// </summary>
    /// <param name="localization">本地化服务实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="localization" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Hooks live Godot tree lifecycle and localization events.")]
    public void BindLocalization(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _localizationScope?.Dispose();
        _localizationScope = new UiSubscriptionScope();
        _ = _localizationScope
            .AddRebindableAction(
                () => localization.LocaleChanged += OnLocaleChanged,
                () => localization.LocaleChanged -= OnLocaleChanged)
            .BindToTreeLifecycle(this);
    }

    /// <summary>标记子内容文案或行结构已变更，立即同步换行宽度并触发容器重测与延迟复核。</summary>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot layout measurement and CallDeferred APIs.")]
    public void NotifyContentChanged()
    {
        _contentDirty = true;
        if (!_expanded || _animatedHeight >= 0f || !IsInsideTree())
        {
            return;
        }

        var width = ResolveCurrentWidth();
        if (width > 1f)
        {
            _ = MeasureContentHeight(width);
        }

        UpdateMinimumSize();
        QueueSort();
        Callable.From(DeferredRefreshLayout).CallDeferred();
    }

    /// <summary>清空宽度缓存并强制按当前宿主宽度与字号重新测量子内容布局。</summary>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot layout invalidation.")]
    public void InvalidateContentLayout()
    {
        _lastSortedWidth = 0f;
        NotifyContentChanged();
    }

    /// <summary>
    ///     切换或设定展开状态，支持补间中途无缝反向、隐藏态零高度起步、暂停/慢动作推进与无障碍减少动态即时落位。
    /// </summary>
    /// <param name="expanded">目标展开状态。</param>
    /// <param name="animate">是否播放过渡补间（受 <see cref="GodotUiMotion.GlobalReducedMotion" /> 约束）。</param>
    /// <param name="slideOffsetY">展开/收起时子内容的垂直滑动偏移（像素，默认 <c>-8f</c>）。</param>
    /// <param name="onCompleted">动画或立即落位完成后的可选回调。</param>
    [ExcludeFromCodeCoverage(Justification = "Runs live Godot Tween and Container layout APIs.")]
    public void SetExpanded(
        bool expanded,
        bool animate = true,
        float slideOffsetY = -8f,
        Action? onCompleted = null)
    {
        if (_content is null || !GodotObject.IsInstanceValid(_content))
        {
            _expanded = expanded;
            Visible = expanded;
            onCompleted?.Invoke();
            return;
        }

        if (_expanded == expanded && _animatedHeight < 0f && Visible == expanded)
        {
            if (expanded)
            {
                NotifyContentChanged();
            }

            onCompleted?.Invoke();
            return;
        }

        var generation = ++_animGeneration;
        var wasSteady = _animatedHeight < 0f;
        KillActiveTween();
        if (wasSteady)
        {
            _restingModulate = GodotUiMotion.ComputeRestingModulate(_content.Modulate);
            _hasRestingModulate = true;
        }

        var startH = ResolveExpandOrCollapseStartHeight(
            Visible,
            _animatedHeight,
            Size.Y,
            _content.GetCombinedMinimumSize().Y);
        _expanded = expanded;
        StartOrSnapTransition(expanded, animate, startH, slideOffsetY, generation, onCompleted);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Node tree lifecycle hooks.")]
    public override void _EnterTree()
    {
        base._EnterTree();
        BindContentSignal();
        if (_expanded && Visible && _content is not null && GodotObject.IsInstanceValid(_content) && _content.Visible)
        {
            _contentDirty = true;
            UpdateMinimumSize();
            QueueSort();
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Node tree lifecycle hooks.")]
    public override void _Ready()
    {
        base._Ready();
        if (!_textScaleBound)
        {
            _textScaleBound = true;
            _ = _textScaleScope
                .AddRebindableAction(
                    () => GodotTextScaleCoordinator.GlobalScaleFactorChanged += OnGlobalTextScaleChanged,
                    () => GodotTextScaleCoordinator.GlobalScaleFactorChanged -= OnGlobalTextScaleChanged)
                .BindToTreeLifecycle(this);
        }

        if (_expanded && _content is not null)
        {
            InvalidateContentLayout();
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Node tree lifecycle hooks.")]
    public override void _ExitTree()
    {
        var wasAnimating = _animatedHeight >= 0f;
        _animGeneration++;
        KillActiveTween();
        _animatedHeight = -1f;
        _animatedOffsetY = 0f;
        ClipContents = false;

        // 仅在补间中途退树时落位目标可见性与静止透明度；静止态常规移除/重挂保留调用方自定义状态。
        if (wasAnimating)
        {
            var (hostVisible, contentVisible, contentModulate) = ResolveSettledVisualState(
                _expanded,
                _hasRestingModulate ? _restingModulate : Colors.White);
            Visible = hostVisible;
            if (_content is not null && GodotObject.IsInstanceValid(_content))
            {
                _content.Visible = contentVisible;
                _content.Modulate = contentModulate;
            }

            _contentDirty = true;
            _lastSortedWidth = 0f;
            UpdateMinimumSize();
        }

        UnbindContentSignal();
        base._ExitTree();
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Control minimum size.")]
    public override Vector2 _GetMinimumSize()
    {
        var hasContent = _content is not null && GodotObject.IsInstanceValid(_content);
        var minH = ResolveMinimumHeight(
            hasContent,
            Visible,
            hasContent && _content!.Visible,
            _expanded,
            _animatedHeight,
            hasContent ? _content!.GetCombinedMinimumSize().Y : 0f);
        return minH > 0f ? new Vector2(0f, minH) : Vector2.Zero;
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Handles live Godot Container NotificationSortChildren.")]
    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            SortContentChild();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Runs live Godot Tween and Container layout APIs.")]
    private void StartOrSnapTransition(
        bool expanded,
        bool animate,
        float startH,
        float slideOffsetY,
        int generation,
        Action? onCompleted)
    {
        var content = _content!;
        if (expanded)
        {
            Visible = true;
            content.Visible = true;
            _contentDirty = true;
        }

        var targetH = expanded ? MeasureContentHeight(ResolveCurrentWidth()) : 0f;
        if (!ShouldAnimateTransition(
                animate,
                reducedMotion: false,
                GodotUiMotion.GlobalReducedMotion,
                IsInsideTree(),
                startH,
                targetH))
        {
            ApplySteadyState(expanded);
            AnimatedHeightChanged?.Invoke(this, EventArgs.Empty);
            onCompleted?.Invoke();
            return;
        }

        var restingModulate = _hasRestingModulate ? _restingModulate : Colors.White;
        _animatedHeight = startH;
        if (expanded && startH < 1f)
        {
            _animatedOffsetY = slideOffsetY;
            content.Modulate = restingModulate with
            {
                A = 0f,
            };
        }

        ClipContents = true;
        UpdateMinimumSize();
        QueueSort();

        var startOffsetY = _animatedOffsetY;
        var targetOffsetY = expanded ? 0f : slideOffsetY;
        _tween = ConfigureTransitionTween(
            content,
            expanded,
            startH,
            targetH,
            startOffsetY,
            targetOffsetY,
            restingModulate.A,
            generation,
            onCompleted);
    }

    [ExcludeFromCodeCoverage(Justification = "Configures live Godot Tween tracks for collapsible transitions.")]
    private Tween ConfigureTransitionTween(
        Control content,
        bool expanded,
        float startH,
        float targetH,
        float startOffsetY,
        float targetOffsetY,
        float targetAlpha,
        int generation,
        Action? onCompleted)
    {
        var tween = GodotUiMotion.CreateUiTween(this);
        var duration = expanded ? 0.28 : 0.22;
        tween.SetParallel(parallel: true);
        tween.TweenMethod(Callable.From<float>(h =>
        {
            if (generation != _animGeneration || !GodotObject.IsInstanceValid(this))
            {
                return;
            }

            _animatedHeight = MathF.Max(0f, h);
            UpdateMinimumSize();
            QueueSort();
            AnimatedHeightChanged?.Invoke(this, EventArgs.Empty);
        }), startH, targetH, duration)
            .SetTrans(expanded ? Tween.TransitionType.Back : Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);

        if (MathF.Abs(targetOffsetY - startOffsetY) > 0.1f)
        {
            tween.TweenMethod(Callable.From<float>(y =>
            {
                if (generation != _animGeneration || !GodotObject.IsInstanceValid(this))
                {
                    return;
                }

                _animatedOffsetY = y;
                QueueSort();
            }), startOffsetY, targetOffsetY, duration * 0.85)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
        }

        tween.TweenProperty(content, "modulate:a", expanded ? targetAlpha : 0f, duration * 0.85)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(expanded ? Tween.EaseType.Out : Tween.EaseType.In);
        tween.SetParallel(parallel: false);
        tween.TweenCallback(Callable.From(() =>
        {
            if (generation != _animGeneration || !GodotObject.IsInstanceValid(this))
            {
                return;
            }

            ApplySteadyState(expanded);
            AnimatedHeightChanged?.Invoke(this, EventArgs.Empty);
            onCompleted?.Invoke();
        }));
        return tween;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout state.")]
    private void ApplySteadyState(bool expanded)
    {
        _animatedHeight = -1f;
        _animatedOffsetY = 0f;
        ClipContents = false;
        Visible = expanded;
        if (_content is not null && GodotObject.IsInstanceValid(_content))
        {
            _content.Visible = expanded;
            _content.Modulate = _hasRestingModulate ? _restingModulate : Colors.White;
            if (expanded)
            {
                _contentDirty = true;
                var width = ResolveCurrentWidth();
                if (width > 1f)
                {
                    _ = MeasureContentHeight(width);
                }
            }
        }

        UpdateMinimumSize();
        if (expanded)
        {
            QueueSort();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Sorts live Godot Container child controls.")]
    private void SortContentChild()
    {
        if (_isSorting || _content is null || !GodotObject.IsInstanceValid(_content) || !_content.Visible)
        {
            return;
        }

        _isSorting = true;
        try
        {
            var width = ResolveCurrentWidth();
            if (width <= 1f)
            {
                return;
            }

            var contentH = MathF.Abs(width - _lastSortedWidth) > 0.5f || _contentDirty
                ? MeasureContentHeight(width)
                : MathF.Max(1f, _content.GetCombinedMinimumSize().Y);
            FitChildInRect(_content, ResolveChildFitRect(width, contentH, _animatedHeight, _animatedOffsetY));
            if (_animatedHeight < 0f && MathF.Abs(contentH - _lastMeasuredHeight) > 0.5f)
            {
                _lastMeasuredHeight = contentH;
                UpdateMinimumSize();
                ExpandedHeightChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _isSorting = false;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Measures live Godot Control subtree.")]
    private float MeasureContentHeight(float width)
    {
        if (_content is null || !GodotObject.IsInstanceValid(_content))
        {
            return 1f;
        }

        if (width > 1f)
        {
            _lastSortedWidth = width;
            _contentDirty = false;
            BeforeMeasureContent?.Invoke(width);
            GodotUiLayoutMeasure.SyncWrappedLabelWidths(_content, width);
        }

        _lastMeasuredHeight = MathF.Max(1f, _content.GetCombinedMinimumSize().Y);
        return _lastMeasuredHeight;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Control sizes.")]
    private float ResolveCurrentWidth()
    {
        if (Size.X > 1f)
        {
            return Size.X;
        }

        return GetParent() is Control parent && parent.Size.X > 1f ? parent.Size.X : 0f;
    }

    [ExcludeFromCodeCoverage(Justification = "Manages live Godot Tween instances.")]
    private void KillActiveTween()
    {
        if (_tween is not null && GodotObject.IsInstanceValid(_tween))
        {
            _tween.Kill();
        }

        _tween = null;
    }

    [ExcludeFromCodeCoverage(Justification = "Subscribes to live Godot Control.MinimumSizeChanged signal.")]
    private void BindContentSignal()
    {
        if (_contentSignalBound || _content is null || !GodotObject.IsInstanceValid(_content))
        {
            return;
        }

        _content.MinimumSizeChanged += OnContentMinSizeChanged;
        _contentSignalBound = true;
    }

    [ExcludeFromCodeCoverage(Justification = "Unsubscribes from live Godot Control.MinimumSizeChanged signal.")]
    private void UnbindContentSignal()
    {
        if (!_contentSignalBound)
        {
            return;
        }

        _contentSignalBound = false;
        if (_content is not null && GodotObject.IsInstanceValid(_content))
        {
            _content.MinimumSizeChanged -= OnContentMinSizeChanged;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot Control.MinimumSizeChanged signal.")]
    private void OnContentMinSizeChanged()
    {
        if (_isSorting || !_expanded || _animatedHeight >= 0f || !IsInsideTree())
        {
            return;
        }

        UpdateMinimumSize();
        QueueSort();
        ExpandedHeightChanged?.Invoke(this, EventArgs.Empty);
    }

    [ExcludeFromCodeCoverage(Justification = "Handles global text scale notifications.")]
    private void OnGlobalTextScaleChanged(object? sender, EventArgs e) => InvalidateContentLayout();

    [ExcludeFromCodeCoverage(Justification = "Handles localization change notifications.")]
    private void OnLocaleChanged(object? sender, LocaleChangedEventArgs e) => InvalidateContentLayout();

    [ExcludeFromCodeCoverage(Justification = "Invoked via Godot CallDeferred to settle wrapped height.")]
    private void DeferredRefreshLayout()
    {
        if (!GodotObject.IsInstanceValid(this) || !_expanded || _animatedHeight >= 0f || !IsInsideTree())
        {
            return;
        }

        var width = ResolveCurrentWidth();
        if (width > 1f)
        {
            _ = MeasureContentHeight(width);
        }

        UpdateMinimumSize();
        QueueSort();
    }
}
