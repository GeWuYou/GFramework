// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;

namespace GFramework.Godot.SourceGenerators.Diagnostics;

/// <summary>
///     基于标准音频清单（<c>*audio_manifest*.json</c>）元数据生成的相关诊断。
/// </summary>
public static class GodotAudioDiagnostics
{
    /// <summary>
    ///     同一音频分区内多个音效或音轨标识规范化为同一 C# 标识符时自动附加稳定数字后缀。
    /// </summary>
    public static readonly DiagnosticDescriptor AudioCueIdentifierCollision = new(
        "GF_GodotAudio_001",
        "Generated audio cue identifier collision",
        "Audio identifier '{0}' in section '{1}' collides with another generated identifier '{2}'; a stable numeric suffix was appended",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
