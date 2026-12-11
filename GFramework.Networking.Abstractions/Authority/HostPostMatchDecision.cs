// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     表示一次战后确认操作的权威裁决结果。
/// </summary>
/// <param name="Accepted">本次确认状态变更是否被接受。</param>
/// <param name="RejectReason">被拒绝时的标准原因；接受时为 <see cref="PostMatchConfirmationRejectReason.None" />。</param>
/// <param name="State">最新的屏障状态快照；当操作在校验早期被拒绝且无需返回状态时可为 <see langword="null" />。</param>
public sealed record HostPostMatchDecision(
    bool Accepted,
    PostMatchConfirmationRejectReason RejectReason,
    HostPostMatchBarrierState? State);
