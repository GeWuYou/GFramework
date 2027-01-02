---
title: "主机席位权威、编解码与状态同步"
description: "使用 HostSeatAuthority、PeerSeatRateLimiter、SeatCommandSequenceGuard、重连协调器、零反射编解码器与复制追踪器构建稳健的主机权威联机内核。"
packages: ["GeWuYou.GFramework.Networking.Abstractions", "GeWuYou.GFramework.Networking"]
host: "any-dotnet"
key_apis: ["HostSeatAuthority", "HostSeatAuthorityOptions", "PeerSeatRateLimiter", "SeatCommandSequenceGuard<TVerdict>", "ReconnectGraceWindow", "PeerReconnectCoordinator", "PeerHeartbeatMonitor", "AutoReconnectPolicy", "PeerBackpressureController", "IPeerTransportDiagnostics", "JsonPacketCodec<TEnvelope>", "DelegatePacketCodec<TEnvelope>", "CompressedPacketCodec<TEnvelope>", "AuthoritativePeerReplicationTracker", "IPeerBroadcastReport<TEnvelope>"]
difficulty: "advanced"
---

# 主机席位权威、编解码与状态同步 {#overview}

写联机玩法时，真正让人崩溃的往往不是“连不上”，而是上线后那些只在玩家真实网络环境下暴露的边界事故：恶意客机伪造别人的玩家编号发指令；客机 Wi-Fi 抖动 3 秒重连回来，发现自己的位置被路人占了；弱网环境下同一条技能请求重发两次导致双倍扣血；或者某位玩家疯狂刷信号把主机主循环拖垮。

`GeWuYou.GFramework.Networking`（纯 .NET，无引擎依赖）把这些高频基础设施沉淀为可独立组合的组件——你可以直接放进纯 C# 领域工程，在 NUnit 里用确定性时钟测完所有异常分支，再挂到任何 `IPeerTransport<TEnvelope>` 上运行。

## 何时使用与何时不必使用 {#when-to-use}

- **适合使用**：
  - 需要主机校验身份、防止重放、支持局内断线重连和战后同步确认的联机游戏；
  - 希望协议层零反射、适配 NativeAOT，且对大型状态快照做透明压缩与体积保护；
  - 希望按对等体精确追踪全量/增量快照同步状态与逐目标广播送达情况。
- **不必使用**：
  - 仅仅在单机本地做同屏分屏（没有远程传输身份与网络丢包问题）；
  - 使用外部第三方 BaaS / 帧同步 Relay 服务且对方已经全权接管房间席位与指令校验。

## 主机席位权威与对局生命周期 {#seat-authority}

`HostSeatAuthority` 维护一张线程安全的「受信任 `peerId` ↔ 1 起始权威席位」映射表：

- 席位 `1`（`NetworkingConstants.HostSeat`）永远属于主机（`NetworkingConstants.HostPeerId == 1`）；
- 远程客机通过 `TryAttachRemotePeer` 或 `TryAttachRemotePeerToSeat` 分配到 `2..MaxSeats`；
- 可以通过 `SetSeatMetadata` / `TryGetSeatMetadata` 挂载昵称、阵营等只读元数据，`CompactLobbySeats()` 在开局前压缩空洞席位并自动搬移元数据；
- 开局调用 `BeginMatch()` 后，对局代数 `Generation` 单调递增，同时默认用 `RandomNumberGenerator` 为每个在线远程席位签发密码学随机重连令牌（默认 16 字节十六进制串，可在 `HostSeatAuthorityOptions.ReconnectTokenByteLength` 调整为 `6..64` 字节，或通过 `ReconnectTokenFactory` 注入自定义工厂）。

::: warning 永远不要信任报文里的 `PlayerId` 或 `Seat`
处理任何远端命令前，必须把传输层事件参数给出的 `e.SenderPeerId` 传给 `authority.TryGetSeatForPeer(e.SenderPeerId, out var seat)` 反查权威席位。凡是未绑定的对等体直接拒绝。
:::

当客机在对局途中意外掉线时：

- 调用 `DetachRemotePeer(peerId, out var seat, voluntaryLeave: false)` 会解绑旧 `peerId`，但**保留该席位的重连令牌**；在令牌被吊销或 `EndMatch()` 前，该席位不会被 `TryAttachRemotePeer` 分给其他新玩家。
- 客机重新连上后获得新的传输 `newPeerId`，主机调用 `TryReconnectRemotePeer(newPeerId, token, matchEnded: false, out var reclaimedSeat, out var rejectReason)`，底层以 `CryptographicOperations.FixedTimeEquals` 全量常量时间比对令牌，成功即恢复原席位；失败会给出明确的 `SeatReconnectRejectReason`（如 `MissingToken`、`InvalidToken`、`SeatAlreadyConnected`、`MatchAlreadyEnded`）。
- 如果宽限期超时或主机决定踢出该离线席位，显式调用 `RevokeReconnectToken(seat)` 释放占位；主动退房则传 `voluntaryLeave: true` 一步清掉令牌与元数据。
- 对局结束后，使用 `SetPostMatchConfirmation(senderPeerId, generation, confirmed, matchEnded)` 维护战后全员确认屏障，配合单调递增的 `generation`（或 `AdvanceGeneration()` 开启下一局）彻底杜绝上一局迟到确认误触发新一局。

```csharp
using System;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

public sealed class HostRoomController
{
    private readonly HostSeatAuthority _authority = new(new HostSeatAuthorityOptions
    {
        MaxSeats = 4,
        MaxSupportedSeats = 4,
        ReconnectTokenByteLength = 16
    });

    public int StartMatch()
    {
        // 开局前压缩空洞席位，保证有效席位连续
        _authority.CompactLobbySeats();
        return _authority.BeginMatch(issueReconnectTokens: true);
    }

    public bool OnRemoteJoinedLobby(int peerId, string nickname, out int seat)
    {
        if (!_authority.TryAttachRemotePeer(peerId, out seat))
        {
            return false;
        }

        _authority.SetSeatMetadata(seat, "name", nickname);
        return true;
    }

    public bool OnRemoteDisconnected(int peerId, bool voluntaryLeave, out int seat)
    {
        return _authority.DetachRemotePeer(
            peerId,
            out seat,
            voluntaryLeave: voluntaryLeave,
            clearPostMatchConfirmation: true);
    }

    public bool OnReconnectHandshake(
        int newPeerId,
        string? token,
        bool matchEnded,
        out int reclaimedSeat,
        out SeatReconnectRejectReason rejectReason)
    {
        return _authority.TryReconnectRemotePeer(
            newPeerId,
            token,
            matchEnded,
            out reclaimedSeat,
            out rejectReason);
    }

    public void OnGraceExpired(int offlineSeat)
    {
        // 宽限期到期后吊销令牌，允许该席位被释放或转为 AI 接管
        _authority.RevokeReconnectToken(offlineSeat);
    }

    public HostPostMatchDecision OnPostMatchReady(int senderPeerId, int generation, bool confirmed)
    {
        return _authority.SetPostMatchConfirmation(
            senderPeerId,
            generation,
            confirmed,
            matchEnded: true);
    }
}
```

## 限频与防重放保护 {#rate-limiting-and-replay}

验证完席位归属后，主机命令入口还需要挡住两类常见攻击与弱网异常：

1. **按席位冷却限频（`PeerSeatRateLimiter`）**：传入 `TimeSpan cooldown`，按 `TryConsume(seat, nowUtcTicks)` 判定是否允许通过。即使系统时钟发生回拨（`nowUtcTicks < lastTicks`），它也会自动刷新基准时间并放行，避免某个席位被永久锁死。
2. **严格递增命令序号与幂等重放缓存（`SeatCommandSequenceGuard<TVerdict>`）**：客机每发一条有副作用的操作命令（出牌、买装备、开宝箱）都携带严格递增的 `long sequence`（`> 0` 且 `< long.MaxValue`）。主机先调用 `TryAccept(seat, sequence, out var cachedVerdict, out var acceptHandle)`：
   - 返回 `SequenceCheckOutcome.Accepted`：执行领域逻辑，完成后用 `TryRecordVerdict(acceptHandle, verdict)` 写入裁决；
   - 返回 `SequenceCheckOutcome.IdempotentReplay`：客机没收到上次响应而重发了同一序号，直接把 `cachedVerdict` 回传即可，不会重复执行副作用；
   - 返回 `SequenceCheckOutcome.Replayed` 或 `InvalidSequence`：直接丢弃。

`SeatCommandAcceptHandle` 内含唯一递增令牌：就算中途调用了 `Reset()` 或从存档调用 `RestoreSeatState(seat, lastSequence)`，旧异步流程里迟到的 `TryRecordVerdict` 也会安全返回 `false`，绝不会污染新状态。

```csharp
using System;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

public sealed class HostCommandGate
{
    private readonly HostSeatAuthority _authority;
    private readonly PeerSeatRateLimiter _pingLimiter = new(TimeSpan.FromMilliseconds(400));
    private readonly SeatCommandSequenceGuard<ActionVerdict> _sequenceGuard = new();

    public HostCommandGate(HostSeatAuthority authority) => _authority = authority;

    public bool TryAllowPing(int senderPeerId, long nowUtcTicks)
    {
        return _authority.TryGetSeatForPeer(senderPeerId, out var seat)
               && _pingLimiter.TryConsume(seat, nowUtcTicks);
    }

    public ActionVerdict HandlePlayerAction(
        int senderPeerId,
        long sequence,
        Func<int, ActionVerdict> executeDomainAction)
    {
        if (!_authority.TryGetSeatForPeer(senderPeerId, out var seat))
        {
            return new ActionVerdict(Accepted: false, "unauthorized_peer");
        }

        var outcome = _sequenceGuard.TryAccept(
            seat,
            sequence,
            out var cachedVerdict,
            out var handle);

        switch (outcome)
        {
            case SequenceCheckOutcome.IdempotentReplay when cachedVerdict is not null:
                return cachedVerdict;

            case SequenceCheckOutcome.Accepted:
                var verdict = executeDomainAction(seat);
                _sequenceGuard.TryRecordVerdict(handle, verdict);
                return verdict;

            default:
                return new ActionVerdict(Accepted: false, "invalid_or_replayed_sequence");
        }
    }
}

public sealed record ActionVerdict(bool Accepted, string Code);
```

## 断线宽限期与客户端重连协调 {#reconnection}

断线重连最容易出现竞态的是**客户端状态混乱**：上一次重连尝试的超时回调还没取消，玩家又点了第二次重试，结果迟到的连接事件把新会话推坏。GFramework 为主机和客户端分别提供了轻量级、纯轮询驱动的协调工具：

```mermaid
stateDiagram-v2
    [*] --> Connected: 已进入房间
    Connected --> Disconnected: Disconnect()
    Disconnected --> Connecting: TryStart(connect, status)
    Failed --> Connecting: TryStart(connect, status)
    Connecting --> AwaitingHandshake: OnConnected(attempt)
    AwaitingHandshake --> Restoring: BeginRestore(attempt)
    Restoring --> Connected: Complete(attempt)
    Connecting --> Failed: Fail(attempt) / Advance 超时
    AwaitingHandshake --> Failed: Fail(attempt) / Advance 超时
    Restoring --> Failed: Fail(attempt) / Advance 超时
    Connected --> Stopped: Stop()
    Disconnected --> Stopped: Stop()
    Failed --> Stopped: Stop()
    Stopped --> [*]
```

- **主机侧 `ReconnectGraceWindow`**：为每个掉线席位持有一个窗口。掉线时调用 `Start(seat, seconds)`，重连令牌通过主机校验后调用 `Cancel(seat)`；主机每帧轮询推进 `Advance(deltaSeconds)`，仅在到期当次返回 `true`（此时由你的游戏决定吊销重连令牌 `RevokeReconnectToken(seat)`、切 AI 或结束对局）。`SecondsRemaining` 返回向上取整秒数，方便直接绑定到 UI 倒计时。
- **客户端侧 `PeerReconnectCoordinator`**：单次重连从「底层建连 → 协议握手 → 应用权威快照」共享一份总超时预算（默认 `15` 秒），并在每次 `TryStart` 时分配递增的本地 `Attempt` 编号。**它不订阅传输事件、不发包、也不自动重试**，由调用方完全掌控节奏。

```csharp
using System;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Authority;
using GFramework.Networking.Transport;

public sealed class ReconnectFlowSample
{
    private readonly ReconnectGraceWindow _hostGrace = new();
    private readonly PeerReconnectCoordinator _clientReconnect = new(timeoutSeconds: 15);

    public void TickHostGrace(double deltaSeconds, HostSeatAuthority authority)
    {
        if (_hostGrace.IsWaiting && _hostGrace.Seat is { } seat && _hostGrace.Advance(deltaSeconds))
        {
            authority.RevokeReconnectToken(seat);
        }
    }

    public bool TryClientReconnect<TEnvelope>(
        IPeerTransport<TEnvelope> transport,
        Action<long> subscribeForAttempt)
    {
        // 在 TryStart 委托内先捕获当前 session.Attempt 再订阅事件并拨号
        return _clientReconnect.TryStart(() =>
        {
            var attempt = _clientReconnect.Attempt;
            subscribeForAttempt(attempt);
            return transport.TryReconnect();
        }, transport as IPeerConnectionStatus);
    }

    public void OnTransportConnected(long capturedAttempt, Action sendReconnectHandshake)
    {
        if (_clientReconnect.OnConnected(capturedAttempt))
        {
            sendReconnectHandshake();
        }
    }

    public void OnHostSnapshotAccepted(long capturedAttempt, Action applySnapshot)
    {
        if (_clientReconnect.BeginRestore(capturedAttempt))
        {
            applySnapshot();
            _clientReconnect.Complete(capturedAttempt);
        }
    }

    public void TickClientReconnect<TEnvelope>(double deltaSeconds, IPeerTransport<TEnvelope> transport)
    {
        if (_clientReconnect.Advance(deltaSeconds))
        {
            transport.Close();
        }
    }
}
```

::: tip 关于 `IPeerConnectionStatus.CanReconnect`
ENet、内存环回和 Steam 传输都实现了 `IPeerConnectionStatus`。`CanReconnect` 只表示底层传输处于未激活且保留了历史端点，能否真正重回对局仍需由业务层校验重连令牌、房间状态与席位资格。永久离开房间时请调用 `_clientReconnect.Stop()` 并 `Dispose()` 传输。
:::

## 零反射报文编解码与压缩 {#codecs}

所有传输层都通过 `IPacketCodec<TEnvelope>` 收发报文。你可以按带宽与性能需求在三种内置编解码器之间选择或组合：

| 编解码器 | 线格式 | 适用场景 | 安全守卫 |
| --- | --- | --- | --- |
| `JsonPacketCodec<TEnvelope>` | UTF-8 JSON（源生成 `JsonTypeInfo<TEnvelope>`） | 绝大多数回合制、合作、大厅与调试期协议 | 零反射、`maxPayloadBytes` 上限、可选 `validator` 回调 |
| `DelegatePacketCodec<TEnvelope>` | 自定义紧凑二进制 | 高频输入帧、位打包快照、已有自定义二进制协议 | 非空检查、`maxPayloadBytes` 上限 |
| `CompressedPacketCodec<TEnvelope>` | 1 字节帧头（`0x00` 原始 / `0x01` Brotli）+ 载荷 | 断线重连全量快照、大地图/背包同步 | 小包直通（默认 `< 512` 字节不压）、解压炸弹上限 `maxUncompressedBytes` |

```csharp
using System;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json.Serialization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;

public static class CodecFactory
{
    public static IPacketCodec<GamePacket> CreateCompressedJsonCodec()
    {
        // 内层上限与 CompressedPacketCodec.MaxUncompressedBytes 对齐，
        // 线上实际字节数再由 maxWirePayloadBytes 严格约束。
        var inner = new JsonPacketCodec<GamePacket>(
            GamePacketJsonContext.Default.GamePacket,
            maxPayloadBytes: 4 * 1024 * 1024,
            validator: packet => packet.ProtocolVersion == 1 ? null : "unsupported_protocol");

        return new CompressedPacketCodec<GamePacket>(
            inner,
            maxWirePayloadBytes: 256 * 1024,
            maxUncompressedBytes: 4 * 1024 * 1024,
            compressionThresholdBytes: 512,
            compressionLevel: CompressionLevel.Fastest);
    }

    public static IPacketCodec<InputFrame> CreateBinaryInputCodec()
    {
        return new DelegatePacketCodec<InputFrame>(
            encoder: frame =>
            {
                var buffer = new byte[12];
                BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(0, 8), frame.Tick);
                BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(8, 4), frame.Buttons);
                return buffer;
            },
            decoder: (ReadOnlySpan<byte> payload, out InputFrame? frame, out string? error) =>
            {
                if (payload.Length != 12)
                {
                    frame = null;
                    error = "invalid_input_frame_length";
                    return false;
                }

                var tick = BinaryPrimitives.ReadInt64LittleEndian(payload[..8]);
                var buttons = BinaryPrimitives.ReadInt32LittleEndian(payload[8..12]);
                frame = new InputFrame(tick, buttons);
                error = null;
                return true;
            },
            maxPayloadBytes: 64);
    }
}

public sealed record GamePacket(int ProtocolVersion, string Kind, string Payload);

public sealed record InputFrame(long Tick, int Buttons);

[JsonSerializable(typeof(GamePacket))]
internal partial class GamePacketJsonContext : JsonSerializerContext;
```

## 权威快照复制与逐目标广播 {#replication}

当主机同时维护 3 位客机的同步状态时，常会遇到“客机 A 刚重连进来需要全量快照，客机 B、C 只需轻量增量帧；且如果发给 B 的增量帧被底层传输拒绝，下一拍必须自动回退给 B 补全量”的需求。

`AuthoritativePeerReplicationTracker`（位于 `GFramework.Networking.Replication`）与传输层的可选能力 `IPeerBroadcastReport<TEnvelope>` 正是为这个闭环设计的：

- 新客机连入时调用 `TrackPeer(peerId)`，默认标记 `RequiresFullSync == true`；切场景、读档或开新局时调用 `MarkAllFullSyncRequired()`；
- 每次提交发送后调用 `RecordDelivery(peerId, tick, isFullSync, succeeded, encodedByteCount)`：如果 `succeeded == false`，追踪器会自动递增 `ConsecutiveSendFailures` 并将该对等体回退为 `RequiresFullSync = true`；
- 收到客机回传的确认刻时调用 `RecordAck(peerId, acknowledgedTick)`，并可通过 `TryGetState` / `CaptureSnapshots()` 读取只读 `PeerReplicationState` 用于 HUD 诊断或剔除长期失步连接；
- 主机广播统一增量帧时，通过 `IPeerBroadcastReport<TEnvelope>.TryBroadcast(envelope, outcomes, reliable)` 复用同一个 `List<PeerSendOutcome>`，编码一次即可拿回每个对等体的本地提交结果。

```csharp
using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Replication;

public sealed class HostReplicationLoop<TEnvelope>
{
    private readonly AuthoritativePeerReplicationTracker _tracker = new();
    private readonly List<PeerSendOutcome> _broadcastOutcomes = [];

    public void OnPeerConnected(int peerId) => _tracker.TrackPeer(peerId);

    public void OnPeerDisconnected(int peerId) => _tracker.RemovePeer(peerId);

    public void SyncTick(
        IPeerTransport<TEnvelope> hostTransport,
        long tick,
        TEnvelope fullSnapshot,
        TEnvelope deltaFrame)
    {
        // 1. 先为需要全量基线的对等体单独下发完整快照
        foreach (var state in _tracker.CaptureSnapshots())
        {
            if (!state.RequiresFullSync)
            {
                continue;
            }

            var result = hostTransport.TrySend(fullSnapshot, state.PeerId, reliable: true);
            _tracker.RecordDelivery(
                state.PeerId,
                tick,
                isFullSync: true,
                result.Succeeded,
                result.EncodedByteCount);
        }

        // 2. 其余场景或后续增量帧可通过 TryBroadcast 一次编码并按对等体记账
        if (hostTransport is IPeerBroadcastReport<TEnvelope> reporter)
        {
            var summary = reporter.TryBroadcast(deltaFrame, _broadcastOutcomes, reliable: false);
            foreach (var outcome in _broadcastOutcomes)
            {
                _tracker.RecordDelivery(
                    outcome.PeerId,
                    tick,
                    isFullSync: false,
                    outcome.Succeeded,
                    summary.EncodedByteCount);
            }
        }
    }
}
```

::: info 嵌套广播注意独立列表
`TryBroadcast` 每次调用都会先清空传入的 `outcomes` 列表。如果你在 `PacketSendFailed` 回调里又触发了一次嵌套广播，务必为嵌套调用传入另一个独立的 `List<PeerSendOutcome>`。此外，本地提交成功只表示传输层接收了报文，是否已到达远端仍由应用层 `RecordAck` 确认。
:::

## 联机可靠性原语：心跳、自动重连与背压 {#reliability-primitives}

`GFramework.Networking.Reliability` 提供三套零引擎依赖、支持注入确定性时钟的纯 C# 可靠性组件，可与 `IPeerTransportDiagnostics`（`PeerTransportDiagnosticsSnapshot`）直接联动：

- **`PeerHeartbeatMonitor`**：负责心跳发送调度（`TryConsumeDueHeartbeat`）、在 `RecordHeartbeatReceived(sequence)` 时计算 EWMA RTT 与抖动样本，并按静默时长评估 `Healthy` / `Suspect` / `TimedOut`，内部防御时钟倒退与时间溢出。
- **`AutoReconnectPolicy`**：提供指数退避（`BaseDelay` / `MaxDelay` / `BackoffMultiplier`）、可注入确定性抖动、最大重试预算、遇到不可恢复 `PeerDisconnectReason` 立即停止以及稳定在线后的冷却重置（`NotifyConnected` / `TryResetCooldownIfStable`）。
- **`PeerBackpressureController`**：基于在途消息数与待发字节双维度低/高水位迟滞阈值，输出 `Normal` / `Throttle` / `DropNonCritical` / `DisconnectProtection` 分级降级建议，可直接消费任意 `IPeerTransportDiagnostics` 实现采出的诊断快照。

```csharp
using System;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Reliability;

public sealed class PeerHealthController
{
    private readonly PeerHeartbeatMonitor _heartbeat = new(new PeerHeartbeatOptions
    {
        Interval = TimeSpan.FromSeconds(2),
        SuspectThreshold = TimeSpan.FromSeconds(5),
        TimeoutThreshold = TimeSpan.FromSeconds(10),
    });

    private readonly AutoReconnectPolicy _reconnect = new(new AutoReconnectPolicyOptions
    {
        BaseDelay = TimeSpan.FromSeconds(1),
        MaxDelay = TimeSpan.FromSeconds(16),
        MaxAttempts = 5,
    });

    private readonly PeerBackpressureController _backpressure = new();

    public BackpressureAction SamplePeer(IPeerTransportDiagnostics diagnostics, int peerId)
    {
        if (diagnostics.TryCapturePeerDiagnostics(peerId, out var snapshot))
        {
            return _backpressure.Update(snapshot).Action;
        }

        return BackpressureAction.Normal;
    }

    public AutoReconnectDecision OnDisconnected(PeerDisconnectReason reason)
        => _reconnect.ScheduleNextAttempt(reason);

    public PeerHeartbeatStatus PollHeartbeat(Action<long> sendPing)
    {
        if (_heartbeat.TryConsumeDueHeartbeat(out var sequence))
        {
            sendPing(sequence);
        }

        return _heartbeat.Evaluate();
    }
}
```

## 常见踩坑 {#common-pitfalls}

- **在异步回调里读取 `session.Attempt` 而非订阅时捕获的局部变量**：如果玩家点了重试，`session.Attempt` 已经变成新编号，此时旧连接的回调若读取 `session.Attempt` 会把新尝试误推到错误阶段。务必在 `TryStart` 委托里捕获 `var attempt = session.Attempt;` 并在回调中传入该局部变量。
- **宽限期超时后忘了调用 `RevokeReconnectToken(seat)`**：对局进行期间，只要离线席位还保留着重连令牌，`TryAttachRemotePeer` 就不会把该席位分配给其他人。如果在 `ReconnectGraceWindow.Advance` 返回 `true` 后忘记吊销令牌，空位会一直锁到 `EndMatch()`。
- **`CompressedPacketCodec` 的内层上限配置过小**：如果你想发送 1 MiB 未压缩快照（压完约 120 KiB），必须把内层 `JsonPacketCodec.maxPayloadBytes` 也设为 `>= 1 MiB`（与 `maxUncompressedBytes` 对齐），否则在压缩之前内层编解码器就已经以 `payload_too_large` 拒绝编码了。
- **把 `DeterministicRandom` 当作重连令牌生成器**：玩法层的确定性随机数用于复盘同步，绝不可用于安全凭证；请保留 `HostSeatAuthority` 默认的 `RandomNumberGenerator` 令牌签发机制。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Godot ENet 与局域网发现", "description": "将主机权威与编解码器接到 GodotEnetPeerTransport 与 UDP 局域网发现。", "href": "/networking/enet-lan", "badge": "Godot / LAN"},
  {"title": "Steam 联机、大厅与平台能力", "description": "通过 SteamPeerTransport 与 Valve SDR 将同一套协议扩展到互联网好友联机。", "href": "/networking/steam", "badge": "Steam"},
  {"title": "接入游戏网络同步", "description": "结合 CQRS 与同步事件总线整理主机权威架构与安全清单。", "href": "/best-practices/multiplayer", "badge": "架构实践"},
  {"title": "网络接口契约", "description": "查阅 GeWuYou.GFramework.Networking.Abstractions 的完整类型清单。", "href": "/abstractions/networking-abstractions", "badge": "参考"}
]' />
