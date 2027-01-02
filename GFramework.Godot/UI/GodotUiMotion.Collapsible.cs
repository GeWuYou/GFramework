// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

public static partial class GodotUiMotion
{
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
    ///     执行折叠面板展开/收起编排逻辑（纯托管可测核心），保证在翻开可见性前先捕获隐藏状态与旧高度、
    ///     已隐藏容器收起直接静默落位、并在补间启动前同步写入初始裁剪高度与起势状态。
    /// </summary>
    /// <param name="expand">为 <see langword="true" /> 时展开，为 <see langword="false" /> 时收起。</param>
    /// <param name="reducedMotion">调用方是否请求减少动态模式。</param>
    /// <param name="globalReducedMotion">全局减少动态开关状态。</param>
    /// <param name="ownerReady">宿主节点是否有效且已入树。</param>
    /// <param name="readWasHidden">在修改可见性之前读取宿主或内容是否处于隐藏态的回调。</param>
    /// <param name="readCustomMinY">读取宿主当前 <c>CustomMinimumSize.Y</c> 的回调。</param>
    /// <param name="readSizeY">读取宿主当前 <c>Size.Y</c> 的回调。</param>
    /// <param name="prepareContent">显示内容并测量目标高度的回调。</param>
    /// <param name="writeCustomMinY">写入宿主 <c>CustomMinimumSize.Y</c> 的回调。</param>
    /// <param name="initializeHiddenReveal">起始高度小于 1 像素时初始化淡入与滑动起势的回调。</param>
    /// <param name="snapState">无需补间时立即落位至终态的回调。</param>
    /// <param name="startExpandTween">启动展开补间的回调，入参为 <c>(startH, targetH)</c>。</param>
    /// <param name="startCollapseTween">启动收起补间的回调，入参为 <c>startH</c>。</param>
    /// <param name="onSnapped">立即落位完成后的回调。</param>
    /// <returns>若启动了补间返回 <see langword="true" />；若已立即落位返回 <see langword="false" />。</returns>
    internal static bool ExecuteCollapsibleTransition(
        bool expand,
        bool reducedMotion,
        bool globalReducedMotion,
        bool ownerReady,
        Func<bool> readWasHidden,
        Func<float> readCustomMinY,
        Func<float> readSizeY,
        Func<float> prepareContent,
        Action<float> writeCustomMinY,
        Action initializeHiddenReveal,
        Action snapState,
        Action<float, float> startExpandTween,
        Action<float> startCollapseTween,
        Action onSnapped) =>
        ExecuteCollapsibleTransition(
            expand,
            reducedMotion,
            globalReducedMotion,
            ownerReady,
            readWasHidden,
            readCustomMinY,
            readSizeY,
            prepareContent,
            writeCustomMinY,
            setClipContents: null,
            restoreContentLayout: null,
            initializeHiddenReveal,
            snapState,
            startExpandTween,
            startCollapseTween,
            onSnapped);

    /// <summary>
    ///     执行折叠面板展开/收起编排逻辑（含过渡期临时 <c>ClipContents</c> 切换与原始水平布局恢复，纯托管可测核心），
    ///     保证仅在补间进行期间开启裁剪掩码，立即落位或收尾时恢复原始水平锚点与偏移并释放静止裁剪。
    /// </summary>
    /// <param name="expand">为 <see langword="true" /> 时展开，为 <see langword="false" /> 时收起。</param>
    /// <param name="reducedMotion">调用方是否请求减少动态模式。</param>
    /// <param name="globalReducedMotion">全局减少动态开关状态。</param>
    /// <param name="ownerReady">宿主节点是否有效且已入树。</param>
    /// <param name="readWasHidden">在修改可见性之前读取宿主或内容是否处于隐藏态的回调。</param>
    /// <param name="readCustomMinY">读取宿主当前 <c>CustomMinimumSize.Y</c> 的回调。</param>
    /// <param name="readSizeY">读取宿主当前 <c>Size.Y</c> 的回调。</param>
    /// <param name="prepareContent">显示内容并测量目标高度的回调。</param>
    /// <param name="writeCustomMinY">写入宿主 <c>CustomMinimumSize.Y</c> 的回调。</param>
    /// <param name="setClipContents">切换宿主 <c>ClipContents</c> 的可选回调。</param>
    /// <param name="restoreContentLayout">恢复内容控件原始水平锚点与左右偏移的可选回调。</param>
    /// <param name="initializeHiddenReveal">起始高度小于 1 像素时初始化淡入与滑动起势的回调。</param>
    /// <param name="snapState">无需补间时立即落位至终态的回调。</param>
    /// <param name="startExpandTween">启动展开补间的回调，入参为 <c>(startH, targetH)</c>。</param>
    /// <param name="startCollapseTween">启动收起补间的回调，入参为 <c>startH</c>。</param>
    /// <param name="onSnapped">立即落位完成后的回调。</param>
    /// <returns>若启动了补间返回 <see langword="true" />；若已立即落位返回 <see langword="false" />。</returns>
    internal static bool ExecuteCollapsibleTransition(
        bool expand,
        bool reducedMotion,
        bool globalReducedMotion,
        bool ownerReady,
        Func<bool> readWasHidden,
        Func<float> readCustomMinY,
        Func<float> readSizeY,
        Func<float> prepareContent,
        Action<float> writeCustomMinY,
        Action<bool>? setClipContents,
        Action? restoreContentLayout,
        Action initializeHiddenReveal,
        Action snapState,
        Action<float, float> startExpandTween,
        Action<float> startCollapseTween,
        Action onSnapped)
    {
        var wasHidden = readWasHidden();
        if (reducedMotion || globalReducedMotion || !ownerReady || (!expand && wasHidden))
        {
            snapState();
            restoreContentLayout?.Invoke();
            setClipContents?.Invoke(false);
            onSnapped();
            return false;
        }

        var prevMinY = readCustomMinY();
        var prevSizeY = readSizeY();
        if (expand)
        {
            var targetH = prepareContent();
            var startH = ResolveCollapsibleExpandStartHeight(wasHidden, prevMinY, prevSizeY);
            setClipContents?.Invoke(true);
            writeCustomMinY(startH);
            if (startH < 1f)
            {
                initializeHiddenReveal();
            }

            startExpandTween(startH, targetH);
        }
        else
        {
            var startH = ResolveCollapsibleCollapseStartHeight(wasHidden, prevMinY, prevSizeY);
            setClipContents?.Invoke(true);
            writeCustomMinY(startH);
            startCollapseTween(startH);
        }

        return true;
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
        var currentLayout = new GodotUiMotionTrackState.CollapsibleLayoutSnapshot(
            content.AnchorRight,
            content.OffsetLeft,
            content.OffsetRight);
        var (restingModulate, restoreScale, restingLayout) = state.BeginCollapsible(
            content.Modulate,
            currentLayout,
            KillTrackedTween,
            CreateCollapsibleHostCleanup(clipHost));
        if (restoreScale is { } restingScale)
        {
            content.Scale = restingScale;
        }

        var createdTween = RunCollapsibleTransition(
            owner,
            clipHost,
            content,
            expand,
            reducedMotion,
            slideOffsetY,
            restingModulate,
            restingLayout,
            settleBounceTarget,
            state,
            onCompleted);

        if (createdTween is null)
        {
            return null;
        }

        activeTween = createdTween;
        TrackTween(state, createdTween);
        return createdTween;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot SceneTree and Tween APIs.")]
    private static Tween? RunCollapsibleTransition(
        Node owner,
        Control clipHost,
        Control content,
        bool expand,
        bool reducedMotion,
        float slideOffsetY,
        Color restingModulate,
        GodotUiMotionTrackState.CollapsibleLayoutSnapshot restingLayout,
        Control? settleBounceTarget,
        GodotUiMotionTrackState state,
        Action? onCompleted)
    {
        var preservedMinX = clipHost.CustomMinimumSize.X;
        Tween? createdTween = null;
        var animated = ExecuteCollapsibleTransition(
            expand: expand,
            reducedMotion: reducedMotion,
            globalReducedMotion: GlobalReducedMotion,
            ownerReady: GodotObject.IsInstanceValid(owner) && owner.IsInsideTree(),
            readWasHidden: () => !clipHost.Visible || !content.Visible,
            readCustomMinY: () => clipHost.CustomMinimumSize.Y,
            readSizeY: () => clipHost.Size.Y,
            prepareContent: () => PrepareCollapsibleContent(clipHost, content),
            writeCustomMinY: height => clipHost.CustomMinimumSize = new Vector2(preservedMinX, height),
            setClipContents: enabled =>
            {
                if (GodotObject.IsInstanceValid(clipHost))
                {
                    clipHost.ClipContents = enabled;
                }
            },
            restoreContentLayout: () => RestoreCollapsibleContentLayout(content, restingLayout),
            initializeHiddenReveal: () => InitializeHiddenCollapsibleReveal(content, restingModulate, slideOffsetY),
            snapState: () => SnapCollapsibleState(clipHost, content, expand, restingModulate),
            startExpandTween: (startH, targetH) =>
            {
                createdTween = CreateUiTween(owner);
                ConfigureExpandCollapsibleTween(
                    createdTween,
                    clipHost,
                    content,
                    preservedMinX,
                    startH,
                    targetH,
                    restingModulate,
                    restingLayout,
                    onCompleted);
            },
            startCollapseTween: startH =>
            {
                createdTween = CreateUiTween(owner);
                ConfigureCollapseCollapsibleTween(
                    createdTween,
                    clipHost,
                    content,
                    preservedMinX,
                    startH,
                    restingModulate,
                    restingLayout,
                    slideOffsetY,
                    settleBounceTarget,
                    onCompleted);
            },
            onSnapped: () =>
            {
                state.Reset();
                onCompleted?.Invoke();
            });

        return animated ? createdTween : null;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Control ClipContents setter.")]
    private static Action CreateCollapsibleHostCleanup(Control clipHost)
    {
        var hostRef = new WeakReference<Control>(clipHost);
        return () =>
        {
            if (hostRef.TryGetTarget(out var host) && GodotObject.IsInstanceValid(host))
            {
                host.ClipContents = false;
            }
        };
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Control APIs.")]
    private static void RestoreCollapsibleContentLayout(
        Control content,
        GodotUiMotionTrackState.CollapsibleLayoutSnapshot layout)
    {
        if (!GodotObject.IsInstanceValid(content))
        {
            return;
        }

        content.AnchorRight = layout.AnchorRight;
        content.OffsetLeft = layout.OffsetLeft;
        content.OffsetRight = layout.OffsetRight;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Control APIs.")]
    private static void InitializeHiddenCollapsibleReveal(Control content, Color restingModulate, float slideOffsetY)
    {
        content.Modulate = restingModulate with
        {
            A = 0f,
        };
        content.Position = new Vector2(0f, slideOffsetY);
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
        float preservedMinX,
        float startH,
        float targetH,
        Color restingModulate,
        GodotUiMotionTrackState.CollapsibleLayoutSnapshot restingLayout,
        Action? onCompleted)
    {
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
                RestoreCollapsibleContentLayout(content, restingLayout);
                clipHost.ClipContents = false;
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
        float preservedMinX,
        float startH,
        Color restingModulate,
        GodotUiMotionTrackState.CollapsibleLayoutSnapshot restingLayout,
        float slideOffsetY,
        Control? settleBounceTarget,
        Action? onCompleted)
    {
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
                RestoreCollapsibleContentLayout(content, restingLayout);
                clipHost.ClipContents = false;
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
    internal static void PlayCollapsibleSettleBounce(Control? target)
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
}
