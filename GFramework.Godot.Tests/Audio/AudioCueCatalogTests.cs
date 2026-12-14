// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Game.Abstractions.Audio;
using GFramework.Godot.Audio;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 <see cref="AudioCueCatalog" /> 的 JSON 清单解析、字段校验与无连续重复变体选择行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AudioCueCatalogTests
{
    private const string SampleManifestJson = """
        {
          "schemaVersion": 1,
          "sampleRate": 24000,
          "cues": [
            {
              "cueId": "WeaponFire",
              "category": "impact",
              "loop": false,
              "variants": [
                "res://assets/audio/sfx/WeaponFire.wav",
                "res://assets/audio/sfx/WeaponFire_2.wav",
                "res://assets/audio/sfx/WeaponFire_3.wav"
              ],
              "voiceGroup": "Combat",
              "priority": 2,
              "minIntervalMsec": 55,
              "maxConcurrentSameCue": 3,
              "gainDb": -2.5,
              "pitchJitter": 0.06,
              "volumeJitterDb": 1.1,
              "bus": "SFX"
            }
          ]
        }
        """;

    /// <summary>
    ///     验证合法清单 JSON 被正确解析为音效定义，且多变体选择避免连续重复。
    /// </summary>
    [Test]
    public void LoadFromJson_AndSelectNextVariantIndex_Should_ParseAndAvoidConsecutiveRepeats()
    {
        var catalog = AudioCueCatalog.LoadFromJson(SampleManifestJson, seed: 0x11223344u);

        Assert.Multiple(() =>
        {
            Assert.That(catalog.SampleRate, Is.EqualTo(24000));
            Assert.That(catalog.Count, Is.EqualTo(1));
            Assert.That(catalog.TryGetDefinition("WeaponFire", out var def), Is.True);
            Assert.That(def!.VariantPaths, Has.Count.EqualTo(3));
            Assert.That(def.MinIntervalMsec, Is.EqualTo(55UL));
            Assert.That(def.MaxConcurrentSameCue, Is.EqualTo(3));
            Assert.That(def.BusOverride, Is.EqualTo("SFX"));
        });

        var previous = -1;
        for (var i = 0; i < 40; i++)
        {
            var next = catalog.SelectNextVariantIndex("WeaponFire", 3);
            Assert.That(next, Is.InRange(0, 2));
            Assert.That(next, Is.Not.EqualTo(previous));
            previous = next;
        }

        Assert.That(catalog.SelectNextVariantIndex("Single", 1), Is.EqualTo(0));
    }

    /// <summary>
    ///     验证不支持或缺失的 schema 版本、缺失 cues 数组或缺失 cueId 被拒绝。
    /// </summary>
    [Test]
    public void LoadFromJson_Should_RejectMalformedManifest()
    {
        Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":2,"cues":[]}"""));
        Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":"2","cues":[]}"""));
        Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":null,"cues":[]}"""));
        Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"cues":[]}"""));
        Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":1}"""));
        Assert.Throws<ArgumentException>(() => AudioCueCatalog.LoadFromJson("""{"schemaVersion":1,"cues":[{}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AudioCueCatalog().SelectNextVariantIndex("x", 0));
    }

    /// <summary>
    ///     验证单变体选择也会记录历史，以便后续扩展为多变体时避免连续重复。
    /// </summary>
    [Test]
    public void SelectNextVariantIndex_Should_RecordHistoryForSingleVariant()
    {
        var catalog = new AudioCueCatalog(2u);
        var first = catalog.SelectNextVariantIndex("ExpandingCue", 1);
        var second = catalog.SelectNextVariantIndex("ExpandingCue", 2);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(0));
            Assert.That(second, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证多次调用 <see cref="AudioCueCatalog.MergeJson" /> 仅返回本次增量解析的条目。
    /// </summary>
    [Test]
    public void MergeJson_Should_ReturnOnlyEntriesFromCurrentManifest()
    {
        var catalog = AudioCueCatalog.LoadFromJson(SampleManifestJson);
        var second = catalog.MergeJson("""
            {
              "schemaVersion": 1,
              "sampleRate": 24000,
              "cues": [
                {
                  "cueId": "UiConfirm",
                  "category": "ui",
                  "variants": ["res://assets/audio/sfx/UiConfirm.wav"]
                }
              ]
            }
            """);

        Assert.Multiple(() =>
        {
            Assert.That(catalog.Count, Is.EqualTo(2));
            Assert.That(second, Has.Count.EqualTo(1));
            Assert.That(second[0].CueId, Is.EqualTo("UiConfirm"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotAudioService" /> 的新旧 <c>PlaySfx</c> / <c>PlayCue</c> / <see cref="IAudioCuePlayer" /> 重载在单参数与多参数调用下无歧义。
    /// </summary>
    [Test]
    public void GodotAudioService_Overloads_Should_ResolveUnambiguously()
    {
        static void CompileGuard(GodotAudioService service)
        {
            _ = service.PlaySfx("legacy");
            _ = service.PlayCue("manifest");
            _ = service.PlayCue("manifest", -2.5f);
            _ = service.PlayCue("manifest", new AudioCueOptions { GainDb = -1f, Pan = 0.25f });
            _ = ((IAudioCuePlayer)service).PlaySfx("contract");
        }

        var admitted = new AudioCueAdmittedEventArgs("manifest", AudioVoiceGroups.Combat, 0, -2f, 1f, playbackSuppressed: false, pan: -0.5f);
        Assert.Multiple(() =>
        {
            Assert.That((Action<GodotAudioService>)CompileGuard, Is.Not.Null);
            Assert.That(admitted.Pan, Is.EqualTo(-0.5f));
        });
    }
}
