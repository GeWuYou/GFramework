// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     表示 Steam Workshop / UGC 操作的结构化失败分类，供调用方按类型区分离线、缺失、未安装、路径非法或超时等错误。
/// </summary>
public enum SteamUgcFailureKind
{
    /// <summary>操作成功，无失败原因。</summary>
    None = 0,

    /// <summary>Steam UGC 服务当前不可用或平台尚未初始化。</summary>
    Unavailable = 1,

    /// <summary>请求参数非法（例如条目 ID 为 0、空查询列表或包含非法路径穿越片段）。</summary>
    InvalidRequest = 2,

    /// <summary>指定的工坊条目或条目内文件不存在。</summary>
    NotFound = 3,

    /// <summary>指定的工坊条目尚未下载或安装到本地目录。</summary>
    NotInstalled = 4,

    /// <summary>无权限访问指定工坊条目或本地目录。</summary>
    AccessDenied = 5,

    /// <summary>Steamworks 远端或本地文件系统发生 I/O 错误。</summary>
    IoFailure = 6,

    /// <summary>等待 Steamworks 异步回调超出操作时限。</summary>
    Timeout = 7,

    /// <summary>操作被外部取消令牌或平台关闭流程取消。</summary>
    Cancelled = 8,

    /// <summary>未归类的其他错误。</summary>
    Unknown = 9,
}
