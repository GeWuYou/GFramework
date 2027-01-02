// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using GFramework.Networking.Steam.Ugc;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     引擎无关的 Steam 联机平台服务契约：统一管理 Steamworks 生命周期、回调泵取、大厅创建/加入/公开检索、
///     Overlay 好友邀请、Rich Presence、成就同步与对等传输构造。
/// </summary>
public interface ISteamPlatform : IDisposable
{
    /// <summary>获取 Steam 平台运行时是否已初始化并可用于大厅与对等通信。</summary>
    bool IsAvailable
    {
        get;
    }

    /// <summary>获取当前是否运行在显式激活的本地回环模拟模式。</summary>
    bool IsMockMode
    {
        get;
    }

    /// <summary>获取简短诊断模式标识（<c>native</c>、<c>mock</c> 或 <c>disabled</c>）。</summary>
    string DiagnosticsMode
    {
        get;
    }

    /// <summary>获取最近一次初始化失败的结构化分类。</summary>
    SteamInitFailureKind InitFailureKind
    {
        get;
    }

    /// <summary>获取最近一次初始化失败的底层详情文本（无错误或无详情时为空字符串）。</summary>
    string InitFailureDetail
    {
        get;
    }

    /// <summary>获取描述当前可用性或离线降级原因的结构化本地化提示。</summary>
    LocalizedMessage StatusNotice
    {
        get;
    }

    /// <summary>获取本地玩家的 64 位 SteamID，不可用时为 0。</summary>
    ulong LocalSteamId
    {
        get;
    }

    /// <summary>获取本地玩家的 Steam 昵称，不可用时为空字符串。</summary>
    string LocalPersonaName
    {
        get;
    }

    /// <summary>获取当前加入的 64 位 Steam 大厅标识，未入房时为 0。</summary>
    ulong ActiveLobbyId
    {
        get;
    }

    /// <summary>获取当前平台关联的 Steam Cloud（Remote Storage）底层存储访问入口。</summary>
    ISteamRemoteStorage RemoteStorage
    {
        get;
    }

    /// <summary>获取当前平台关联的 Steam 排行榜客户端入口（默认回退为空实现以保持 4.x 向后兼容）。</summary>
    ISteamLeaderboardClient Leaderboards => NullSteamLeaderboardClient.Instance;

    /// <summary>获取当前平台关联的 Steam Workshop / UGC 客户端入口（默认回退为空实现以保持向后兼容）。</summary>
    ISteamUgcClient Ugc => NullSteamUgcClient.Instance;

    /// <summary>当玩家接受好友邀请或从好友列表发起加入大厅请求时在轮询线程触发。</summary>
    event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested;

    /// <summary>当 Steam Overlay 打开或关闭时触发。</summary>
    event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated;

    /// <summary>当活跃大厅中有成员加入、离开、断线或被移出时在轮询线程触发。</summary>
    event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged;

    /// <summary>当活跃大厅收到聊天消息时在轮询线程触发。</summary>
    event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived;

    /// <summary>在宿主主线程初始化底层 Steamworks 或回环模拟运行时。</summary>
    void Initialize();

    /// <summary>在宿主主线程周期性泵取 Steam 回调或本地模拟邀请事件。</summary>
    void RunCallbacks();

    /// <summary>退出当前大厅并安全关闭底层运行时。</summary>
    void Shutdown();

    /// <summary>发布玩家当前 Rich Presence 状态，不覆盖活跃大厅的 <c>connect</c> 字段。</summary>
    /// <param name="statusKey">状态键或展示文本。</param>
    /// <param name="detail">可选附加详情。</param>
    void SetRichPresenceStatus(string statusKey, string? detail = null);

    /// <summary>
    ///     非破坏性地写入或移除单个 Rich Presence 键值对；将 <paramref name="value" /> 设为
    ///     <see langword="null" /> 或空字符串时仅移除该键而不影响其他键。
    /// </summary>
    /// <param name="key">Rich Presence 键名。</param>
    /// <param name="value">目标值；为 <see langword="null" /> 或空字符串时移除该键。</param>
    /// <returns>操作已受理返回 <see langword="true" />；平台不可用或键为空返回 <see langword="false" />。</returns>
    bool SetRichPresenceKey(string key, string? value);

    /// <summary>
    ///     非破坏性地更新 <c>steam_display</c> 本地化展示令牌及可选替换键值，保留 <c>connect</c>、<c>status</c> 与其他外部键。
    /// </summary>
    /// <param name="displayToken">Steamworks 后台配置的本地化展示令牌（如 <c>#Status_InMatch</c>）。</param>
    /// <param name="tokens">可选的模板替换键值字典。</param>
    void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens = null);

    /// <summary>非破坏性地批量移除指定 Rich Presence 键，不影响未列出的其他键。</summary>
    /// <param name="keys">待移除的键集合。</param>
    void ClearRichPresenceKeys(IEnumerable<string> keys);

    /// <summary>在平台可用时解锁并持久化单项 Steam 成就。</summary>
    /// <param name="achievementId">Steamworks 后台配置的成就 API 名称。</param>
    void UnlockAchievement(string achievementId);

    /// <summary>在平台可用时批量同步本地已解锁的 Steam 成就标识集合。</summary>
    /// <param name="achievementIds">已解锁成就的 API 名称集合。</param>
    void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds);

    /// <summary>读取指定 Steam 成就的解锁状态。</summary>
    /// <param name="achievementId">Steamworks 后台配置的成就 API 名称。</param>
    /// <param name="achieved">输出是否已解锁。</param>
    /// <returns>查询成功返回 <see langword="true" />；平台不可用或查询失败返回 <see langword="false" />。</returns>
    bool GetAchievement(string achievementId, out bool achieved);

    /// <summary>清除指定 Steam 成就的解锁状态（常用于开发测试或存档重置），并可选立即提交持久化。</summary>
    /// <param name="achievementId">Steamworks 后台配置的成就 API 名称。</param>
    /// <param name="storeStats">是否在清除后立即调用 <c>StoreStats</c> 持久化（默认 <see langword="true" />）。</param>
    /// <returns>清除成功返回 <see langword="true" />；平台不可用或名称为空返回 <see langword="false" />。</returns>
    bool ClearAchievement(string achievementId, bool storeStats = true);

    /// <summary>向 Steam 客户端报告指定成就的当前进度，触发原生进度弹窗提示。</summary>
    /// <param name="achievementId">Steamworks 后台配置的成就 API 名称。</param>
    /// <param name="currentProgress">当前已完成进度值。</param>
    /// <param name="maxProgress">成就解锁所需最大进度值（必须大于 0 且不小于 <paramref name="currentProgress" />）。</param>
    /// <returns>提交成功返回 <see langword="true" />；平台不可用或参数非法返回 <see langword="false" />。</returns>
    bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress);

    /// <summary>获取 Steam 客户端为当前应用配置的语言标识（不可用或未就绪时返回 <see langword="null" />）。</summary>
    /// <returns>Steam 语言代码（如 <c>schinese</c>、<c>english</c>）或 <see langword="null" />。</returns>
    string? GetCurrentGameLanguage();

    /// <summary>查询指定 64 位 SteamID 当前是否为目标大厅成员（平台不可用或无法查询时返回 <see langword="null" />）。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="steamId">目标玩家 64 位 SteamID。</param>
    /// <returns>属于成员返回 <see langword="true" />，不属于返回 <see langword="false" />，无法判定返回 <see langword="null" />。</returns>
    bool? IsLobbyMember(ulong lobbyId, ulong steamId);

    /// <summary>查询当前 Steam 账号是否拥有或订阅指定 AppID（可用于 DLC 与扩展包权益判定）。</summary>
    /// <param name="appId">目标 Steam AppID 或 DLC AppID。</param>
    /// <returns>已拥有返回 <see langword="true" />；平台不可用或未拥有返回 <see langword="false" />。</returns>
    bool IsSubscribedApp(uint appId);

    /// <summary>打开 Steam Overlay 指向指定 AppID 的商店页面。</summary>
    /// <param name="appId">目标 Steam AppID。</param>
    /// <returns>请求已发起返回 <see langword="true" />；平台不可用或 AppID 无效返回 <see langword="false" />。</returns>
    bool OpenStoreOverlay(uint appId);

    /// <summary>更新指定整数型 Steam 用户统计项，并可选择立即提交至 Steam 后端。</summary>
    /// <param name="statName">Steamworks 后台配置的统计 API 名称。</param>
    /// <param name="value">目标整数值。</param>
    /// <param name="storeStats">是否在设置成功后立即调用 <c>StoreStats</c> 持久化（默认 <see langword="true" />）。</param>
    /// <returns>设置成功返回 <see langword="true" />；平台不可用或名称为空返回 <see langword="false" />。</returns>
    bool SetStat(string statName, int value, bool storeStats = true);

    /// <summary>更新指定浮点型 Steam 用户统计项，并可选择立即提交至 Steam 后端。</summary>
    /// <param name="statName">Steamworks 后台配置的统计 API 名称。</param>
    /// <param name="value">目标浮点值（非有限值将被拒绝）。</param>
    /// <param name="storeStats">是否在设置成功后立即调用 <c>StoreStats</c> 持久化（默认 <see langword="true" />）。</param>
    /// <returns>设置成功返回 <see langword="true" />；平台不可用、名称为空或值非有限返回 <see langword="false" />。</returns>
    bool SetStat(string statName, float value, bool storeStats = true);

    /// <summary>尝试读取指定整数型 Steam 用户统计项。</summary>
    /// <param name="statName">Steamworks 后台配置的统计 API 名称。</param>
    /// <param name="value">输出读取到的整数值。</param>
    /// <returns>读取成功返回 <see langword="true" />；平台不可用、名称为空或统计项不存在返回 <see langword="false" />。</returns>
    bool TryGetStat(string statName, out int value);

    /// <summary>尝试读取指定浮点型 Steam 用户统计项。</summary>
    /// <param name="statName">Steamworks 后台配置的统计 API 名称。</param>
    /// <param name="value">输出读取到的浮点值。</param>
    /// <returns>读取成功返回 <see langword="true" />；平台不可用、名称为空或统计项不存在返回 <see langword="false" />。</returns>
    bool TryGetStat(string statName, out float value);

    /// <summary>将本地已修改的 Steam 用户统计项与成就状态立即提交至 Steam 后端持久化。</summary>
    /// <returns>提交请求已受理返回 <see langword="true" />；平台不可用或后端不支持返回 <see langword="false" />。</returns>
    bool StoreStats() => false;

    /// <summary>触发或确保 Steam Datagram Relay（SDR）中继网络访问已开始初始化。</summary>
    void EnsureRelayNetworkAccess();

    /// <summary>查询当前 Steam Datagram Relay（SDR）中继网络就绪状态快照。</summary>
    /// <returns>包含总体可用性、配置可用性与测速状态的 <see cref="SteamRelayNetworkStatus" />。</returns>
    SteamRelayNetworkStatus GetRelayNetworkStatus();

    /// <summary>按指定人数上限、可见性与初始键值元数据异步创建 Steam 大厅。</summary>
    /// <param name="maxMembers">大厅最大成员数量（至少为 2）。</param>
    /// <param name="visibility">大厅可见性（仅好友或公开）。</param>
    /// <param name="metadata">写入大厅的初始键值元数据字典。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含创建结果与大厅快照的异步任务。</returns>
    Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);

    /// <summary>按指定人数上限、可见性、初始可加入状态与初始键值元数据异步创建 Steam 大厅。</summary>
    /// <param name="maxMembers">大厅最大成员数量（至少为 2）。</param>
    /// <param name="visibility">大厅可见性（仅好友或公开）。</param>
    /// <param name="initiallyJoinable">大厅创建成功后是否立即允许其他玩家加入。</param>
    /// <param name="metadata">写入大厅的初始键值元数据字典。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含创建结果与大厅快照的异步任务。</returns>
    /// <remarks>
    ///     默认接口方法为兼容未覆写此重载的既有实现，会先委托给四参数
    ///     <see cref="CreateLobbyAsync(int, SteamLobbyVisibility, IReadOnlyDictionary{string, string}, CancellationToken)" />
    ///     完成建房与元数据写入，随后在 <paramref name="initiallyJoinable" /> 为 <see langword="false" /> 时调用
    ///     <see cref="SetLobbyJoinable" /> 关闭加入许可。需要在写入元数据或对外暴露前严格关闭加入许可的后端应覆写此重载。
    /// </remarks>
    async Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        bool initiallyJoinable,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
#pragma warning disable MA0004
        var result = await CreateLobbyAsync(maxMembers, visibility, metadata, cancellationToken);
#pragma warning restore MA0004
        if (result.Success && !initiallyJoinable && result.Lobby is { LobbyId: > 0 })
        {
            SetLobbyJoinable(result.Lobby.LobbyId, joinable: false);
        }

        return result;
    }

    /// <summary>按 64 位大厅 ID 异步加入已有 Steam 大厅并读取其元数据快照。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含加入结果与大厅快照的异步任务。</returns>
    Task<SteamLobbyOperationResult> JoinLobbyAsync(
        ulong lobbyId,
        CancellationToken cancellationToken = default);

    /// <summary>按给定过滤条件异步检索公开 Steam 大厅列表。</summary>
    /// <param name="query">检索过滤条件；为 <see langword="null" /> 时使用默认配置。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含匹配大厅快照集合的异步任务。</returns>
    Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
        SteamLobbyQueryOptions? query = null,
        CancellationToken cancellationToken = default);

    /// <summary>将键值元数据字典写入指定活跃大厅。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="metadata">待写入的键值对字典。</param>
    void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata);

    /// <summary>动态调整指定大厅的最大成员人数上限。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="maxMembers">新的最大成员数。</param>
    void SetLobbyMemberLimit(ulong lobbyId, int maxMembers);

    /// <summary>动态切换指定大厅的可见性（仅好友或公开）。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="visibility">目标可见性策略。</param>
    void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility);

    /// <summary>控制是否允许新玩家加入指定大厅。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="joinable">是否允许加入。</param>
    void SetLobbyJoinable(ulong lobbyId, bool joinable);

    /// <summary>离开指定大厅并清理 Rich Presence 中的 <c>connect</c> 字段。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    void LeaveLobby(ulong lobbyId);

    /// <summary>向指定活跃 Steam 大厅广播一条 UTF-8 聊天消息。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="message">待发送的非空消息正文。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>发送成功返回 <see langword="true" />；平台不可用、参数无效或超长返回 <see langword="false" />。</returns>
    Task<bool> SendLobbyChatMessageAsync(
        ulong lobbyId,
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>打开 Steam Overlay 好友邀请面板（在本地模拟模式下发送广播邀请）。</summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <returns>请求已成功发起返回 <see langword="true" />。</returns>
    bool OpenInviteOverlay(ulong lobbyId);

    /// <summary>创建绑定到 <paramref name="lobbyId" /> 的房主侧对等传输实例。</summary>
    /// <typeparam name="TEnvelope">协议信封类型。</typeparam>
    /// <param name="codec">协议报文编解码器。</param>
    /// <param name="lobbyId">关联的 64 位大厅 ID（在传输 <see cref="IDisposable.Dispose" /> 时自动退房）。</param>
    /// <param name="maxClients">允许接入的最大远程客机数量。</param>
    /// <param name="options">可选的传输配置；为 <see langword="null" /> 时使用平台默认配置。</param>
    /// <returns>已启动监听的房主侧 <see cref="SteamPeerTransport{TEnvelope}" />。</returns>
    SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        int maxClients,
        SteamPeerTransportOptions? options = null);

    /// <summary>创建连向 <paramref name="hostSteamId" /> 的客机侧对等传输实例。</summary>
    /// <typeparam name="TEnvelope">协议信封类型。</typeparam>
    /// <param name="codec">协议报文编解码器。</param>
    /// <param name="lobbyId">关联的 64 位大厅 ID（在传输 <see cref="IDisposable.Dispose" /> 时自动退房）。</param>
    /// <param name="hostSteamId">目标房主的 64 位 SteamID。</param>
    /// <param name="options">可选的传输配置；为 <see langword="null" /> 时使用平台默认配置。</param>
    /// <returns>已发起拨号的客机侧 <see cref="SteamPeerTransport{TEnvelope}" />。</returns>
    SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        ulong hostSteamId,
        SteamPeerTransportOptions? options = null);
}
