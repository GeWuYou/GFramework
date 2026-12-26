// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Loopback;

/// <summary>
///     记录本地回环模式下通过 <c>IndicateAchievementProgress</c> 上报的成就进度快照。
/// </summary>
/// <param name="CurrentProgress">当前已完成进度值。</param>
/// <param name="MaxProgress">解锁所需最大进度值。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamAchievementProgress(uint CurrentProgress, uint MaxProgress);
