// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     递归为 Godot UI 节点树中的 <see cref="BaseButton" /> 幂等绑定悬停、焦点进入（<see cref="Control.FocusEntered" />）与默认点击音效，
///     并支持保留自定义点击音效标记及处理禁用按钮点击反馈。
/// </summary>
public static class GodotUiAudioBinder
{
    private static readonly GodotUiAudioOptions DefaultOptions = new();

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
    ///     递归为节点树中的所有 <see cref="BaseButton" /> 幂等绑定悬停与默认点击音效。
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
        AttachTree(
            root,
            (cueId, minInterval) => audio.PlayCue(cueId, new AudioCueOptions
            {
                VoiceGroup = resolved.VoiceGroup,
                MinIntervalMsec = minInterval,
            }),
            resolved);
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
        AttachRecursive(root, playCue, options ?? DefaultOptions);
    }

    /// <summary>
    ///     为单个按钮幂等绑定悬停与可选点击音效（传入非默认 <paramref name="clickCueId" /> 时自动标记自定义点击）。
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
        AttachButton(
            button,
            (cueId, minInterval) => audio.PlayCue(cueId, new AudioCueOptions
            {
                VoiceGroup = resolved.VoiceGroup,
                MinIntervalMsec = minInterval,
            }),
            clickCueId,
            resolved);
    }

    /// <summary>
    ///     使用自定义播放委托为单个按钮幂等绑定悬停与点击音效。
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

        var resolved = options ?? DefaultOptions;
        var effectiveClickCue = string.IsNullOrWhiteSpace(clickCueId) ? resolved.ClickCueId : clickCueId;
        var isCustomClick = !string.Equals(effectiveClickCue, resolved.ClickCueId, StringComparison.Ordinal);
        if (isCustomClick && !button.HasMeta(resolved.CustomClickMetaKey))
        {
            button.SetMeta(resolved.CustomClickMetaKey, value: true);
            button.Pressed += () => playCue(effectiveClickCue, resolved.ClickMinIntervalMsec);
        }

        if (button.HasMeta(resolved.BoundMetaKey))
        {
            return;
        }

        button.SetMeta(resolved.BoundMetaKey, value: true);
        button.MouseEntered += () =>
        {
            if (TryResolveHoverCue(resolved, button.Disabled, out var hoverCue, out var hoverInterval))
            {
                playCue(hoverCue, hoverInterval);
            }
        };
        button.FocusEntered += () =>
        {
            if (TryResolveFocusCue(resolved, button.Disabled, out var focusCue, out var focusInterval))
            {
                playCue(focusCue, focusInterval);
            }
        };
        if (!isCustomClick && !string.IsNullOrWhiteSpace(effectiveClickCue))
        {
            button.Pressed += () =>
            {
                if (!button.HasMeta(resolved.CustomClickMetaKey))
                {
                    playCue(effectiveClickCue, resolved.ClickMinIntervalMsec);
                }
            };
        }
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
        out ulong minIntervalMsec)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (isDisabled || string.IsNullOrWhiteSpace(options.HoverCueId))
        {
            cueId = string.Empty;
            minIntervalMsec = 0;
            return false;
        }

        cueId = options.HoverCueId;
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
        out ulong minIntervalMsec)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (isDisabled || !options.EnableFocusAudio || string.IsNullOrWhiteSpace(options.FocusCueId))
        {
            cueId = string.Empty;
            minIntervalMsec = 0;
            return false;
        }

        cueId = options.FocusCueId;
        minIntervalMsec = options.FocusMinIntervalMsec;
        return true;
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
            (cueId, minInterval) => audio.PlayCue(cueId, new AudioCueOptions
            {
                VoiceGroup = resolved.VoiceGroup,
                MinIntervalMsec = minInterval,
            }),
            resolved);
    }

    /// <summary>
    ///     使用自定义播放委托检测鼠标左键点击禁用按钮并播放反馈音效。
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

        if (viewport?.GuiGetHoveredControl() is not BaseButton { Disabled: true })
        {
            return false;
        }

        var resolved = options ?? DefaultOptions;
        if (string.IsNullOrWhiteSpace(resolved.DisabledClickCueId))
        {
            return false;
        }

        playCue(resolved.DisabledClickCueId, resolved.DisabledClickMinIntervalMsec);
        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot scene tree and BaseButton signals.")]
    private static void AttachRecursive(Node node, Action<string, ulong> playCue, GodotUiAudioOptions options)
    {
        if (node is BaseButton button)
        {
            AttachButton(button, playCue, clickCueId: null, options);
        }

        foreach (var child in node.GetChildren())
        {
            AttachRecursive(child, playCue, options);
        }
    }
}
