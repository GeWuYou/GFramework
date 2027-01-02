// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading;

namespace GFramework.Godot.UI;

/// <summary>
///     提供尊重无障碍 <c>ReducedMotion</c> 偏好的 Godot UI 通用轻量级补间动效辅助（入场、弹出、交错揭示与高亮闪烁）。
/// </summary>
/// <remarks>
///     所有动效均在修改控件前校验 <see cref="GodotObject.IsInstanceValid" /> 与 <see cref="Node.IsInsideTree" />；
///     当 <c>reducedMotion</c> 为 <see langword="true" /> 或有效时长不大于 0 时，不创建任何 <see cref="Tween" />，
///     直接将控件置为清晰可见的终态以保证无障碍可读性与冒烟测试确定性。
/// </remarks>
public static class GodotUiMotion
{
    /// <summary>UI 动效补间默认暂停模式（在 <see cref="SceneTree.Paused" /> 期间继续推进，防止暂停菜单动画冻结）。</summary>
    internal const Tween.TweenPauseMode UiTweenPauseMode = Tween.TweenPauseMode.Process;

    /// <summary>UI 动效补间默认忽略 <c>Engine.TimeScale</c>（在慢动作或时间静止期间保持恒定界面反馈时长）。</summary>
    internal const bool UiTweenIgnoreTimeScale = true;

    private static readonly ConditionalWeakTable<Control, GodotUiMotionTrackState> ActiveMotionStates = [];
    private static int _globalReducedMotion;

    /// <summary>
    ///     对抽象补间配置委托应用统一的 UI 补间策略（纯托管可测试辅助）。
    /// </summary>
    /// <param name="setPauseMode">设置暂停模式的回调。</param>
    /// <param name="setIgnoreTimeScale">设置忽略时间缩放标志的回调。</param>
    internal static void ApplyUiTweenPolicy(
        Action<Tween.TweenPauseMode> setPauseMode,
        Action<bool> setIgnoreTimeScale)
    {
        ArgumentNullException.ThrowIfNull(setPauseMode);
        ArgumentNullException.ThrowIfNull(setIgnoreTimeScale);
        setPauseMode(UiTweenPauseMode);
        setIgnoreTimeScale(UiTweenIgnoreTimeScale);
    }

    /// <summary>
    ///     为 UI 控件创建配置了 <see cref="UiTweenPauseMode" /> 与 <see cref="UiTweenIgnoreTimeScale" /> 的 <see cref="Tween" />，
    ///     确保暂停态与 <c>Engine.TimeScale == 0</c> 下所有 UI 动效和按钮反馈均不冻结。
    /// </summary>
    /// <param name="owner">宿主节点。</param>
    /// <returns>已配置暂停与非缩放时间策略的补间实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Node.CreateTween and Tween configuration APIs.")]
    internal static Tween CreateUiTween(Node owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        var tween = owner.CreateTween();
        ApplyUiTweenPolicy(
            mode => tween.SetPauseMode(mode),
            ignore => tween.SetIgnoreTimeScale(ignore));
        return tween;
    }

    /// <summary>
    ///     获取或设置全局无障碍减少动态偏好；启用后所有 <see cref="GodotUiMotion" /> 动效入口自动跳过补间并直接落位至终态，
    ///     无需调用方在每处重复传递 <c>reducedMotion</c> 参数。
    /// </summary>
    /// <remarks>
    ///     使用原子整数读写维护进程级标志，可在任意线程读取并在无障碍设置应用器中统一更新。
    /// </remarks>
    public static bool GlobalReducedMotion
    {
        get => Volatile.Read(ref _globalReducedMotion) != 0;
        set => Volatile.Write(ref _globalReducedMotion, value ? 1 : 0);
    }

    /// <summary>
    ///     解析考虑减少动态偏好后的有效动画持续时长；启用减少动态或输入非法/非正时返回 <c>0</c>。
    /// </summary>
    /// <param name="durationSeconds">期望动画时长（秒）。</param>
    /// <param name="reducedMotion">是否启用减少动态模式。</param>
    /// <returns>非负有限的有效时长（秒）。</returns>
    public static double ResolveEffectiveDuration(double durationSeconds, bool reducedMotion)
    {
        if (reducedMotion || !double.IsFinite(durationSeconds) || durationSeconds <= 0d)
        {
            return 0d;
        }

        return durationSeconds;
    }

    /// <summary>
    ///     计算交错揭示中指定索引条目的延迟时长（秒）。
    /// </summary>
    /// <param name="index">从 0 开始的条目序号。</param>
    /// <param name="stepSeconds">每项步进延迟（秒）。</param>
    /// <param name="reducedMotion">是否启用减少动态模式。</param>
    /// <returns>非负有限的延迟时长（秒）。</returns>
    public static double ComputeStaggerDelay(int index, double stepSeconds, bool reducedMotion)
    {
        if (reducedMotion || index <= 0 || !double.IsFinite(stepSeconds) || stepSeconds <= 0d)
        {
            return 0d;
        }

        var delay = index * stepSeconds;
        return double.IsFinite(delay) ? delay : 0d;
    }

    /// <summary>
    ///     将透明度值规范化至 <c>[0, 1]</c> 合法区间；<see cref="float.NaN" /> 归零。
    /// </summary>
    /// <param name="alpha">原始透明度。</param>
    /// <returns>钳制后的透明度值。</returns>
    public static float ClampAlpha(float alpha)
    {
        return float.IsNaN(alpha) ? 0f : Math.Clamp(alpha, 0f, 1f);
    }

    /// <summary>
    ///     规范化缩放比例；非法或非正值回退为 <c>1f</c>。
    /// </summary>
    /// <param name="scale">原始缩放比例。</param>
    /// <returns>大于 0 的有限缩放比例。</returns>
    public static float NormalizeScale(float scale)
    {
        return !float.IsFinite(scale) || scale <= 0f ? 1f : scale;
    }

    /// <summary>
    ///     保留控件当前的 RGB 调制色并计算清晰可见的终态颜色（若当前透明度不大于 0 则恢复为 <c>1f</c>）。
    /// </summary>
    /// <param name="currentModulate">控件当前 <see cref="CanvasItem.Modulate" />。</param>
    /// <returns>终态颜色。</returns>
    public static Color ComputeRestingModulate(Color currentModulate)
    {
        var targetAlpha = currentModulate.A <= 0f ? 1f : ClampAlpha(currentModulate.A);
        return new Color(currentModulate.R, currentModulate.G, currentModulate.B, targetAlpha);
    }

    /// <summary>
    ///     为面板或页面容器执行淡入与微幅垂直位移动画；在减少动态模式下直接落位至终态。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="options">动效参数与减少动态配置。</param>
    /// <returns>创建的补间对象；减少动态模式或节点未入树时返回 <see langword="null" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="control" /> 或 <paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Tween? AnimateEntrance(Control control, GodotUiMotionOptions options)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(options);

        return AnimateEntranceCore(
            control,
            options.ReducedMotion,
            options.OffsetY,
            options.DurationSeconds,
            options.InitialAlpha,
            options.Transition,
            options.Ease);
    }

    /// <summary>
    ///     为面板或页面容器执行淡入与微幅垂直位移动画；在减少动态模式下直接落位至终态。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="reducedMotion">是否启用减少动态模式。</param>
    /// <param name="offsetY">起始垂直偏移量（像素）。</param>
    /// <param name="durationSeconds">动画持续时长（秒）。</param>
    /// <param name="initialAlpha">起始透明度（<c>0..1</c>）。</param>
    /// <returns>创建的补间对象；减少动态模式或节点未入树时返回 <see langword="null" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="control" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Tween? AnimateEntrance(
        Control control,
        bool reducedMotion = false,
        float offsetY = 14f,
        double durationSeconds = 0.22,
        float initialAlpha = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);

        return AnimateEntranceCore(
            control,
            reducedMotion,
            offsetY,
            durationSeconds,
            initialAlpha,
            Tween.TransitionType.Cubic,
            Tween.EaseType.Out);
    }

    /// <summary>
    ///     为弹窗或卡片面板执行居中微缩放弹出与淡入动画；在减少动态模式下直接落位至终态。
    /// </summary>
    /// <param name="panel">目标面板控件。</param>
    /// <param name="options">动效参数与减少动态配置。</param>
    /// <returns>创建的补间对象；减少动态模式或节点未入树时返回 <see langword="null" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="panel" /> 或 <paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Tween? AnimatePopup(Control panel, GodotUiMotionOptions options)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(options);

        return AnimatePopupCore(
            panel,
            options.ReducedMotion,
            options.DurationSeconds,
            options.InitialScale,
            options.InitialAlpha,
            options.Transition,
            options.Ease);
    }

    /// <summary>
    ///     为弹窗或卡片面板执行居中微缩放弹出与淡入动画；在减少动态模式下直接落位至终态。
    /// </summary>
    /// <param name="panel">目标面板控件。</param>
    /// <param name="reducedMotion">是否启用减少动态模式。</param>
    /// <param name="durationSeconds">动画持续时长（秒）。</param>
    /// <param name="initialScale">初始缩放比例。</param>
    /// <param name="initialAlpha">初始透明度（<c>0..1</c>）。</param>
    /// <returns>创建的补间对象；减少动态模式或节点未入树时返回 <see langword="null" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="panel" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Tween? AnimatePopup(
        Control panel,
        bool reducedMotion = false,
        double durationSeconds = 0.18,
        float initialScale = 0.94f,
        float initialAlpha = 0f)
    {
        ArgumentNullException.ThrowIfNull(panel);

        return AnimatePopupCore(
            panel,
            reducedMotion,
            durationSeconds,
            initialScale,
            initialAlpha,
            Tween.TransitionType.Back,
            Tween.EaseType.Out);
    }

    /// <summary>
    ///     按指定动效选项交错揭示一组卡片或列表控件，并在减少动态模式下立即落位并同步触发可选回调。
    /// </summary>
    /// <param name="items">待揭示的控件序列。</param>
    /// <param name="options">动效参数与减少动态配置（读取 <see cref="GodotUiMotionOptions.StaggerStepSeconds" />、<see cref="GodotUiMotionOptions.DurationSeconds" />、<see cref="GodotUiMotionOptions.InitialScale" />、<see cref="GodotUiMotionOptions.InitialAlpha" />、<see cref="GodotUiMotionOptions.Transition" /> 与 <see cref="GodotUiMotionOptions.Ease" />）。</param>
    /// <param name="onItemRevealed">条目揭示时触发的可选回调（如附加表面扫光等表现层特效）。</param>
    /// <returns>已创建的补间列表；减少动态模式或无有效入树控件时为空集合。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items" /> 或 <paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public static IReadOnlyList<Tween> StaggerReveal(
        IEnumerable<Control> items,
        GodotUiMotionOptions options,
        Action<Control>? onItemRevealed = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(options);

        return StaggerRevealCore(
            items,
            options.ReducedMotion,
            options.StaggerStepSeconds,
            options.DurationSeconds,
            options.InitialScale,
            options.InitialAlpha,
            options.Transition,
            options.Ease,
            onItemRevealed);
    }

    /// <summary>
    ///     按序交错揭示一组卡片或列表控件，并在减少动态模式下立即落位并同步触发可选回调。
    /// </summary>
    /// <param name="items">待揭示的控件序列。</param>
    /// <param name="reducedMotion">是否启用减少动态模式。</param>
    /// <param name="stepSeconds">相邻条目的交错步进延迟（秒）。</param>
    /// <param name="durationSeconds">单个条目的过渡时长（秒）。</param>
    /// <param name="initialScale">单个条目的初始缩放比例。</param>
    /// <param name="initialAlpha">单个条目的初始透明度。</param>
    /// <param name="onItemRevealed">条目揭示时触发的可选回调（如附加表面扫光等表现层特效）。</param>
    /// <returns>已创建的补间列表；减少动态模式或无有效入树控件时为空集合。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items" /> 为 <see langword="null" /> 时抛出。</exception>
    public static IReadOnlyList<Tween> StaggerReveal(
        IEnumerable<Control> items,
        bool reducedMotion = false,
        double stepSeconds = 0.035,
        double durationSeconds = 0.18,
        float initialScale = 0.97f,
        float initialAlpha = 0.94f,
        Action<Control>? onItemRevealed = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        return StaggerRevealCore(
            items,
            reducedMotion,
            stepSeconds,
            durationSeconds,
            initialScale,
            initialAlpha,
            Tween.TransitionType.Cubic,
            Tween.EaseType.Out,
            onItemRevealed);
    }

    /// <summary>
    ///     为数值标签或状态控件执行一次简短的高亮颜色闪烁并回落至基准色；减少动态模式下直接应用基准色。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="flashColor">瞬时高亮颜色。</param>
    /// <param name="baseColor">回落终态基准色。</param>
    /// <param name="reducedMotion">是否启用减少动态模式。</param>
    /// <param name="durationSeconds">回落时长（秒）。</param>
    /// <returns>创建的补间对象；减少动态模式或节点未入树时返回 <see langword="null" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="control" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Tween? PulseHighlight(
        Control control,
        Color flashColor,
        Color baseColor,
        bool reducedMotion = false,
        double durationSeconds = 0.28)
    {
        ArgumentNullException.ThrowIfNull(control);

        return PulseHighlightCore(control, flashColor, baseColor, reducedMotion, durationSeconds);
    }

    /// <summary>
    ///     解析折叠面板展开补间的起始裁剪高度；当宿主或内容在展开前处于隐藏态时强制归零，
    ///     避免回落读取隐藏前残留的旧布局 <c>Size.Y</c> 导致展开跳过淡入或直接瞬开。
    /// </summary>
    /// <param name="wasHidden">展开前宿主容器或内容控件是否处于隐藏态。</param>
    /// <param name="customMinHeight">展开前宿主容器的 <c>CustomMinimumSize.Y</c>。</param>
    /// <param name="currentSizeHeight">展开前宿主容器的 <c>Size.Y</c>。</param>
    /// <returns>非负有限的展开起始裁剪高度（像素）。</returns>
    internal static float ResolveCollapsibleExpandStartHeight(
        bool wasHidden,
        float customMinHeight,
        float currentSizeHeight)
    {
        if (wasHidden)
        {
            return 0f;
        }

        if (float.IsFinite(customMinHeight) && customMinHeight > 0.5f)
        {
            return customMinHeight;
        }

        return float.IsFinite(currentSizeHeight) && currentSizeHeight > 0f
            ? currentSizeHeight
            : 0f;
    }

    /// <summary>
    ///     解析折叠面板收起补间的起始裁剪高度；当宿主或内容已处于隐藏态时归零，避免触发幽灵收起动画。
    /// </summary>
    /// <param name="wasHidden">收起前宿主容器或内容控件是否已处于隐藏态。</param>
    /// <param name="customMinHeight">收起前宿主容器的 <c>CustomMinimumSize.Y</c>。</param>
    /// <param name="currentSizeHeight">收起前宿主容器的 <c>Size.Y</c>。</param>
    /// <returns>非负有限的收起起始裁剪高度（像素）。</returns>
    internal static float ResolveCollapsibleCollapseStartHeight(
        bool wasHidden,
        float customMinHeight,
        float currentSizeHeight)
    {
        if (wasHidden)
        {
            return 0f;
        }

        if (float.IsFinite(currentSizeHeight) && currentSizeHeight > 0.5f)
        {
            return currentSizeHeight;
        }

        return float.IsFinite(customMinHeight) && customMinHeight > 0f
            ? customMinHeight
            : 0f;
    }

    /// <summary>
    ///     为支持折叠/展开的裁剪面板执行弹性弹簧展开或收起动画（自动同步自动换行标签宽度、隐藏态从零高度起步并尊重减少动态偏好）。
    /// </summary>
    /// <param name="owner">用于创建 <see cref="Tween" /> 的入树宿主节点。</param>
    /// <param name="clipHost">负责高度裁剪的外层容器（通常开启 <c>ClipContents</c>）。</param>
    /// <param name="content">实际承载内容的子控件。</param>
    /// <param name="expand">为 <see langword="true" /> 时展开，为 <see langword="false" /> 时收起。</param>
    /// <param name="activeTween">调用方持有的当前补间引用，将被安全中止并更新。</param>
    /// <param name="reducedMotion">是否启用减少动态模式；开启时直接落位至终态并返回 <see langword="null" />。</param>
    /// <param name="slideOffsetY">展开/收起时的垂直滑动起始偏移（像素，默认 <c>-8f</c>）。</param>
    /// <param name="settleBounceTarget">收起完成后可选触发轻微回弹反馈的目标控件（如标题栏）。</param>
    /// <param name="onCompleted">动画或立即落位完成后的可选回调。</param>
    /// <returns>创建的补间对象；减少动态模式或节点未入树时返回 <see langword="null" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    public static Tween? AnimateCollapsible(
        Node owner,
        Control clipHost,
        Control content,
        bool expand,
        ref Tween? activeTween,
        bool reducedMotion = false,
        float slideOffsetY = -8f,
        Control? settleBounceTarget = null,
        Action? onCompleted = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(clipHost);
        ArgumentNullException.ThrowIfNull(content);

        if (activeTween is not null && GodotObject.IsInstanceValid(activeTween))
        {
            activeTween.Kill();
        }

        activeTween = null;
        var state = GetOrCreateTrackState(content);
        var (restingModulate, restoreScale) = state.BeginCollapsible(content.Modulate, KillTrackedTween);
        if (restoreScale is { } restingScale)
        {
            content.Scale = restingScale;
        }

        var wasHidden = !clipHost.Visible || !content.Visible;
        if (reducedMotion || GlobalReducedMotion || !GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree() || (!expand && wasHidden))
        {
            SnapCollapsibleState(clipHost, content, expand, restingModulate);
            state.Reset();
            onCompleted?.Invoke();
            return null;
        }

        var tween = CreateUiTween(owner);
        activeTween = tween;
        if (expand)
        {
            ConfigureExpandCollapsibleTween(tween, clipHost, content, wasHidden, restingModulate, slideOffsetY, onCompleted);
        }
        else
        {
            ConfigureCollapseCollapsibleTween(tween, clipHost, content, wasHidden, restingModulate, slideOffsetY, settleBounceTarget, onCompleted);
        }

        TrackTween(state, tween);
        return tween;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Control APIs.")]
    private static void SnapCollapsibleState(
        Control clipHost,
        Control content,
        bool expand,
        Color restingModulate)
    {
        if (expand)
        {
            var targetH = PrepareCollapsibleContent(clipHost, content);
            clipHost.CustomMinimumSize = new Vector2(clipHost.CustomMinimumSize.X, targetH);
            content.Position = Vector2.Zero;
            content.Modulate = restingModulate;
        }
        else
        {
            clipHost.Visible = false;
            content.Visible = false;
            clipHost.CustomMinimumSize = new Vector2(clipHost.CustomMinimumSize.X, 0f);
            content.Position = Vector2.Zero;
            content.Modulate = restingModulate;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Control APIs.")]
    private static float PrepareCollapsibleContent(Control clipHost, Control content)
    {
        clipHost.Visible = true;
        content.Visible = true;
        var hostW = clipHost.Size.X;
        if (hostW <= 1f && clipHost.GetParent() is Control parentControl)
        {
            hostW = parentControl.Size.X;
        }

        if (hostW > 1f)
        {
            content.AnchorRight = 0f;
            content.OffsetLeft = 0f;
            content.OffsetRight = 0f;
            content.Size = new Vector2(hostW, content.Size.Y);
            GodotUiLayoutMeasure.SyncWrappedLabelWidths(content, hostW);
        }
        else
        {
            content.ResetSize();
        }

        var targetH = MathF.Max(1f, content.GetCombinedMinimumSize().Y);
        if (hostW > 1f)
        {
            content.Size = new Vector2(hostW, targetH);
        }

        return targetH;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    private static void ConfigureExpandCollapsibleTween(
        Tween tween,
        Control clipHost,
        Control content,
        bool wasHidden,
        Color restingModulate,
        float slideOffsetY,
        Action? onCompleted)
    {
        var preservedMinX = clipHost.CustomMinimumSize.X;
        var prevMinY = clipHost.CustomMinimumSize.Y;
        var prevSizeY = clipHost.Size.Y;
        var targetH = PrepareCollapsibleContent(clipHost, content);
        var startH = ResolveCollapsibleExpandStartHeight(wasHidden, prevMinY, prevSizeY);
        clipHost.CustomMinimumSize = new Vector2(preservedMinX, startH);
        if (startH < 1f)
        {
            content.Modulate = restingModulate with
            {
                A = 0f,
            };
            content.Position = new Vector2(0f, slideOffsetY);
        }

        tween.SetParallel(parallel: true);
        tween.TweenMethod(Callable.From<float>(h =>
        {
            if (GodotObject.IsInstanceValid(clipHost))
            {
                clipHost.CustomMinimumSize = new Vector2(preservedMinX, MathF.Max(0f, h));
            }
        }), startH, targetH, 0.34f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(content, "modulate:a", restingModulate.A, 0.20f)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(content, "position:y", 0f, 0.30f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(clipHost) && GodotObject.IsInstanceValid(content))
            {
                clipHost.CustomMinimumSize = new Vector2(preservedMinX, MathF.Max(1f, content.GetCombinedMinimumSize().Y));
                content.Position = Vector2.Zero;
                content.Modulate = restingModulate;
            }

            onCompleted?.Invoke();
        }));
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    private static void ConfigureCollapseCollapsibleTween(
        Tween tween,
        Control clipHost,
        Control content,
        bool wasHidden,
        Color restingModulate,
        float slideOffsetY,
        Control? settleBounceTarget,
        Action? onCompleted)
    {
        var preservedMinX = clipHost.CustomMinimumSize.X;
        var startH = ResolveCollapsibleCollapseStartHeight(wasHidden, clipHost.CustomMinimumSize.Y, clipHost.Size.Y);
        clipHost.CustomMinimumSize = new Vector2(preservedMinX, startH);
        tween.SetParallel(parallel: true);
        tween.TweenMethod(Callable.From<float>(h =>
        {
            if (GodotObject.IsInstanceValid(clipHost))
            {
                clipHost.CustomMinimumSize = new Vector2(preservedMinX, MathF.Max(0f, h));
            }
        }), startH, 0f, 0.26f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.In);
        tween.TweenProperty(content, "modulate:a", 0f, 0.16f)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.In);
        tween.TweenProperty(content, "position:y", slideOffsetY * 0.6f, 0.20f)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.In);
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(clipHost) && GodotObject.IsInstanceValid(content))
            {
                clipHost.Visible = false;
                content.Visible = false;
                clipHost.CustomMinimumSize = new Vector2(preservedMinX, 0f);
                content.Position = Vector2.Zero;
                content.Modulate = restingModulate;
            }

            PlayCollapsibleSettleBounce(settleBounceTarget);
            onCompleted?.Invoke();
        }));
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    private static void PlayCollapsibleSettleBounce(Control? target)
    {
        if (target is null || !GodotObject.IsInstanceValid(target) || !target.IsInsideTree())
        {
            return;
        }

        target.PivotOffset = target.Size * 0.5f;
        var bounce = CreateUiTween(target);
        bounce.TweenProperty(target, "scale", new Vector2(0.985f, 0.96f), 0.06f)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);
        bounce.TweenProperty(target, "scale", Vector2.One, 0.16f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static Tween? AnimateEntranceCore(
        Control control,
        bool reducedMotion,
        float offsetY,
        double durationSeconds,
        float initialAlpha,
        Tween.TransitionType transition,
        Tween.EaseType ease)
    {
        if (!IsLiveInTree(control))
        {
            return null;
        }

        // Container 子节点的位置由父容器布局接管，严禁覆写 Position 以免在首帧延迟测量时将面板钉在左上角；
        // TopLevel 控件不受容器布局排序管辖，继续保留垂直位移动画。
        if (!control.TopLevel && control.GetParent() is Container container)
        {
            return AnimateContainerEntranceCore(
                control,
                container,
                reducedMotion,
                durationSeconds,
                initialAlpha,
                transition,
                ease);
        }

        var state = GetOrCreateTrackState(control);
        var (targetColor, targetPosition, restoreScale) =
            state.BeginEntrance(control.Modulate, control.Position, KillTrackedTween);
        if (restoreScale is { } restingScale)
        {
            control.Scale = restingScale;
        }

        var effectiveDuration = ResolveEffectiveDuration(durationSeconds, reducedMotion || GlobalReducedMotion);
        if (effectiveDuration <= 0d)
        {
            control.Modulate = targetColor;
            control.Position = targetPosition;
            state.Reset();
            return null;
        }

        var safeOffsetY = float.IsFinite(offsetY) ? offsetY : 0f;
        control.Modulate = new Color(targetColor.R, targetColor.G, targetColor.B, ClampAlpha(initialAlpha));
        control.Position = targetPosition + new Vector2(0f, safeOffsetY);

        var tween = CreateUiTween(control).SetParallel(parallel: true).SetTrans(transition).SetEase(ease);
        tween.TweenProperty(control, "modulate", targetColor, effectiveDuration);
        tween.TweenProperty(control, "position", targetPosition, effectiveDuration);
        TrackTween(state, tween);
        return tween;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static Tween? AnimateContainerEntranceCore(
        Control control,
        Container container,
        bool reducedMotion,
        double durationSeconds,
        float initialAlpha,
        Tween.TransitionType transition,
        Tween.EaseType ease)
    {
        var state = GetOrCreateTrackState(control);
        var (targetColor, targetScale, _) = state.BeginPopupOrStagger(control.Modulate, KillTrackedTween);
        container.QueueSort();

        var effectiveDuration = ResolveEffectiveDuration(durationSeconds, reducedMotion || GlobalReducedMotion);
        if (effectiveDuration <= 0d)
        {
            control.Modulate = targetColor;
            control.Scale = targetScale;
            state.Reset();
            return null;
        }

        control.Modulate = new Color(targetColor.R, targetColor.G, targetColor.B, ClampAlpha(initialAlpha));
        var tween = CreateUiTween(control).SetParallel(parallel: true).SetTrans(transition).SetEase(ease);
        tween.TweenProperty(control, "modulate", targetColor, effectiveDuration);

        if (control.Size.X > 1f && control.Size.Y > 1f)
        {
            var startScale = new Vector2(0.96f, 0.96f);
            control.PivotOffset = control.Size * 0.5f;
            control.Scale = startScale;
            tween.TweenProperty(control, "scale", targetScale, effectiveDuration).From(startScale);
        }
        else
        {
            control.Scale = targetScale;
        }

        TrackTween(state, tween);
        return tween;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static Tween? AnimatePopupCore(
        Control panel,
        bool reducedMotion,
        double durationSeconds,
        float initialScale,
        float initialAlpha,
        Tween.TransitionType transition,
        Tween.EaseType ease)
    {
        if (!IsLiveInTree(panel))
        {
            return null;
        }

        var state = GetOrCreateTrackState(panel);
        var (targetColor, targetScale, restorePosition) =
            state.BeginPopupOrStagger(panel.Modulate, KillTrackedTween);
        if (restorePosition is { } restingPosition)
        {
            panel.Position = restingPosition;
        }

        var effectiveDuration = ResolveEffectiveDuration(durationSeconds, reducedMotion || GlobalReducedMotion);
        if (effectiveDuration <= 0d)
        {
            panel.Modulate = targetColor;
            panel.Scale = targetScale;
            state.Reset();
            return null;
        }

        var normalizedScale = NormalizeScale(initialScale);
        panel.PivotOffset = panel.Size * 0.5f;
        panel.Scale = new Vector2(normalizedScale, normalizedScale);
        panel.Modulate = new Color(targetColor.R, targetColor.G, targetColor.B, ClampAlpha(initialAlpha));

        var tween = CreateUiTween(panel).SetParallel(parallel: true).SetTrans(transition).SetEase(ease);
        tween.TweenProperty(panel, "scale", targetScale, effectiveDuration);
        tween.TweenProperty(panel, "modulate", targetColor, effectiveDuration * 0.85d);
        TrackTween(state, tween);
        return tween;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static List<Tween> StaggerRevealCore(
        IEnumerable<Control> items,
        bool reducedMotion,
        double stepSeconds,
        double durationSeconds,
        float initialScale,
        float initialAlpha,
        Tween.TransitionType transition,
        Tween.EaseType ease,
        Action<Control>? onItemRevealed)
    {
        var liveItems = new List<Control>();
        foreach (var item in items)
        {
            if (IsLiveInTree(item))
            {
                liveItems.Add(item);
            }
        }

        if (liveItems.Count == 0)
        {
            return [];
        }

        var effectiveDuration = ResolveEffectiveDuration(durationSeconds, reducedMotion || GlobalReducedMotion);
        if (effectiveDuration <= 0d)
        {
            foreach (var item in liveItems)
            {
                var state = GetOrCreateTrackState(item);
                var (targetColor, targetScale, restorePosition) =
                    state.BeginPopupOrStagger(item.Modulate, KillTrackedTween);
                if (restorePosition is { } restingPosition)
                {
                    item.Position = restingPosition;
                }

                item.Modulate = targetColor;
                item.Scale = targetScale;
                state.Reset();
                onItemRevealed?.Invoke(item);
            }

            return [];
        }

        var normalizedScale = NormalizeScale(initialScale);
        var clampedAlpha = ClampAlpha(initialAlpha);
        var tweens = new List<Tween>(liveItems.Count);
        for (var i = 0; i < liveItems.Count; i++)
        {
            var delay = ComputeStaggerDelay(i, stepSeconds, reducedMotion: false);
            tweens.Add(CreateStaggerItemTween(
                liveItems[i],
                normalizedScale,
                clampedAlpha,
                effectiveDuration,
                delay,
                transition,
                ease,
                onItemRevealed));
        }

        return tweens;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static Tween CreateStaggerItemTween(
        Control card,
        float normalizedScale,
        float clampedAlpha,
        double effectiveDuration,
        double delay,
        Tween.TransitionType transition,
        Tween.EaseType ease,
        Action<Control>? onItemRevealed)
    {
        var state = GetOrCreateTrackState(card);
        var (targetColor, targetScale, restorePosition) =
            state.BeginPopupOrStagger(card.Modulate, KillTrackedTween);
        if (restorePosition is { } restingPosition)
        {
            card.Position = restingPosition;
        }

        card.PivotOffset = card.Size * 0.5f;
        card.Modulate = new Color(targetColor.R, targetColor.G, targetColor.B, clampedAlpha);
        card.Scale = new Vector2(normalizedScale, normalizedScale);

        var tween = CreateUiTween(card)
            .SetParallel(parallel: true)
            .SetTrans(transition)
            .SetEase(ease);
        tween.TweenProperty(card, "modulate", targetColor, effectiveDuration).SetDelay(delay);
        tween.TweenProperty(card, "scale", targetScale, effectiveDuration).SetDelay(delay);
        if (onItemRevealed is not null)
        {
            var captured = card;
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(captured))
                {
                    onItemRevealed(captured);
                }
            })).SetDelay(delay);
        }

        TrackTween(state, tween);
        return tween;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static Tween? PulseHighlightCore(
        Control control,
        Color flashColor,
        Color baseColor,
        bool reducedMotion,
        double durationSeconds)
    {
        if (!IsLiveInTree(control))
        {
            return null;
        }

        var state = GetOrCreateTrackState(control);
        var (restorePosition, restoreScale) = state.BeginPulse(baseColor, KillTrackedTween);
        if (restorePosition is { } restingPosition)
        {
            control.Position = restingPosition;
        }

        if (restoreScale is { } restingScale)
        {
            control.Scale = restingScale;
        }

        var effectiveDuration = ResolveEffectiveDuration(durationSeconds, reducedMotion || GlobalReducedMotion);
        if (effectiveDuration <= 0d)
        {
            control.Modulate = baseColor;
            state.Reset();
            return null;
        }

        control.Modulate = flashColor;
        var tween = CreateUiTween(control)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(control, "modulate", baseColor, effectiveDuration);
        TrackTween(state, tween);
        return tween;
    }

    /// <summary>停止未完成的补间并恢复控件初始状态。</summary>
    public static void CancelAndRestore(Control control)
    {
        if (!GodotObject.IsInstanceValid(control) || !ActiveMotionStates.TryGetValue(control, out var state))
        {
            return;
        }

        if (state.ActiveToken is { } active)
        {
            KillTrackedTween(active);
        }

        if (state.RestingPosition is { } position)
        {
            control.Position = position;
        }

        if (state.RestingModulate is { } modulate)
        {
            control.Modulate = modulate;
        }

        if (state.RestingScale is { } scale)
        {
            control.Scale = scale;
        }

        state.Reset();
    }

    private static GodotUiMotionTrackState GetOrCreateTrackState(Control control)
    {
        return ActiveMotionStates.GetOrCreateValue(control);
    }

    /// <summary>
    ///     追踪运行期补间的弱引用句柄与完成信号回调，避免原生 <see cref="Tween" /> 信号表与托管状态形成强引用环。
    /// </summary>
    /// <param name="TweenRef">指向活动补间的弱引用（活动期由 Godot 场景树持有原生引用）。</param>
    /// <param name="FinishedCallable">已连接到 <see cref="Tween.SignalName.Finished" /> 的一次性回调。</param>
    /// <param name="Generation">本次动效对应的单调递增代次编号。</param>
    internal sealed record ActiveTweenHandle(WeakReference<Tween> TweenRef, Callable FinishedCallable, long Generation);

    /// <summary>
    ///     创建仅捕获追踪状态与值类型代次编号的完成回调，确保原生信号表持有该委托时不会强引用任何补间实例。
    /// </summary>
    /// <param name="state">控件对应的动效追踪状态。</param>
    /// <param name="generation">本次动效的单调递增代次编号。</param>
    /// <returns>用于绑定到 <see cref="Tween.SignalName.Finished" /> 的无环完成委托。</returns>
    internal static Action CreateCompletionCallback(GodotUiMotionTrackState state, long generation)
    {
        ArgumentNullException.ThrowIfNull(state);
        return () => state.CompleteIfCurrent(generation);
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    private static void TrackTween(GodotUiMotionTrackState state, Tween tween)
    {
        var generation = state.NextGeneration();
        var finishedCallable = Callable.From(CreateCompletionCallback(state, generation));
        var handle = new ActiveTweenHandle(new WeakReference<Tween>(tween), finishedCallable, generation);
        state.AttachActive(handle, generation);
        tween.Connect(Tween.SignalName.Finished, finishedCallable, (uint)GodotObject.ConnectFlags.OneShot);
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Tween APIs.")]
    private static void KillTrackedTween(object token)
    {
        if (token is ActiveTweenHandle handle)
        {
            if (handle.TweenRef.TryGetTarget(out var tracked) && GodotObject.IsInstanceValid(tracked))
            {
                if (tracked.IsConnected(Tween.SignalName.Finished, handle.FinishedCallable))
                {
                    tracked.Disconnect(Tween.SignalName.Finished, handle.FinishedCallable);
                }

                tracked.Kill();
            }

            return;
        }

        if (token is Tween active && GodotObject.IsInstanceValid(active))
        {
            active.Kill();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot object validity and scene tree APIs.")]
    private static bool IsLiveInTree(Control control)
    {
        return GodotObject.IsInstanceValid(control) && control.IsInsideTree();
    }
}
