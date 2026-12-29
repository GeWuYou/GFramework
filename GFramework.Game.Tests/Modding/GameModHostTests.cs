// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text.Json;
using System.Threading;
using System.Linq.Expressions;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using GFramework.Game.Abstractions.Modding;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;
using GFramework.Game.Yaml.Content;
using GFramework.Game.Modding;

namespace GFramework.Game.Tests.Modding;

/// <summary>Exercises compiled external DLLs, real private dependency identity, approval and lifecycle rollback.</summary>
[TestFixture]
[Category("Integration")]
public sealed class GameModHostTests
{
    /// <summary>Different mod contexts load different versions of the same private dependency while sharing contracts.</summary>
    [Test]
    public async Task Startup_IsolatesPrivateDependenciesAndCleansInReverseOrder()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        workspace.AddMod("beta", "two");
        var plan = await workspace.ResolveAsync("alpha", "beta").ConfigureAwait(false);
        var observed = new List<string>();
        var host = await GameModHost.PrepareAsync(plan, Options(observed)).ConfigureAwait(false);
        await using var cleanup = host.ConfigureAwait(false);
        Assert.That(observed, Is.Empty, "Preparing code must not invoke lifecycle callbacks.");
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ContentCatalogLoader().LoadAsync(plan)).ConfigureAwait(false);
        var catalog = await new ContentCatalogLoader().LoadAsync(plan, host.Admission).ConfigureAwait(false);
        Assert.That(catalog.Snapshot.Packs.Select(static stamp => stamp.Id), Is.EqualTo(["base", "alpha", "beta"]));
        await host.StartAsync().ConfigureAwait(false);
        await host.StartAsync().ConfigureAwait(false);
        await host.StopAsync().ConfigureAwait(false);
        await host.StopAsync().ConfigureAwait(false);
        Assert.That(observed, Is.EqualTo([ "alpha:init:1", "alpha:start", "beta:init:2", "beta:start",
            "beta:stop", "beta:dispose", "alpha:stop", "alpha:dispose" ]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ContentCatalogLoader().LoadAsync(plan, host.Admission)).ConfigureAwait(false);
    }

    /// <summary>A rejected dispatch cannot silently retire live registrations or reopen admission.</summary>
    [Test]
    public async Task StopRejectedBeforeDispatchAllowsCleanupRetry()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        var plan = await workspace.ResolveAsync("alpha").ConfigureAwait(false);
        var observed = new List<string>();
        var dispatcher = new ControlledDispatcher();
        var host = await GameModHost.PrepareAsync(plan, Options(observed, dispatcher)).ConfigureAwait(false);
        await using var cleanup = host.ConfigureAwait(false);
        await host.StartAsync().ConfigureAwait(false);
        dispatcher.Reject = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.StopAsync()).ConfigureAwait(false);
        Assert.That(host.IsStarted, Is.False);
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.StartAsync()).ConfigureAwait(false);
        dispatcher.Reject = false;
        await Task.WhenAll(host.StopAsync(), host.StopAsync()).ConfigureAwait(false);
        Assert.That(observed, Is.EqualTo(["alpha:init:1", "alpha:start", "alpha:stop", "alpha:dispose"]));
    }

    /// <summary>Simulates a host thread temporarily refusing work before it enters the callback.</summary>
    private sealed class ControlledDispatcher : IGameDispatcher
    {
        /// <summary>Refuse dispatch before the callback can take ownership of its work.</summary>
        internal bool Reject
        {
            get; set;
        }

        /// <inheritdoc />
        public Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default) =>
            Reject ? Task.FromException(new InvalidOperationException("Dispatcher unavailable")) : callback();
    }

    /// <summary>Cancel admission while another operation owns the lifecycle and drain all registered resources once.</summary>
    [Test]
    public async Task CancelledWaitDoesNotStealCleanupOrShareScopes()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        workspace.AddMod("beta", "two");
        var plan = await workspace.ResolveAsync("alpha", "beta").ConfigureAwait(false);
        var extension = new TrackingExtension();
        var dispatcher = new BlockingDispatcher();
        var host = await GameModHost.PrepareAsync(plan, new GameModHostOptions
        {
            GameId = "test",
            CodeApiVersion = "1.0.0",
            TrustPolicy = static _ => true,
            Extensions = [extension],
            Dispatcher = dispatcher,
        }).ConfigureAwait(false);
        await using var cleanup = host.ConfigureAwait(false);
        var starting = host.StartAsync();
        try
        {
            await dispatcher.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            using var cancel = new CancellationTokenSource();
            var pending = host.StopAsync(cancel.Token);
            await cancel.CancelAsync().ConfigureAwait(false);
            Assert.That(async () => await pending.ConfigureAwait(false), Throws.InstanceOf<OperationCanceledException>());
        }
        finally
        {
            dispatcher.Resume.TrySetResult();
        }
        await starting.ConfigureAwait(false);
        Assert.That(extension.Scopes, Has.Count.EqualTo(2));
        Assert.That(extension.Scopes[0], Is.Not.SameAs(extension.Scopes[1]));
        await Task.WhenAll(host.DisposeAsync().AsTask(), host.StopAsync()).ConfigureAwait(false);
        foreach (var scope in extension.Scopes)
            Assert.That((scope.Registrations, scope.Disposals), Is.EqualTo((1, 1)));
    }

    private sealed class BlockingDispatcher : IGameDispatcher
    {
        /// <summary>Signals when the first operation holds the lifecycle gate.</summary>
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>Unblocks the dispatcher after cancellation of the waiting operation.</summary>
        internal TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public async Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            Entered.TrySetResult();
            await Resume.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            await callback().ConfigureAwait(false);
        }
    }

    private sealed class TrackingExtension : IGameModExtension
    {
        /// <summary>Per-module scopes retained for post-shutdown accounting.</summary>
        internal List<TrackingScope> Scopes { get; } = [];
        /// <inheritdoc />
        public string Capability => "tracking";
        /// <inheritdoc />
        public IReadOnlyList<System.Reflection.Assembly> SharedAssemblies => [];
        /// <inheritdoc />
        public IGameModServiceScope CreateScope(IGameModContext context)
        {
            var scope = new TrackingScope();
            Scopes.Add(scope);
            context.OwnRegistration(scope);
            return scope;
        }
    }

    private sealed class TrackingScope : IGameModServiceScope, IDisposable
    {
        /// <summary>Number of releases through the synchronous registration handle.</summary>
        internal int Registrations
        {
            get; private set;
        }
        /// <summary>Number of times the owning scope released this dependency.</summary>
        internal int Disposals
        {
            get; private set;
        }
        /// <inheritdoc />
        public object? GetService(Type serviceType) => null;
        /// <inheritdoc />
        public void Dispose() => Registrations++;
        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Disposals++;
            return ValueTask.CompletedTask;
        }
    }

    private static readonly string[] value = ["alpha"];

    /// <summary>Self-contained engine hosts may own a separate IServiceProvider assembly; external mod calls must share it.</summary>
    [Test]
    public async Task CustomHostContext_PreservesServiceProviderContractIdentity()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        var custom = new EngineHostContext();
        var modding = custom.LoadFromAssemblyPath(typeof(GameModHost).Assembly.Location);
        var game = custom.LoadFromAssemblyPath(typeof(ContentPackDiscovery).Assembly.Location);
        var contracts = custom.LoadFromAssemblyPath(typeof(IGameMod).Assembly.Location);
        var contextType = contracts.GetType(typeof(IGameModContext).FullName!, throwOnError: true)!;
        Assert.That(contextType.GetProperty("Services")!.PropertyType, Is.Not.SameAs(typeof(IServiceProvider)),
            "The fixture must reproduce the engine's separate System.ComponentModel identity.");

        var discoveryType = game.GetType(typeof(ContentPackDiscovery).FullName!, throwOnError: true)!;
        var discovery = Activator.CreateInstance(discoveryType)!;
        var packages = await InvokeResultAsync(discoveryType.GetMethod("DiscoverAsync")!.Invoke(discovery,
            [new[] { workspace.Root }, CancellationToken.None])!).ConfigureAwait(false);
        var profile = Activator.CreateInstance(contracts.GetType(typeof(ContentPackProfile).FullName!, throwOnError: true)!)!;
        profile.GetType().GetProperty("EnabledPackages")!.SetValue(profile, value);
        var compatibility = Activator.CreateInstance(contracts.GetType(typeof(ContentHostCompatibility).FullName!, throwOnError: true)!)!;
        compatibility.GetType().GetProperty("GameId")!.SetValue(compatibility, "test");
        compatibility.GetType().GetProperty("CodeApiVersion")!.SetValue(compatibility, "1.0.0");
        var resolveMethod = game.GetType(typeof(ContentPackResolver).FullName!, throwOnError: true)!
            .GetMethods()
            .Single(static method => string.Equals(method.Name, "Resolve", StringComparison.Ordinal) &&
                                     method.GetParameters().Length == 3);
        var plan = resolveMethod.Invoke(null, [packages, profile, compatibility])!;
        var options = Activator.CreateInstance(modding.GetType(typeof(GameModHostOptions).FullName!, throwOnError: true)!)!;
        options.GetType().GetProperty("GameId")!.SetValue(options, "test");
        options.GetType().GetProperty("CodeApiVersion")!.SetValue(options, "1.0.0");
        var trust = options.GetType().GetProperty("TrustPolicy")!;
        var stamp = Expression.Parameter(trust.PropertyType.GetGenericArguments()[0], "stamp");
        trust.SetValue(options, Expression.Lambda(trust.PropertyType, Expression.Constant(true), stamp).Compile());
        var hostType = modding.GetType(typeof(GameModHost).FullName!, throwOnError: true)!;
        var host = await InvokeResultAsync(hostType.GetMethod("PrepareAsync")!.Invoke(null,
            [plan, options, (object)CancellationToken.None])!).ConfigureAwait(false);
        try
        {
            // BasicMod actually calls context.Services.GetService, so this catches a return-type ABI mismatch.
            await ((Task)hostType.GetMethod("StartAsync")!.Invoke(host, [CancellationToken.None])!).ConfigureAwait(false);
            Assert.That(hostType.GetProperty("IsStarted")!.GetValue(host), Is.True);
        }
        finally
        {
            await ((Task)hostType.GetMethod("StopAsync")!.Invoke(host, [CancellationToken.None])!).ConfigureAwait(false);
        }
    }

    /// <summary>Awaits a dynamically loaded host's generic task without resolving its game types in the default ALC.</summary>
    private static async Task<object> InvokeResultAsync(object value)
    {
        await ((Task)value).ConfigureAwait(false);
        return value.GetType().GetProperty("Result")!.GetValue(value)!;
    }

    /// <summary>Reproduces an engine ALC that owns contracts and colocated System.ComponentModel/netstandard facades.</summary>
    private sealed class EngineHostContext : AssemblyLoadContext
    {
        private readonly Dictionary<string, string> _assemblies = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GFramework.Game"] = typeof(GameModHost).Assembly.Location,
            ["GFramework.Game.Abstractions"] = typeof(IGameMod).Assembly.Location,
            ["GFramework.Core.Abstractions"] = typeof(GFramework.Core.Abstractions.Events.IEventBus).Assembly.Location,
            ["System.ComponentModel"] = typeof(IServiceProvider).Assembly.Location,
            ["netstandard"] = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "netstandard.dll"),
        };
        /// <summary>Creates a distinct process-lifetime engine contract context.</summary>
        internal EngineHostContext() : base("EngineHost:" + Guid.NewGuid().ToString("N"), isCollectible: false) { }
        /// <inheritdoc />
        protected override Assembly? Load(AssemblyName assemblyName) =>
            _assemblies.TryGetValue(assemblyName.Name!, out var path) ? LoadFromAssemblyPath(path) : null;
    }

    /// <summary>A failing Initialize is stopped and its resources are cleaned before earlier mods.</summary>
    [Test]
    public async Task PartialInitializationFailure_CleansFailingAndEarlierMods()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        workspace.AddMod("failing", "two");
        var plan = await workspace.ResolveAsync("alpha", "failing").ConfigureAwait(false);
        var observed = new List<string>();
        var host = await GameModHost.PrepareAsync(plan, Options(observed)).ConfigureAwait(false);
        await using var cleanup = host.ConfigureAwait(false);
        var error = await Assert.ThrowsAsync<GameModException>(() => host.StartAsync()).ConfigureAwait(false);
        Assert.That(error!.PackId, Is.EqualTo("failing"));
        Assert.That(observed, Is.EqualTo([ "alpha:init:1", "alpha:start", "failing:init:2",
            "failing:stop", "failing:dispose", "alpha:stop", "alpha:dispose" ]));
        Assert.That(host.IsStarted, Is.False);
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.StartAsync()).ConfigureAwait(false);
    }

    /// <summary>Cleanup failure from one participant does not skip later resources or earlier mod scopes.</summary>
    [TestCase("stop-failing")]
    [TestCase("dispose-failing")]
    public async Task CleanupFailure_ContinuesAndIsNotRepeated(string failingId)
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        workspace.AddMod(failingId, "two");
        var plan = await workspace.ResolveAsync("alpha", failingId).ConfigureAwait(false);
        var observed = new List<string>();
        var host = await GameModHost.PrepareAsync(plan, Options(observed)).ConfigureAwait(false);
        await using var cleanup = host.ConfigureAwait(false);
        await host.StartAsync().ConfigureAwait(false);
        await Assert.ThrowsAsync<AggregateException>(() => host.StopAsync()).ConfigureAwait(false);
        Assert.That(observed.TakeLast(4), Is.EqualTo([failingId + ":stop", failingId + ":dispose", "alpha:stop", "alpha:dispose"]));
        var count = observed.Count;
        await host.StopAsync().ConfigureAwait(false);
        Assert.That(observed, Has.Count.EqualTo(count));
    }

    /// <summary>All approvals are checked before trying to load any selected entrypoint, including invalid images.</summary>
    [Test]
    public async Task UnapprovedSelection_DoesNotLoadEarlierCode()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        workspace.AddMod("beta", "two");
        await File.WriteAllTextAsync(Path.Combine(workspace.Root, "alpha", "FixtureMod.dll"), "invalid image").ConfigureAwait(false);
        var plan = await workspace.ResolveAsync("alpha", "beta").ConfigureAwait(false);
        var error = await Assert.ThrowsAsync<ContentLoadException>(() => GameModHost.PrepareAsync(plan, new GameModHostOptions
        {
            GameId = "test",
            CodeApiVersion = "1.0.0",
            TrustPolicy = static stamp => string.Equals(stamp.Id, "alpha", StringComparison.Ordinal),
        })).ConfigureAwait(false);
        Assert.That(error!.Diagnostic.Code, Is.EqualTo("CodeNotApproved"));
        Assert.That(error.Diagnostic.PackId, Is.EqualTo("beta"));
    }

    /// <summary>Mod bytes edited after discovery cannot reuse a previously approved stamp.</summary>
    [Test]
    public async Task ChangedBytes_AreRejectedBeforeCodeLoads()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        var plan = await workspace.ResolveAsync("alpha").ConfigureAwait(false);
        await File.AppendAllTextAsync(Path.Combine(workspace.Root, "alpha", "FixtureMod.dll"), "edit").ConfigureAwait(false);
        var error = await Assert.ThrowsAsync<ContentLoadException>(() => GameModHost.PrepareAsync(plan, Options([]))).ConfigureAwait(false);
        Assert.That(error!.Diagnostic.Code, Is.EqualTo("PackageChanged"));
    }

    /// <summary>A disabled code mod whose hashing was skipped during discovery cannot bypass GameModHost admission.</summary>
    [Test]
    public async Task DeferredFingerprintCodeMod_IsRejectedBeforeCodeLoads()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        var packages = await new ContentPackDiscovery(new ContentPackDiscoveryOptions
        {
            EnabledPackIds = ["base"],
        }).DiscoverAsync([workspace.Root]).ConfigureAwait(false);
        var plan = ContentPackResolver.Resolve(
            packages,
            new ContentPackProfile { EnabledPackages = ["alpha"], LoadOrder = ["alpha"] },
            new ContentHostCompatibility { GameId = "test", CodeApiVersion = "1.0.0" });

        var error = await Assert.ThrowsAsync<ContentLoadException>(() => GameModHost.PrepareAsync(plan, Options([])))
            .ConfigureAwait(false);
        Assert.That(error!.Diagnostic.Code, Is.EqualTo("PackageChanged"));
    }

    /// <summary>Oversized opaque PCK archives avoid full-byte hashing while preserving full TOCTOU verification on mod DLLs.</summary>
    [Test]
    public async Task LargeOpaquePck_PreservesFullDllToctouVerificationOnLoad()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one", resourcePacks: ["assets.pck"]);
        var pckPath = Path.Combine(workspace.Root, "alpha", "assets.pck");
        await File.WriteAllBytesAsync(pckPath, new byte[4096]).ConfigureAwait(false);

        var packages = await new ContentPackDiscovery(new ContentPackDiscoveryOptions
        {
            MaxFullHashResourcePackBytes = 512,
        }).DiscoverAsync([workspace.Root]).ConfigureAwait(false);
        var plan = ContentPackResolver.Resolve(
            packages,
            new ContentPackProfile { EnabledPackages = ["alpha"], LoadOrder = ["alpha"] },
            new ContentHostCompatibility { GameId = "test", CodeApiVersion = "1.0.0" });

        var observed = new List<string>();
        var host = await GameModHost.PrepareAsync(plan, Options(observed)).ConfigureAwait(false);
        await using (host.ConfigureAwait(false))
        {
            await host.StartAsync().ConfigureAwait(false);
            await host.StopAsync().ConfigureAwait(false);
        }

        Assert.That(observed, Does.Contain("alpha:start"));

        // 篡改托管程序集 DLL 后，即使存在采样阈值，GameModHost 仍必须严格拦截 TOCTOU 变更。
        await File.AppendAllTextAsync(Path.Combine(workspace.Root, "alpha", "FixtureMod.dll"), "tamper")
            .ConfigureAwait(false);
        var error = await Assert.ThrowsAsync<ContentLoadException>(() => GameModHost.PrepareAsync(plan, Options([])))
            .ConfigureAwait(false);
        Assert.That(error!.Diagnostic.Code, Is.EqualTo("PackageChanged"));
    }

    /// <summary>Required adapter capabilities and exact public entrypoint types fail explicitly.</summary>
    [Test]
    public async Task MissingCapabilityAndEntrypoint_ArePackageLocalFailures()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one", capabilities: ["harmony"]);
        var plan = await workspace.ResolveAsync("alpha").ConfigureAwait(false);
        var error = await Assert.ThrowsAsync<ContentLoadException>(() => GameModHost.PrepareAsync(plan, Options([]))).ConfigureAwait(false);
        Assert.That(error!.Diagnostic.Code, Is.EqualTo("MissingCodeCapability"));
        workspace.AddMod("alpha", "one", entryType: "FixtureMod.NotThere");
        plan = await workspace.ResolveAsync("alpha").ConfigureAwait(false);
        error = await Assert.ThrowsAsync<ContentLoadException>(() => GameModHost.PrepareAsync(plan, Options([]))).ConfigureAwait(false);
        Assert.That(error!.Diagnostic.Code, Is.EqualTo("CodeLoadFailed"));
    }

    /// <summary>Admission cannot be borrowed by a distinct plan, even if package snapshots are equal.</summary>
    [Test]
    public async Task Admission_IsBoundToExactPlan()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        var first = await workspace.ResolveAsync("alpha").ConfigureAwait(false);
        var second = await workspace.ResolveAsync("alpha").ConfigureAwait(false);
        var host = await GameModHost.PrepareAsync(first, Options([])).ConfigureAwait(false);
        await using var cleanup = host.ConfigureAwait(false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ContentCatalogLoader().LoadAsync(second, host.Admission)).ConfigureAwait(false);
    }

    /// <summary>Resolver requires an explicit compatible code API instead of accepting code as ordinary data.</summary>
    [Test]
    public async Task CodeApi_IsExplicitAndVersioned()
    {
        using var workspace = new ModWorkspace();
        workspace.AddMod("alpha", "one");
        var packages = await new ContentPackDiscovery().DiscoverAsync([workspace.Root]).ConfigureAwait(false);
        var profile = new ContentPackProfile { EnabledPackages = ["alpha"] };
        Assert.That(Assert.Throws<ContentLoadException>(() => ContentPackResolver.Resolve(packages, profile,
            new ContentHostCompatibility { GameId = "test" }))!.Diagnostic.Code, Is.EqualTo("CodeApiIncompatible"));
        Assert.That(Assert.Throws<ContentLoadException>(() => ContentPackResolver.Resolve(packages, profile,
            new ContentHostCompatibility { GameId = "test", CodeApiVersion = "2.0.0" }))!.Diagnostic.Code,
            Is.EqualTo("CodeApiIncompatible"));
    }

    /// <summary>Supplies a host observer through standard services while approving exact discovered stamps.</summary>
    private static GameModHostOptions Options(List<string> observed, IGameDispatcher? dispatcher = null) => new()
    {
        GameId = "test",
        CodeApiVersion = "1.0.0",
        TrustPolicy = static _ => true,
        Services = new ObserverServices(observed.Add),
        Dispatcher = dispatcher ?? new GFramework.Game.Runtime.InlineGameDispatcher(),
    };

    /// <summary>Shares only a BCL delegate so fixture-private types never leak into the host contract.</summary>
    private sealed class ObserverServices(Action<string> observer) : IServiceProvider
    {
        /// <inheritdoc />
        public object? GetService(Type serviceType) => serviceType == typeof(Action<string>) ? observer : null;
    }

    /// <summary>Owns an isolated installation tree containing actual compiled mod artifacts.</summary>
    private sealed class ModWorkspace : IDisposable
    {
        private static readonly JsonSerializerOptions _manifestOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };


        /// <summary>Creates one mandatory data-only base package.</summary>
        public ModWorkspace()
        {
            Directory.CreateDirectory(Root);
            WriteManifest("base", code: null);
        }
        /// <summary>Gets this test installation root, never a real player profile.</summary>
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "gframework-mod-tests-" + Guid.NewGuid().ToString("N"));
        /// <summary>Installs a fixture and its dependency closure as an ordinary discovered package.</summary>
        public void AddMod(string id, string fixture, string entryType = "FixtureMod.BasicMod", string[]? capabilities = null,
            string[]? resourcePacks = null)
        {
            var directory = Path.Combine(Root, id);
            Directory.CreateDirectory(directory);
            foreach (var file in Directory.GetFiles(Path.Combine(TestContext.CurrentContext.TestDirectory, "ModFixtures", fixture)))
                File.Copy(file, Path.Combine(directory, Path.GetFileName(file)), overwrite: true);
            WriteManifest(id, new ContentCodeEntrypoint
            {
                AssemblyPath = "FixtureMod.dll",
                EntryType = entryType,
                ApiVersions = new ContentVersionRange { MinimumInclusive = "1.0.0", MaximumExclusive = "2.0.0" },
                RequiredCapabilities = capabilities ?? [],
            }, resourcePacks);
        }
        /// <summary>Discovers fresh bytes and applies the requested player order with explicit code support.</summary>
        public async Task<ContentLoadPlan> ResolveAsync(params string[] enabled)
        {
            var packages = await new ContentPackDiscovery().DiscoverAsync([Root]).ConfigureAwait(false);
            return ContentPackResolver.Resolve(packages,
                new ContentPackProfile { EnabledPackages = enabled, LoadOrder = enabled },
                new ContentHostCompatibility { GameId = "test", CodeApiVersion = "1.0.0" });
        }
        private void WriteManifest(string id, ContentCodeEntrypoint? code, string[]? resourcePacks = null)
        {
            var directory = Path.Combine(Root, id);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "content-pack.json"), JsonSerializer.Serialize(new ContentPackManifest
            {
                Id = id,
                Name = id,
                GameId = "test",
                Code = code,
                ResourcePacks = resourcePacks ?? [],
            }, _manifestOptions));
        }
        /// <inheritdoc />
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
