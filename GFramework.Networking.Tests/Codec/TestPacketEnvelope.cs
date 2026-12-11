// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Tests.Codec;

/// <summary>
///     用于验证源生成 JSON 编解码的测试协议信封。
/// </summary>
/// <param name="Kind">消息类型键。</param>
/// <param name="Sequence">测试序号。</param>
internal sealed record TestPacketEnvelope(string Kind, int Sequence);
