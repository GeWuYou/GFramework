// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Arch.Core;
using GFramework.Benchmarks.Core;
using GFramework.Core.Events;
using GFramework.Core.Pool;
using GFramework.Gameplay.Timing;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using GFramework.Godot.Data;
using GFramework.SourceGenerators.Benchmarks.Generators;

namespace GFramework.Stability.Tests;

/// <summary>Bounded, repeatable workloads. A failed invariant aborts the run immediately.</summary>
/// <param name="seed">Seed shared by the bounded input generators.</param>
internal sealed class Scenarios(int seed)
{
    private readonly Random _random = new(seed);
    private readonly StateMachineAndStartupBenchmarks _startup = new();
    private readonly CoreSourceGeneratorBenchmarks _driver = new() { Candidates = 100 };

    /// <summary>Capacity of the most recently leased builder after appending the seeded payload.</summary>
    internal int PoolCapacity
    {
        get; private set;
    }
    /// <summary>Final entity count after reconciling this frame with the independent model.</summary>
    internal int Entities
    {
        get; private set;
    }

    private static readonly string[] _documents = ["a", "b"];

    /// <summary>Entries retained after invalidation and explicit cache cleanup.</summary>
    internal int CachedEntries
    {
        get; private set;
    }
    /// <summary>Completed leases whose handlers no longer receive events after disposal.</summary>
    internal long VerifiedSubscriptions
    {
        get; private set;
    }

    /// <summary>Abort the run when an operation violates its observable contract.</summary>
    /// <param name="condition">Expected invariant.</param>
    /// <param name="reason">Failure detail to preserve in the report.</param>
    /// <exception cref="InvalidOperationException">The invariant failed.</exception>
    internal static void Require(bool condition, string reason)
    {
        if (!condition)
            throw new InvalidOperationException(reason);
    }

    /// <summary>Exercise container teardown, pause boundaries and event subscription ownership.</summary>
    internal async Task CoreAsync()
    {
        Require(await _startup.Architecture_ColdInitializeAndDestroyAsync().ConfigureAwait(false) == 1, "Container identity");
        var bus = new EventBus(enableStatistics: false);
        var count = 0;
        var clock = new FixedTimestepClock();
        using (bus.Subscribe<int>(value => count += value))
        {
            clock.IsPaused = true;
            Require(clock.Advance(1) == 0, "Paused tick");
            clock.IsPaused = false;
            clock.Advance(0.15, _ => bus.Publish(1));
        }
        bus.Publish(1);
        Require(count == 3, "Leaked subscription or lost tick");
        VerifiedSubscriptions++;
        using var lease = StringBuilderPool.GetScoped(256);
        Require(lease.Value.Length == 0, "Pooled content leaked");
        lease.Value.Append('x', _random.Next(1, 512));
        PoolCapacity = lease.Value.Capacity;
    }

    /// <summary>Apply seeded entity mutations on the creating thread and compare the native query with a reference set.</summary>
    internal void Ecs()
    {
        using var world = World.Create();
        var runtime = new ArchRuntime(world, [], new ArchOptions { EnableStatistics = true });
        runtime.Initialize();
        try
        {
            var model = new Dictionary<int, (Entity Entity, bool Tagged)>();
            for (var i = 0; i < 512; i++)
            {
                var key = _random.Next(128);
                if (!model.TryGetValue(key, out var row))
                    model.Add(key, (world.Create(new Identity(key)), false));
                else if (_random.Next(3) == 0)
                {
                    world.Destroy(row.Entity);
                    model.Remove(key);
                }
                else
                {
                    if (row.Tagged)
                        world.Remove<Marker>(row.Entity);
                    else
                        world.Add(row.Entity, new Marker());
                    model[key] = (row.Entity, !row.Tagged);
                }
                if (i % 16 == 15)
                    runtime.Update(0.05f);
            }
            var query = new QueryDescription().WithAll<Identity, Marker>();
            var seen = new HashSet<int>();
            world.Query(in query, (ref Identity id) => Require(seen.Add(id.Key), "Duplicate entity"));
            Require(seen.SetEquals(model.Where(static pair => pair.Value.Tagged).Select(static pair => pair.Key)), "Query divergence");
            var stats = runtime.GetStatistics()!;
            Entities = stats.EntityCount;
            Require(stats.EntityCount == model.Count && stats.CompletedFrames == 32, "Frame divergence");
        }
        finally
        {
            runtime.Stop();
        }
    }

    private readonly record struct Identity(int Key);
    private readonly record struct Marker;

    /// <summary>Hold an in-flight metadata factory across invalidation and check its write ticket is revoked.</summary>
    internal async Task CacheAsync()
    {
        using var cache = new GodotAssetCache();
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stale = Task.Run(() => cache.GetOrAddMetadata(1, _ =>
        {
            entered.SetResult();
            Require(release.Wait(TimeSpan.FromSeconds(10)), "Cache barrier");
            return 1;
        }));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
        cache.InvalidateMetadata<int, int>(1);
        release.Set();
        await stale.ConfigureAwait(false);
        Require(cache.GetOrAddMetadata(1, static _ => 2) == 2, "Stale metadata");
        cache.Clear();
        CachedEntries = cache.CachedResourceCount + cache.CachedVariantCount;
        Require(CachedEntries == 0, "Cache retained entries");
    }

    /// <summary>Race two guarded writes, cancel an update and explicitly recover a damaged document.</summary>
    internal static async Task SaveAsync()
    {
        var storage = new InMemoryStorage();
        using var store = new VersionedDocumentStore<string>(storage, "probe", static text => text,
            static text => text is "bad" ? DocumentParseResult.Corrupt<string>("invalid") : DocumentParseResult.Valid(text));
        var original = await store.LoadAsync().ConfigureAwait(false);
        var writes = await Task.WhenAll(_documents.Select(value =>
            Task.Run(() => store.SaveGuardedAsync(value, original)))).ConfigureAwait(false);
        Require(writes.Where(static r => r.Status == DocumentSaveStatus.Saved).Take(2).Count() == 1 &&
            writes.Where(static r => r.Status == DocumentSaveStatus.Conflict).Take(2).Count() == 1, "Document write collision");
        var winner = await store.LoadAsync().ConfigureAwait(false);
        Require(winner.IsValid && winner.Value is "a" or "b", "Torn document");
        try
        {
            await store.SaveGuardedAsync("cancelled", winner, cancellationToken: new CancellationToken(canceled: true)).ConfigureAwait(false);
            throw new InvalidOperationException("Cancellation ignored");
        }
        catch (OperationCanceledException)
        {
            Require(string.Equals((await store.LoadAsync().ConfigureAwait(false)).Value, winner.Value, StringComparison.Ordinal), "Cancelled write committed");
        }
        await store.SaveAsync("bad").ConfigureAwait(false);
        var damaged = await store.LoadAsync().ConfigureAwait(false);
        Require(damaged.Status == DocumentLoadStatus.Corrupt, "Damage not detected");
        var recovery = await store.SaveGuardedAsync("fixed", damaged, confirmRecovery: true).ConfigureAwait(false);
        Require(recovery.Status == DocumentSaveStatus.Saved, "Recovery failed");
    }

    /// <summary>Compile the fixture and prime the incremental driver before timing.</summary>
    internal void PrepareGenerators() => _driver.Setup();

    /// <summary>Check cold and warm output counts through edits and removal of the input file.</summary>
    internal void Generators()
    {
        // 100 generated target trees plus the 2 post-initialization attribute files (EnumExtensions + Priority).
        const int postInitAttributeTrees = 2;
        var count = _driver.ColdRun();
        Require(count == 100 + postInitAttributeTrees && _driver.WarmCachedRun() == count &&
            _driver.IncrementalUnrelatedEdit() == count && _driver.TargetEdit() == count &&
            _driver.DeleteTargets() == postInitAttributeTrees, "Generator output count");
    }
}
