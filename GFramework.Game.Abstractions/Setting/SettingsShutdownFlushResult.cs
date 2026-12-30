// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Setting;

/// <summary>
///     表示宿主退出阶段执行设置停止与重试冲刷后的结构化结果。
/// </summary>
/// <param name="Succeeded">设置是否在退出前成功落盘（或因处于只读保护态安全跳过）。</param>
/// <param name="Attempts">实际执行的落盘尝试次数（写保护跳过时为 <c>0</c>）。</param>
/// <param name="SkippedDueToWriteProtection">是否因读取失败写保护锁存而安全跳过磁盘写入。</param>
/// <param name="LastError">全部重试失败时的最近一次异常；成功或跳过时为 <see langword="null" />。</param>
public readonly record struct SettingsShutdownFlushResult(
    bool Succeeded,
    int Attempts,
    bool SkippedDueToWriteProtection = false,
    Exception? LastError = null);
