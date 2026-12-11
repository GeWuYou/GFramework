// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;

namespace GFramework.Networking.Tests.Codec;

/// <summary>
///     提供 <see cref="TestPacketEnvelope" /> 的源生成 JSON 序列化元数据上下文。
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TestPacketEnvelope))]
internal sealed partial class TestPacketJsonContext : JsonSerializerContext;
