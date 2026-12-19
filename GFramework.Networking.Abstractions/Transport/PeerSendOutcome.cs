// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示广播中一个对等体的本地传输提交结果。
/// </summary>
/// <param name="PeerId">实际尝试提交的对等体标识。</param>
/// <param name="Succeeded">本地传输是否接受报文。</param>
/// <param name="Error">拒绝提交的原因；成功时为 <see langword="null" />。</param>
public readonly record struct PeerSendOutcome(int PeerId, bool Succeeded, string? Error);
