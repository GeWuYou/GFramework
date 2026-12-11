// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     抽象单声道环境音铺底淡入淡出控制器对底层播放器的最小操作接口。
/// </summary>
public interface IAudioAmbientVoiceSink
{
    /// <summary>
    ///     启动指定环境音轨并应用初始分贝音量。
    /// </summary>
    /// <param name="trackId">环境音轨标识键。</param>
    /// <param name="initialVolumeDb">初始分贝音量（dB）。</param>
    void StartAmbient(string trackId, float initialVolumeDb);

    /// <summary>
    ///     更新环境音播放器的当前分贝音量。
    /// </summary>
    /// <param name="volumeDb">目标分贝音量（dB）。</param>
    void SetAmbientVolumeDb(float volumeDb);

    /// <summary>
    ///     停止并清空当前环境音播放器。
    /// </summary>
    void StopAmbient();
}
