// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     本地目录回环工坊条目的可选元数据清单模型（序列化为条目目录下的 <c>.gframework-ugc-item.json</c>）。
/// </summary>
internal sealed record LoopbackUgcItemMetadata(
    ulong PublishedFileId,
    string Title,
    string Description,
    ulong OwnerSteamId,
    IReadOnlyList<string>? Tags = null,
    DateTimeOffset? CreatedAtUtc = null,
    DateTimeOffset? UpdatedAtUtc = null,
    bool Subscribed = true,
    bool DisabledLocally = false,
    bool Installed = true);
