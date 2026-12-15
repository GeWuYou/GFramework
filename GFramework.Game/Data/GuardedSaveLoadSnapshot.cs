// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     表示主档案槽与局内断点槽一次联合加载的不可变快照结果。
/// </summary>
/// <typeparam name="TProfile">主档案文档类型。</typeparam>
/// <typeparam name="TCheckpoint">局内断点文档类型。</typeparam>
/// <param name="Profile">主档案槽的加载结果。</param>
/// <param name="Checkpoint">局内断点槽的加载结果。</param>
public readonly record struct GuardedSaveLoadSnapshot<TProfile, TCheckpoint>(
    DocumentLoadResult<TProfile> Profile,
    DocumentLoadResult<TCheckpoint> Checkpoint)
    where TProfile : class
    where TCheckpoint : class;
