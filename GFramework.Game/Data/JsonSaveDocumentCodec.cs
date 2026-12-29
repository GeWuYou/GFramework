// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Content;

namespace GFramework.Game.Data;

/// <summary>
///     使用 <see cref="System.Text.Json" /> 源生成元数据将稳定存档信封编码为 UTF-8 JSON，完全零反射并兼容 NativeAOT 与裁剪。
///     拒绝重复属性名、尾随令牌及超过 64 层的嵌套，不启用任何受文件控制的 CLR 类型激活；未知载荷字段在转换期间得以保留。
/// </summary>
public sealed class JsonSaveDocumentCodec : ISaveDocumentCodec
{
    private const int MaxJsonDepth = 64;

    private static readonly JsonSerializerOptions EnvelopeSerializerOptions = new()
    {
        MaxDepth = MaxJsonDepth,
        WriteIndented = false,
    };

    private static readonly JsonReaderOptions ReaderOptions = new()
    {
        MaxDepth = MaxJsonDepth,
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
    };

    private readonly JsonSerializerOptions _payloadOptions;

    /// <summary>
    ///     使用显式 <see cref="IJsonTypeInfoResolver" />（例如源生成 <see cref="JsonSerializerContext" />）创建零反射存档编解码器。
    /// </summary>
    /// <param name="typeInfoResolver">为存档载荷 DTO 提供 <see cref="JsonTypeInfo{T}" /> 的元数据解析器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfoResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public JsonSaveDocumentCodec(IJsonTypeInfoResolver typeInfoResolver)
    {
        ArgumentNullException.ThrowIfNull(typeInfoResolver);

        var options = new JsonSerializerOptions
        {
            MaxDepth = MaxJsonDepth,
            WriteIndented = false,
            TypeInfoResolver = typeInfoResolver,
        };
        options.MakeReadOnly();
        _payloadOptions = options;
    }

    /// <summary>
    ///     使用已配置显式 <see cref="IJsonTypeInfoResolver" /> 的 <see cref="JsonSerializerOptions" /> 创建零反射存档编解码器。
    /// </summary>
    /// <param name="options">
    ///     必须配置 <see cref="JsonSerializerOptions.TypeInfoResolver" /> 或非空
    ///     <see cref="JsonSerializerOptions.TypeInfoResolverChain" /> 的载荷序列化选项。
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="options" /> 未配置任何类型元数据解析器时抛出。</exception>
    public JsonSaveDocumentCodec(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!HasConfiguredTypeInfoResolver(options))
        {
            throw new ArgumentException(
                $"Reflection-based payload serialization is not supported. Configure {nameof(JsonSerializerOptions)}.{nameof(JsonSerializerOptions.TypeInfoResolver)} " +
                $"with a source-generated {nameof(JsonSerializerContext)} or explicit {nameof(IJsonTypeInfoResolver)}.",
                nameof(options));
        }

        _payloadOptions = options;
    }

    /// <summary>获取用于载荷 DTO 转换的 <see cref="JsonSerializerOptions" />。</summary>
    public JsonSerializerOptions PayloadOptions => _payloadOptions;

    /// <summary>使用指定的 <see cref="IJsonTypeInfoResolver" /> 创建零反射存档编解码器。</summary>
    /// <param name="typeInfoResolver">为存档载荷 DTO 提供 <see cref="JsonTypeInfo{T}" /> 的元数据解析器。</param>
    /// <returns>配置完成的 <see cref="JsonSaveDocumentCodec" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfoResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public static JsonSaveDocumentCodec Create(IJsonTypeInfoResolver typeInfoResolver) =>
        new(typeInfoResolver);

    /// <summary>使用已配置类型解析器的 <see cref="JsonSerializerOptions" /> 创建零反射存档编解码器。</summary>
    /// <param name="options">载荷序列化选项。</param>
    /// <returns>配置完成的 <see cref="JsonSaveDocumentCodec" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="options" /> 未配置任何类型元数据解析器时抛出。</exception>
    public static JsonSaveDocumentCodec Create(JsonSerializerOptions options) =>
        new(options);

    /// <inheritdoc />
    public SaveDocument Decode(StorageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var root = ParseStrictJsonObject(snapshot.ReadText());
        ValidateEnvelopeShape(root);
        var document = ParseEnvelope(root);
        ValidateDocument(document);
        return document;
    }

    /// <inheritdoc />
    public StorageSnapshot Encode(SaveDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ValidateDocument(document);
        var root = BuildEnvelopeObject(document);
        var json = root.ToJsonString(EnvelopeSerializerOptions);
        return new StorageSnapshot(Encoding.UTF8.GetBytes(json));
    }

    /// <inheritdoc />
    public JsonObject SerializeData<T>(T data) where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        return SerializeData(data, ResolvePayloadTypeInfo<T>());
    }

    /// <summary>使用调用方显式提供的 <see cref="JsonTypeInfo{T}" /> 将游戏 DTO 转换为 JSON 对象。</summary>
    /// <typeparam name="T">载荷 DTO 类型。</typeparam>
    /// <param name="data">待编码的 DTO 实例。</param>
    /// <param name="jsonTypeInfo">源生成的类型元数据。</param>
    /// <returns>拥有独立所有权的 <see cref="JsonObject" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 或 <paramref name="jsonTypeInfo" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">序列化结果不是 JSON 对象时抛出。</exception>
    public static JsonObject SerializeData<T>(T data, JsonTypeInfo<T> jsonTypeInfo) where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        var node = System.Text.Json.JsonSerializer.SerializeToNode(data, jsonTypeInfo);
        return node as JsonObject
            ?? throw new InvalidOperationException("The game payload must serialize to a JSON object.");
    }

    /// <inheritdoc />
    public T DeserializeData<T>(JsonObject data) where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        return DeserializeData(data, ResolvePayloadTypeInfo<T>());
    }

    /// <summary>使用调用方显式提供的 <see cref="JsonTypeInfo{T}" /> 将 JSON 对象反序列化为当前 DTO。</summary>
    /// <typeparam name="T">目标 DTO 类型。</typeparam>
    /// <param name="data">当前架构的 JSON 对象载荷。</param>
    /// <param name="jsonTypeInfo">源生成的类型元数据。</param>
    /// <returns>新构造的非空 DTO 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 或 <paramref name="jsonTypeInfo" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">反序列化返回 <see langword="null" /> 时抛出。</exception>
    public static T DeserializeData<T>(JsonObject data, JsonTypeInfo<T> jsonTypeInfo) where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        var value = System.Text.Json.JsonSerializer.Deserialize(data, jsonTypeInfo);
        return value
            ?? throw new InvalidOperationException("The game payload cannot deserialize to null.");
    }

    private JsonTypeInfo<T> ResolvePayloadTypeInfo<T>() where T : class
    {
        if (!HasConfiguredTypeInfoResolver(_payloadOptions))
        {
            throw CreateMissingTypeInfoException(typeof(T));
        }

        if (!_payloadOptions.IsReadOnly)
        {
            _payloadOptions.MakeReadOnly();
        }

        if (_payloadOptions.TryGetTypeInfo(typeof(T), out var resolved) &&
            resolved is JsonTypeInfo<T> typedInfo)
        {
            return typedInfo;
        }

        throw CreateMissingTypeInfoException(typeof(T));
    }

    private static bool HasConfiguredTypeInfoResolver(JsonSerializerOptions options) =>
        options.TypeInfoResolver is not null || options.TypeInfoResolverChain.Count > 0;

    private static InvalidOperationException CreateMissingTypeInfoException(Type payloadType) =>
        new(
            $"No System.Text.Json metadata was resolved for save payload type '{payloadType.FullName}'. " +
            $"Register the type in the configured {nameof(IJsonTypeInfoResolver)} or {nameof(JsonSerializerContext)}.");

    private static JsonObject ParseStrictJsonObject(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(bytes, ReaderOptions);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("A save document root must be a JSON object.");
        }

        var root = ReadObject(ref reader);
        if (HasTrailingNonWhitespace(bytes.AsSpan((int)reader.BytesConsumed)))
        {
            throw new InvalidOperationException("A save must contain exactly one JSON document.");
        }

        return root;
    }

    private static bool HasTrailingNonWhitespace(ReadOnlySpan<byte> trailing)
    {
        for (var i = 0; i < trailing.Length; i++)
        {
            if (trailing[i] is not ((byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
            {
                return true;
            }
        }

        return false;
    }

    private static JsonNode? ReadNode(ref Utf8JsonReader reader)
    {
        return reader.TokenType switch
        {
            JsonTokenType.StartObject => ReadObject(ref reader),
            JsonTokenType.StartArray => ReadArray(ref reader),
            JsonTokenType.String => JsonValue.Create(reader.GetString()),
            JsonTokenType.Number => ReadNumber(ref reader),
            JsonTokenType.True => JsonValue.Create(value: true),
            JsonTokenType.False => JsonValue.Create(value: false),
            JsonTokenType.Null => null,
            _ => throw new JsonException($"Unexpected JSON token '{reader.TokenType}'."),
        };
    }

    private static JsonObject ReadObject(ref Utf8JsonReader reader)
    {
        var obj = new JsonObject();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return obj;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException("Expected JSON property name.");
            }

            var name = reader.GetString() ?? throw new JsonException("JSON property name cannot be null.");
            if (obj.ContainsKey(name))
            {
                throw new JsonException($"Duplicate JSON property '{name}' is not allowed.");
            }

            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading property value.");
            }

            obj.Add(name, ReadNode(ref reader));
        }

        throw new JsonException("Unterminated JSON object.");
    }

    private static JsonArray ReadArray(ref Utf8JsonReader reader)
    {
        var array = new JsonArray();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray)
            {
                return array;
            }

            array.Add(ReadNode(ref reader));
        }

        throw new JsonException("Unterminated JSON array.");
    }

    private static JsonValue ReadNumber(ref Utf8JsonReader reader)
    {
        if (reader.TryGetInt32(out var int32Value))
        {
            return JsonValue.Create(int32Value);
        }

        if (reader.TryGetInt64(out var int64Value))
        {
            return JsonValue.Create(int64Value);
        }

        if (reader.TryGetDecimal(out var decimalValue))
        {
            return JsonValue.Create(decimalValue);
        }

        return JsonValue.Create(reader.GetDouble());
    }

    private static SaveDocument ParseEnvelope(JsonObject root)
    {
        var mods = new Dictionary<string, SaveDataBlock>(StringComparer.Ordinal);
        foreach (var pair in root["Mods"]!.AsObject())
        {
            mods.Add(pair.Key, ParseBlock(pair.Value!.AsObject()));
        }

        ContentSnapshot? content = null;
        if (root["Content"] is JsonObject contentObj)
        {
            var packs = new List<ContentPackStamp>();
            foreach (var item in contentObj["Packs"]!.AsArray())
            {
                var stamp = item!.AsObject();
                packs.Add(new ContentPackStamp(
                    stamp["Id"]!.GetValue<string>(),
                    stamp["Version"]!.GetValue<string>(),
                    stamp["Fingerprint"]!.GetValue<string>()));
            }

            content = new ContentSnapshot(packs);
        }

        return new SaveDocument
        {
            FormatVersion = ReadExactInt32(root["FormatVersion"]!),
            GameId = root["GameId"]!.GetValue<string>(),
            Game = ParseBlock(root["Game"]!.AsObject()),
            Content = content,
            Mods = mods,
        };
    }

    private static SaveDataBlock ParseBlock(JsonObject block) => new()
    {
        Version = ReadExactInt32(block["Version"]!),
        Data = (JsonObject)block["Data"]!.DeepClone(),
    };

    private static JsonObject BuildEnvelopeObject(SaveDocument document)
    {
        var modsObj = new JsonObject();
        foreach (var pair in document.Mods)
        {
            modsObj.Add(pair.Key, BuildBlockObject(pair.Value));
        }

        JsonNode? contentNode = null;
        if (document.Content is not null)
        {
            var packsArr = new JsonArray();
            foreach (var pack in document.Content.Packs)
            {
                packsArr.Add((JsonNode)new JsonObject
                {
                    ["Id"] = pack.Id,
                    ["Version"] = pack.Version,
                    ["Fingerprint"] = pack.Fingerprint,
                });
            }

            contentNode = new JsonObject
            {
                ["Packs"] = packsArr,
            };
        }

        return new JsonObject
        {
            ["FormatVersion"] = document.FormatVersion,
            ["GameId"] = document.GameId,
            ["Game"] = BuildBlockObject(document.Game),
            ["Content"] = contentNode,
            ["Mods"] = modsObj,
        };
    }

    private static JsonObject BuildBlockObject(SaveDataBlock block) => new()
    {
        ["Version"] = block.Version,
        ["Data"] = (JsonObject)block.Data.DeepClone(),
    };

    private static void ValidateEnvelopeShape(JsonObject root)
    {
        if (!IsIntegerNode(root["FormatVersion"]) || !IsStringNode(root["GameId"]) ||
            root["Game"] is not JsonObject game || root["Mods"] is not JsonObject mods ||
            !root.ContainsKey("Content"))
        {
            throw new InvalidOperationException("A save requires explicit FormatVersion, GameId, Game, Content and Mods metadata.");
        }

        ValidateBlockShape(game);
        foreach (var property in mods)
        {
            if (property.Value is not JsonObject block)
            {
                throw new InvalidOperationException("A mod block must be an object.");
            }

            ValidateBlockShape(block);
        }

        var contentNode = root["Content"];
        if (contentNode is null)
        {
            return;
        }

        if (contentNode is not JsonObject content || content["Packs"] is not JsonArray packs)
        {
            throw new InvalidOperationException("Content metadata requires an explicit package array.");
        }

        foreach (var pack in packs)
        {
            if (pack is not JsonObject stamp || !IsStringNode(stamp["Id"]) ||
                !IsStringNode(stamp["Version"]) || !IsStringNode(stamp["Fingerprint"]))
            {
                throw new InvalidOperationException("Content stamps require explicit ID, version and fingerprint.");
            }
        }
    }

    private static void ValidateBlockShape(JsonObject block)
    {
        if (!IsIntegerNode(block["Version"]) || block["Data"] is not JsonObject)
        {
            throw new InvalidOperationException("Save blocks require explicit Version and Data properties.");
        }
    }

    private static bool IsStringNode(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out _);

    private static bool IsIntegerNode(JsonNode? node) =>
        node is JsonValue value && (value.TryGetValue<int>(out _) || value.TryGetValue<long>(out _));

    private static int ReadExactInt32(JsonNode node)
    {
        var value = node.AsValue();
        if (value.TryGetValue<int>(out var intVal))
        {
            return intVal;
        }

        var longVal = value.GetValue<long>();
        return checked((int)longVal);
    }

    private static void ValidateDocument(SaveDocument document)
    {
        if (document.FormatVersion != 1 || string.IsNullOrWhiteSpace(document.GameId))
        {
            throw new InvalidOperationException("Unknown save envelope format or missing game identity.");
        }

        ValidateBlock(document.Game);
        if (document.Mods is null)
        {
            throw new InvalidOperationException("A save requires a mod data map.");
        }

        foreach (var pair in document.Mods)
        {
            if (!ContentId.IsCanonicalSegment(pair.Key))
            {
                throw new InvalidOperationException("Invalid mod data namespace.");
            }

            ValidateBlock(pair.Value);
        }

        if (document.Content is not null)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pack in document.Content.Packs)
            {
                if (pack is null || !ContentId.IsCanonicalSegment(pack.Id) || !ids.Add(pack.Id) ||
                    string.IsNullOrWhiteSpace(pack.Version) || string.IsNullOrWhiteSpace(pack.Fingerprint))
                {
                    throw new InvalidOperationException("Invalid or duplicate save content metadata.");
                }
            }
        }
    }

    private static void ValidateBlock(SaveDataBlock? block)
    {
        if (block is null || block.Version < 1 || block.Data is null)
        {
            throw new InvalidOperationException("Save blocks require a positive schema version and object payload.");
        }
    }
}
