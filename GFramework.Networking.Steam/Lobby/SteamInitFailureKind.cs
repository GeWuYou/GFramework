// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     结构化的 Steamworks 运行时初始化失败分类，用于在界面上区分客户端版本不匹配与常规离线降级。
/// </summary>
public enum SteamInitFailureKind
{
    /// <summary>未发生初始化失败（尚未初始化或已就绪）。</summary>
    None = 0,

    /// <summary>本机未启动 Steam 客户端或当前处于离线状态。</summary>
    NotRunning = 1,

    /// <summary>本机 Steam 客户端接口版本与当前 SDK 不匹配（如缺少所需接口版本）。</summary>
    VersionMismatch = 2,

    /// <summary>已通过 <c>RestartAppIfNecessary</c> 请求由 Steam 客户端重新拉起进程。</summary>
    RestartRequired = 3,

    /// <summary>原生 Steamworks 动态库缺失、架构不匹配或类型初始化失败。</summary>
    NativeLoadFailed = 4,

    /// <summary>其他 Steamworks 初始化错误。</summary>
    Failed = 5,
}
