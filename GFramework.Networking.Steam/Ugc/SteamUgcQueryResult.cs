// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     封装一次 Steam Workshop / UGC 条目详情查询的不可变结果。
/// </summary>
/// <param name="Success">查询成功完成时为 <see langword="true" />；否则为 <see langword="false" />。</param>
/// <param name="Items">查询返回的不可变条目详情集合；失败时为空列表。</param>
/// <param name="FailureKind">失败时的结构化分类；成功时为 <see cref="SteamUgcFailureKind.None" />。</param>
/// <param name="ErrorMessage">可选诊断错误信息；成功时为 <see langword="null" />。</param>
public sealed record SteamUgcQueryResult(
    bool Success,
    IReadOnlyList<SteamUgcItemDetails> Items,
    SteamUgcFailureKind FailureKind = SteamUgcFailureKind.None,
    string? ErrorMessage = null);
