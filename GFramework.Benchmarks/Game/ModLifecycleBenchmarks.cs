// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;
using GFramework.Game.Modding;

namespace GFramework.Benchmarks.Game;

/// <summary>Load only the compiled fixture. Limit invocations because code load contexts live until process exit.</summary>
[BenchmarkCategory("ModLifecycle")]
[InvocationCount(1)]
[IterationCount(3)]
[WarmupCount(1)]
public class ModLifecycleBenchmarks
{
    /// <summary>Both entrypoints supply a private directory owned by the supervising process.</summary>
    internal const string InstallationRootVariable = "GFRAMEWORK_MOD_BENCHMARK_ROOT";
    private ContentLoadPlan _plan = null!;
    private int _stops;
    private int _disposals;

    /// <summary>Unique manifest identities sharing a known fixture implementation.</summary>
    [Params(1, 10, 50)]
    public int Modules
    {
        get; set;
    }

    /// <summary>Prepare trusted fixture manifests outside the timed operation.</summary>
    [GlobalSetup]
    public async Task Setup()
    {
        var project = typeof(ModLifecycleBenchmarks).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(static item => item.Key is "GFrameworkBenchmarkProjectPath").Value!;
        var fixture = Path.Combine(Path.GetDirectoryName(project)!, "../GFramework.Game.Tests/Modding/Fixtures/ModOne/bin/Release/net10.0");
        // Code contexts are non-collectible. On Windows their images stay mapped
        // until this worker exits, so cleanup must be performed by its parent.
        var parent = Environment.GetEnvironmentVariable(InstallationRootVariable)
            ?? throw new InvalidOperationException("Mod measurements require a supervising process.");
        var directory = Path.Combine(parent, Guid.NewGuid().ToString("N"));
        var ids = Enumerable.Range(1, Modules).Select(static index => string.Create(CultureInfo.InvariantCulture, $"mod-{index}")).ToArray();
        foreach (var id in ids.Prepend("base"))
        {
            var folder = Directory.CreateDirectory(Path.Combine(directory, id)).FullName;
            var manifest = new ContentPackManifest
            {
                Id = id,
                Name = id,
                GameId = "test",
                Code = id is "base" ? null : new ContentCodeEntrypoint
                {
                    AssemblyPath = "FixtureMod.dll",
                    EntryType = "FixtureMod.BasicMod",
                    ApiVersions = new ContentVersionRange { MinimumInclusive = "1.0.0", MaximumExclusive = "2.0.0" },
                },
            };
            await File.WriteAllTextAsync(Path.Combine(folder, "content-pack.json"), JsonSerializer.Serialize(manifest, JsonSerializerOptions.Web)).ConfigureAwait(false);
            if (manifest.Code is not null)
                foreach (var file in Directory.EnumerateFiles(fixture))
                    if (file.EndsWith(".dll", StringComparison.Ordinal) || file.EndsWith(".deps.json", StringComparison.Ordinal))
                        File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        }
        var packs = await new ContentPackDiscovery().DiscoverAsync([directory]).ConfigureAwait(false);
        _plan = ContentPackResolver.Resolve(packs, new ContentPackProfile { EnabledPackages = ids, LoadOrder = ids },
            new ContentHostCompatibility { GameId = "test", CodeApiVersion = "1.0.0" });
    }

    /// <summary>Exercise all lifecycle stages and verify that each fixture reports both cleanup operations.</summary>
    [Benchmark]
    public async Task RunCycle()
    {
        _stops = _disposals = 0;
        var options = new GameModHostOptions
        {
            GameId = "test",
            CodeApiVersion = "1.0.0",
            TrustPolicy = static _ => true,
            Services = new Observer(text =>
            {
                if (text.EndsWith(":stop", StringComparison.Ordinal))
                    _stops++;
                if (text.EndsWith(":dispose", StringComparison.Ordinal))
                    _disposals++;
            }),
        };
        var host = await GameModHost.PrepareAsync(_plan, options).ConfigureAwait(false);
        await using (host.ConfigureAwait(false))
            await host.StartAsync().ConfigureAwait(false);
        if (_stops != Modules || _disposals != Modules)
            throw new InvalidOperationException("Incomplete mod cleanup.");
    }

    private sealed class Observer(Action<string> observe) : IServiceProvider
    {
        /// <inheritdoc />
        public object? GetService(Type serviceType) => serviceType == typeof(Action<string>) ? observe : null;
    }
}
