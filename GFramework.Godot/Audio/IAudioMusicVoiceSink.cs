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
