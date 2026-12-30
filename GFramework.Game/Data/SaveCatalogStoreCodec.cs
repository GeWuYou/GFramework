// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     封装 <see cref="SaveCatalogStore{TEntry, TPayload}" /> 所需的目录文档（含可选头部元数据）与槽位载荷编解码委托。
/// </summary>
/// <typeparam name="TEntry">目录索引条目类型。</typeparam>
/// <typeparam name="TPayload">槽位完整载荷类型。</typeparam>
public sealed class SaveCatalogStoreCodec<TEntry, TPayload>
    where TEntry : class
    where TPayload : class
{
    /// <summary>
    ///     使用文本模式目录与载荷编解码委托初始化 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" />。
    /// </summary>
    /// <param name="serializeCatalogText">文本模式目录文档序列化委托。</param>
    /// <param name="parseCatalogText">文本模式目录文档解析委托。</param>
    /// <param name="getSlotId">槽位唯一标识提取委托。</param>
    /// <param name="getPayloadKey">槽位载荷键提取委托。</param>
    /// <param name="serializePayloadText">文本模式槽位载荷序列化委托。</param>
    /// <param name="parsePayloadText">文本模式槽位载荷解析委托。</param>
    internal SaveCatalogStoreCodec(
        Func<SaveCatalogDocument<TEntry>, string> serializeCatalogText,
        Func<string, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalogText,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, string> serializePayloadText,
        Func<string, DocumentParseResult<TPayload>> parsePayloadText)
    {
        SerializeCatalogText = serializeCatalogText;
        ParseCatalogText = parseCatalogText;
        GetSlotId = getSlotId;
        GetPayloadKey = getPayloadKey;
        SerializePayloadText = serializePayloadText;
        ParsePayloadText = parsePayloadText;
    }

    /// <summary>
    ///     使用 UTF-8 字节模式目录与载荷编解码委托初始化 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" />。
    /// </summary>
    /// <param name="serializeCatalogUtf8">UTF-8 模式目录文档序列化委托。</param>
    /// <param name="parseCatalogUtf8">UTF-8 模式目录文档解析委托。</param>
    /// <param name="getSlotId">槽位唯一标识提取委托。</param>
    /// <param name="getPayloadKey">槽位载荷键提取委托。</param>
    /// <param name="serializePayloadUtf8">UTF-8 模式槽位载荷序列化委托。</param>
    /// <param name="parsePayloadUtf8">UTF-8 模式槽位载荷解析委托。</param>
    internal SaveCatalogStoreCodec(
        Func<SaveCatalogDocument<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalogUtf8,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)
    {
        SerializeCatalogUtf8 = serializeCatalogUtf8;
        ParseCatalogUtf8 = parseCatalogUtf8;
        GetSlotId = getSlotId;
        GetPayloadKey = getPayloadKey;
        SerializePayloadUtf8 = serializePayloadUtf8;
        ParsePayloadUtf8 = parsePayloadUtf8;
    }

    /// <summary>获取文本模式目录文档序列化委托。</summary>
    internal Func<SaveCatalogDocument<TEntry>, string>? SerializeCatalogText
    {
        get;
    }

    /// <summary>获取文本模式目录文档解析委托。</summary>
    internal Func<string, DocumentParseResult<SaveCatalogDocument<TEntry>>>? ParseCatalogText
    {
        get;
    }

    /// <summary>获取 UTF-8 模式目录文档序列化委托。</summary>
    internal Func<SaveCatalogDocument<TEntry>, ReadOnlyMemory<byte>>? SerializeCatalogUtf8
    {
        get;
    }

    /// <summary>获取 UTF-8 模式目录文档解析委托。</summary>
    internal Func<ReadOnlyMemory<byte>, DocumentParseResult<SaveCatalogDocument<TEntry>>>? ParseCatalogUtf8
    {
        get;
    }

    /// <summary>获取提取槽位唯一标识的委托。</summary>
    internal Func<TEntry, string> GetSlotId
    {
        get;
    }

    /// <summary>获取提取槽位载荷键的委托。</summary>
    internal Func<TEntry, string> GetPayloadKey
    {
        get;
    }

    /// <summary>获取文本模式槽位载荷序列化委托。</summary>
    internal Func<TPayload, string>? SerializePayloadText
    {
        get;
    }

    /// <summary>获取文本模式槽位载荷解析委托。</summary>
    internal Func<string, DocumentParseResult<TPayload>>? ParsePayloadText
    {
        get;
    }

    /// <summary>获取 UTF-8 模式槽位载荷序列化委托。</summary>
    internal Func<TPayload, ReadOnlyMemory<byte>>? SerializePayloadUtf8
    {
        get;
    }

    /// <summary>获取 UTF-8 模式槽位载荷解析委托。</summary>
    internal Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>>? ParsePayloadUtf8
    {
        get;
    }
}

/// <summary>
///     提供创建 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 的静态工厂方法，支持自定义文档编解码与向后兼容 JSON 头部封装。
/// </summary>
public static class SaveCatalogStoreCodec
{
    /// <summary>
    ///     使用显式文本 <see cref="SaveCatalogDocument{TEntry}" /> 编解码委托创建目录编解码器。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <typeparam name="TPayload">槽位载荷类型。</typeparam>
    /// <param name="serializeCatalog">目录文档序列化委托。</param>
    /// <param name="parseCatalog">目录文档解析委托。</param>
    /// <param name="getSlotId">槽位标识提取委托。</param>
    /// <param name="getPayloadKey">载荷存储键提取委托。</param>
    /// <param name="serializePayload">载荷序列化委托。</param>
    /// <param name="parsePayload">载荷解析委托。</param>
    /// <returns>新的 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 实例。</returns>
    public static SaveCatalogStoreCodec<TEntry, TPayload> CreateDocumentText<TEntry, TPayload>(
        Func<SaveCatalogDocument<TEntry>, string> serializeCatalog,
        Func<string, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalog,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, string> serializePayload,
        Func<string, DocumentParseResult<TPayload>> parsePayload)
        where TEntry : class
        where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(serializeCatalog);
        ArgumentNullException.ThrowIfNull(parseCatalog);
        ArgumentNullException.ThrowIfNull(getSlotId);
        ArgumentNullException.ThrowIfNull(getPayloadKey);
        ArgumentNullException.ThrowIfNull(serializePayload);
        ArgumentNullException.ThrowIfNull(parsePayload);

        return new SaveCatalogStoreCodec<TEntry, TPayload>(
            serializeCatalog,
            parseCatalog,
            getSlotId,
            getPayloadKey,
            serializePayload,
            parsePayload);
    }

    /// <summary>
    ///     使用显式 UTF-8 <see cref="SaveCatalogDocument{TEntry}" /> 编解码委托创建目录编解码器。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <typeparam name="TPayload">槽位载荷类型。</typeparam>
    /// <param name="serializeCatalogUtf8">目录文档 UTF-8 序列化委托。</param>
    /// <param name="parseCatalogUtf8">目录文档 UTF-8 解析委托。</param>
    /// <param name="getSlotId">槽位标识提取委托。</param>
    /// <param name="getPayloadKey">载荷存储键提取委托。</param>
    /// <param name="serializePayloadUtf8">载荷 UTF-8 序列化委托。</param>
    /// <param name="parsePayloadUtf8">载荷 UTF-8 解析委托。</param>
    /// <returns>新的 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 实例。</returns>
    public static SaveCatalogStoreCodec<TEntry, TPayload> CreateDocumentUtf8<TEntry, TPayload>(
        Func<SaveCatalogDocument<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalogUtf8,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)
        where TEntry : class
        where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(serializeCatalogUtf8);
        ArgumentNullException.ThrowIfNull(parseCatalogUtf8);
        ArgumentNullException.ThrowIfNull(getSlotId);
        ArgumentNullException.ThrowIfNull(getPayloadKey);
        ArgumentNullException.ThrowIfNull(serializePayloadUtf8);
        ArgumentNullException.ThrowIfNull(parsePayloadUtf8);

        return new SaveCatalogStoreCodec<TEntry, TPayload>(
            serializeCatalogUtf8,
            parseCatalogUtf8,
            getSlotId,
            getPayloadKey,
            serializePayloadUtf8,
            parsePayloadUtf8);
    }

    /// <summary>
    ///     基于已有条目列表 JSON 编解码委托创建带头部封装的文本目录编解码器，同时向后兼容读取旧版无头部 JSON。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <typeparam name="TPayload">槽位载荷类型。</typeparam>
    /// <param name="serializeEntriesJson">条目列表 JSON 序列化委托。</param>
    /// <param name="parseEntriesJson">条目列表 JSON 解析委托。</param>
    /// <param name="getSlotId">槽位标识提取委托。</param>
    /// <param name="getPayloadKey">载荷存储键提取委托。</param>
    /// <param name="serializePayload">载荷序列化委托。</param>
    /// <param name="parsePayload">载荷解析委托。</param>
    /// <returns>新的 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 实例。</returns>
    public static SaveCatalogStoreCodec<TEntry, TPayload> CreateJsonEnvelopeText<TEntry, TPayload>(
        Func<IReadOnlyList<TEntry>, string> serializeEntriesJson,
        Func<string, DocumentParseResult<List<TEntry>>> parseEntriesJson,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, string> serializePayload,
        Func<string, DocumentParseResult<TPayload>> parsePayload)
        where TEntry : class
        where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(serializeEntriesJson);
        ArgumentNullException.ThrowIfNull(parseEntriesJson);

        return CreateDocumentText(
            doc => SaveCatalogDocument.SerializeJsonEnvelope(doc, serializeEntriesJson),
            raw => SaveCatalogDocument.ParseJsonEnvelope(raw, parseEntriesJson),
            getSlotId,
            getPayloadKey,
            serializePayload,
            parsePayload);
    }

    /// <summary>
    ///     基于已有条目列表 UTF-8 JSON 编解码委托创建带头部封装的 UTF-8 目录编解码器，同时向后兼容读取旧版无头部 JSON。
    /// </summary>
    /// <typeparam name="TEntry">目录条目类型。</typeparam>
    /// <typeparam name="TPayload">槽位载荷类型。</typeparam>
    /// <param name="serializeEntriesJsonUtf8">条目列表 UTF-8 JSON 序列化委托。</param>
    /// <param name="parseEntriesJsonUtf8">条目列表 UTF-8 JSON 解析委托。</param>
    /// <param name="getSlotId">槽位标识提取委托。</param>
    /// <param name="getPayloadKey">载荷存储键提取委托。</param>
    /// <param name="serializePayloadUtf8">载荷 UTF-8 序列化委托。</param>
    /// <param name="parsePayloadUtf8">载荷 UTF-8 解析委托。</param>
    /// <returns>新的 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 实例。</returns>
    public static SaveCatalogStoreCodec<TEntry, TPayload> CreateJsonEnvelopeUtf8<TEntry, TPayload>(
        Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeEntriesJsonUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)
        where TEntry : class
        where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(serializeEntriesJsonUtf8);
        ArgumentNullException.ThrowIfNull(parseEntriesJsonUtf8);

        return CreateDocumentUtf8(
            doc => SaveCatalogDocument.SerializeJsonEnvelopeUtf8(doc, serializeEntriesJsonUtf8),
            raw => SaveCatalogDocument.ParseJsonEnvelopeUtf8(raw, parseEntriesJsonUtf8),
            getSlotId,
            getPayloadKey,
            serializePayloadUtf8,
            parsePayloadUtf8);
    }
}
