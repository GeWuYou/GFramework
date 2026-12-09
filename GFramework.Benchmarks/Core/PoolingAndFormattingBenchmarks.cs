// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using BenchmarkDotNet.Attributes;
using GFramework.Core.Pool;
using GFramework.Core.Utility.Numeric;

namespace GFramework.Benchmarks.Core;

/// <summary>
///     测量 <see cref="StringBuilderPool" /> 对象复用与 <see cref="NumericDisplayFormatter" /> 紧凑数值格式化的热路径开销。
/// </summary>
[BenchmarkCategory("Micro", "Allocation")]
public class PoolingAndFormattingBenchmarks
{
    private readonly int _capacity = 256;
    private readonly string _prefix = "frame-";
    private NumericDisplayFormatter _formatter = null!;

    /// <summary>
    ///     初始化数值格式化器并预热 <see cref="StringBuilderPool" /> 的线程本地槽位。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _formatter = new NumericDisplayFormatter();
        var builder = StringBuilderPool.Rent(256);
        StringBuilderPool.Return(builder);
    }

    /// <summary>
    ///     测量稳态下 <see cref="StringBuilderPool.Rent" />、写入并 <see cref="StringBuilderPool.Return" /> 的零分配复用开销。
    /// </summary>
    /// <returns>写入后的字符长度。</returns>
    [Benchmark]
    public int StringBuilderPool_RentAppendReturn()
    {
        var builder = StringBuilderPool.Rent(_capacity);
        try
        {
            builder.Append(_prefix);
            builder.Append(42);
            return builder.Length;
        }
        finally
        {
            StringBuilderPool.Return(builder);
        }
    }

    /// <summary>
    ///     测量每次直接分配 <see cref="StringBuilder" /> 的对照基线开销。
    /// </summary>
    /// <returns>写入后的字符长度。</returns>
    [Benchmark]
    public int NewStringBuilder_AllocateAppend()
    {
        var builder = new StringBuilder(_capacity);
        builder.Append(_prefix);
        builder.Append(42);
        return builder.Length;
    }

    /// <summary>
    ///     测量 <see cref="NumericDisplayFormatter.Format{T}" /> 对大整数的紧凑格式化开销。
    /// </summary>
    /// <returns>格式化后的展示文本。</returns>
    [Benchmark]
    public string NumericDisplayFormatter_FormatCompact_Long()
    {
        return _formatter.Format(12_345_678L);
    }

    /// <summary>
    ///     测量 <see cref="NumericDisplayFormatter.Format{T}" /> 对浮点数的紧凑格式化开销。
    /// </summary>
    /// <returns>格式化后的展示文本。</returns>
    [Benchmark]
    public string NumericDisplayFormatter_FormatCompact_Double()
    {
        return _formatter.Format(98_765_432.5d);
    }
}
