// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音效清单目录与确定性无连续重复变体选择器：负责解析 <c>audio_manifest.json</c>、
///     存储每条音效的默认播放策略，并为多变体音效提供可复现的洗牌索引选择。
/// </summary>
public sealed class AudioCueCatalog
{
    private const uint FallbackSeed = 0x2468ACE1u;
    private readonly Dictionary<string, AudioCueDefinition> _definitions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _lastVariantIndex = new(StringComparer.Ordinal);
    private readonly uint _initialSeed;
    private uint _rngState;

    /// <summary>
    ///     使用可选确定性随机种子初始化音效清单目录。
    /// </summary>
    /// <param name="seed">变体选择器的非零随机种子；传 0 时回退至内置种子。</param>
    public AudioCueCatalog(uint seed = FallbackSeed)
    {
        _initialSeed = seed == 0u ? FallbackSeed : seed;
        _rngState = _initialSeed;
    }

    /// <summary>
    ///     获取已注册音效定义数量。
    /// </summary>
    public int Count => _definitions.Count;

    /// <summary>
    ///     获取清单声明的统一采样率（Hz）；未从清单加载时为 <c>0</c>。
    /// </summary>
    public int SampleRate
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前已注册的全部音效定义枚举。
    /// </summary>
    public IEnumerable<AudioCueDefinition> Definitions => _definitions.Values;

    /// <summary>
    ///     从 JSON 文本解析并构建一个新的 <see cref="AudioCueCatalog" /> 实例。
    /// </summary>
    /// <param name="json">符合音频清单 schema v1 的 JSON 字符串。</param>
    /// <param name="seed">可选变体选择器种子。</param>
    /// <returns>包含清单内所有音效定义的目录实例。</returns>
    /// <exception cref="ArgumentException">JSON 空白或缺少合法字段时抛出。</exception>
    /// <exception cref="JsonException">JSON 语法非法时抛出。</exception>
    public static AudioCueCatalog LoadFromJson(string json, uint seed = FallbackSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var catalog = new AudioCueCatalog(seed);
        _ = catalog.MergeJson(json);
        return catalog;
    }

    /// <summary>
    ///     将 JSON 清单内容合并注册到当前目录中；重复的 <c>cueId</c> 将覆盖旧定义。
    /// </summary>
    /// <param name="json">清单 JSON 文本。</param>
    /// <returns>本次调用解析并合并的音效定义列表。</returns>
    /// <exception cref="ArgumentException">JSON 为空、schema 版本不受支持或条目非法时抛出。</exception>
    public IReadOnlyList<AudioCueDefinition> MergeJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Audio manifest root must be a JSON object.", nameof(json));
        }

        if (!root.TryGetProperty("schemaVersion", out var versionProp) ||
            versionProp.ValueKind != JsonValueKind.Number ||
            !versionProp.TryGetInt32(out var schemaVersion))
        {
            throw new ArgumentException("Audio manifest requires an integer 'schemaVersion' property.", nameof(json));
        }

        if (schemaVersion != 1)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Unsupported audio manifest schemaVersion: {schemaVersion}."),
                nameof(json));
        }

        if (root.TryGetProperty("sampleRate", out var rateProp) && rateProp.ValueKind == JsonValueKind.Number)
        {
            SampleRate = rateProp.GetInt32();
        }

        if (!root.TryGetProperty("cues", out var cuesElement) || cuesElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Audio manifest requires a 'cues' array.", nameof(json));
        }

        var merged = new List<AudioCueDefinition>();
        foreach (var item in cuesElement.EnumerateArray())
        {
            var definition = ParseCueElement(item, nameof(json));
            Register(definition);
            merged.Add(definition);
        }

        return merged;
    }

    /// <summary>
    ///     以代码方式注册或更新一条音效定义。
    /// </summary>
    /// <param name="definition">音效定义对象。</param>
    /// <exception cref="ArgumentNullException"><paramref name="definition" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">音效标识空白时抛出。</exception>
    public void Register(AudioCueDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.CueId))
        {
            throw new ArgumentException("AudioCueDefinition.CueId cannot be null or whitespace.", nameof(definition));
        }

        _definitions[definition.CueId] = definition;
    }

    /// <summary>
    ///     尝试按标识获取音效定义。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="definition">命中时输出对应定义。</param>
    /// <returns>存在该定义时返回 <see langword="true" />。</returns>
    public bool TryGetDefinition(string cueId, [NotNullWhen(true)] out AudioCueDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(cueId))
        {
            definition = null;
            return false;
        }

        return _definitions.TryGetValue(cueId, out definition);
    }

    /// <summary>
    ///     为指定音效选择一个确定性变体下标；当 <paramref name="variantCount" /> 大于 1 时避免连续两次选中同一变体。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="variantCount">可用变体总数。</param>
    /// <returns>选中的零基变体下标。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="variantCount" /> 小于等于 0 时抛出。</exception>
    public int SelectNextVariantIndex(string cueId, int variantCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(variantCount);
        if (variantCount == 1)
        {
            _lastVariantIndex[cueId] = 0;
            return 0;
        }

        var next = (int)(NextUInt() % (uint)variantCount);
        if (_lastVariantIndex.TryGetValue(cueId, out var last) && next == last)
        {
            next = (next + 1) % variantCount;
        }

        _lastVariantIndex[cueId] = next;
        return next;
    }

    /// <summary>
    ///     将变体选择历史与随机数发生器重置为初始状态。
    /// </summary>
    public void ResetSelectionState()
    {
        _lastVariantIndex.Clear();
        _rngState = _initialSeed;
    }

    private uint NextUInt()
    {
        _rngState ^= _rngState << 13;
        _rngState ^= _rngState >> 17;
        _rngState ^= _rngState << 5;
        return _rngState;
    }

    private static AudioCueDefinition ParseCueElement(JsonElement item, string paramName)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Each cue entry in audio manifest must be a JSON object.", paramName);
        }

        var cueId = ReadString(item, "cueId");
        if (string.IsNullOrWhiteSpace(cueId))
        {
            throw new ArgumentException("Audio manifest cue entry is missing a non-empty 'cueId'.", paramName);
        }

        var variants = new List<string>();
        if (item.TryGetProperty("variants", out var variantsProp) && variantsProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var v in variantsProp.EnumerateArray())
            {
                if (v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                {
                    variants.Add(v.GetString()!);
                }
            }
        }

        return new AudioCueDefinition
        {
            CueId = cueId,
            Category = ReadString(item, "category") ?? "impact",
            Loop = ReadBool(item, "loop"),
            VariantPaths = variants,
            VoiceGroup = ReadString(item, "voiceGroup") ?? AudioVoiceGroups.Combat,
            Priority = ReadInt(item, "priority"),
            MinIntervalMsec = ReadUlong(item, "minIntervalMsec"),
            MaxConcurrentSameCue = ReadInt(item, "maxConcurrentSameCue"),
            GainDb = ReadFloat(item, "gainDb"),
            PitchJitter = ReadFloat(item, "pitchJitter"),
            VolumeJitterDb = ReadFloat(item, "volumeJitterDb"),
            BusOverride = ReadString(item, "bus"),
        };
    }

    private static string? ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static bool ReadBool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var prop) &&
               (prop.ValueKind == JsonValueKind.True || prop.ValueKind == JsonValueKind.False) &&
               prop.GetBoolean();
    }

    private static int ReadInt(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.Number
            ? prop.GetInt32()
            : 0;
    }

    private static ulong ReadUlong(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.Number && prop.TryGetUInt64(out var val)
            ? val
            : 0UL;
    }

    private static float ReadFloat(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.Number
            ? (float)prop.GetDouble()
            : 0f;
    }
}
