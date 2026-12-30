// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     控制 <see cref="GodotAudioService" /> 播放 BGM 或环境音轨时，调用方分贝增益参数与清单定义基准增益的合成方式。
/// </summary>
public enum AudioTrackGainMode
{
    /// <summary>
    ///     相对清单定义叠加（默认）：将调用方增益偏移叠加到清单 <see cref="AudioTrackDefinition.GainDb" /> 之上
    ///     （<c>effectiveGainDb = callerGainDb + definition.GainDb</c>）。
    /// </summary>
    RelativeToDefinition = 0,

    /// <summary>
    ///     绝对覆盖：直接使用调用方传入的目标分贝增益，忽略清单 <see cref="AudioTrackDefinition.GainDb" />。
    /// </summary>
    AbsoluteOverride = 1,
}
