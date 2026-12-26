// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;
using Steamworks;

namespace GFramework.Networking.Steam.Tests.Transport;

/// <summary>
///     验证 <see cref="SteamworksSocketsBackend" /> 的单次轮询条数上限、超限载荷零分配释放与释放后原生调用阻断。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamworksSocketsBackendTests
{
    /// <summary>
    ///     验证构造函数拒绝非正数的单次轮询条数上限或单条载荷字节上限。
    /// </summary>
    [Test]
    public void Constructor_ShouldRejectNonPositiveLimits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamworksSocketsBackend(onDisposed: null, maxMessagesPerReceive: 0, maxMessageSizeBytes: 1024));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamworksSocketsBackend(onDisposed: null, maxMessagesPerReceive: 64, maxMessageSizeBytes: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamworksSocketsBackend(onDisposed: null, maxMessagesPerReceive: -1, maxMessageSizeBytes: 1024));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamworksSocketsBackend(onDisposed: null, maxMessagesPerReceive: 64, maxMessageSizeBytes: -1));
    }

    /// <summary>
    ///     验证 <see cref="SteamworksSocketsBackend.ReceiveMessages(uint, int, Action{byte[]})" /> 遵守单次报文预算，
    ///     不无界循环且按剩余预算向原生层请求批次大小。
    /// </summary>
    [Test]
    public void ReceiveMessages_ShouldCapDrainedMessagesPerPollToBudget()
    {
        var native = new FakeNativeSockets();
        for (var i = 0; i < 300; i++)
        {
            native.EnqueueMessage(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"msg-{i}")));
        }

        using var backend = new SteamworksSocketsBackend(
            onDisposed: null,
            maxMessagesPerReceive: 256,
            maxMessageSizeBytes: 4096,
            native: native);

        var firstBatch = new List<string>();
        backend.ReceiveMessages(10u, payload => firstBatch.Add(Encoding.UTF8.GetString(payload)));

        Assert.Multiple(() =>
        {
            Assert.That(firstBatch, Has.Count.EqualTo(256));
            Assert.That(native.ReleasedMessageIds, Has.Count.EqualTo(256));
            Assert.That(native.RemainingMessageCount, Is.EqualTo(44));
        });

        var cappedBatch = new List<string>();
        backend.ReceiveMessages(10u, maxMessages: 10, payload => cappedBatch.Add(Encoding.UTF8.GetString(payload)));

        Assert.Multiple(() =>
        {
            Assert.That(cappedBatch, Has.Count.EqualTo(10));
            Assert.That(native.LastRequestedBatchSize, Is.EqualTo(10));
            Assert.That(native.RemainingMessageCount, Is.EqualTo(34));
        });
    }

    /// <summary>
    ///     验证断连前排空接口 <see cref="SteamworksSocketsBackend.ReceiveAllPendingMessages" /> 会按有界原生批次循环排空
    ///     超过单次轮询上限（如 300 条）的全部已到达报文，避免截断断连前已入队的可靠消息。
    /// </summary>
    [Test]
    public void ReceiveAllPendingMessages_ShouldDrainEntireBacklogInBoundedNativeBatches()
    {
        var native = new FakeNativeSockets();
        for (var i = 0; i < 300; i++)
        {
            native.EnqueueMessage(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"final-{i}")));
        }

        using var backend = new SteamworksSocketsBackend(
            onDisposed: null,
            maxMessagesPerReceive: 256,
            maxMessageSizeBytes: 4096,
            native: native);

        var drained = new List<string>();
        backend.ReceiveAllPendingMessages(10u, payload => drained.Add(Encoding.UTF8.GetString(payload)));

        Assert.Multiple(() =>
        {
            Assert.That(drained, Has.Count.EqualTo(300));
            Assert.That(drained[0], Is.EqualTo("final-0"));
            Assert.That(drained[^1], Is.EqualTo("final-299"));
            Assert.That(native.RemainingMessageCount, Is.EqualTo(0));
            Assert.That(native.ReleasedMessageIds, Has.Count.EqualTo(300));
        });
    }

    /// <summary>
    ///     验证超出单条消息上限的原生载荷在分配托管数组之前即被拒绝，且原生消息句柄仍被可靠释放，
    ///     同批次内其余合法消息正常投递。
    /// </summary>
    [Test]
    public void ReceiveMessages_ShouldRejectOversizedPayloadBeforeAllocationAndReleaseNativeMessage()
    {
        var native = new FakeNativeSockets();
        var validFirstId = native.EnqueueMessage(Encoding.UTF8.GetBytes("ok-1"));
        var oversizedExactId = native.EnqueueOversizedMessage(17);
        var oversizedHugeId = native.EnqueueOversizedMessage(int.MaxValue);
        var validSecondId = native.EnqueueMessage(Encoding.UTF8.GetBytes("ok-2"));

        using var backend = new SteamworksSocketsBackend(
            onDisposed: null,
            maxMessagesPerReceive: 64,
            maxMessageSizeBytes: 16,
            native: native);

        var delivered = new List<string>();
        backend.ReceiveMessages(10u, payload => delivered.Add(Encoding.UTF8.GetString(payload)));

        Assert.Multiple(() =>
        {
            Assert.That(delivered, Is.EqualTo(["ok-1", "ok-2"]));
            Assert.That(native.CopiedMessageIds, Is.EqualTo([validFirstId, validSecondId]));
            Assert.That(native.ReleasedMessageIds, Is.EqualTo([validFirstId, oversizedExactId, oversizedHugeId, validSecondId]));
        });
    }

    /// <summary>
    ///     验证释放后端时会关闭已追踪的原生监听与连接句柄，且释放后全部方法不再触发任何原生调用。
    /// </summary>
    [Test]
    public void Dispose_ShouldCloseTrackedSocketsAndSuppressAllSubsequentNativeCalls()
    {
        var native = new FakeNativeSockets();
        var backend = new SteamworksSocketsBackend(
            onDisposed: null,
            maxMessagesPerReceive: 64,
            maxMessageSizeBytes: 1024,
            native: native);

        var listenHandle = backend.CreateListenSocket(0);
        Assert.That(listenHandle, Is.EqualTo(1u));
        Assert.That(backend.AcceptConnection(42u), Is.True);

        backend.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(backend.IsDisposed, Is.True);
            Assert.That(native.ClosedConnections, Is.EqualTo([42u]));
            Assert.That(native.ClosedListenSockets, Is.EqualTo([1u]));
        });

        var callsBeforePostDispose = native.TotalNativeCalls;
        Assert.Multiple(() =>
        {
            Assert.That(backend.CreateListenSocket(0), Is.EqualTo(0u));
            Assert.That(backend.Connect(76561198000000001UL, 0), Is.EqualTo(0u));
            Assert.That(backend.AcceptConnection(99u), Is.False);
            Assert.That(backend.TrySendMessage(42u, "hi"u8, reliable: true, out var errorCode), Is.False);
            Assert.That(errorCode, Is.EqualTo("backend_disposed"));
            Assert.That(backend.TryGetConnectionDiagnostics(42u, out _), Is.False);
        });

        backend.CloseListenSocket(listenHandle);
        backend.CloseConnection(42u, 1000, "after_dispose", enableLinger: false);
        backend.FlushMessages(42u);
        backend.ReceiveMessages(42u, static _ => Assert.Fail("Disposed backend must not deliver messages."));
        backend.Dispose();

        Assert.That(native.TotalNativeCalls, Is.EqualTo(callsBeforePostDispose));
    }

    private sealed class FakeNativeSockets : ISteamworksNativeSockets
    {
        private readonly Queue<int> _pendingIds = new();
        private readonly Dictionary<int, (byte[]? Payload, int ReportedSize)> _messages = [];
        private int _nextMessageId = 1;

        /// <summary>获取尚未被原生接收调用取出的待处理消息数量。</summary>
        internal int RemainingMessageCount => _pendingIds.Count;

        /// <summary>获取最近一次原生接收调用请求的批次大小。</summary>
        internal int LastRequestedBatchSize
        {
            get; private set;
        }

        /// <summary>获取累计发生的原生套接字调用总次数。</summary>
        internal int TotalNativeCalls
        {
            get; private set;
        }

        /// <summary>获取已完成托管拷贝的消息标识列表。</summary>
        internal List<int> CopiedMessageIds { get; } = [];

        /// <summary>获取已释放的原生消息标识列表。</summary>
        internal List<int> ReleasedMessageIds { get; } = [];

        /// <summary>获取已关闭的连接句柄列表。</summary>
        internal List<uint> ClosedConnections { get; } = [];

        /// <summary>获取已关闭的监听套接字句柄列表。</summary>
        internal List<uint> ClosedListenSockets { get; } = [];

        /// <summary>入队一条包含真实载荷的测试消息并返回其标识。</summary>
        internal int EnqueueMessage(byte[] payload)
        {
            var id = _nextMessageId++;
            _messages[id] = (payload, payload.Length);
            _pendingIds.Enqueue(id);
            return id;
        }

        /// <summary>入队一条仅报告超大字节长度且无托管载荷的测试消息并返回其标识。</summary>
        internal int EnqueueOversizedMessage(int reportedSize)
        {
            var id = _nextMessageId++;
            _messages[id] = (null, reportedSize);
            _pendingIds.Enqueue(id);
            return id;
        }

        /// <inheritdoc />
        public EResult GetConnectionRealTimeStatus(uint connection, ref SteamNetConnectionRealTimeStatus_t status)
        {
            TotalNativeCalls++;
            return EResult.k_EResultOK;
        }

        /// <inheritdoc />
        public uint CreateListenSocketP2P(int virtualPort, SteamNetworkingConfigValue_t[]? options)
        {
            TotalNativeCalls++;
            return 1u;
        }

        /// <inheritdoc />
        public void CloseListenSocket(uint listenSocket)
        {
            TotalNativeCalls++;
            ClosedListenSockets.Add(listenSocket);
        }

        /// <inheritdoc />
        public uint ConnectP2P(ulong remoteSteamId, int virtualPort, SteamNetworkingConfigValue_t[]? options)
        {
            TotalNativeCalls++;
            return 2u;
        }

        /// <inheritdoc />
        public EResult AcceptConnection(uint connection)
        {
            TotalNativeCalls++;
            return EResult.k_EResultOK;
        }

        /// <inheritdoc />
        public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
        {
            TotalNativeCalls++;
            ClosedConnections.Add(connection);
        }

        /// <inheritdoc />
        public EResult SendMessageToConnection(uint connection, IntPtr data, uint size, int sendFlags)
        {
            TotalNativeCalls++;
            return EResult.k_EResultOK;
        }

        /// <inheritdoc />
        public void FlushMessagesOnConnection(uint connection)
        {
            TotalNativeCalls++;
        }

        /// <inheritdoc />
        public int ReceiveMessagesOnConnection(uint connection, IntPtr[] buffer, int maxMessages)
        {
            TotalNativeCalls++;
            LastRequestedBatchSize = maxMessages;
            var count = 0;
            while (count < maxMessages && count < buffer.Length && _pendingIds.Count > 0)
            {
                buffer[count++] = new IntPtr(_pendingIds.Dequeue());
            }

            return count;
        }

        /// <inheritdoc />
        public bool TryReadMessageMetadata(IntPtr messagePtr, out IntPtr payloadPtr, out int payloadSize)
        {
            var id = messagePtr.ToInt32();
            if (!_messages.TryGetValue(id, out var entry))
            {
                payloadPtr = IntPtr.Zero;
                payloadSize = 0;
                return false;
            }

            payloadPtr = messagePtr;
            payloadSize = entry.ReportedSize;
            return true;
        }

        /// <inheritdoc />
        public void CopyPayload(IntPtr payloadPtr, byte[] destination, int length)
        {
            var id = payloadPtr.ToInt32();
            CopiedMessageIds.Add(id);
            var payload = _messages[id].Payload!;
            Buffer.BlockCopy(payload, 0, destination, 0, length);
        }

        /// <inheritdoc />
        public void ReleaseMessage(IntPtr messagePtr)
        {
            ReleasedMessageIds.Add(messagePtr.ToInt32());
        }
    }
}
