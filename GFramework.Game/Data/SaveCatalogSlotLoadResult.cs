// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     单个多槽位存档读取结果（隔离单个损坏或过期槽位，不阻断其他健康槽位）。
/// </summary>
/// <typeparam name="TEntry">目录索引条目类型。</typeparam>
/// <typeparam name="TPayload">槽位完整存档载荷类型。</typeparam>
/// <param name="Status">该槽位的加载状态。</param>
/// <param name="Entry">匹配的目录条目（目录缺失时为 <see langword="null" />）。</param>
/// <param name="Payload">加载成功时的槽位载荷（失败或缺失时为 <see langword="null" />）。</param>
public sealed record SaveCatalogSlotLoadResult<TEntry, TPayload>(
    SaveCatalogSlotStatus Status,
    TEntry? Entry,
    TPayload? Payload)
    where TEntry : class
    where TPayload : class;
