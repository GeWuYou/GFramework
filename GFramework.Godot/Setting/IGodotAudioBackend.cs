// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Setting;

/// <summary>
///     定义 <see cref="GodotAudioSettings" /> 依赖的最小音频总线后端能力，
///     以便在无原生 Godot 引擎的单元测试中验证多总线映射、基准增益偏移与静音阈值逻辑。
/// </summary>
internal interface IGodotAudioBackend
{
    /// <summary>
    ///     根据总线名称查询 Godot 音频总线索引；未找到时返回负值。
    /// </summary>
    /// <param name="busName">音频总线名称。</param>
    /// <returns>总线索引，不存在时返回 <c>-1</c>。</returns>
    int GetBusIndex(string busName);

    /// <summary>
    ///     设置指定索引音频总线的分贝音量。
    /// </summary>
    /// <param name="busIndex">有效总线索引。</param>
    /// <param name="volumeDb">目标分贝值（dB）。</param>
    void SetBusVolumeDb(int busIndex, float volumeDb);

    /// <summary>
    ///     查询指定索引音频总线当前是否处于静音状态。
    /// </summary>
    /// <param name="busIndex">有效总线索引。</param>
    /// <returns>处于静音状态时返回 <see langword="true" />。</returns>
    bool IsBusMute(int busIndex);

    /// <summary>
    ///     设置指定索引音频总线的静音状态。
    /// </summary>
    /// <param name="busIndex">有效总线索引。</param>
    /// <param name="mute">是否静音该总线。</param>
    void SetBusMute(int busIndex, bool mute);
}
