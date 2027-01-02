// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Godot.Vfx.Text;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Text;

/// <summary>
///     验证 Wave 0 世界空间飘字零分配快照（<see cref="FloatingTextSnapshot" />）、
///     <see cref="FloatingNumberAggregator" /> 热路径遍历/复制与 <see cref="FloatingNumberAggregator.Entries" /> 懒缓存一致性，
///     以及稳态更新零托管堆分配性能契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave0FloatingTextPerfTests
{
    /// <summary>验证 <see cref="FloatingTextSnapshot" /> 的归一化寿命与尾部 30% 线性淡出透明度计算。</summary>
    [Test]
    public void FloatingTextSnapshot_NormalizedAgeAndAlpha_Should_FollowFadeCurve()
    {
        var early = CreateSampleSnapshot(styleOverride: default);
        var fading = early with
        {
            AgeSeconds = 0.85,
        };
        var instantExpire = early with
        {
            LifetimeSeconds = 0.0,
        };

        Assert.Multiple(() =>
        {
            Assert.That(early.NormalizedAge, Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(early.Alpha, Is.EqualTo(1.0f).Within(1e-5f));
            Assert.That(fading.Alpha, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(instantExpire.NormalizedAge, Is.EqualTo(1.0f));
            Assert.That(instantExpire.Alpha, Is.Zero);
        });
    }

    /// <summary>验证 <see cref="FloatingTextSnapshot.ToEntry" /> 对基础字段及单条目样式覆写的保真度。</summary>
    [Test]
    public void FloatingTextSnapshot_ToEntry_Should_PreserveFieldsAndStyleOverrides()
    {
        var style = new FloatingTextStyleOverride
        {
            EnablePopOvershoot = true,
            PopStartScale = 0.55f,
            PopOvershootPeakScale = 1.45f,
            PopDurationNormalized = 0.25f,
            UseStringOutline = true,
            OutlineSizePx = 3,
            DrawOutline = false,
            OutlineThicknessPx = 2f,
            OutlineColor = Colors.Gold,
        };
        var styledSnapshot = CreateSampleSnapshot(style);
        var plainSnapshot = CreateSampleSnapshot(styleOverride: default);

        var entry = styledSnapshot.ToEntry();
        var plainEntry = plainSnapshot.ToEntry();

        Assert.Multiple(() =>
        {
            Assert.That(entry.Id, Is.EqualTo(styledSnapshot.Id));
            Assert.That(entry.TargetId, Is.EqualTo(styledSnapshot.TargetId));
            Assert.That(entry.Category, Is.EqualTo(styledSnapshot.Category));
            Assert.That(entry.Amount, Is.EqualTo(styledSnapshot.Amount));
            Assert.That(entry.DisplayText, Is.EqualTo(styledSnapshot.DisplayText));
            Assert.That(entry.WorldPosition, Is.EqualTo(styledSnapshot.WorldPosition));
            Assert.That(entry.Color, Is.EqualTo(styledSnapshot.Color));
            Assert.That(entry.Scale, Is.EqualTo(styledSnapshot.Scale));
            Assert.That(entry.EnablePopOvershoot, Is.True);
            Assert.That(entry.PopOvershootPeakScale, Is.EqualTo(1.45f));
            Assert.That(entry.OutlineSizePx, Is.EqualTo(3));
            Assert.That(entry.OutlineColor, Is.EqualTo(Colors.Gold));
            Assert.That(plainEntry.EnablePopOvershoot, Is.Null);
            Assert.That(plainEntry.OutlineSizePx, Is.Null);
        });
    }

    /// <summary>验证 <c>ForEachActive</c>、<c>CopyActiveTo</c> 与 <c>Entries</c> 懒缓存及合并一致性。</summary>
    [Test]
    public void FloatingNumberAggregator_ForEachCopyAndEntriesCache_Should_StayConsistentAcrossUpdates()
    {
        var aggregator = new FloatingNumberAggregator(maxEntries: 8, mergeWindowSeconds: 0.25, riseSpeedPxPerSecond: 50f);
        var style = new FloatingTextStyleOverride
        {
            OutlineSizePx = 4,
            OutlineColor = Colors.OrangeRed,
        };

        _ = aggregator.PushNumber(1L, "damage", 40, new Vector2(100f, 200f), Colors.White, style, lifetimeSeconds: 1.0);
        _ = aggregator.PushNumber(1L, "damage", 25, new Vector2(100f, 200f), Colors.White, lifetimeSeconds: 1.0);
        _ = aggregator.PushText("DODGE", new Vector2(160f, 200f), Colors.Cyan, lifetimeSeconds: 0.5);

        var firstEntriesRef = aggregator.Entries[0];
        var secondEntriesRef = aggregator.Entries[0];
        var visited = new List<FloatingTextSnapshot>();
        aggregator.ForEachActive(static (snapshot, list) => list.Add(snapshot), visited);

        var fullBuffer = new FloatingTextSnapshot[4];
        var copiedAll = aggregator.CopyActiveTo(fullBuffer);
        var smallBuffer = new FloatingTextSnapshot[1];
        var copiedOne = aggregator.CopyActiveTo(smallBuffer);

        Assert.Multiple(() =>
        {
            Assert.That(aggregator.Count, Is.EqualTo(2));
            Assert.That(firstEntriesRef, Is.SameAs(secondEntriesRef));
            Assert.That(firstEntriesRef.Amount, Is.EqualTo(65.0));
            Assert.That(firstEntriesRef.OutlineSizePx, Is.EqualTo(4));
            Assert.That(visited, Has.Count.EqualTo(2));
            Assert.That(copiedAll, Is.EqualTo(2));
            Assert.That(copiedOne, Is.EqualTo(1));
            Assert.That(fullBuffer[0].Id, Is.EqualTo(firstEntriesRef.Id));
            Assert.That(fullBuffer[0].Amount, Is.EqualTo(65.0));
            Assert.That(fullBuffer[0].StyleOverride.OutlineSizePx, Is.EqualTo(4));
            Assert.That(fullBuffer[1].DisplayText, Is.EqualTo("DODGE"));
            Assert.That(smallBuffer[0].Id, Is.EqualTo(fullBuffer[0].Id));
        });
    }

    /// <summary>验证推进与清空后 <c>Entries</c> 懒缓存及时失效，且快照样式解析与条目样式解析完全一致。</summary>
    [Test]
    public void FloatingNumberAggregator_UpdateClearAndSnapshotStyleHelpers_Should_StayConsistent()
    {
        var aggregator = new FloatingNumberAggregator(maxEntries: 8, mergeWindowSeconds: 0.25, riseSpeedPxPerSecond: 50f);
        var style = new FloatingTextStyleOverride
        {
            OutlineSizePx = 4,
            OutlineColor = Colors.OrangeRed,
        };
        _ = aggregator.PushNumber(1L, "damage", 65, new Vector2(100f, 200f), Colors.White, style, lifetimeSeconds: 1.0);
        _ = aggregator.PushText("DODGE", new Vector2(160f, 200f), Colors.Cyan, lifetimeSeconds: 0.5);
        var initialEntry = aggregator.Entries[0];

        // 推进 0.6 秒后纯文本条目应过期，保留的数值条目上升 30px 且懒缓存刷新。
        aggregator.Update(0.6, reducedMotion: false);
        var updatedEntry = aggregator.Entries[0];
        var buffer = new FloatingTextSnapshot[4];
        var copiedAfterUpdate = aggregator.CopyActiveTo(buffer);

        var snapPop = GodotWorldTextOverlay.ResolveSnapshotPopScale(in buffer[0], defaultEnablePopOvershoot: true);
        var entryPop = GodotWorldTextOverlay.ResolveEntryPopScale(updatedEntry, defaultEnablePopOvershoot: true);
        var snapOutline = GodotWorldTextOverlay.ResolveSnapshotOutlineStyle(
            in buffer[0],
            defaultUseStringOutline: false,
            defaultOutlineSizePx: 0,
            defaultDrawOutline: false,
            defaultOutlineThicknessPx: 1.5f,
            defaultOutlineColor: Colors.Black);
        var entryOutline = GodotWorldTextOverlay.ResolveEntryOutlineStyle(
            updatedEntry,
            defaultUseStringOutline: false,
            defaultOutlineSizePx: 0,
            defaultDrawOutline: false,
            defaultOutlineThicknessPx: 1.5f,
            defaultOutlineColor: Colors.Black);

        aggregator.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(copiedAfterUpdate, Is.EqualTo(1));
            Assert.That(updatedEntry, Is.Not.SameAs(initialEntry));
            Assert.That(updatedEntry.AgeSeconds, Is.EqualTo(0.6).Within(1e-6));
            Assert.That(updatedEntry.WorldPosition.Y, Is.EqualTo(170f).Within(1e-3f));
            Assert.That(updatedEntry.OutlineSizePx, Is.EqualTo(4));
            Assert.That(buffer[0].AgeSeconds, Is.EqualTo(0.6).Within(1e-6));
            Assert.That(buffer[0].WorldPosition.Y, Is.EqualTo(170f).Within(1e-3f));
            Assert.That(snapPop, Is.EqualTo(entryPop).Within(1e-5f));
            Assert.That(snapOutline, Is.EqualTo(entryOutline));
            Assert.That(aggregator.Count, Is.Zero);
            Assert.That(aggregator.Entries, Is.Empty);
            Assert.That(aggregator.CopyActiveTo(buffer), Is.Zero);
        });
    }

    /// <summary>验证预先缓存的 <see cref="FloatingNumberAggregator.Entries" /> 引用能实时反映后续推送、推进与清空。</summary>
    [Test]
    public void FloatingNumberAggregator_CachedEntriesReference_Should_ReflectMutationsLive()
    {
        var aggregator = new FloatingNumberAggregator(maxEntries: 8, mergeWindowSeconds: 0.25, riseSpeedPxPerSecond: 40f);
        var cachedEntries = aggregator.Entries;

        Assert.That(cachedEntries, Is.Empty);

        _ = aggregator.PushText("HIT", new Vector2(10f, 20f), Colors.White, lifetimeSeconds: 1.0);
        _ = aggregator.PushNumber(2L, "damage", 50, new Vector2(30f, 40f), Colors.Yellow, lifetimeSeconds: 1.0);
        var countAfterPush = cachedEntries.Count;

        var enumeratedTexts = new List<string>();
        foreach (var item in cachedEntries)
        {
            enumeratedTexts.Add(item.DisplayText);
        }

        aggregator.Update(0.25, reducedMotion: false);
        var ageAfterUpdate = cachedEntries[0].AgeSeconds;

        aggregator.Clear();
        string[] expectedTexts = ["HIT", "50"];
        Assert.Multiple(() =>
        {
            Assert.That(aggregator.Entries, Is.SameAs(cachedEntries));
            Assert.That(countAfterPush, Is.EqualTo(2));
            Assert.That(enumeratedTexts, Is.EqualTo(expectedTexts));
            Assert.That(ageAfterUpdate, Is.EqualTo(0.25).Within(1e-6));
            Assert.That(cachedEntries, Is.Empty);
        });
    }

    /// <summary>验证 <see cref="FloatingNumberAggregator.ForEachActive{TState}" /> 回调重入修改集合时抛出 <see cref="InvalidOperationException" />。</summary>
    [Test]
    public void FloatingNumberAggregator_ForEachActive_Should_ThrowWhenCallbackMutatesCollection()
    {
        var singleAggregator = new FloatingNumberAggregator();
        _ = singleAggregator.PushText("ONE", Vector2.Zero, Colors.White, lifetimeSeconds: 1.0);

        var multiAggregator = new FloatingNumberAggregator();
        _ = multiAggregator.PushText("A", Vector2.Zero, Colors.White, lifetimeSeconds: 1.0);
        _ = multiAggregator.PushText("B", new Vector2(10f, 0f), Colors.White, lifetimeSeconds: 1.0);

        var updateAggregator = new FloatingNumberAggregator();
        _ = updateAggregator.PushText("C", Vector2.Zero, Colors.White, lifetimeSeconds: 1.0);
        _ = updateAggregator.PushText("D", new Vector2(10f, 0f), Colors.White, lifetimeSeconds: 1.0);

        Assert.Multiple(() =>
        {
            Assert.That(
                () => singleAggregator.ForEachActive(static (_, agg) => agg.Clear(), singleAggregator),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(
                () => multiAggregator.ForEachActive(
                    static (snapshot, agg) =>
                    {
                        _ = snapshot;
                        _ = agg.PushText("MUTATED", Vector2.Zero, Colors.Red);
                    },
                    multiAggregator),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(
                () => updateAggregator.ForEachActive(
                    static (_, agg) => agg.Update(0.1, reducedMotion: false),
                    updateAggregator),
                Throws.TypeOf<InvalidOperationException>());
        });
    }

    private static FloatingTextSnapshot CreateSampleSnapshot(FloatingTextStyleOverride styleOverride) =>
        new(
            Id: 1L,
            TargetId: 10L,
            Category: "crit",
            Amount: 320.0,
            DisplayText: "320",
            WorldPosition: new Vector2(12f, 34f),
            Color: Colors.Yellow,
            Scale: 1.25f,
            AgeSeconds: 0.4,
            LifetimeSeconds: 1.0,
            StyleOverride: styleOverride);

    /// <summary>
    ///     验证 <see cref="FloatingNumberAggregator" /> 稳态逐帧更新与零分配快照读取的托管堆零分配性能契约。
    /// </summary>
    [TestFixture]
    [Category("PerformanceContract")]
    [NonParallelizable]
    public sealed class AllocationContractTests
    {
        /// <summary>验证稳态下 <see cref="FloatingNumberAggregator.Update" /> 在常规与减少动态模式均严格分配 0 字节。</summary>
        [Test]
        public void FloatingNumberAggregator_SteadyStateUpdate_Should_AllocateZeroBytes()
        {
            var aggregator = new FloatingNumberAggregator(maxEntries: 64, mergeWindowSeconds: 0.0, riseSpeedPxPerSecond: 42f);
            for (var i = 0; i < 32; i++)
            {
                _ = aggregator.PushNumber(
                    targetId: 0L,
                    category: "damage",
                    amount: 10 + i,
                    worldPosition: new Vector2(i * 12f, 100f),
                    color: Colors.White,
                    lifetimeSeconds: 120.0);
            }

            // 预热 JIT 与内部结构路径，避免首次编译或缓存影响测量。
            for (var i = 0; i < 8; i++)
            {
                aggregator.Update(0.016, reducedMotion: false);
                aggregator.Update(0.016, reducedMotion: true);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1_000; i++)
            {
                aggregator.Update(0.016, reducedMotion: false);
            }

            for (var i = 0; i < 1_000; i++)
            {
                aggregator.Update(0.016, reducedMotion: true);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Multiple(() =>
            {
                Assert.That(allocated, Is.Zero, "Steady-state FloatingNumberAggregator.Update must allocate 0 bytes.");
                Assert.That(aggregator.Count, Is.EqualTo(32));
            });
        }

        /// <summary>验证热路径 <see cref="FloatingNumberAggregator.ForEachActive{TState}" /> 与 <see cref="FloatingNumberAggregator.CopyActiveTo" /> 严格分配 0 字节。</summary>
        [Test]
        public void FloatingNumberAggregator_HotPathSnapshotRead_Should_AllocateZeroBytes()
        {
            var aggregator = new FloatingNumberAggregator(maxEntries: 64, mergeWindowSeconds: 0.0, riseSpeedPxPerSecond: 42f);
            for (var i = 0; i < 32; i++)
            {
                _ = aggregator.PushNumber(
                    targetId: 0L,
                    category: "damage",
                    amount: 10 + i,
                    worldPosition: new Vector2(i * 12f, 100f),
                    color: Colors.White,
                    lifetimeSeconds: 120.0);
            }

            var buffer = new FloatingTextSnapshot[32];
            var accumulator = new float[1];
            Action<FloatingTextSnapshot, float[]> visitor = AccumulateY;

            for (var i = 0; i < 8; i++)
            {
                aggregator.ForEachActive(visitor, accumulator);
                _ = aggregator.CopyActiveTo(buffer);
            }

            accumulator[0] = 0f;
            var before = GC.GetAllocatedBytesForCurrentThread();
            var copiedTotal = 0;
            for (var i = 0; i < 1_000; i++)
            {
                aggregator.ForEachActive(visitor, accumulator);
                copiedTotal += aggregator.CopyActiveTo(buffer);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Multiple(() =>
            {
                Assert.That(allocated, Is.Zero, "ForEachActive and CopyActiveTo hot paths must allocate 0 bytes.");
                Assert.That(copiedTotal, Is.EqualTo(32_000));
                Assert.That(accumulator[0], Is.GreaterThan(0f));
            });
        }

        private static void AccumulateY(FloatingTextSnapshot snapshot, float[] totals)
        {
            totals[0] += snapshot.WorldPosition.Y;
        }
    }
}
