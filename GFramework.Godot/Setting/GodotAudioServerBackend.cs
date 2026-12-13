// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Setting;

/// <summary>
///     基于 Godot 原生 <see cref="AudioServer" /> 的默认音频总线后端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes Godot AudioServer in live Godot runtime.")]
internal sealed class GodotAudioServerBackend : IGodotAudioBackend
{
    /// <inheritdoc />
    public int GetBusIndex(string busName)
    {
        return AudioServer.GetBusIndex(busName);
    }

    /// <inheritdoc />
    public void SetBusVolumeDb(int busIndex, float volumeDb)
    {
        AudioServer.SetBusVolumeDb(busIndex, volumeDb);
    }

    /// <inheritdoc />
    public bool IsBusMute(int busIndex)
    {
        return AudioServer.IsBusMute(busIndex);
    }

    /// <inheritdoc />
    public void SetBusMute(int busIndex, bool mute)
    {
        AudioServer.SetBusMute(busIndex, mute);
    }
}
