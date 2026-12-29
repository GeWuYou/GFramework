// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using GFramework.Gameplay.Timing;

namespace GFramework.Benchmarks.Core;

/// <summary>Measures steady frames and capped catch-up using the same clock policy.</summary>
[BenchmarkCategory("Micro", "Allocation")]
public class TimingBenchmarks
{
    private FixedTimestepClock _clock = null!;
    private double _delta;

    /// <summary>Simulation ticks per second.</summary>
    [Params(20, 30, 60, 120)]
    public int Hertz
    {
        get; set;
    }

    /// <summary>Reset before changing rates, outside measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _delta = 1d / Hertz;
        _clock = new FixedTimestepClock(_delta);
    }

    /// <summary>One complete tick.</summary>
    [Benchmark]
    public int Frame() => _clock.Advance(_delta);

    /// <summary>Ten incoming ticks with the default five-step limit.</summary>
    [Benchmark]
    public int CatchUp() => _clock.Advance(10 * _delta);
}
