// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Text;
using System.Text.Json.Nodes;
using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     表示包含可选 <see cref="SaveCatalogHeader" /> 与目录条目列表的完整存档目录文档。
/// </summary>
/// <typeparam name="TEntry">目录索引条目类型。</typeparam>
public sealed class SaveCatalogDocument<TEntry>
    where TEntry : class
{
    /// <summary>
    ///     获取或设置目录头部元数据。
    /// </summary>
    public SaveCatalogHeader Header { get; set; } = new();

    /// <summary>
    ///     获取或设置目录索引条目列表。
    /// </summary>
    public IReadOnlyList<TEntry> Entries { get; set; } = [];
}

/// <summary>
///     提供 AOT 兼容且向后兼容旧版裸数组 JSON 的 <see cref="SaveCatalogDocument{TEntry}" /> 编解码辅助方法。
/// </summary>
public static class SaveCatalogDocument
{
    private const string HeaderPropertyName = "header";
    private const string EntriesPropertyName = "entries";
    private const string FormatVersionPropertyName = "formatVersion";
    private const string ActiveSlotIdPropertyName = "activeSlotId";
    private const string UpdatedAtUtcPropertyName = "updatedAtUtc";
    private const string MetadataPropertyName = "metadata";

    private static readonly JsonDocumentOptions _jsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>
    ///     将 <see cref="SaveCatalogDocument{TEntry}" /> 序列化为包含 <c>header</c> 与 <c>entries</c> 的 UTF-8 JSON 字符串。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <param name="document">完整目录文档。</param>
    /// <param name="serializeEntriesJson">将条目列表序列化为合法 JSON（通常为 JSON 数组）的显式委托。</param>
    /// <returns>封装后的 JSON 字符串。</returns>
    public static string SerializeJsonEnvelope<TEntry>(
        SaveCatalogDocument<TEntry> document,
        Func<IReadOnlyList<TEntry>, string> serializeEntriesJson)
        where TEntry : class
    {
        var utf8 = SerializeJsonEnvelopeUtf8(
            document,
            entries => Encoding.UTF8.GetBytes(serializeEntriesJson(entries)));
        return Encoding.UTF8.GetString(utf8.Span);
    }

    /// <summary>
    ///     将 <see cref="SaveCatalogDocument{TEntry}" /> 序列化为包含 <c>header</c> 与 <c>entries</c> 的 UTF-8 字节序列。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <param name="document">完整目录文档。</param>
    /// <param name="serializeEntriesJsonUtf8">将条目列表序列化为 UTF-8 JSON 字节序列的显式委托。</param>
    /// <returns>封装后的 UTF-8 JSON 字节序列。</returns>
    public static ReadOnlyMemory<byte> SerializeJsonEnvelopeUtf8<TEntry>(
        SaveCatalogDocument<TEntry> document,
        Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeEntriesJsonUtf8)
        where TEntry : class
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(serializeEntriesJsonUtf8);

        var entriesUtf8 = serializeEntriesJsonUtf8(document.Entries);
        var entriesNode = JsonNode.Parse(entriesUtf8.Span, nodeOptions: null, documentOptions: _jsonOptions)
                          ?? new JsonArray();

        var root = new JsonObject
        {
            [HeaderPropertyName] = BuildHeaderNode(document.Header ?? new SaveCatalogHeader()),
            [EntriesPropertyName] = entriesNode,
        };

        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            root.WriteTo(writer);
        }

        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>
    ///     解析带头部封装或旧版无头部 JSON（如裸数组 <c>[...]</c>）为 <see cref="SaveCatalogDocument{TEntry}" />。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <param name="rawJson">原始 JSON 字符串。</param>
    /// <param name="parseEntriesJson">解析条目列表 JSON 的显式委托。</param>
    /// <returns>文档解析结果。</returns>
    public static DocumentParseResult<SaveCatalogDocument<TEntry>> ParseJsonEnvelope<TEntry>(
        string rawJson,
        Func<string, DocumentParseResult<List<TEntry>>> parseEntriesJson)
        where TEntry : class
    {
        ArgumentNullException.ThrowIfNull(parseEntriesJson);
        return ParseJsonEnvelopeUtf8(
            Encoding.UTF8.GetBytes(rawJson),
            utf8 => parseEntriesJson(Encoding.UTF8.GetString(utf8.Span)));
    }

    /// <summary>
    ///     从 UTF-8 字节解析带头部封装或旧版无头部 JSON 为 <see cref="SaveCatalogDocument{TEntry}" />。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <param name="rawJsonUtf8">原始 UTF-8 JSON 字节序列。</param>
    /// <param name="parseEntriesJsonUtf8">解析条目列表 UTF-8 JSON 的显式委托。</param>
    /// <returns>文档解析结果。</returns>
    public static DocumentParseResult<SaveCatalogDocument<TEntry>> ParseJsonEnvelopeUtf8<TEntry>(
        ReadOnlyMemory<byte> rawJsonUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8)
        where TEntry : class
    {
        ArgumentNullException.ThrowIfNull(parseEntriesJsonUtf8);

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(rawJsonUtf8.Span, nodeOptions: null, documentOptions: _jsonOptions);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(ex.Message, ex);
        }

        if (root is JsonObject rootObject && rootObject.TryGetPropertyValue(EntriesPropertyName, out var entriesNode))
        {
            return ParseEnvelopeObject(rootObject, entriesNode, parseEntriesJsonUtf8);
        }

        // 向后兼容旧版裸数组或无封装格式的目录 JSON：回退至原始条目列表解析器并使用默认头部。
        var legacyEntries = parseEntriesJsonUtf8(rawJsonUtf8);
        return ConvertEntriesResult(legacyEntries, new SaveCatalogHeader());
    }

    private static DocumentParseResult<SaveCatalogDocument<TEntry>> ParseEnvelopeObject<TEntry>(
        JsonObject rootObject,
        JsonNode? entriesNode,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8)
        where TEntry : class
    {
        if (entriesNode is null)
        {
            return DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(
                "Catalog envelope 'entries' property cannot be null.");
        }

        if (!TryParseHeader(rootObject, out var header, out var headerError))
        {
            return DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(headerError);
        }

        var entriesBuffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(entriesBuffer))
        {
            entriesNode.WriteTo(writer);
        }

        var parsedEntries = parseEntriesJsonUtf8(entriesBuffer.WrittenSpan.ToArray());
        return ConvertEntriesResult(parsedEntries, header);
    }

    private static bool TryParseHeader(JsonObject rootObject, out SaveCatalogHeader header, out string? error)
    {
        header = new SaveCatalogHeader();
        error = null;

        if (!rootObject.TryGetPropertyValue(HeaderPropertyName, out var headerNode) || headerNode is null)
        {
            return true;
        }

        if (headerNode is not JsonObject headerObject)
        {
            error = "Catalog envelope 'header' property must be a JSON object.";
            return false;
        }

        return TryPopulateHeaderFields(headerObject, header, out error);
    }

    private static bool TryPopulateHeaderFields(
        JsonObject headerObject,
        SaveCatalogHeader header,
        out string? error)
    {
        error = null;

        if (headerObject.TryGetPropertyValue(FormatVersionPropertyName, out var versionNode) && versionNode is not null)
        {
            if (versionNode is not JsonValue versionValue || !versionValue.TryGetValue<int>(out var formatVersion))
            {
                error = "Catalog header 'formatVersion' must be an integer.";
                return false;
            }

            header.FormatVersion = formatVersion;
        }

        if (headerObject.TryGetPropertyValue(ActiveSlotIdPropertyName, out var activeNode) && activeNode is not null)
        {
            if (activeNode is not JsonValue activeValue || !activeValue.TryGetValue<string>(out var activeSlotId))
            {
                error = "Catalog header 'activeSlotId' must be a string.";
                return false;
            }

            header.ActiveSlotId = activeSlotId;
        }

        if (headerObject.TryGetPropertyValue(UpdatedAtUtcPropertyName, out var updatedNode) && updatedNode is not null)
        {
            if (updatedNode is not JsonValue updatedValue ||
                !updatedValue.TryGetValue<string>(out var updatedRaw) ||
                !DateTimeOffset.TryParse(updatedRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedTime))
            {
                error = "Catalog header 'updatedAtUtc' must be an ISO-8601 timestamp string.";
                return false;
            }

            header.UpdatedAtUtc = parsedTime;
        }

        return TryPopulateHeaderMetadata(headerObject, header, out error);
    }

    private static bool TryPopulateHeaderMetadata(
        JsonObject headerObject,
        SaveCatalogHeader header,
        out string? error)
    {
        error = null;
        if (!headerObject.TryGetPropertyValue(MetadataPropertyName, out var metadataNode) || metadataNode is null)
        {
            return true;
        }

        if (metadataNode is not JsonObject metadataObject)
        {
            error = "Catalog header 'metadata' must be a JSON object.";
            return false;
        }

        foreach (var kvp in metadataObject)
        {
            if (kvp.Value is null)
            {
                continue;
            }

            if (kvp.Value is JsonValue stringValue && stringValue.TryGetValue<string>(out var text))
            {
                header.Metadata[kvp.Key] = text;
            }
            else
            {
                header.Metadata[kvp.Key] = kvp.Value.ToJsonString();
            }
        }

        return true;
    }

    private static JsonObject BuildHeaderNode(SaveCatalogHeader header)
    {
        var node = new JsonObject
        {
            [FormatVersionPropertyName] = header.FormatVersion,
        };

        if (header.ActiveSlotId is not null)
        {
            node[ActiveSlotIdPropertyName] = header.ActiveSlotId;
        }

        if (header.UpdatedAtUtc is { } updatedAt)
        {
            node[UpdatedAtUtcPropertyName] = updatedAt.ToString("O", CultureInfo.InvariantCulture);
        }

        if (header.Metadata is { Count: > 0 })
        {
            var metadataNode = new JsonObject();
            foreach (var kvp in header.Metadata)
            {
                metadataNode[kvp.Key] = kvp.Value;
            }

            node[MetadataPropertyName] = metadataNode;
        }

        return node;
    }

    private static DocumentParseResult<SaveCatalogDocument<TEntry>> ConvertEntriesResult<TEntry>(
        DocumentParseResult<List<TEntry>> entriesResult,
        SaveCatalogHeader header)
        where TEntry : class
    {
        ArgumentNullException.ThrowIfNull(entriesResult);

        return entriesResult.Status switch
        {
            DocumentLoadStatus.Valid when entriesResult.Value is not null =>
                DocumentParseResult.Valid(new SaveCatalogDocument<TEntry>
                {
                    Header = header,
                    Entries = entriesResult.Value,
                }),
            DocumentLoadStatus.IncompatibleVersion =>
                DocumentParseResult.IncompatibleVersion<SaveCatalogDocument<TEntry>>(
                    entriesResult.Message,
                    entriesResult.Error),
            DocumentLoadStatus.Corrupt =>
                DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(
                    entriesResult.Message,
                    entriesResult.Error),
            _ => DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(
                entriesResult.Message ?? "Catalog entries parser returned an invalid status.",
                entriesResult.Error),
        };
    }
}
