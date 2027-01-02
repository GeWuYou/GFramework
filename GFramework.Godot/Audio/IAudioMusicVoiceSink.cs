// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     抽象双声道背景音乐交叉淡入淡出控制器对底层播放槽（0 / 1）的最小操作接口。
/// </summary>
public interface IAudioMusicVoiceSink
{
    /// <summary>
    ///     在指定播放槽启动目标音轨并设置初始分贝音量。
    /// </summary>
    /// <param name="slot">播放槽索引（<c>0</c> 或 <c>1</c>）。</param>
    /// <param name="trackId">音轨标识键。</param>
    /// <param name="initialVolumeDb">启动时的初始分贝音量（dB）。</param>
    void StartVoice(int slot, string trackId, float initialVolumeDb);

    /// <summary>
    ///     在指定播放槽从给定秒数定位启动目标音轨并设置初始分贝音量（默认接口方法回退至从头启动，保持既有实现二进制兼容）。
    /// </summary>
    /// <param name="slot">播放槽索引（<c>0</c> 或 <c>1</c>）。</param>
    /// <param name="trackId">音轨标识键。</param>
    /// <param name="initialVolumeDb">启动时的初始分贝音量（dB）。</param>
    /// <param name="seekSeconds">起始播放定位（秒，非负有限值生效）。</param>
    void StartVoice(int slot, string trackId, float initialVolumeDb, float seekSeconds) =>
        StartVoice(slot, trackId, initialVolumeDb);

    /// <summary>
    ///     读取指定播放槽的当前播放位置（秒）；未播放或未实现定位探测时返回 <c>0f</c>。
    /// </summary>
    /// <param name="slot">播放槽索引（<c>0</c> 或 <c>1</c>）。</param>
    /// <returns>当前播放进度（秒）。</returns>
    float GetVoicePlaybackPosition(int slot) => 0f;

    /// <summary>
    ///     查询指定已注册音轨的总时长（秒）；未知或未注册时返回 <c>0f</c>。
    /// </summary>
    /// <param name="trackId">音轨标识键。</param>
    /// <returns>音轨总时长（秒）。</returns>
    float GetTrackLengthSeconds(string trackId) => 0f;

    /// <summary>
    ///     更新指定播放槽的当前分贝音量。
    /// </summary>
    /// <param name="slot">播放槽索引（<c>0</c> 或 <c>1</c>）。</param>
    /// <param name="volumeDb">目标分贝音量（dB）。</param>
    void SetVoiceVolumeDb(int slot, float volumeDb);

    /// <summary>
    ///     停止并清空指定播放槽。
    /// </summary>
    /// <param name="slot">播放槽索引（<c>0</c> 或 <c>1</c>）。</param>
    void StopVoice(int slot);
}
