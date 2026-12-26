// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Transport;

/// <summary>
///     验证 <see cref="PeerMessageReceivedEventArgs{TEnvelope}.PayloadLength" /> 在传输层与参数校验中的契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InMemoryPayloadLengthTests
{
    /// <summary>
    ///     验证 <see cref="InMemoryPeerTransport{TEnvelope}" /> 收到报文时正确透传原始字节载荷长度。
    /// </summary>
    [Test]
    public void InMemoryPeerTransport_ShouldPopulatePayloadLengthOnMessageReceived()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var hub = new InMemoryPeerTransportHub<string>(codec);
        using var host = hub.CreateHost(maxClients: 2, port: 7788);
        using var client = hub.CreateClient("127.0.0.1", 7788);

        var receivedLength = -1;
        host.MessageReceived += (_, args) => receivedLength = args.PayloadLength;

        host.Poll();
        client.Poll();
        client.Send("hello-payload");
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(receivedLength, Is.EqualTo(Encoding.UTF8.GetByteCount("hello-payload")));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new PeerMessageReceivedEventArgs<string>(1, "x", -1));
        });
    }

    private static bool DecodeUtf8(ReadOnlySpan<byte> bytes, [NotNullWhen(true)] out string? envelope, out string? error)
    {
        envelope = Encoding.UTF8.GetString(bytes);
        error = null;
        return true;
    }
}
