// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Godot.Audio;

/// <summary>
///     表示一次 <see cref="AudioCueCatalog.MergeManifestJson" /> 调用增量解析并合并的音效（<c>cues</c>）、
///     背景音乐（<c>bgm</c>）与环境音（<c>ambient</c>）条目集合。
/// </summary>
/// <param name="Cues">本次清单中解析的音效条目列表。</param>
/// <param name="BgmTracks">本次清单中解析的背景音乐音轨列表。</param>
/// <param name="AmbientTracks">本次清单中解析的环境音轨列表。</param>
public sealed record AudioManifestMergeResult(
    IReadOnlyList<AudioCueDefinition> Cues,
    IReadOnlyList<AudioTrackDefinition> BgmTracks,
    IReadOnlyList<AudioTrackDefinition> AmbientTracks);
