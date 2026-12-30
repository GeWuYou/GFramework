// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Threading;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="VersionedDocumentStoreLocks" /> 的路径规范化、作用域存储解包一致性、
///     引用计数租约确定性回收及并发串行化契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VersionedDocumentStoreLocksTests
{
    /// <summary>
    ///     验证斜杠方向、冗余重复分隔符、当前目录段与 Godot 虚拟前缀等价路径解析为同一规范锁目标。
    /// </summary>
    [Test]
    public async Task ResolveCanonicalTarget_Should_CanonicalizeSlashesAndGodotVirtualPaths()
    {
        var storage = new InMemoryStorage();
        var (canonicalStorage, canonicalKey) = VersionedDocumentStoreLocks.ResolveCanonicalTarget(storage, "user://saves//slot1.json");
        var (CanonicalStorage, CanonicalKey) = VersionedDocumentStoreLocks.ResolveCanonicalTarget(storage, "user://saves\\slot1.json");
        var targetC = VersionedDocumentStoreLocks.ResolveCanonicalTarget(storage, "  user://saves/./slot1.json  ");

        Assert.Multiple(() =>
        {
            Assert.That(canonicalStorage, Is.SameAs(storage));
            Assert.That(CanonicalStorage, Is.SameAs(storage));
            Assert.That(targetC.CanonicalStorage, Is.SameAs(storage));
            Assert.That(canonicalKey, Is.EqualTo(CanonicalKey));
            Assert.That(canonicalKey, Is.EqualTo(targetC.CanonicalKey));
        });

        using var firstLease = await VersionedDocumentStoreLocks.AcquireAsync(storage, "user://saves//slot1.json")
            .ConfigureAwait(false);
        var waitTask = VersionedDocumentStoreLocks.AcquireAsync(storage, "user://saves\\slot1.json").AsTask();
        Assert.That(waitTask.IsCompleted, Is.False);

        firstLease.Dispose();
        using var secondLease = await waitTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.That(secondLease.Gate, Is.SameAs(firstLease.Gate));
    }

    /// <summary>
    ///     验证单层与多层嵌套 <see cref="ScopedStorage" /> 与底层 <see cref="InMemoryStorage" /> 解析到完全一致的锁目标，
    ///     并在并发受保护写入时严格串行化、防止双重锁失配导致的覆盖丢失。
    /// </summary>
    [Test]
    public async Task ScopedStorage_Should_ShareCanonicalLockWithUnderlyingStorage()
    {
        var inner = new InMemoryStorage();
        var scoped = new ScopedStorage(inner, "saves\\slot1/");
        var nested = scoped.Scope("nested");
        var doubleWrapped = new ScopedStorage(new ScopedStorage(inner, "saves/slot1"), "nested");

        var (_, canonicalKey) = VersionedDocumentStoreLocks.ResolveCanonicalTarget(inner, "saves/slot1/nested/doc.json");
        var (CanonicalStorage, CanonicalKey) = VersionedDocumentStoreLocks.ResolveCanonicalTarget(nested, "/doc.json");
        var wrappedTarget = VersionedDocumentStoreLocks.ResolveCanonicalTarget(doubleWrapped, "./doc.json");

        Assert.Multiple(() =>
        {
            Assert.That(CanonicalStorage, Is.SameAs(inner));
            Assert.That(wrappedTarget.CanonicalStorage, Is.SameAs(inner));
            Assert.That(CanonicalKey, Is.EqualTo(canonicalKey));
            Assert.That(wrappedTarget.CanonicalKey, Is.EqualTo(canonicalKey));
        });

        using var directStore = new VersionedDocumentStore<string>(
            inner,
            "saves/slot1/profile.json",
            static value => value,
            static raw => DocumentParseResult.Valid(raw));
        using var scopedStore = new VersionedDocumentStore<string>(
            scoped,
            "profile.json",
            static value => value,
            static raw => DocumentParseResult.Valid(raw));

        var initial = await directStore.SaveAsync("initial").ConfigureAwait(false);
        var results = await Task.WhenAll(
            Task.Run(() => directStore.SaveAsync("direct-writer", expectedFingerprint: initial.Fingerprint)),
            Task.Run(() => scopedStore.SaveAsync("scoped-writer", expectedFingerprint: initial.Fingerprint)))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(results.Count(static r => r.Status == DocumentSaveStatus.Saved), Is.EqualTo(1));
            Assert.That(results.Count(static r => r.Status == DocumentSaveStatus.Conflict), Is.EqualTo(1));
            Assert.That(VersionedDocumentStoreLocks.GetActiveGateCount(inner), Is.Zero);
        });
    }

    /// <summary>
    ///     验证大量不同动态键租约释放以及等待期间被取消后，锁表条目全部确定性归零，不会造成内存无界增长。
    /// </summary>
    [Test]
    public async Task AcquireAsync_Should_EvictIdleEntriesDeterministicallyWithoutUnboundedGrowth()
    {
        var storage = new InMemoryStorage();
        for (var i = 0; i < 500; i++)
        {
            var key = string.Create(CultureInfo.InvariantCulture, $"dynamic/slot_{i}.json");
            using var lease = await VersionedDocumentStoreLocks.AcquireAsync(storage, key).ConfigureAwait(false);
        }

        Assert.That(VersionedDocumentStoreLocks.GetActiveGateCount(storage), Is.Zero);

        // 验证等待者取消时也能归还引用并在最后持有者释放后回收条目（必须 await Assert.CatchAsync 等待取消收尾完成）。
        using var cts = new CancellationTokenSource();
        using (var held = await VersionedDocumentStoreLocks.AcquireAsync(storage, "cancel-key.json", CancellationToken.None).ConfigureAwait(false))
        {
            Assert.That(VersionedDocumentStoreLocks.GetActiveGateCount(storage), Is.EqualTo(1));
            var waiterTask = VersionedDocumentStoreLocks.AcquireAsync(storage, "cancel-key.json", cts.Token).AsTask();
            await cts.CancelAsync().ConfigureAwait(false);
            _ = await Assert.CatchAsync<OperationCanceledException>(() => waiterTask).ConfigureAwait(false);
        }

        Assert.That(VersionedDocumentStoreLocks.GetActiveGateCount(storage), Is.Zero);
    }

    /// <summary>
    ///     在高并发竞争与随机取消压力下重复 200 轮验证引用计数锁表始终确定性归零，不发生条目泄漏或信号量提前释放。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task AcquireAsync_UnderRepeatedContentionAndCancellationStress_Should_AlwaysEvictAllGates()
    {
        var storage = new InMemoryStorage();
        for (var round = 0; round < 200; round++)
        {
            var key = string.Create(CultureInfo.InvariantCulture, $"stress/slot_{round % 4}.json");
            using var cancelCts = new CancellationTokenSource();

            var holder = await VersionedDocumentStoreLocks.AcquireAsync(storage, key, CancellationToken.None)
                .ConfigureAwait(false);
            var cancelledWaiter = VersionedDocumentStoreLocks.AcquireAsync(storage, key, cancelCts.Token).AsTask();
            var succeedingWaiter = VersionedDocumentStoreLocks.AcquireAsync(storage, key, CancellationToken.None).AsTask();

            var cancelTask = cancelCts.CancelAsync();
            holder.Dispose();

            await cancelTask.ConfigureAwait(false);
            try
            {
                using var acquired = await cancelledWaiter.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // 取消与释放并发竞态下，等待者要么被取消要么成功获取并立即释放。
            }

            using var secondHolder = await succeedingWaiter.ConfigureAwait(false);
        }

        Assert.That(VersionedDocumentStoreLocks.GetActiveGateCount(storage), Is.Zero);
    }
}
