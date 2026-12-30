// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音效清单目录与确定性无连续重复变体选择器：负责解析 <c>audio_manifest.json</c> 中的 <c>cues</c>、
///     <c>bgm</c> 与 <c>ambient</c> 分区，存储默认播放策略，并为多变体音效提供可复现的洗牌索引选择。
/// </summary>
public sealed class AudioCueCatalog
{
    private const uint FallbackSeed = 0x2468ACE1u;
    private readonly Dictionary<string, AudioCueDefinition> _definitions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioTrackDefinition> _bgmDefinitions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioTrackDefinition> _ambientDefinitions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _lastVariantIndex = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _prefixVoiceGroupRules = new(StringComparer.Ordinal);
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
    ///     获取已注册背景音乐（<c>bgm</c>）定义数量。
    /// </summary>
    public int BgmCount => _bgmDefinitions.Count;

    /// <summary>
    ///     获取已注册环境音（<c>ambient</c>）定义数量。
    /// </summary>
    public int AmbientCount => _ambientDefinitions.Count;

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
    ///     获取当前已注册的全部背景音乐定义枚举。
    /// </summary>
    public IEnumerable<AudioTrackDefinition> BgmDefinitions => _bgmDefinitions.Values;

    /// <summary>
    ///     获取当前已注册的全部环境音定义枚举。
    /// </summary>
    public IEnumerable<AudioTrackDefinition> AmbientDefinitions => _ambientDefinitions.Values;

    /// <summary>
    ///     获取当前已注册的音效前缀声道组路由规则只读视图。
    /// </summary>
    public IReadOnlyDictionary<string, string> PrefixVoiceGroupRules => _prefixVoiceGroupRules;

    /// <summary>
    ///     注册或更新一条基于音效标识前缀的声道组路由规则（多条规则同时命中时按最长前缀优先）。
    /// </summary>
    /// <param name="prefix">非空音效标识前缀（如 <c>"ui."</c>、<c>"combat.boss."</c>）。</param>
    /// <param name="voiceGroup">目标声道组名称。</param>
    /// <exception cref="ArgumentException"><paramref name="prefix" /> 或 <paramref name="voiceGroup" /> 为空白时抛出。</exception>
    public void RegisterPrefixVoiceGroupRule(string prefix, string voiceGroup)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(voiceGroup);
        _prefixVoiceGroupRules[prefix] = voiceGroup.Trim();
    }

    /// <summary>
    ///     移除指定前缀对应的声道组路由规则。
    /// </summary>
    /// <param name="prefix">音效标识前缀。</param>
    /// <returns>成功移除既有规则返回 <see langword="true" />。</returns>
    public bool RemovePrefixVoiceGroupRule(string prefix)
    {
        return !string.IsNullOrWhiteSpace(prefix) && _prefixVoiceGroupRules.Remove(prefix);
    }

    /// <summary>
    ///     清空全部已注册的前缀声道组路由规则。
    /// </summary>
    public void ClearPrefixVoiceGroupRules() => _prefixVoiceGroupRules.Clear();

    /// <summary>
    ///     根据已注册的前缀规则为给定音效标识解析声道组（多规则命中时最长前缀胜出）。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="voiceGroup">命中时输出目标声道组名称。</param>
    /// <returns>命中任意前缀规则时返回 <see langword="true" />。</returns>
    public bool TryResolvePrefixVoiceGroup(string cueId, [NotNullWhen(true)] out string? voiceGroup)
    {
        voiceGroup = null;
        if (string.IsNullOrWhiteSpace(cueId) || _prefixVoiceGroupRules.Count == 0)
        {
            return false;
        }

        var bestLength = -1;
        string? bestGroup = null;
        foreach (var pair in _prefixVoiceGroupRules)
        {
            if (cueId.StartsWith(pair.Key, StringComparison.Ordinal) && pair.Key.Length > bestLength)
            {
                bestLength = pair.Key.Length;
                bestGroup = pair.Value;
            }
        }

        if (bestGroup is null)
        {
            return false;
        }

        voiceGroup = bestGroup;
        return true;
    }

    /// <summary>
    ///     按“已注册音效定义 &gt; 最长匹配前缀规则 &gt; 回退声道组”的优先级解析音效的目标声道组。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="fallbackVoiceGroup">均未命中时的默认声道组。</param>
    /// <returns>解析后的声道组名称。</returns>
    public string ResolveVoiceGroup(string cueId, string fallbackVoiceGroup = AudioVoiceGroups.Interface)
    {
        if (TryGetDefinition(cueId, out var def) && !string.IsNullOrWhiteSpace(def.VoiceGroup))
        {
            return def.VoiceGroup;
        }

        if (TryResolvePrefixVoiceGroup(cueId, out var prefixGroup))
        {
            return prefixGroup;
        }

        return fallbackVoiceGroup;
    }

    /// <summary>
    ///     从 JSON 文本解析并构建一个新的 <see cref="AudioCueCatalog" /> 实例。
    /// </summary>
    /// <param name="json">符合音频清单 schema v1 的 JSON 字符串。</param>
    /// <param name="seed">可选变体选择器种子。</param>
    /// <returns>包含清单内所有音效与音轨定义的目录实例。</returns>
    /// <exception cref="ArgumentException">JSON 空白或缺少合法字段时抛出。</exception>
    /// <exception cref="JsonException">JSON 语法非法时抛出。</exception>
    public static AudioCueCatalog LoadFromJson(string json, uint seed = FallbackSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var catalog = new AudioCueCatalog(seed);
        _ = catalog.MergeManifestJson(json);
        return catalog;
    }

    /// <summary>
    ///     将 JSON 清单内容合并注册到当前目录中（支持 <c>cues</c>、<c>bgm</c> 与 <c>ambient</c> 分区），
    ///     并返回本次调用增量解析的音效定义列表。
    /// </summary>
    /// <param name="json">清单 JSON 文本。</param>
    /// <returns>本次调用解析并合并的音效定义列表。</returns>
    /// <exception cref="ArgumentException">JSON 为空、schema 版本不受支持或条目非法时抛出。</exception>
    public IReadOnlyList<AudioCueDefinition> MergeJson(string json) => MergeManifestJson(json).Cues;

    /// <summary>
    ///     将 JSON 清单内容合并注册到当前目录中（支持 <c>cues</c>、<c>bgm</c> 与 <c>ambient</c> 分区），
    ///     并返回包含三类增量解析条目的结构化结果。
    /// </summary>
    /// <param name="json">清单 JSON 文本。</param>
    /// <returns>本次调用增量解析并合并的音效、BGM 与环境音条目。</returns>
    /// <exception cref="ArgumentException">JSON 为空、schema 版本不受支持、缺少有效分区或条目非法时抛出。</exception>
    public AudioManifestMergeResult MergeManifestJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        ValidateManifestHeader(root, nameof(json));

        if (root.TryGetProperty("sampleRate", out var rateProp) && rateProp.ValueKind == JsonValueKind.Number)
        {
            SampleRate = rateProp.GetInt32();
        }

        var hasCues = root.TryGetProperty("cues", out var cuesElement);
        var hasBgm = root.TryGetProperty("bgm", out var bgmElement);
        var hasAmbient = root.TryGetProperty("ambient", out var ambientElement);
        if (!hasCues && !hasBgm && !hasAmbient)
        {
            throw new ArgumentException("Audio manifest requires at least one of 'cues', 'bgm', or 'ambient' arrays.", nameof(json));
        }

        var mergedCues = ParseCuesSection(hasCues, cuesElement, nameof(json));
        var mergedBgm = ParseTracksSection(hasBgm, bgmElement, "bgm", RegisterBgmDefinition, nameof(json));
        var mergedAmbient = ParseTracksSection(hasAmbient, ambientElement, "ambient", RegisterAmbientDefinition, nameof(json));
        return new AudioManifestMergeResult(mergedCues, mergedBgm, mergedAmbient);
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
    ///     以代码方式注册或更新一条背景音乐音轨定义。
    /// </summary>
    /// <param name="definition">背景音乐音轨定义。</param>
    /// <exception cref="ArgumentNullException"><paramref name="definition" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">音轨标识空白时抛出。</exception>
    public void RegisterBgmDefinition(AudioTrackDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.TrackId))
        {
            throw new ArgumentException("AudioTrackDefinition.TrackId cannot be null or whitespace.", nameof(definition));
        }

        _bgmDefinitions[definition.TrackId] = definition;
    }

    /// <summary>
    ///     以代码方式注册或更新一条环境音轨定义。
    /// </summary>
    /// <param name="definition">环境音轨定义。</param>
    /// <exception cref="ArgumentNullException"><paramref name="definition" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">音轨标识空白时抛出。</exception>
    public void RegisterAmbientDefinition(AudioTrackDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.TrackId))
        {
            throw new ArgumentException("AudioTrackDefinition.TrackId cannot be null or whitespace.", nameof(definition));
        }

        _ambientDefinitions[definition.TrackId] = definition;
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
    ///     尝试按标识获取背景音乐音轨定义。
    /// </summary>
    /// <param name="trackId">音轨标识键。</param>
    /// <param name="definition">命中时输出对应定义。</param>
    /// <returns>存在该定义时返回 <see langword="true" />。</returns>
    public bool TryGetBgmDefinition(string trackId, [NotNullWhen(true)] out AudioTrackDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(trackId))
        {
            definition = null;
            return false;
        }

        return _bgmDefinitions.TryGetValue(trackId, out definition);
    }

    /// <summary>
    ///     尝试按标识获取环境音轨定义。
    /// </summary>
    /// <param name="trackId">音轨标识键。</param>
    /// <param name="definition">命中时输出对应定义。</param>
    /// <returns>存在该定义时返回 <see langword="true" />。</returns>
    public bool TryGetAmbientDefinition(string trackId, [NotNullWhen(true)] out AudioTrackDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(trackId))
        {
            definition = null;
            return false;
        }

        return _ambientDefinitions.TryGetValue(trackId, out definition);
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

    private static void ValidateManifestHeader(JsonElement root, string paramName)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Audio manifest root must be a JSON object.", paramName);
        }

        if (!root.TryGetProperty("schemaVersion", out var versionProp) ||
            versionProp.ValueKind != JsonValueKind.Number ||
            !versionProp.TryGetInt32(out var schemaVersion))
        {
            throw new ArgumentException("Audio manifest requires an integer 'schemaVersion' property.", paramName);
        }

        if (schemaVersion != 1)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Unsupported audio manifest schemaVersion: {schemaVersion}."),
                paramName);
        }
    }

    private List<AudioCueDefinition> ParseCuesSection(bool hasCues, JsonElement cuesElement, string paramName)
    {
        var merged = new List<AudioCueDefinition>();
        if (!hasCues)
        {
            return merged;
        }

        if (cuesElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Audio manifest 'cues' property must be a JSON array.", paramName);
        }

        foreach (var item in cuesElement.EnumerateArray())
        {
            var definition = ParseCueElement(item, paramName);
            Register(definition);
            merged.Add(definition);
        }

        return merged;
    }

    private static List<AudioTrackDefinition> ParseTracksSection(
        bool hasSection,
        JsonElement sectionElement,
        string sectionName,
        Action<AudioTrackDefinition> registerAction,
        string paramName)
    {
        var merged = new List<AudioTrackDefinition>();
        if (!hasSection)
        {
            return merged;
        }

        if (sectionElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException(
$"Audio manifest '{sectionName}' property must be a JSON array.",
                paramName);
        }

        foreach (var item in sectionElement.EnumerateArray())
        {
            var definition = ParseTrackElement(item, sectionName, paramName);
            registerAction(definition);
            merged.Add(definition);
        }

        return merged;
    }

    private AudioCueDefinition ParseCueElement(JsonElement item, string paramName)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Each cue entry in audio manifest must be a JSON object.", paramName);
        }

        var cueId = ReadString(item, "cueId") ?? ReadString(item, "id");
        if (string.IsNullOrWhiteSpace(cueId))
        {
            throw new ArgumentException("Audio manifest cue entry is missing a non-empty 'cueId'.", paramName);
        }

        // 与 audio_gate.py 保持一致的首个非空路径源优先级：variants -> paths -> path。
        var variants = ReadStringArray(item, "variants");
        if (variants.Count == 0)
        {
            variants = ReadStringArray(item, "paths");
        }

        if (variants.Count == 0 && ReadString(item, "path") is { } singlePath && !string.IsNullOrWhiteSpace(singlePath))
        {
            variants.Add(singlePath);
        }

        var explicitVoiceGroup = ReadString(item, "voiceGroup");
        var resolvedVoiceGroup = !string.IsNullOrWhiteSpace(explicitVoiceGroup)
            ? explicitVoiceGroup
            : (TryResolvePrefixVoiceGroup(cueId, out var prefixGroup) ? prefixGroup : AudioVoiceGroups.Combat);

        return new AudioCueDefinition
        {
            CueId = cueId,
            Category = ReadString(item, "category") ?? "impact",
            Loop = ReadBool(item, "loop", defaultValue: false),
            VariantPaths = variants,
            VoiceGroup = resolvedVoiceGroup,
            Priority = ReadInt(item, "priority"),
            MinIntervalMsec = ReadUlong(item, "minIntervalMsec"),
            MaxConcurrentSameCue = ReadInt(item, "maxConcurrentSameCue"),
            GainDb = ReadFloat(item, "gainDb"),
            PitchJitter = ReadFloat(item, "pitchJitter"),
            PitchScaleBias = ReadFloat(item, "pitchScaleBias"),
            VolumeJitterDb = ReadFloat(item, "volumeJitterDb"),
            BusOverride = ReadString(item, "bus"),
        };
    }

    private static AudioTrackDefinition ParseTrackElement(JsonElement item, string sectionName, string paramName)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException(
$"Each '{sectionName}' entry in audio manifest must be a JSON object.",
                paramName);
        }

        var trackId = ReadString(item, "trackId") ?? ReadString(item, "id") ?? ReadString(item, "cueId");
        if (string.IsNullOrWhiteSpace(trackId))
        {
            throw new ArgumentException(
$"Audio manifest '{sectionName}' entry is missing a non-empty 'trackId'.",
                paramName);
        }

        var paths = ReadStringArray(item, "paths");
        if (paths.Count == 0)
        {
            paths = ReadStringArray(item, "variants");
        }

        if (paths.Count == 0 && ReadString(item, "path") is { } singlePath && !string.IsNullOrWhiteSpace(singlePath))
        {
            paths.Add(singlePath);
        }

        return new AudioTrackDefinition
        {
            TrackId = trackId,
            Paths = paths,
            Loop = ReadBool(item, "loop", defaultValue: true),
            GainDb = ReadFloat(item, "gainDb"),
            BusOverride = ReadString(item, "bus"),
        };
    }

    private static List<string> ReadStringArray(JsonElement item, string propertyName)
    {
        var values = new List<string>();
        if (item.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Array)
        {
            foreach (var v in prop.EnumerateArray())
            {
                if (v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                {
                    values.Add(v.GetString()!);
                }
            }
        }

        return values;
    }

    private static string? ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static bool ReadBool(JsonElement element, string name, bool defaultValue)
    {
        return element.TryGetProperty(name, out var prop) &&
               (prop.ValueKind == JsonValueKind.True || prop.ValueKind == JsonValueKind.False)
            ? prop.GetBoolean()
            : defaultValue;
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
