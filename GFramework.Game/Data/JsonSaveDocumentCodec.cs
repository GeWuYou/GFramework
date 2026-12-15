// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Abstractions.Storage;

namespace GFramework.Game.Data;

/// <summary>
/// Encodes the stable save envelope as UTF-8 JSON using <see cref="System.Text.Json" />.
/// Duplicate property names, trailing tokens, and depths beyond 64 are rejected;
/// no file-controlled CLR type activation is used. Unknown payload fields survive conversion.
/// </summary>
public sealed class JsonSaveDocumentCodec : ISaveDocumentCodec
{
    private const int MaxJsonDepth = 64;

    private static readonly JsonSerializerOptions SerializerOptions = new()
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
        var json = root.ToJsonString(SerializerOptions);
        return new StorageSnapshot(Encoding.UTF8.GetBytes(json));
    }

    /// <inheritdoc />
    public JsonObject SerializeData<T>(T data) where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        var node = System.Text.Json.JsonSerializer.SerializeToNode(data, SerializerOptions);
        return node as JsonObject
            ?? throw new InvalidOperationException("The game payload must serialize to a JSON object.");
    }

    /// <inheritdoc />
    public T DeserializeData<T>(JsonObject data) where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Deserialize<T>(SerializerOptions)
            ?? throw new InvalidOperationException("The game payload cannot deserialize to null.");
    }

    /// <summary>Parses a single UTF-8 JSON object while rejecting duplicate property names and trailing data.</summary>
    private static JsonObject ParseStrictJsonObject(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(bytes, ReaderOptions);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("A save document root must be a JSON object.");
        }

        var root = ReadObject(ref reader);
        if (reader.Read())
        {
            throw new InvalidOperationException("A save must contain exactly one JSON document.");
        }

        return root;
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
                packsArr.Add(new JsonObject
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

    /// <summary>Requires explicit metadata instead of interpreting missing fields through CLR property defaults.</summary>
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
