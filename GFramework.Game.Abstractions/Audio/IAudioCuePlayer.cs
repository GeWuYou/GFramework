// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Audio;

/// <summary>
///     引擎无关的全局音频播放契约：供纯托管业务与模拟层按语义化标识触发音效、背景音乐与环境底噪，
///     而无需直接依赖特定引擎音频节点实现。
/// </summary>
public interface IAudioCuePlayer
{
    /// <summary>
    ///     获取当前主音频总线是否处于静音状态。
    /// </summary>
    bool IsMuted
    {
        get;
    }

    /// <summary>
    ///     检查指定语义标识的音效是否已注册到当前音频库。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <returns>已注册时返回 <see langword="true" />。</returns>
    bool HasSfx(string cueId);

    /// <summary>
    ///     播放一条指定标识的音效，并按需应用单次播放覆写选项。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="options">可选的单次播放覆写参数。</param>
    /// <returns>成功通过限流并准入播放时返回 <see langword="true" />。</returns>
    bool PlaySfx(string cueId, AudioCueOptions? options = null);

    /// <summary>
    ///     平滑切换到目标背景音乐音轨；传入 <see langword="null" /> 或未注册标识时淡出静音。
    /// </summary>
    /// <param name="trackId">目标背景音乐标识键。</param>
    /// <param name="targetGainDb">稳态分贝增益（dB）。</param>
    /// <param name="fadeSeconds">可选自定义淡入淡出时长（秒）。</param>
    void SetBgm(string? trackId, float targetGainDb = 0f, float? fadeSeconds = null);

    /// <summary>
    ///     平滑切换到目标环境底噪音轨；传入 <see langword="null" /> 或未注册标识时淡出静音。
    /// </summary>
    /// <param name="trackId">目标环境音标识键。</param>
    /// <param name="targetGainDb">稳态分贝增益（dB）。</param>
    void SetAmbient(string? trackId, float targetGainDb = 0f);

    /// <summary>
    ///     设置全局主总线静音状态。
    /// </summary>
    /// <param name="muted">是否静音。</param>
    void SetMuted(bool muted);
}
