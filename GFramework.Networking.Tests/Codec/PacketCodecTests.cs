// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using GFramework.Networking.Codec;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Codec;

/// <summary>
///     验证 <see cref="JsonPacketCodec{TEnvelope}" /> 与 <see cref="DelegatePacketCodec{TEnvelope}" /> 的编解码与边界约束。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PacketCodecTests
{
    [Test]
    public void JsonPacketCodecRoundTripsValidEnvelopeAndEnforcesValidator()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 256,
            validator: static envelope => string.IsNullOrWhiteSpace(envelope.Kind) ? "missing_kind" : null);

        var bytes = codec.Encode(new TestPacketEnvelope("hello", 7));
        Assert.That(codec.TryDecode(bytes, out var decoded, out var error), Is.True);
        Assert.That(error, Is.Null);
        Assert.That(decoded, Is.EqualTo(new TestPacketEnvelope("hello", 7)));

        var invalidBytes = codec.Encode(new TestPacketEnvelope(string.Empty, 1));
        Assert.That(codec.TryDecode(invalidBytes, out _, out var validationError), Is.False);
        Assert.That(validationError, Is.EqualTo("missing_kind"));
    }

    [Test]
    public void JsonPacketCodecRejectsOversizedEmptyAndMalformedPayloads()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 32);

        Assert.That(() => codec.Encode(null!), Throws.ArgumentNullException);
        Assert.That(
            () => codec.Encode(new TestPacketEnvelope(new string('a', 64), 1)),
            Throws.InvalidOperationException);

        Assert.That(codec.TryDecode([], out _, out var emptyError), Is.False);
        Assert.That(emptyError, Is.EqualTo("invalid_payload_size"));

        Assert.That(codec.TryDecode(new byte[33], out _, out var oversizedError), Is.False);
        Assert.That(oversizedError, Is.EqualTo("invalid_payload_size"));

        Assert.That(codec.TryDecode("{not-json"u8, out _, out var malformedError), Is.False);
        Assert.That(malformedError, Is.EqualTo("malformed_json"));

        Assert.That(codec.TryDecode("null"u8, out _, out var nullError), Is.False);
        Assert.That(nullError, Is.EqualTo("invalid_envelope"));

        Assert.That(
            codec.TryEncode(new TestPacketEnvelope(new string('a', 64), 1), out var failedPayload, out var encodeError),
            Is.False);
        Assert.That(failedPayload, Is.Null);
        Assert.That(encodeError, Is.EqualTo("payload_too_large"));
    }

    [Test]
    public void DelegatePacketCodecEnforcesSizeBoundsAndDelegatesProperly()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8String,
            maxPayloadBytes: 8);

        var encoded = codec.Encode("ping");
        Assert.That(codec.TryDecode(encoded, out var decoded, out var error), Is.True);
        Assert.That(decoded, Is.EqualTo("ping"));
        Assert.That(error, Is.Null);
        Assert.That(() => codec.Encode("123456789"), Throws.InvalidOperationException);
        Assert.That(codec.TryEncode("123456789", out var oversizedPayload, out var encodeError), Is.False);
        Assert.That(oversizedPayload, Is.Null);
        Assert.That(encodeError, Is.EqualTo("payload_too_large"));
        Assert.That(codec.TryEncode(string.Empty, out var emptyPayload, out var emptyError), Is.False);
        Assert.That(emptyPayload, Is.Null);
        Assert.That(emptyError, Is.EqualTo("empty_payload"));
        Assert.That(codec.TryDecode(new byte[9], out _, out var sizeError), Is.False);
        Assert.That(sizeError, Is.EqualTo("invalid_payload_size"));
    }

    private static bool DecodeUtf8String(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        envelope = Encoding.UTF8.GetString(payload);
        error = null;
        return true;
    }
}
