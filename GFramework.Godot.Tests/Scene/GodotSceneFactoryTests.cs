// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Runtime.CompilerServices;
using GFramework.Godot.Scene;
using Godot;

namespace GFramework.Godot.Tests.Scene;

/// <summary>Checks managed argument admission and runs the native ownership contract when Godot is available.</summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSceneFactoryTests
{
    private const string NativeExecutableVariable = "GFRAMEWORK_GODOT_TEST_EXECUTABLE";

    /// <summary>A null scene must be rejected before the system invokes the binder.</summary>
    [Test]
    public void CreateTyped_NullScene_RejectsBeforeBinding()
    {
        var factory = new GodotSceneFactory(new GodotSceneRegistry());
        var error = Assert.Throws<ArgumentNullException>(() =>
            factory.Create<Node>(null!, "play", _ => Assert.Fail("The binder was invoked.")));

        Assert.That(error!.ParamName, Is.EqualTo("scene"));
    }

    /// <summary>All forms of missing scene keys must be rejected before native construction.</summary>
    [TestCase(null, typeof(ArgumentNullException))]
    [TestCase("", typeof(ArgumentException))]
    [TestCase(" \t", typeof(ArgumentException))]
    public void CreateTyped_InvalidSceneKey_RejectsBeforeBinding(string? sceneKey, Type exceptionType)
    {
        var factory = new GodotSceneFactory(new GodotSceneRegistry());
        var error = (ArgumentException)Assert.Throws(exceptionType, () =>
            factory.Create<Node>(CreateManagedSceneShell(), sceneKey!, _ => Assert.Fail("The binder was invoked.")))!;

        Assert.That(error.ParamName, Is.EqualTo("sceneKey"));
    }

    /// <summary>A typed call must supply its binder before it can access the packed scene.</summary>
    [Test]
    public void CreateTyped_NullBinder_RejectsBeforeInstantiation()
    {
        var factory = new GodotSceneFactory(new GodotSceneRegistry());
        var error = Assert.Throws<ArgumentNullException>(() => factory.Create<Node>(CreateManagedSceneShell(), "play", null!));

        Assert.That(error!.ParamName, Is.EqualTo("bind"));
    }

    /// <summary>
    /// Runs the native contract in the QuickStart project, including normal returns from binders
    /// that free, queue for deletion, or reparent a root. A built and imported Debug sample is required.
    /// </summary>
    [Test]
    [Category("NativeHost")]
    [Explicit("Requires Godot .NET and the built and imported GodotIntegration sample.")]
    public async Task CreateTyped_RejectsInvalidRoots_InGodot()
    {
        var executable = System.Environment.GetEnvironmentVariable(NativeExecutableVariable);
        Assert.That(executable, Is.Not.Null.And.Not.Empty, $"Set {NativeExecutableVariable} to the Godot .NET executable.");
        var project = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "Samples", "GodotIntegration"));
        Assert.That(File.Exists(Path.Combine(project, "project.godot")), Is.True, "Could not find the native sample project.");

        var start = new ProcessStartInfo(executable!)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[]
                 {
                     "--headless", "--audio-driver", "Dummy", "--path", project, "res://GettingStarted/QuickStart.tscn",
                 })
        {
            start.ArgumentList.Add(argument);
        }

        var dataRoot = Directory.CreateTempSubdirectory("gframework-godot-test-").FullName;
        try
        {
            start.Environment["XDG_DATA_HOME"] = Path.Combine(dataRoot, "data");
            start.Environment["XDG_CONFIG_HOME"] = Path.Combine(dataRoot, "config");
            start.Environment["XDG_CACHE_HOME"] = Path.Combine(dataRoot, "cache");
            start.Environment["APPDATA"] = dataRoot;
            start.ArgumentList.Add("--log-file");
            start.ArgumentList.Add(Path.Combine(dataRoot, "godot.log"));
            start.ArgumentList.Add("--");
            start.ArgumentList.Add("--quickstart-smoke");
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the Godot test.");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var standardOutput = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var standardError = process.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException timeoutError) when (timeout.IsCancellationRequested)
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                throw new TimeoutException("Godot did not finish the native ownership contract within 45 seconds.", timeoutError);
            }

            var output = await standardOutput.ConfigureAwait(false);
            var error = await standardError.ConfigureAwait(false);
            Assert.That(process.ExitCode, Is.Zero, output + error);
            Assert.That(output, Does.Contain("GFRAMEWORK_TYPED_NATIVE_SCENE_OWNERSHIP_PASS"), output + error);
        }
        finally
        {
            Directory.Delete(dataRoot, recursive: true);
        }
    }

    /// <summary>Provides a non-null managed argument without starting native Godot for guard-only tests.</summary>
    private static PackedScene CreateManagedSceneShell()
    {
        var scene = (PackedScene)RuntimeHelpers.GetUninitializedObject(typeof(PackedScene));
#pragma warning disable CA1816 // This guard-only test shell never acquires a Godot native handle.
        GC.SuppressFinalize(scene);
#pragma warning restore CA1816
        return scene;
    }
}
