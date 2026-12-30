// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     递归为 Godot UI 节点树中的 <see cref="BaseButton" /> 幂等绑定悬停、焦点进入（<see cref="Control.FocusEntered" />）与点击音效，
///     使用弱引用音频服务与可卸载命名委托彻底避免 <c>TreeExiting</c> / 闭包泄漏，支持按钮级可配置音效键覆写、作用域自动解绑及禁用按钮点击反馈。
/// </summary>
public static class GodotUiAudioBinder
{
    private static readonly GodotUiAudioOptions DefaultOptions = new();
    private static readonly ConditionalWeakTable<BaseButton, ButtonAudioBinding> ActiveBindings = [];

    /// <summary>
    ///     标记指定按钮使用独立自定义点击音效，避免递归绑树时叠加播放默认点击音效。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="button" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton node metadata runtime.")]
    public static void MarkCustomClick(BaseButton button, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        var resolved = options ?? DefaultOptions;
        button.SetMeta(resolved.CustomClickMetaKey, value: true);
    }

    /// <summary>
    ///     为单个按钮写入可配置的悬停、焦点、点击与禁用点击音效键元数据覆写，后续调用 <see cref="AttachTree(Node, GodotAudioService?, GodotUiAudioOptions?)" />
    ///     或 <see cref="AttachButton(BaseButton, GodotAudioService?, string?, GodotUiAudioOptions?)" /> 时自动生效。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="overrides">按钮级音效键覆写对象。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="button" /> 或 <paramref name="overrides" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton node metadata runtime.")]
    public static void SetButtonCues(
        BaseButton button,
        GodotUiButtonCueOverrides overrides,
        GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(overrides);
        var resolved = options ?? DefaultOptions;
        SetOptionalCueMeta(button, resolved.ClickCueMetaKey, overrides.ClickCueId);
        SetOptionalCueMeta(button, resolved.HoverCueMetaKey, overrides.HoverCueId);
        SetOptionalCueMeta(button, resolved.FocusCueMetaKey, overrides.FocusCueId);
        SetOptionalCueMeta(button, resolved.DisabledClickCueMetaKey, overrides.DisabledClickCueId);
    }

    /// <summary>
    ///     递归为节点树中的所有 <see cref="BaseButton" /> 幂等绑定悬停与默认点击音效（以弱引用持有 <paramref name="audio" />，避免泄漏）。
    /// </summary>
    /// <param name="root">要遍历的根节点。</param>
    /// <param name="audio">目标音频服务实例；为 <see langword="null" /> 时不执行任何操作。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="root" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    public static void AttachTree(Node root, GodotAudioService? audio, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (audio is null)
        {
            return;
        }

        var resolved = options ?? DefaultOptions;
        AttachRecursive(root, CreateWeakServiceDispatcher(audio, resolved), resolved, handles: null);
    }

    /// <summary>
    ///     使用自定义播放委托递归为节点树中的所有 <see cref="BaseButton" /> 幂等绑定悬停与默认点击音效。
    /// </summary>
    /// <param name="root">要遍历的根节点。</param>
    /// <param name="playCue">播放音效委托（参数依次为音效键名与最小限流毫秒间隔）。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="root" /> 或 <paramref name="playCue" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    public static void AttachTree(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(playCue);
        AttachRecursive(root, playCue, options ?? DefaultOptions, handles: null);
    }

    /// <summary>
    ///     递归为节点树中的所有 <see cref="BaseButton" /> 绑定 UI 音效，并返回可在离开界面或释放时一键解绑所有按钮信号的 <see cref="IDisposable" /> 作用域句柄。
    /// </summary>
    /// <param name="root">要遍历的根节点。</param>
    /// <param name="audio">目标音频服务实例；为 <see langword="null" /> 时返回空操作句柄。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>调用 <see cref="IDisposable.Dispose" /> 时自动解绑全部本次关联按钮信号的句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    public static IDisposable AttachTreeScoped(Node root, GodotAudioService? audio, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (audio is null)
        {
            return EmptyBindingScope.Instance;
        }

        var resolved = options ?? DefaultOptions;
        var handles = new List<IDisposable>();
        AttachRecursive(root, CreateWeakServiceDispatcher(audio, resolved), resolved, handles);
        return new CompositeBindingScope(handles);
    }

    /// <summary>
    ///     使用自定义播放委托递归绑定节点树，并返回可统一解绑的 <see cref="IDisposable" /> 作用域句柄。
    /// </summary>
    /// <param name="root">要遍历的根节点。</param>
    /// <param name="playCue">播放音效委托。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>调用 <see cref="IDisposable.Dispose" /> 时自动解绑全部本次关联按钮信号的句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    public static IDisposable AttachTreeScoped(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(playCue);
        var handles = new List<IDisposable>();
        AttachRecursive(root, playCue, options ?? DefaultOptions, handles);
        return new CompositeBindingScope(handles);
    }

    /// <summary>
    ///     为单个按钮幂等绑定悬停、焦点与可选点击音效（以弱引用持有 <paramref name="audio" />；传入非默认 <paramref name="clickCueId" /> 时自动标记自定义点击）。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="audio">目标音频服务实例；为 <see langword="null" /> 时不执行任何操作。</param>
    /// <param name="clickCueId">可选点击音效键；为 <see langword="null" /> 时使用默认点击音效键。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="button" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton signals.")]
    public static void AttachButton(
        BaseButton button,
        GodotAudioService? audio,
        string? clickCueId = null,
        GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (audio is null)
        {
            return;
        }

        var resolved = options ?? DefaultOptions;
        _ = AttachButtonInternal(button, CreateWeakServiceDispatcher(audio, resolved), clickCueId, overrides: null, resolved);
    }

    /// <summary>
    ///     使用自定义播放委托为单个按钮幂等绑定悬停、焦点与点击音效。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="playCue">播放音效委托（参数依次为音效键名与最小限流毫秒间隔）。</param>
    /// <param name="clickCueId">可选点击音效键；为 <see langword="null" /> 时使用默认点击音效键。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="button" /> 或 <paramref name="playCue" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton signals.")]
    public static void AttachButton(
        BaseButton button,
        Action<string, ulong> playCue,
        string? clickCueId = null,
        GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(playCue);
        _ = AttachButtonInternal(button, playCue, clickCueId, overrides: null, options ?? DefaultOptions);
    }

    /// <summary>
    ///     为单个按钮绑定可配置的多事件音效键覆写，并返回可显式解绑该按钮信号的 <see cref="IDisposable" /> 句柄。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="audio">目标音频服务实例；为 <see langword="null" /> 时返回空操作句柄。</param>
    /// <param name="overrides">可选按钮级音效键覆写。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>调用 <see cref="IDisposable.Dispose" /> 时解绑按钮信号的句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton signals.")]
    public static IDisposable AttachButtonScoped(
        BaseButton button,
        GodotAudioService? audio,
        GodotUiButtonCueOverrides? overrides = null,
        GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (audio is null)
        {
            return EmptyBindingScope.Instance;
        }

        var resolved = options ?? DefaultOptions;
        return AttachButtonInternal(button, CreateWeakServiceDispatcher(audio, resolved), clickCueId: null, overrides, resolved);
    }

    /// <summary>
    ///     使用自定义播放委托为单个按钮绑定可配置音效键覆写，并返回可显式解绑该按钮信号的 <see cref="IDisposable" /> 句柄。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="playCue">播放音效委托。</param>
    /// <param name="overrides">可选按钮级音效键覆写。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>调用 <see cref="IDisposable.Dispose" /> 时解绑按钮信号的句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton signals.")]
    public static IDisposable AttachButtonScoped(
        BaseButton button,
        Action<string, ulong> playCue,
        GodotUiButtonCueOverrides? overrides = null,
        GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(playCue);
        return AttachButtonInternal(button, playCue, clickCueId: null, overrides, options ?? DefaultOptions);
    }

    /// <summary>
    ///     显式解绑单个按钮上由 <see cref="GodotUiAudioBinder" /> 注册的全部信号处理器并清理绑定元数据。
    /// </summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>存在活跃绑定并成功解绑返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton signals.")]
    public static bool DetachButton(BaseButton button, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        var removed = false;
        if (ActiveBindings.TryGetValue(button, out var binding))
        {
            binding.Dispose();
            ActiveBindings.Remove(button);
            removed = true;
        }

        var resolved = options ?? DefaultOptions;
        if (GodotObject.IsInstanceValid(button) && button.HasMeta(resolved.BoundMetaKey))
        {
            button.RemoveMeta(resolved.BoundMetaKey);
        }

        return removed;
    }

    /// <summary>
    ///     递归解绑节点树中所有已绑定按钮的 UI 音效信号处理器。
    /// </summary>
    /// <param name="root">要遍历的根节点。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>成功解绑的按钮数量。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    public static int DetachTree(Node root, GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        var resolved = options ?? DefaultOptions;
        var count = 0;
        if (root is BaseButton button && DetachButton(button, resolved))
        {
            count++;
        }

        foreach (var child in root.GetChildren())
        {
            count += DetachTree(child, resolved);
        }

        return count;
    }

    /// <summary>
    ///     根据按钮禁用状态与配置解析悬停音效键及限流间隔。
    /// </summary>
    /// <param name="options">UI 音效配置。</param>
    /// <param name="isDisabled">目标按钮当前是否处于禁用状态。</param>
    /// <param name="cueId">输出可播放的音效键。</param>
    /// <param name="minIntervalMsec">输出对应的最小限流间隔（毫秒）。</param>
    /// <returns>应当触发悬停音效时返回 <see langword="true" />。</returns>
    internal static bool TryResolveHoverCue(
        GodotUiAudioOptions options,
        bool isDisabled,
        out string cueId,
        out ulong minIntervalMsec) =>
        TryResolveHoverCue(options, isDisabled, overrideCueId: null, out cueId, out minIntervalMsec);

    /// <summary>
    ///     根据按钮禁用状态、全局配置与可选按钮级覆写解析悬停音效键及限流间隔。
    /// </summary>
    /// <param name="options">UI 音效配置。</param>
    /// <param name="isDisabled">目标按钮当前是否处于禁用状态。</param>
    /// <param name="overrideCueId">可选按钮级悬停音效键覆写。</param>
    /// <param name="cueId">输出可播放的音效键。</param>
    /// <param name="minIntervalMsec">输出对应的最小限流间隔（毫秒）。</param>
    /// <returns>应当触发悬停音效时返回 <see langword="true" />。</returns>
    internal static bool TryResolveHoverCue(
        GodotUiAudioOptions options,
        bool isDisabled,
        string? overrideCueId,
        out string cueId,
        out ulong minIntervalMsec)
    {
        ArgumentNullException.ThrowIfNull(options);
        var effectiveCue = !string.IsNullOrWhiteSpace(overrideCueId) ? overrideCueId : options.HoverCueId;
        if (isDisabled || string.IsNullOrWhiteSpace(effectiveCue))
        {
            cueId = string.Empty;
            minIntervalMsec = 0;
            return false;
        }

        cueId = effectiveCue;
        minIntervalMsec = options.HoverMinIntervalMsec;
        return true;
    }

    /// <summary>
    ///     根据按钮禁用状态与配置解析焦点进入（<see cref="Control.FocusEntered" />）音效键及限流间隔。
    /// </summary>
    /// <param name="options">UI 音效配置。</param>
    /// <param name="isDisabled">目标按钮当前是否处于禁用状态。</param>
    /// <param name="cueId">输出可播放的音效键。</param>
    /// <param name="minIntervalMsec">输出对应的最小限流间隔（毫秒）。</param>
    /// <returns>应当触发焦点音效时返回 <see langword="true" />。</returns>
    internal static bool TryResolveFocusCue(
        GodotUiAudioOptions options,
        bool isDisabled,
        out string cueId,
        out ulong minIntervalMsec) =>
        TryResolveFocusCue(options, isDisabled, overrideCueId: null, out cueId, out minIntervalMsec);

    /// <summary>
    ///     根据按钮禁用状态、全局配置与可选按钮级覆写解析焦点进入音效键及限流间隔。
    /// </summary>
    /// <param name="options">UI 音效配置。</param>
    /// <param name="isDisabled">目标按钮当前是否处于禁用状态。</param>
    /// <param name="overrideCueId">可选按钮级焦点音效键覆写。</param>
    /// <param name="cueId">输出可播放的音效键。</param>
    /// <param name="minIntervalMsec">输出对应的最小限流间隔（毫秒）。</param>
    /// <returns>应当触发焦点音效时返回 <see langword="true" />。</returns>
    internal static bool TryResolveFocusCue(
        GodotUiAudioOptions options,
        bool isDisabled,
        string? overrideCueId,
        out string cueId,
        out ulong minIntervalMsec)
    {
        ArgumentNullException.ThrowIfNull(options);
        var effectiveCue = !string.IsNullOrWhiteSpace(overrideCueId) ? overrideCueId : options.FocusCueId;
        if (isDisabled || !options.EnableFocusAudio || string.IsNullOrWhiteSpace(effectiveCue))
        {
            cueId = string.Empty;
            minIntervalMsec = 0;
            return false;
        }

        cueId = effectiveCue;
        minIntervalMsec = options.FocusMinIntervalMsec;
        return true;
    }

    /// <summary>
    ///     根据全局配置与可选按钮级覆写解析点击音效键及限流间隔。
    /// </summary>
    /// <param name="options">UI 音效配置。</param>
    /// <param name="overrideCueId">可选按钮级点击音效键覆写。</param>
    /// <param name="cueId">输出可播放的音效键。</param>
    /// <param name="minIntervalMsec">输出对应的最小限流间隔（毫秒）。</param>
    /// <returns>存在有效点击音效键时返回 <see langword="true" />。</returns>
    internal static bool TryResolveClickCue(
        GodotUiAudioOptions options,
        string? overrideCueId,
        out string cueId,
        out ulong minIntervalMsec)
    {
        ArgumentNullException.ThrowIfNull(options);
        var effectiveCue = !string.IsNullOrWhiteSpace(overrideCueId) ? overrideCueId : options.ClickCueId;
        if (string.IsNullOrWhiteSpace(effectiveCue))
        {
            cueId = string.Empty;
            minIntervalMsec = 0;
            return false;
        }

        cueId = effectiveCue;
        minIntervalMsec = options.ClickMinIntervalMsec;
        return true;
    }

    /// <summary>
    ///     根据全局配置与可选按钮级覆写解析禁用按钮点击反馈音效键及限流间隔。
    /// </summary>
    /// <param name="options">UI 音效配置。</param>
    /// <param name="overrideCueId">可选按钮级禁用点击音效键覆写。</param>
    /// <param name="cueId">输出可播放的音效键。</param>
    /// <param name="minIntervalMsec">输出对应的最小限流间隔（毫秒）。</param>
    /// <returns>存在有效禁用反馈音效键时返回 <see langword="true" />。</returns>
    internal static bool TryResolveDisabledClickCue(
        GodotUiAudioOptions options,
        string? overrideCueId,
        out string cueId,
        out ulong minIntervalMsec)
    {
        ArgumentNullException.ThrowIfNull(options);
        var effectiveCue = !string.IsNullOrWhiteSpace(overrideCueId) ? overrideCueId : options.DisabledClickCueId;
        if (string.IsNullOrWhiteSpace(effectiveCue))
        {
            cueId = string.Empty;
            minIntervalMsec = 0;
            return false;
        }

        cueId = effectiveCue;
        minIntervalMsec = options.DisabledClickMinIntervalMsec;
        return true;
    }

    /// <summary>
    ///     创建弱引用音频服务调度委托：目标服务存活时执行播放回调，目标被回收后静默空操作（纯托管静态辅助，便于单元测试）。
    /// </summary>
    /// <typeparam name="TService">音频服务引用类型。</typeparam>
    /// <param name="service">要以弱引用持有的服务实例。</param>
    /// <param name="invoke">服务仍存活时的播放调用委托。</param>
    /// <returns>不延长 <paramref name="service" /> 生命周期的播放委托。</returns>
    internal static Action<string, ulong> CreateWeakTargetDispatcher<TService>(
        TService service,
        Action<TService, string, ulong> invoke)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(invoke);
        var weakRef = new WeakReference<TService>(service);
        return (cueId, minInterval) =>
        {
            if (weakRef.TryGetTarget(out var live))
            {
                invoke(live, cueId, minInterval);
            }
        };
    }

    /// <summary>
    ///     在根宿主 <c>_Input</c> 中检测鼠标左键点击处于禁用状态的悬停按钮并播放禁用反馈音效。
    /// </summary>
    /// <param name="inputEvent">当前输入事件。</param>
    /// <param name="viewport">当前视口。</param>
    /// <param name="audio">目标音频服务实例。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>命中禁用按钮并触发反馈时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent and Viewport GUI hover runtime.")]
    public static bool TryHandleDisabledButtonClick(
        InputEvent? inputEvent,
        Viewport? viewport,
        GodotAudioService? audio,
        GodotUiAudioOptions? options = null)
    {
        if (audio is null)
        {
            return false;
        }

        var resolved = options ?? DefaultOptions;
        return TryHandleDisabledButtonClick(
            inputEvent,
            viewport,
            CreateWeakServiceDispatcher(audio, resolved),
            resolved);
    }

    /// <summary>
    ///     使用自定义播放委托检测鼠标左键点击禁用按钮并播放反馈音效（支持按钮级禁用音效键覆写）。
    /// </summary>
    /// <param name="inputEvent">当前输入事件。</param>
    /// <param name="viewport">当前视口。</param>
    /// <param name="playCue">播放音效委托。</param>
    /// <param name="options">可选 UI 音效配置。</param>
    /// <returns>命中禁用按钮并触发反馈时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent and Viewport GUI hover runtime.")]
    public static bool TryHandleDisabledButtonClick(
        InputEvent? inputEvent,
        Viewport? viewport,
        Action<string, ulong> playCue,
        GodotUiAudioOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(playCue);
        if (inputEvent is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            return false;
        }

        if (viewport?.GuiGetHoveredControl() is not BaseButton { Disabled: true } hoveredButton)
        {
            return false;
        }

        var resolved = options ?? DefaultOptions;
        var overrideCue = ReadOptionalCueMeta(hoveredButton, resolved.DisabledClickCueMetaKey);
        if (!TryResolveDisabledClickCue(resolved, overrideCue, out var cueId, out var interval))
        {
            return false;
        }

        playCue(cueId, interval);
        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live GodotAudioService runtime.")]
    private static Action<string, ulong> CreateWeakServiceDispatcher(
        GodotAudioService audio,
        GodotUiAudioOptions options)
    {
        var voiceGroup = options.VoiceGroup;
        return CreateWeakTargetDispatcher(
            audio,
            (liveAudio, cueId, minInterval) =>
            {
                if (!GodotObject.IsInstanceValid(liveAudio))
                {
                    return;
                }

                liveAudio.PlayCue(cueId, new AudioCueOptions
                {
                    VoiceGroup = voiceGroup,
                    MinIntervalMsec = minInterval,
                });
            });
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot BaseButton signals and metadata.")]
    private static ButtonAudioBinding AttachButtonInternal(
        BaseButton button,
        Action<string, ulong> playCue,
        string? clickCueId,
        GodotUiButtonCueOverrides? overrides,
        GodotUiAudioOptions options)
    {
        var effectiveOverrides = MergeButtonOverrides(button, clickCueId, overrides, options);
        var hasCustomClick = !string.IsNullOrWhiteSpace(effectiveOverrides?.ClickCueId) &&
                             !string.Equals(effectiveOverrides.ClickCueId, options.ClickCueId, StringComparison.Ordinal);

        if (ActiveBindings.TryGetValue(button, out var existing) && existing.IsAttached)
        {
            if (hasCustomClick && !existing.HasCustomClickOverride)
            {
                existing.Dispose();
                ActiveBindings.Remove(button);
            }
            else
            {
                return existing;
            }
        }

        if (hasCustomClick && !button.HasMeta(options.CustomClickMetaKey))
        {
            button.SetMeta(options.CustomClickMetaKey, value: true);
        }

        var binding = new ButtonAudioBinding(button, playCue, options, effectiveOverrides, ownsCustomClickMeta: hasCustomClick);
        binding.Attach();
        ActiveBindings.AddOrUpdate(button, binding);
        return binding;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Node metadata.")]
    private static GodotUiButtonCueOverrides? MergeButtonOverrides(
        BaseButton button,
        string? clickCueId,
        GodotUiButtonCueOverrides? explicitOverrides,
        GodotUiAudioOptions options)
    {
        var click = !string.IsNullOrWhiteSpace(clickCueId)
            ? clickCueId
            : (explicitOverrides?.ClickCueId ?? ReadOptionalCueMeta(button, options.ClickCueMetaKey));
        var hover = explicitOverrides?.HoverCueId ?? ReadOptionalCueMeta(button, options.HoverCueMetaKey);
        var focus = explicitOverrides?.FocusCueId ?? ReadOptionalCueMeta(button, options.FocusCueMetaKey);
        var disabled = explicitOverrides?.DisabledClickCueId ?? ReadOptionalCueMeta(button, options.DisabledClickCueMetaKey);

        if (string.IsNullOrWhiteSpace(click) &&
            string.IsNullOrWhiteSpace(hover) &&
            string.IsNullOrWhiteSpace(focus) &&
            string.IsNullOrWhiteSpace(disabled))
        {
            return null;
        }

        return new GodotUiButtonCueOverrides
        {
            ClickCueId = click,
            HoverCueId = hover,
            FocusCueId = focus,
            DisabledClickCueId = disabled,
        };
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Node metadata.")]
    private static void SetOptionalCueMeta(BaseButton button, string metaKey, string? cueId)
    {
        if (string.IsNullOrWhiteSpace(cueId))
        {
            if (button.HasMeta(metaKey))
            {
                button.RemoveMeta(metaKey);
            }

            return;
        }

        button.SetMeta(metaKey, cueId);
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Node metadata.")]
    private static string? ReadOptionalCueMeta(BaseButton button, string metaKey)
    {
        if (!button.HasMeta(metaKey))
        {
            return null;
        }

        var value = button.GetMeta(metaKey);
        return value.VariantType == Variant.Type.String ? value.AsString() : null;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    private static void AttachRecursive(
        Node node,
        Action<string, ulong> playCue,
        GodotUiAudioOptions options,
        List<IDisposable>? handles)
    {
        if (node is BaseButton button)
        {
            var handle = AttachButtonInternal(button, playCue, clickCueId: null, overrides: null, options);
            handles?.Add(handle);
        }

        foreach (var child in node.GetChildren())
        {
            AttachRecursive(child, playCue, options, handles);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Binds and detaches live Godot BaseButton signals.")]
    private sealed class ButtonAudioBinding : IDisposable
    {
        private readonly WeakReference<BaseButton> _buttonRef;
        private readonly GodotUiAudioOptions _options;
        private readonly bool _ownsCustomClickMeta;
        private readonly UiButtonAudioBindingCore _core;

        public ButtonAudioBinding(
            BaseButton button,
            Action<string, ulong> playCue,
            GodotUiAudioOptions options,
            GodotUiButtonCueOverrides? overrides,
            bool ownsCustomClickMeta)
        {
            _buttonRef = new WeakReference<BaseButton>(button);
            _options = options;
            _ownsCustomClickMeta = ownsCustomClickMeta;
            HasCustomClickOverride = !string.IsNullOrWhiteSpace(overrides?.ClickCueId);
            _core = new UiButtonAudioBindingCore(CreateSignalHooks(), playCue, options, overrides);
        }

        private UiButtonSignalHooks CreateSignalHooks() => new()
        {
            SubscribeHover = handler => WithLiveButton(live => live.MouseEntered += handler),
            UnsubscribeHover = handler => WithLiveButton(live => live.MouseEntered -= handler),
            SubscribeFocus = handler => WithLiveButton(live => live.FocusEntered += handler),
            UnsubscribeFocus = handler => WithLiveButton(live => live.FocusEntered -= handler),
            SubscribePressed = handler => WithLiveButton(live => live.Pressed += handler),
            UnsubscribePressed = handler => WithLiveButton(live => live.Pressed -= handler),
            SubscribeTreeExiting = handler => WithLiveButton(live => live.TreeExiting += handler),
            UnsubscribeTreeExiting = handler => WithLiveButton(live => live.TreeExiting -= handler),
            IsDisabled = () => !TryGetLiveButton(out var live) || live.Disabled,
            HasExternalCustomClick = () => TryGetLiveButton(out var live) && live.HasMeta(_options.CustomClickMetaKey),
            IsQueuedForDeletion = () => !TryGetLiveButton(out var live) || live.IsQueuedForDeletion(),
            OnDetached = CleanupMetadataAndRegistry,
        };

        private void WithLiveButton(Action<BaseButton> action)
        {
            if (TryGetLiveButton(out var live))
            {
                action(live);
            }
        }

        public bool IsAttached => _core.IsAttached;

        public bool HasCustomClickOverride
        {
            get;
        }

        public void Attach()
        {
            if (TryGetLiveButton(out var live))
            {
                live.SetMeta(_options.BoundMetaKey, value: true);
            }

            _core.Attach();
        }

        public void Dispose() => _core.Dispose();

        private bool TryGetLiveButton([NotNullWhen(true)] out BaseButton? button)
        {
            if (_buttonRef.TryGetTarget(out var candidate) && GodotObject.IsInstanceValid(candidate))
            {
                button = candidate;
                return true;
            }

            button = null;
            return false;
        }

        private void CleanupMetadataAndRegistry()
        {
            if (!TryGetLiveButton(out var live))
            {
                return;
            }

            if (live.HasMeta(_options.BoundMetaKey))
            {
                live.RemoveMeta(_options.BoundMetaKey);
            }

            if (_ownsCustomClickMeta && live.HasMeta(_options.CustomClickMetaKey))
            {
                live.RemoveMeta(_options.CustomClickMetaKey);
            }

            ActiveBindings.Remove(live);
        }
    }

    private sealed class EmptyBindingScope : IDisposable
    {
        public static EmptyBindingScope Instance { get; } = new();

        public void Dispose()
        {
        }
    }

    private sealed class CompositeBindingScope(List<IDisposable> handles) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            for (var i = 0; i < handles.Count; i++)
            {
                handles[i].Dispose();
            }

            handles.Clear();
        }
    }
}
