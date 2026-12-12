// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using GFramework.Core.Time;
using GFramework.Core.Pool;

namespace GFramework.Benchmarks.Core;

/// <summary>Exercise reuse, forced expansion and return of oversized builders.</summary>
[BenchmarkCategory("Micro", "Allocation")]
public class PoolCapacityBenchmarks
{
    /// <summary>Requested number of characters.</summary>
    [Params(16, 4096, 65536)]
    public int Length
    {
        get; set;
    }

    /// <summary>Measure the complete lease so cleanup cannot escape the benchmark.</summary>
    [Benchmark]
    public int RentAndReturn()
    {
        var builder = StringBuilderPool.Rent(256);
        try
        {
            return builder.Append('a', Length).Length;
        }
        finally
        {
            StringBuilderPool.Return(builder);
        }
    }
}
