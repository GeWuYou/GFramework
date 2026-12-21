// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;

namespace GFramework.Godot.Tests.Coroutine;

/// <summary>
///     在真实 Godot .NET 原生宿主中运行协程异步等待、池化信号、取消、离树清理与分组时间倍率端到端烟测。
/// </summary>
[TestFixture]
[Category("NativeHost")]
[Explicit("Requires Godot .NET and the built and imported GodotIntegration sample.")]
public sealed class GodotCoroutineNativeRuntimeTests
{
    private const string NativeExecutableVariable = "GFRAMEWORK_GODOT_TEST_EXECUTABLE";

    /// <summary>
    ///     启动隔离数据目录的 <c>Samples/GodotIntegration -- --smoke</c> 进程，并验证全部协程原生运行时标记通过。
    /// </summary>
    [Test]
    public async Task CoroutineAsyncSignalsAndGroupTimeScale_Should_Pass_In_Godot()
    {
        var executable = System.Environment.GetEnvironmentVariable(NativeExecutableVariable);
        Assert.That(executable, Is.Not.Null.And.Not.Empty, $"Set {NativeExecutableVariable} to the Godot .NET executable.");
        var project = Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..",
            "..",
            "..",
            "..",
            "Samples",
            "GodotIntegration"));
        Assert.That(File.Exists(Path.Combine(project, "project.godot")), Is.True, "Could not find the native sample project.");

        var dataRoot = Directory.CreateTempSubdirectory("gframework-godot-coroutine-test-").FullName;
        var start = CreateSmokeStartInfo(executable!, project, dataRoot);
        try
        {
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the Godot coroutine smoke test.");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var standardOutput = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var standardError = process.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException timeoutError) when (timeout.IsCancellationRequested)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }

                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                throw new TimeoutException("Godot did not finish the coroutine native smoke test within 60 seconds.", timeoutError);
            }

            var output = await standardOutput.ConfigureAwait(false);
            var error = await standardError.ConfigureAwait(false);
            Assert.That(process.ExitCode, Is.Zero, output + error);
            Assert.That(output, Does.Contain("GFRAMEWORK_SMOKE_CHECKS coroutine-stages,pause,ownership,finally: PASS"), output + error);
            Assert.That(output, Does.Contain("GFRAMEWORK_SMOKE_CHECKS coroutine-intrinsic-scope-child-lifetimes: PASS"), output + error);
            Assert.That(output, Does.Contain("GFRAMEWORK_SMOKE_CHECKS coroutine-async-signal-valuetask: PASS"), output + error);
        }
        finally
        {
            Directory.Delete(dataRoot, recursive: true);
        }
    }

    private static ProcessStartInfo CreateSmokeStartInfo(string executable, string project, string dataRoot)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[] { "--headless", "--audio-driver", "Dummy", "--path", project })
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["XDG_DATA_HOME"] = Path.Combine(dataRoot, "data");
        start.Environment["XDG_CONFIG_HOME"] = Path.Combine(dataRoot, "config");
        start.Environment["XDG_CACHE_HOME"] = Path.Combine(dataRoot, "cache");
        start.Environment["APPDATA"] = dataRoot;
        start.ArgumentList.Add("--log-file");
        start.ArgumentList.Add(Path.Combine(dataRoot, "godot.log"));
        start.ArgumentList.Add("--");
        start.ArgumentList.Add("--smoke");
        return start;
    }
}
