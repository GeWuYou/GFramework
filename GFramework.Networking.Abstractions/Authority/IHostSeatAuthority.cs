// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     定义联机主机侧的席位绑定、断线重连令牌、对局代数与战后确认屏障权威契约。
/// </summary>
/// <remarks>
///     所有远程命令都应通过 <see cref="TryGetSeatForPeer" /> 由受信任的传输对等体标识反查权威席位，
///     严禁采信客户端报文内自报的玩家或席位字段。
/// </remarks>
public interface IHostSeatAuthority
{
    /// <summary>
    ///     获取当前房间允许的最大席位数（含主机，至少为 2）。
    /// </summary>
    int MaxSeats
    {
        get;
    }

    /// <summary>
    ///     获取该权威实例支持的席位上限。
    /// </summary>
    int MaxSupportedSeats
    {
        get;
    }

    /// <summary>
    ///     获取当前对局生效的席位总数；未开局时为 0。
    /// </summary>
    int ActiveSeatCount
    {
        get;
    }

    /// <summary>
    ///     获取当前是否处于已开局状态。
    /// </summary>
    bool MatchStarted
    {
        get;
    }

    /// <summary>
    ///     获取单调递增的对局代数，用于过滤过期状态帧与旧局战后确认。
    /// </summary>
    int Generation
    {
        get;
    }

    /// <summary>
    ///     获取当前是否至少绑定了一名远程对等体。
    /// </summary>
    bool HasRemotePeer
    {
        get;
    }

    /// <summary>
    ///     获取当前最小的已绑定远程对等体标识；无远程对等体时为 <see langword="null" />。
    /// </summary>
    int? LowestRemotePeerId
    {
        get;
    }

    /// <summary>
    ///     获取当前已连接远程对等体标识到权威席位编号的只读快照。
    /// </summary>
    IReadOnlyDictionary<int, int> ConnectedRemotePeers
    {
        get;
    }

    /// <summary>
    ///     获取当前已连接远程对等体标识的有序只读快照。
    /// </summary>
    IReadOnlyCollection<int> RemotePeerIds
    {
        get;
    }

    /// <summary>
    ///     在开局前动态调整房间最大席位数；不得小于当前已占用的最高席位。
    /// </summary>
    /// <param name="maxSeats">新的最大席位数。</param>
    /// <returns>调整成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TrySetMaxSeats(int maxSeats);

    /// <summary>
    ///     将通过握手的远程对等体分配到最低空闲远程席位（开局前为 2..MaxSeats，开局后受限于 2..ActiveSeatCount，
    ///     且跳过已保留断线重连令牌的离线席位）。
    /// </summary>
    /// <param name="peerId">远程对等体标识（必须大于主机保留标识）。</param>
    /// <param name="assignedSeat">成功时输出分配到的 1 起始席位编号。</param>
    /// <returns>分配成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryAttachRemotePeer(int peerId, out int assignedSeat);

    /// <summary>
    ///     将远程对等体直接绑定至指定的空闲远程席位（开局前为 2..MaxSeats，开局后受限于 2..ActiveSeatCount，
    ///     且开局后拒绝覆盖仍保留断线重连令牌的离线席位）。
    /// </summary>
    /// <param name="peerId">远程对等体标识。</param>
    /// <param name="targetSeat">目标远程席位编号（2..MaxSeats）。</param>
    /// <returns>绑定成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryAttachRemotePeerToSeat(int peerId, int targetSeat);

    /// <summary>
    ///     按受信任的对等体标识解析其权威绑定席位；主机保留标识固定解析为席位 1。
    /// </summary>
    /// <param name="peerId">传输层提供的对等体标识。</param>
    /// <param name="seat">成功时输出权威席位编号。</param>
    /// <returns>找到有效绑定返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryGetSeatForPeer(int peerId, out int seat);

    /// <summary>
    ///     按席位编号反查当前绑定的传输对等体标识；席位 1 固定解析为主机保留标识。
    /// </summary>
    /// <param name="seat">1 起始席位编号。</param>
    /// <param name="peerId">成功时输出绑定的对等体标识。</param>
    /// <returns>该席位当前在线返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryGetPeerForSeat(int seat, out int peerId);

    /// <summary>
    ///     释放已断开连接的远程对等体绑定。
    /// </summary>
    /// <param name="peerId">断开的远程对等体标识。</param>
    /// <param name="detachedSeat">成功时输出被释放的席位编号。</param>
    /// <param name="voluntaryLeave">为主动离开时吊销该席位的断线重连令牌；意外断线时保留令牌。</param>
    /// <param name="clearPostMatchConfirmation">为 <see langword="true" /> 时同步移除该席位的战后确认记录。</param>
    /// <returns>找到并释放绑定返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool DetachRemotePeer(
        int peerId,
        out int detachedSeat,
        bool voluntaryLeave = false,
        bool clearPostMatchConfirmation = false);

    /// <summary>
    ///     标记对局正式开始、签发或应用断线重连令牌，并递增对局代数。
    /// </summary>
    /// <param name="activeSeatCount">可选的本局生效席位总数；为空时按当前最高已占席位与 2 的较大值确定。</param>
    /// <param name="issueReconnectTokens">是否为当前在线远程席位签发断线重连令牌。</param>
    /// <param name="presetReconnectTokens">可选的预设席位重连令牌映射（如从持久化存档恢复对局时复用凭证）。</param>
    /// <returns>递增后的最新对局代数。</returns>
    int BeginMatch(
        int? activeSeatCount = null,
        bool issueReconnectTokens = true,
        IReadOnlyDictionary<int, string>? presetReconnectTokens = null);

    /// <summary>
    ///     在当前已开局会话内递增对局代数（如房主重开本局）。
    /// </summary>
    /// <param name="resetPostMatchConfirmations">是否清空战后确认记录。</param>
    /// <param name="reissueReconnectTokens">是否为当前在线远程席位重新签发重连令牌。</param>
    /// <returns>递增后的最新对局代数。</returns>
    int AdvanceGeneration(
        bool resetPostMatchConfirmations = true,
        bool reissueReconnectTokens = false);

    /// <summary>
    ///     结束当前对局并退回大厅态，清空战后确认状态。
    /// </summary>
    /// <param name="clearReconnectTokens">是否同时清空已签发的断线重连令牌。</param>
    void EndMatch(bool clearReconnectTokens = true);

    /// <summary>
    ///     查询指定远程席位当前的断线重连令牌（仅供主机下发给对应席位，禁止写入日志）。
    /// </summary>
    /// <param name="seat">远程席位编号。</param>
    /// <returns>令牌字符串；不存在时返回 <see langword="null" />。</returns>
    string? GetReconnectToken(int seat);

    /// <summary>
    ///     显式为指定远程席位设置或替换断线重连令牌。
    /// </summary>
    /// <param name="seat">远程席位编号。</param>
    /// <param name="token">非空重连令牌，不得与其它席位令牌冲突。</param>
    /// <returns>设置成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TrySetReconnectToken(int seat, string token);

    /// <summary>
    ///     吊销指定远程席位当前保留的断线重连令牌，使该席位不再接受旧令牌重连，并在离线时恢复为可普通接入的空位。
    /// </summary>
    /// <param name="seat">远程席位编号。</param>
    /// <returns>该席位原先存在重连令牌并成功吊销时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool RevokeReconnectToken(int seat);

    /// <summary>
    ///     校验断线重连令牌并将新连入的远程对等体重新绑定到原离线席位。
    /// </summary>
    /// <param name="newPeerId">新建立连接的远程对等体标识。</param>
    /// <param name="reconnectToken">客户端提交的重连令牌。</param>
    /// <param name="matchEnded">当前对局是否已经结束。</param>
    /// <param name="reclaimedSeat">成功时输出恢复绑定的席位编号。</param>
    /// <param name="rejectReason">失败时输出标准拒因；成功时为 <see cref="SeatReconnectRejectReason.None" />。</param>
    /// <returns>认领成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryReconnectRemotePeer(
        int newPeerId,
        string? reconnectToken,
        bool matchEnded,
        out int reclaimedSeat,
        out SeatReconnectRejectReason rejectReason);

    /// <summary>
    ///     记录或取消某个在线席位的战后退出确认状态，并返回当前权威屏障状态。
    /// </summary>
    /// <param name="senderPeerId">提交确认的发送方对等体标识。</param>
    /// <param name="generation">请求携带的对局代数。</param>
    /// <param name="confirmed">为 <see langword="true" /> 表示确认退出，为 <see langword="false" /> 表示撤销确认。</param>
    /// <param name="matchEnded">当前对局是否已经结束。</param>
    /// <param name="rejectWhenAlreadyCompleted">当全员已达成确认时是否拒绝进一步变更。</param>
    /// <returns>战后确认裁决结果。</returns>
    HostPostMatchDecision SetPostMatchConfirmation(
        int senderPeerId,
        int generation,
        bool confirmed,
        bool matchEnded,
        bool rejectWhenAlreadyCompleted = true);

    /// <summary>
    ///     获取当前战后全员确认屏障的权威快照。
    /// </summary>
    /// <returns>战后确认屏障状态。</returns>
    HostPostMatchBarrierState GetPostMatchBarrierState();

    /// <summary>
    ///     清空当前已记录的所有战后确认状态。
    /// </summary>
    void ResetPostMatchConfirmations();

    /// <summary>
    ///     构建当前房间席位名册的只读快照。
    /// </summary>
    /// <param name="activeSeatsOnly">为 <see langword="true" /> 且已开局时仅返回本局生效席位，否则返回 1..MaxSeats 全部席位。</param>
    /// <returns>按席位升序排列的只读名册。</returns>
    IReadOnlyList<HostSeatRosterEntry> BuildRoster(bool activeSeatsOnly = false);

    /// <summary>
    ///     在开局前将当前在线的远程席位紧缩到连续最低席位编号（<c>2..N</c>），并同步迁移对应席位元数据；
    ///     已开局或无需移动时返回空映射。
    /// </summary>
    /// <returns>发生变动的旧席位到新席位映射字典。</returns>
    IReadOnlyDictionary<int, int> CompactLobbySeats();

    /// <summary>
    ///     为指定席位写入或覆盖键值展示元数据（例如昵称、准备状态、职业标识）。
    /// </summary>
    /// <param name="seat">1 起始席位编号。</param>
    /// <param name="key">非空元数据键。</param>
    /// <param name="value">元数据值。</param>
    void SetSeatMetadata(int seat, string key, string value);

    /// <summary>
    ///     查询指定席位的元数据键值。
    /// </summary>
    /// <param name="seat">1 起始席位编号。</param>
    /// <param name="key">元数据键。</param>
    /// <param name="value">命中时输出对应值，未命中输出空字符串。</param>
    /// <returns>存在该键返回 <see langword="true" />。</returns>
    bool TryGetSeatMetadata(int seat, string key, out string value);

    /// <summary>
    ///     获取指定席位全部元数据的只读快照副本。
    /// </summary>
    /// <param name="seat">1 起始席位编号。</param>
    /// <returns>元数据只读字典快照。</returns>
    IReadOnlyDictionary<string, string> GetSeatMetadataSnapshot(int seat);

    /// <summary>
    ///     移除指定席位的单个元数据键。
    /// </summary>
    /// <param name="seat">1 起始席位编号。</param>
    /// <param name="key">元数据键。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    bool RemoveSeatMetadata(int seat, string key);

    /// <summary>
    ///     清空指定席位的全部元数据。
    /// </summary>
    /// <param name="seat">1 起始席位编号。</param>
    void ClearSeatMetadata(int seat);
}
