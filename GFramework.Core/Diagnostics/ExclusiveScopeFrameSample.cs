// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     单帧内某个细分性能作用域的零分配统计采样（同时包含包容耗时与扣除嵌套子作用域后的独占耗时）。
/// </summary>
/// <param name="Name">作用域标识名称。</param>
/// <param name="InclusiveMs">本帧累计包容耗时（毫秒）。</param>
/// <param name="ExclusiveMs">本帧扣除嵌套子作用域后的独占耗时（毫秒）。</param>
/// <param name="HitCount">本帧内该作用域被进入的次数。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ExclusiveScopeFrameSample(
    string Name,
    double InclusiveMs,
    double ExclusiveMs,
    int HitCount);
