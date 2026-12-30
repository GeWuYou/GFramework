// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Godot.Vfx.Pooling;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Pooling;

/// <summary>
///     验证 <see cref="Sprite2DPoolTracker{T}" />（<see cref="GodotSprite2DPool" /> 的纯托管池化内核）的容量上限、
///     预热、复用、无效实例跳过、幂等归还、清空与释放语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSprite2DPoolTests
{
    private sealed class FakeSprite(int id)
    {
        public int Id { get; } = id;

        public bool IsValid { get; set; } = true;

        public int ResetCount
        {
            get;
            set;
        }

        public bool IsDisposed
        {
            get;
            set;
        }
    }

    /// <summary>验证对象池预热、借用复用、容量封顶与幂等归还契约。</summary>
    [Test]
    public void Sprite2DPoolTracker_Should_EnforceCapacityAndReuseLifo()
    {
        var created = new List<FakeSprite>();
        using var pool = CreateTracker(maxCapacity: 2, created);

        pool.Prewarm(5);
        var first = pool.Acquire();
        var second = pool.Acquire();
        var overflow = pool.Acquire();

        Assert.Multiple(() =>
        {
            Assert.That(created, Has.Count.EqualTo(2));
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Not.Null);
            Assert.That(overflow, Is.Null);
            Assert.That(pool.ActiveCount, Is.EqualTo(2));
            Assert.That(pool.Release(first!), Is.True);
            Assert.That(pool.Release(first!), Is.False);
            Assert.That(pool.Acquire(), Is.SameAs(first));
        });
    }

    /// <summary>验证对象池跳过失效空闲实例、清空销毁与释放后拒绝继续借用。</summary>
    [Test]
    public void Sprite2DPoolTracker_Should_SkipInvalidClearAndGuardAfterDispose()
    {
        var created = new List<FakeSprite>();
        var pool = CreateTracker(maxCapacity: 2, created);
        var first = pool.Acquire()!;
        var second = pool.Acquire()!;

        pool.ReleaseAll();
        first.IsValid = false;
        second.IsValid = false;

        var fresh = pool.Acquire();
        pool.Clear();
        pool.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(fresh, Is.Not.Null);
            Assert.That(fresh!.Id, Is.EqualTo(3));
            Assert.That(fresh.IsDisposed, Is.True);
            Assert.That(pool.TotalCount, Is.Zero);
            Assert.That(pool.IsDisposed, Is.True);
            Assert.That(() => pool.Acquire(), Throws.TypeOf<ObjectDisposedException>());
            Assert.That(() => pool.Prewarm(1), Throws.TypeOf<ObjectDisposedException>());
        });
    }

    /// <summary>验证活跃池达到容量上限后，若已有活跃元素被外部释放失效，<see cref="Sprite2DPoolTracker{T}.Acquire" /> 会先清理无效活跃项并成功分配新实例。</summary>
    [Test]
    public void Acquire_Should_PruneInvalidActiveSpritesBeforeEnforcingMaxCapacity()
    {
        var created = new List<FakeSprite>();
        using var pool = CreateTracker(maxCapacity: 2, created);

        var first = pool.Acquire()!;
        var second = pool.Acquire()!;
        Assert.That(pool.Acquire(), Is.Null);

        // 模拟外部场景树释放了首个活跃节点。
        first.IsValid = false;
        var replacement = pool.Acquire();

        Assert.Multiple(() =>
        {
            Assert.That(replacement, Is.Not.Null);
            Assert.That(replacement!.Id, Is.EqualTo(3));
            Assert.That(pool.ActiveCount, Is.EqualTo(2));
            Assert.That(second.IsValid, Is.True);
        });
    }

    private static Sprite2DPoolTracker<FakeSprite> CreateTracker(int maxCapacity, List<FakeSprite> created)
    {
        var nextId = 0;
        return new Sprite2DPoolTracker<FakeSprite>(
            maxCapacity,
            create: () =>
            {
                var sprite = new FakeSprite(++nextId);
                created.Add(sprite);
                return sprite;
            },
            isValid: static s => s.IsValid,
            onRelease: static s => s.ResetCount++,
            onDisposeItem: static s => s.IsDisposed = true);
    }
}
