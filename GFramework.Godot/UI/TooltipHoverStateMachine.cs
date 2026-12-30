// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管的悬停提示状态机：管理首次悬停延迟、连续切换短延迟（快速切项宽限期）与整像素对齐矩形计算，
///     可供 <see cref="GodotTooltipOverlay" /> 与无头单元测试复用。
/// </summary>
public sealed class TooltipHoverStateMachine
{
    private double _hoverDelaySeconds;
    private double _switchDelaySeconds;
    private double _switchGraceSeconds;
    private double _pendingElapsed;
    private double _graceRemaining;
    private bool _hasPending;
    private object? _pendingTarget;
    private string _pendingTitle = string.Empty;
    private string _pendingBody = string.Empty;
    private bool _pendingIsRichText;
    private Rect2 _pendingAnchor;

    /// <summary>初始化悬停提示状态机。</summary>
    /// <param name="hoverDelaySeconds">首次悬停展示延迟（秒，默认 <c>0.35</c>）。</param>
    /// <param name="switchDelaySeconds">已展示或宽限期内切换到相邻目标时的短延迟（秒，默认 <c>0.08</c>）。</param>
    /// <param name="switchGraceSeconds">隐藏后仍视作连续浏览并沿用短切换延迟的宽限窗口（秒，默认 <c>0.25</c>）。</param>
    public TooltipHoverStateMachine(
        double hoverDelaySeconds = 0.35,
        double switchDelaySeconds = 0.08,
        double switchGraceSeconds = 0.25)
    {
        HoverDelaySeconds = hoverDelaySeconds;
        SwitchDelaySeconds = switchDelaySeconds;
        SwitchGraceSeconds = switchGraceSeconds;
    }

    /// <summary>获取或设置首次悬停延迟（秒）。</summary>
    public double HoverDelaySeconds
    {
        get => _hoverDelaySeconds;
        set => _hoverDelaySeconds = double.IsFinite(value) && value >= 0d ? value : 0.35d;
    }

    /// <summary>获取或设置连续切换目标时的短延迟（秒）。</summary>
    public double SwitchDelaySeconds
    {
        get => _switchDelaySeconds;
        set => _switchDelaySeconds = double.IsFinite(value) && value >= 0d ? value : 0.08d;
    }

    /// <summary>获取或设置隐藏后保留快速切换语义的宽限期（秒）。</summary>
    public double SwitchGraceSeconds
    {
        get => _switchGraceSeconds;
        set => _switchGraceSeconds = double.IsFinite(value) && value >= 0d ? value : 0.25d;
    }

    /// <summary>获取当前提示框是否处于可见状态。</summary>
    public bool IsVisible
    {
        get;
        private set;
    }

    /// <summary>获取当前可见目标键。</summary>
    public object? ActiveTarget
    {
        get;
        private set;
    }

    /// <summary>获取当前可见标题文本。</summary>
    public string ActiveTitle { get; private set; } = string.Empty;

    /// <summary>获取当前可见正文文本。</summary>
    public string ActiveBody { get; private set; } = string.Empty;

    /// <summary>获取当前可见正文是否请求按 BBCode 富文本模式渲染。</summary>
    public bool ActiveIsRichText
    {
        get;
        private set;
    }

    /// <summary>获取当前可见锚点矩形。</summary>
    public Rect2 ActiveAnchor
    {
        get;
        private set;
    }

    /// <summary>
    ///     请求展示指定目标的提示；若目标文本与标题均为空则隐藏。
    ///     若当前正在展示或处于宽限期，则按 <see cref="SwitchDelaySeconds" /> 切换；否则按 <see cref="HoverDelaySeconds" /> 等待。
    /// </summary>
    /// <param name="targetKey">悬停目标唯一标识对象。</param>
    /// <param name="body">提示正文。</param>
    /// <param name="anchorRect">目标全局矩形。</param>
    /// <param name="title">可选标题。</param>
    /// <returns>若立即导致可见状态或内容变化返回 <see langword="true" />。</returns>
    public bool RequestShow(object targetKey, string body, Rect2 anchorRect, string? title = null) =>
        RequestShow(targetKey, body, anchorRect, title, isRichText: false);

    /// <summary>
    ///     请求展示指定目标的提示（支持显式声明 BBCode 富文本正文）；若目标文本与标题均为空则隐藏。
    /// </summary>
    /// <param name="targetKey">悬停目标唯一标识对象。</param>
    /// <param name="body">提示正文（普通文本或 BBCode）。</param>
    /// <param name="anchorRect">目标全局矩形。</param>
    /// <param name="title">可选标题。</param>
    /// <param name="isRichText">是否请求以 BBCode 富文本模式渲染正文。</param>
    /// <returns>若立即导致可见状态或内容变化返回 <see langword="true" />。</returns>
    public bool RequestShow(object targetKey, string body, Rect2 anchorRect, string? title, bool isRichText)
    {
        ArgumentNullException.ThrowIfNull(targetKey);
        var safeTitle = title ?? string.Empty;
        var safeBody = body ?? string.Empty;
        if (string.IsNullOrWhiteSpace(safeTitle) && string.IsNullOrWhiteSpace(safeBody))
        {
            return RequestHide();
        }

        if (IsVisible && Equals(ActiveTarget, targetKey))
        {
            var changed = !string.Equals(ActiveTitle, safeTitle, StringComparison.Ordinal) ||
                          !string.Equals(ActiveBody, safeBody, StringComparison.Ordinal) ||
                          ActiveIsRichText != isRichText ||
                          ActiveAnchor != anchorRect;
            ActiveTitle = safeTitle;
            ActiveBody = safeBody;
            ActiveIsRichText = isRichText;
            ActiveAnchor = anchorRect;
            _hasPending = false;
            return changed;
        }

        if (_hasPending && Equals(_pendingTarget, targetKey))
        {
            // 对同一待显示目标的逐帧刷新仅更新文案与锚点，保留已累计的悬停计时，避免提示框永远无法触发。
            _pendingTitle = safeTitle;
            _pendingBody = safeBody;
            _pendingIsRichText = isRichText;
            _pendingAnchor = anchorRect;
            return false;
        }

        var delay = (IsVisible || _graceRemaining > 0d) ? _switchDelaySeconds : _hoverDelaySeconds;
        _pendingTarget = targetKey;
        _pendingTitle = safeTitle;
        _pendingBody = safeBody;
        _pendingIsRichText = isRichText;
        _pendingAnchor = anchorRect;
        _pendingElapsed = 0d;

        if (delay <= 0d)
        {
            CommitPending();
            return true;
        }

        _hasPending = true;
        return false;
    }

    /// <summary>
    ///     请求隐藏提示；若提供 <paramref name="targetKey" />，仅在当前活动或待显示目标匹配时隐藏。
    /// </summary>
    /// <param name="targetKey">可选目标键；为空时无条件隐藏。</param>
    /// <returns>可见状态发生变化返回 <see langword="true" />。</returns>
    public bool RequestHide(object? targetKey = null)
    {
        if (targetKey is not null)
        {
            if (_hasPending && Equals(_pendingTarget, targetKey))
            {
                _hasPending = false;
                _pendingTarget = null;
            }

            if (!IsVisible || !Equals(ActiveTarget, targetKey))
            {
                return false;
            }
        }
        else
        {
            _hasPending = false;
            _pendingTarget = null;
        }

        if (!IsVisible)
        {
            return false;
        }

        IsVisible = false;
        ActiveTarget = null;
        _graceRemaining = _switchGraceSeconds;
        return true;
    }

    /// <summary>按帧时间推进延迟计时器与切换宽限期。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧触发了提示显示或切换返回 <see langword="true" />。</returns>
    public bool Update(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0d)
        {
            return false;
        }

        if (!IsVisible && _graceRemaining > 0d)
        {
            _graceRemaining = Math.Max(0d, _graceRemaining - deltaSeconds);
        }

        if (!_hasPending)
        {
            return false;
        }

        var requiredDelay = (IsVisible || _graceRemaining > 0d) ? _switchDelaySeconds : _hoverDelaySeconds;
        _pendingElapsed += deltaSeconds;
        if (_pendingElapsed < requiredDelay)
        {
            return false;
        }

        CommitPending();
        return true;
    }

    /// <summary>
    ///     基于 <see cref="GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)" /> 计算整像素对齐且防越界的提示框矩形（纯托管数学函数）。
    /// </summary>
    /// <param name="anchorRect">锚点控件全局矩形。</param>
    /// <param name="contentSize">提示框内容尺寸。</param>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="margin">距视口边缘的最小留白（像素，默认 <c>8f</c>）。</param>
    /// <param name="gap">提示框与锚点之间的间距（像素，默认 <c>6f</c>）。</param>
    /// <returns>坐标与尺寸均已对齐至整像素的视口内矩形。</returns>
    public static Rect2 ComputeSnappedRect(
        Rect2 anchorRect,
        Vector2 contentSize,
        Rect2 viewportRect,
        float margin = 8f,
        float gap = 6f)
    {
        var clamped = GodotUiLayoutMeasure.ComputeClampedPopoverRect(anchorRect, contentSize, viewportRect, margin, gap);
        var snappedWidth = MathF.Ceiling(clamped.Size.X);
        var snappedHeight = MathF.Ceiling(clamped.Size.Y);
        var safeMargin = MathF.Max(0f, margin);
        var minX = MathF.Ceiling(viewportRect.Position.X + safeMargin);
        var maxX = MathF.Floor(viewportRect.End.X - safeMargin - snappedWidth);
        var minY = MathF.Ceiling(viewportRect.Position.Y + safeMargin);
        var maxY = MathF.Floor(viewportRect.End.Y - safeMargin - snappedHeight);

        var snappedX = Math.Clamp(MathF.Round(clamped.Position.X, MidpointRounding.AwayFromZero), minX, MathF.Max(minX, maxX));
        var snappedY = Math.Clamp(MathF.Round(clamped.Position.Y, MidpointRounding.AwayFromZero), minY, MathF.Max(minY, maxY));
        return new Rect2(snappedX, snappedY, snappedWidth, snappedHeight);
    }

    private void CommitPending()
    {
        IsVisible = true;
        ActiveTarget = _pendingTarget;
        ActiveTitle = _pendingTitle;
        ActiveBody = _pendingBody;
        ActiveIsRichText = _pendingIsRichText;
        ActiveAnchor = _pendingAnchor;
        _hasPending = false;
        _pendingTarget = null;
        _pendingElapsed = 0d;
        _graceRemaining = 0d;
    }
}
