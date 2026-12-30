// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     配置 <see cref="GodotUiAudioBinder" /> 的默认 UI 音效键名、限流间隔、声道组与节点元数据标记键。
/// </summary>
public sealed class GodotUiAudioOptions
{
    /// <summary>
    ///     获取或设置默认按钮悬停音效键，默认 <c>"ui.hover"</c>。
    /// </summary>
    public string HoverCueId { get; set; } = "ui.hover";

    /// <summary>
    ///     获取或设置默认控件获得焦点（<see cref="Control.FocusEntered" />）时的音效键，默认 <c>"ui.focus"</c>。
    /// </summary>
    public string FocusCueId { get; set; } = "ui.focus";

    /// <summary>
    ///     获取或设置是否启用控件获得焦点音效，默认 <see langword="true" />。
    /// </summary>
    public bool EnableFocusAudio { get; set; } = true;

    /// <summary>
    ///     获取或设置默认按钮点击音效键，默认 <c>"ui.click"</c>。
    /// </summary>
    public string ClickCueId { get; set; } = "ui.click";

    /// <summary>
    ///     获取或设置禁用按钮被点击时的提示音效键，默认 <c>"ui.disabled"</c>。
    /// </summary>
    public string DisabledClickCueId { get; set; } = "ui.disabled";

    /// <summary>
    ///     获取或设置 UI 音效使用的声道组名称，默认 <see cref="AudioVoiceGroups.Interface" />。
    /// </summary>
    public string VoiceGroup { get; set; } = AudioVoiceGroups.Interface;

    /// <summary>
    ///     获取或设置悬停音效的最小限流间隔（毫秒），默认 <c>70</c>。
    /// </summary>
    public ulong HoverMinIntervalMsec { get; set; } = 70;

    /// <summary>
    ///     获取或设置焦点音效的最小限流间隔（毫秒），默认 <c>70</c>。
    /// </summary>
    public ulong FocusMinIntervalMsec { get; set; } = 70;

    /// <summary>
    ///     获取或设置点击音效的最小限流间隔（毫秒），默认 <c>45</c>。
    /// </summary>
    public ulong ClickMinIntervalMsec { get; set; } = 45;

    /// <summary>
    ///     获取或设置禁用按钮点击音效的最小限流间隔（毫秒），默认 <c>120</c>。
    /// </summary>
    public ulong DisabledClickMinIntervalMsec { get; set; } = 120;

    /// <summary>
    ///     获取或设置防止重复绑定信号的节点元数据键，默认 <c>"_gf_audio_bound"</c>。
    /// </summary>
    public string BoundMetaKey { get; set; } = "_gf_audio_bound";

    /// <summary>
    ///     获取或设置标识按钮拥有自定义点击音效的节点元数据键，默认 <c>"_gf_custom_audio_click"</c>。
    /// </summary>
    public string CustomClickMetaKey { get; set; } = "_gf_custom_audio_click";

    /// <summary>
    ///     获取或设置在按钮触发 <see cref="Node.TreeExiting" /> 时是否自动解绑所有信号处理器并清理绑定标记，默认 <see langword="true" />。
    ///     设为 <see langword="false" /> 时仅在按钮标记为待释放（<c>Node.IsQueuedForDeletion</c>）或显式调用
    ///     <see cref="GodotUiAudioBinder.DetachButton" /> / <see cref="IDisposable.Dispose" /> 时解绑。
    /// </summary>
    public bool AutoDetachOnTreeExiting { get; set; } = true;

    /// <summary>
    ///     获取或设置按钮级自定义点击音效键的节点元数据键，默认 <c>"_gf_audio_click_cue"</c>。
    /// </summary>
    public string ClickCueMetaKey { get; set; } = "_gf_audio_click_cue";

    /// <summary>
    ///     获取或设置按钮级自定义悬停音效键的节点元数据键，默认 <c>"_gf_audio_hover_cue"</c>。
    /// </summary>
    public string HoverCueMetaKey { get; set; } = "_gf_audio_hover_cue";

    /// <summary>
    ///     获取或设置按钮级自定义焦点音效键的节点元数据键，默认 <c>"_gf_audio_focus_cue"</c>。
    /// </summary>
    public string FocusCueMetaKey { get; set; } = "_gf_audio_focus_cue";

    /// <summary>
    ///     获取或设置按钮级自定义禁用点击音效键的节点元数据键，默认 <c>"_gf_audio_disabled_cue"</c>。
    /// </summary>
    public string DisabledClickCueMetaKey { get; set; } = "_gf_audio_disabled_cue";
}
