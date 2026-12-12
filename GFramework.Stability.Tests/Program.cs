// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using GFramework.Benchmarks.Game;

namespace GFramework.Stability.Tests;

/// <summary>Single long-lived process. The parent supervises progress independently of the worker thread.</summary>
internal static class Program
{
    private static async Task Main(string[] args)
    {
        if (args is ["mod", var modules])
        {
            var mod = new ModLifecycleBenchmarks { Modules = int.Parse(modules, CultureInfo.InvariantCulture) };
            await mod.Setup().ConfigureAwait(false);
            try
            {
                await mod.RunCycle().ConfigureAwait(false);
                Console.WriteLine("MOD_CLEANUP_PASS");
            }
            finally
            {
                mod.Cleanup();
            }
            return;
        }

        var scenarios = new Scenarios(int.Parse(args[0], CultureInfo.InvariantCulture));
        var duration = TimeSpan.FromSeconds(int.Parse(args[1], CultureInfo.InvariantCulture));
        using var dispatch = new Dispatch();
        var work = new Dictionary<string, Func<Task>>(StringComparer.Ordinal)
        {
            ["core"] = scenarios.CoreAsync,
            ["cqrs"] = dispatch.RunAsync,
            ["ecs"] = () => { scenarios.Ecs(); return Task.CompletedTask; },
            ["cache"] = scenarios.CacheAsync,
            ["save"] = Scenarios.SaveAsync,
            ["generators"] = () => { scenarios.Generators(); return Task.CompletedTask; },
        };
        foreach (var key in work.Keys.ToArray())
            if (args[2] is not "all" && !string.Equals(args[2], key, StringComparison.Ordinal))
                work.Remove(key);
        Scenarios.Require(work.Count > 0, "Unknown scenario");
        if (work.ContainsKey("generators"))
            scenarios.PrepareGenerators();

        await RotateAsync(work, duration, scenarios, dispatch).ConfigureAwait(false);
    }

    private static async Task RotateAsync(Dictionary<string, Func<Task>> work, TimeSpan duration, Scenarios scenarios, Dispatch dispatch)
    {
        using var process = Process.GetCurrentProcess();
        var samples = work.Keys.ToDictionary(static key => key, static _ => new List<double>(), StringComparer.Ordinal);
        var elapsed = Stopwatch.StartNew();
        var next = TimeSpan.FromSeconds(10);
        var cycle = 0;
        while (elapsed.Elapsed < duration)
        {
            foreach (var (key, run) in work)
            {
                if (cycle % 10 == 0)
                    Console.WriteLine("BEGIN " + key);
                var started = Stopwatch.GetTimestamp();
                await run().ConfigureAwait(false);
                samples[key].Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            }
            cycle++;
            if (elapsed.Elapsed >= next)
            {
                Sample(process, elapsed, cycle, samples, scenarios, dispatch);
                next += TimeSpan.FromSeconds(10);
            }
            // Avoid an unbounded busy loop while retaining a fixed workload per round.
            await Task.Delay(75).ConfigureAwait(false);
        }
        if (samples.Values.First().Count > 0)
            Sample(process, elapsed, cycle, samples, scenarios, dispatch);
        Console.WriteLine("COMPLETE");
    }

    private static void Sample(Process process, Stopwatch elapsed, int cycle, Dictionary<string, List<double>> samples, Scenarios scenarios, Dispatch dispatch)
    {
        // Retained heap is sampled after collection outside the timed operation. GC counters include these collections.
        var live = GC.GetTotalMemory(forceFullCollection: true);
        process.Refresh();
        var p95 = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var (key, values) in samples)
        {
            values.Sort();
            p95[key] = values[(int)Math.Ceiling(values.Count * 0.95) - 1];
            values.Clear();
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            elapsed = elapsed.Elapsed.TotalSeconds,
            cycle,
            live,
            scenarios.Entities,
            scenarios.PoolCapacity,
            scenarios.VerifiedSubscriptions,
            scenarios.CachedEntries,
            dispatch.ScopesReleased,
            activeScopes = dispatch.ScopesCreated - dispatch.ScopesReleased,
            allocated = GC.GetTotalAllocatedBytes(),
            gen0 = GC.CollectionCount(0),
            gen1 = GC.CollectionCount(1),
            gen2 = GC.CollectionCount(2),
            pauseMs = GC.GetTotalPauseDuration().TotalMilliseconds,
            threads = process.Threads.Count,
            handles = process.HandleCount,
            rss = process.WorkingSet64,
            privateBytes = process.PrivateMemorySize64,
            p95,
        }));
    }
}
