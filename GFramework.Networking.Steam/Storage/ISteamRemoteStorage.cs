// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     抽象 Steamworks Remote Storage（Steam Cloud）的底层文件读写与配额查询契约，
///     以便在生产 Steamworks、本地回环模式与纯内存单元测试之间无缝切换。
/// </summary>
public interface ISteamRemoteStorage
{
    /// <summary>获取当前远端存储后端是否处于可用状态。</summary>
    bool IsAvailable
    {
        get;
    }

    /// <summary>获取当前 Steam 账号是否启用了 Steam Cloud。</summary>
    bool IsCloudEnabledForAccount
    {
        get;
    }

    /// <summary>获取当前应用是否启用了 Steam Cloud。</summary>
    bool IsCloudEnabledForApp
    {
        get;
    }

    /// <summary>检查指定云端文件是否存在。</summary>
    /// <param name="fileName">规范化后的云端相对文件路径。</param>
    /// <returns>文件存在时返回 <see langword="true" />。</returns>
    bool FileExists(string fileName);

    /// <summary>获取指定云端文件的字节大小；不存在或不可用时返回 <c>0</c>。</summary>
    /// <param name="fileName">云端相对文件路径。</param>
    /// <returns>文件字节数。</returns>
    int GetFileSize(string fileName);

    /// <summary>读取指定云端文件的全部原始字节；不存在、读取失败或不可用时返回 <see langword="null" />。</summary>
    /// <param name="fileName">云端相对文件路径。</param>
    /// <returns>原始字节数组，或 <see langword="null" />。</returns>
    byte[]? ReadAllBytes(string fileName);

    /// <summary>将原始字节内容写入指定云端文件。</summary>
    /// <param name="fileName">云端相对文件路径。</param>
    /// <param name="data">要写入的字节数组。</param>
    /// <returns>写入成功返回 <see langword="true" />。</returns>
    bool WriteAllBytes(string fileName, byte[] data);

    /// <summary>删除指定云端文件。</summary>
    /// <param name="fileName">云端相对文件路径。</param>
    /// <returns>删除成功返回 <see langword="true" />。</returns>
    bool DeleteFile(string fileName);

    /// <summary>枚举当前云端存储中的全部文件信息列表。</summary>
    /// <returns>云端文件信息只读列表。</returns>
    IReadOnlyList<SteamCloudFileInfo> ListFiles();

    /// <summary>尝试查询当前云端存储的总配额与可用空间。</summary>
    /// <param name="quota">输出配额快照。</param>
    /// <returns>查询成功返回 <see langword="true" />。</returns>
    bool TryGetQuota(out SteamCloudQuota quota);
}
