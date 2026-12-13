// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common;

/// <summary>
///     <see cref="DeterministicRandom" /> 的可序列化内部状态快照，用于存档断点无损恢复随机序列。
/// </summary>
/// <param name="State">SplitMix64 当前内部状态值。</param>
public readonly record struct DeterministicRandomState(ulong State);
