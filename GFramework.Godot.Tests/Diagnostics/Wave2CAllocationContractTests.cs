// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Diagnostics;
using GFramework.Godot.Data;
using GFramework.Godot.Diagnostics;
using Godot;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 Wave 2C Godot 热路径（非卡顿帧 EMA 评估与图集单元格缓存命中）的零托管堆分配性能契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class Wave2CAllocationContractTests
{
    /// <summary>验证非卡顿帧上的 <see cref="GodotPerformanceMonitorNode.EvaluateAndRecordHitch" /> 严格分配 0 字节。</summary>
    [Test]
    public void EvaluateAndRecordHitch_NonHitchFrames_Should_AllocateZeroBytes()
    {
        var detector = new EmaHitchDetector(new EmaHitchDetectorOptions
        {
            WarmupFrames = 2,
            AbsoluteThresholdMs = 33.3,
            SevereThresholdMs = 50.0,
        });
        var hitches = new HitchRingBuffer<GodotHitchRecord>(capacity: 8);

        for (var i = 0; i < 8; i++)
        {
            _ = GodotPerformanceMonitorNode.EvaluateAndRecordHitch(detector, hitches, 16.0, 0, 0, 0);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = GodotPerformanceMonitorNode.EvaluateAndRecordHitch(detector, hitches, 16.0, 0, 0, 0);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(allocated, Is.Zero, "Non-hitch frames must allocate 0 bytes.");
            Assert.That(hitches.Count, Is.Zero);
        });
    }

    /// <summary>验证 <see cref="GodotAssetCache.TryGetAtlasCellCore" /> 缓存命中热路径严格分配 0 字节。</summary>
    [Test]
    public void GodotAssetCache_AtlasCellHit_Should_AllocateZeroBytes()
    {
        var atlas = new FakeAtlas(128, 64);
        var backend = new FakeBackend
        {
            Assets = { ["res://sheets/icons.png"] = atlas },
        };
        using var cache = new GodotAssetCache(backend, cacheMissing: true);
        static (int Width, int Height) GetDims(FakeAtlas a) => (a.Width, a.Height);
        static FakeAtlasCell CreateCell(FakeAtlas a, Rect2 r) => new(a, r);

        Assert.That(
            cache.TryGetAtlasCellCore<FakeAtlas, FakeAtlasCell>("res://sheets/icons.png", 5, 4, 32, 32, GetDims, CreateCell, out _),
            Is.True);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = cache.TryGetAtlasCellCore<FakeAtlas, FakeAtlasCell>("res://sheets/icons.png", 5, 4, 32, 32, GetDims, CreateCell, out _);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "Repeated atlas cell cache hits must allocate 0 bytes.");
    }

    private sealed record FakeAtlas(int Width, int Height);

    private sealed record FakeAtlasCell(FakeAtlas Atlas, Rect2 Region);

    private sealed class FakeBackend : IGodotResourceLoaderBackend
    {
        public Dictionary<string, object> Assets { get; } = new(StringComparer.Ordinal);

        public bool Exists(string resourcePath) => Assets.ContainsKey(resourcePath);

        public object? Load(string resourcePath, Type resourceType) =>
            Assets.TryGetValue(resourcePath, out var value) && resourceType.IsInstanceOfType(value)
                ? value
                : null;
    }
}
