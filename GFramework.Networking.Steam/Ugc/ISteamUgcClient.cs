// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     引擎无关的 Steam Workshop / UGC 客户端契约：封装已订阅条目列表、安装信息查询、条目详情查询、
///     订阅/退订、下载以及安全的内容目录枚举与文件读取能力。
/// </summary>
public interface ISteamUgcClient
{
    /// <summary>获取当前 UGC 客户端后端是否可用。</summary>
    bool IsAvailable
    {
        get;
    }

    /// <summary>
    ///     获取当前用户已订阅的 64 位工坊条目 ID 列表；平台不可用时返回空列表。
    /// </summary>
    /// <param name="includeLocallyDisabled">是否包含在本地被用户禁用的已订阅条目，默认 <see langword="false" />。</param>
    /// <returns>按确定性顺序排列的已订阅条目 ID 只读列表。</returns>
    IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled = false);

    /// <summary>
    ///     获取指定工坊条目当前的按位状态标志；平台不可用或条目 ID 为 0 时返回 <see cref="SteamUgcItemState.None" />。
    /// </summary>
    /// <param name="publishedFileId">64 位工坊条目 ID。</param>
    /// <returns>条目的按位状态标志。</returns>
    SteamUgcItemState GetItemState(ulong publishedFileId);

    /// <summary>
    ///     尝试查询指定工坊条目的本地安装目录、磁盘占用与时间戳快照。
    /// </summary>
    /// <param name="publishedFileId">64 位工坊条目 ID。</param>
    /// <param name="installInfo">查询成功时输出的安装信息快照；不可用、未安装或不存在时为默认值。</param>
    /// <returns>条目已安装且成功读取安装目录信息时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo);

    /// <summary>
    ///     按 64 位工坊条目 ID 列表异步查询条目元数据详情。
    /// </summary>
    /// <param name="publishedFileIds">待查询的非空工坊条目 ID 列表。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含查询结果与结构化失败分类的异步任务。</returns>
    Task<SteamUgcQueryResult> QueryItemsAsync(
        IReadOnlyList<ulong> publishedFileIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步订阅指定 Steam Workshop 条目。
    /// </summary>
    /// <param name="publishedFileId">目标 64 位工坊条目 ID。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含订阅结果与结构化失败分类的异步任务。</returns>
    Task<SteamUgcOperationResult> SubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步取消订阅指定 Steam Workshop 条目。
    /// </summary>
    /// <param name="publishedFileId">目标 64 位工坊条目 ID。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含退订结果与结构化失败分类的异步任务。</returns>
    Task<SteamUgcOperationResult> UnsubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     触发并异步等待指定 Steam Workshop 条目的内容下载完成。
    /// </summary>
    /// <param name="publishedFileId">目标 64 位工坊条目 ID。</param>
    /// <param name="highPriority">是否以高优先级排队下载，默认 <see langword="true" />。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含下载结果与结构化失败分类的异步任务。</returns>
    Task<SteamUgcOperationResult> DownloadItemAsync(
        ulong publishedFileId,
        bool highPriority = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     枚举已安装工坊条目内容目录下的相对文件路径列表（使用正斜杠分隔），并校验子目录无路径穿越。
    /// </summary>
    /// <param name="publishedFileId">目标 64 位工坊条目 ID。</param>
    /// <param name="relativeSubdirectory">可选的条目内相对子目录；为 <see langword="null" /> 或空时枚举整个条目根目录。</param>
    /// <returns>按序排列的条目内相对路径只读列表；不可用、未安装、子目录非法或不存在时返回空列表。</returns>
    IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory = null);

    /// <summary>
    ///     安全读取已安装工坊条目内容目录内指定相对路径文件的原始字节，并拒绝任何路径穿越或符号链接越界。
    /// </summary>
    /// <param name="publishedFileId">目标 64 位工坊条目 ID。</param>
    /// <param name="relativePath">相对于条目安装根目录的文件路径。</param>
    /// <returns>包含读取字节或结构化失败分类的读取结果。</returns>
    SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath);
}
