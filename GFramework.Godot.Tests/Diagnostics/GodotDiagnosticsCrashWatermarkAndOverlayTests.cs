// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Diagnostics;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="GodotDiagnosticsCoordinator" /> 的全局崩溃处理器挂载、导出目录打开校验与自定义水印计数器能力。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotDiagnosticsCrashWatermarkAndOverlayTests
{
    /// <summary>验证全局崩溃处理器支持幂等解绑、协调器释放联动清理、异常落盘与回调异常隔离。</summary>
    [Test]
    public void AttachGlobalCrashHandlers_Should_RecordCrashIsolateCallbackAndDetachCleanly()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-crash-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(
                tempDir,
                "1.0.0",
                skipEngineLogCollection: true,
                sessionId: "20260401_120000_0001");

            using var handle = coordinator.AttachGlobalCrashHandlers();
            handle.Dispose();
            handle.Dispose();

            Exception? observedEx = null;
            string? observedContext = null;
            coordinator.DispatchGlobalCrash(
                new InvalidOperationException("boom"),
                "AppDomain.UnhandledException",
                (ex, ctx) =>
                {
                    observedEx = ex;
                    observedContext = ctx;
                });

            // 回调抛错与非 Exception 崩溃对象均不得向外抛出异常。
            Assert.That(
                () => coordinator.DispatchGlobalCrash(
                    "raw-crash-payload",
                    "non-exception",
                    static (_, _) => throw new InvalidOperationException("observer failed")),
                Throws.Nothing);

            var events = coordinator.Events.GetSince(0);
            Assert.Multiple(() =>
            {
                Assert.That(observedEx, Is.TypeOf<InvalidOperationException>());
                Assert.That(observedContext, Is.EqualTo("AppDomain.UnhandledException"));
                Assert.That(
                    events.Any(static ev =>
                        string.Equals(ev.Category, "Crash", StringComparison.Ordinal) &&
                        string.Equals(ev.Severity, "Fatal", StringComparison.Ordinal)),
                    Is.True);
            });

            var autoDetachedHandle = coordinator.AttachGlobalCrashHandlers();
            coordinator.Dispose();
            Assert.Multiple(() =>
            {
                Assert.That(() => autoDetachedHandle.Dispose(), Throws.Nothing);
                Assert.That(() => coordinator.AttachGlobalCrashHandlers(), Throws.TypeOf<ObjectDisposedException>());
            });
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>验证 OpenExportFolderCore 路径安全校验、自动建目录、覆盖目录支持与释放守卫。</summary>
    [Test]
    public void OpenExportFolderCore_Should_CreateAndValidateFolderAndGuardDisposal()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-open-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(
                tempDir,
                "1.0.0",
                skipEngineLogCollection: true,
                sessionId: "20260401_120000_0002");

            string? openedDefault = null;
            var defaultResult = coordinator.OpenExportFolderCore(
                outputDirectoryOverride: null,
                path =>
                {
                    openedDefault = path;
                    return Error.Ok;
                });

            var customDir = Path.Combine(tempDir, "custom_exports");
            string? openedCustom = null;
            var customResult = coordinator.OpenExportFolderCore(
                customDir,
                path =>
                {
                    openedCustom = path;
                    return Error.Ok;
                });

            var failedShell = coordinator.OpenExportFolderCore(outputDirectoryOverride: null, static _ => Error.Failed);
            var rejectedScheme = coordinator.OpenExportFolderCore("https://example.invalid/export", static _ => Error.Ok);
            var rejectedControl = coordinator.OpenExportFolderCore("bad\0path", static _ => Error.Ok);

            coordinator.Dispose();
            var afterDispose = coordinator.OpenExportFolderCore(outputDirectoryOverride: null, static _ => Error.Ok);

            Assert.Multiple(() =>
            {
                Assert.That(defaultResult, Is.True);
                Assert.That(openedDefault, Is.EqualTo(Path.GetFullPath(coordinator.ExportBundlesDirectory)));
                Assert.That(Directory.Exists(coordinator.ExportBundlesDirectory), Is.True);
                Assert.That(customResult, Is.True);
                Assert.That(openedCustom, Is.EqualTo(Path.GetFullPath(customDir)));
                Assert.That(Directory.Exists(customDir), Is.True);
                Assert.That(failedShell, Is.False);
                Assert.That(rejectedScheme, Is.False);
                Assert.That(rejectedControl, Is.False);
                Assert.That(afterDispose, Is.False);
            });
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>验证自定义诊断水印计数器的注册、覆盖安全注销、脱敏、异常隔离与多行格式化。</summary>
    [Test]
    public void WatermarkCounters_Should_PreserveOrderSanitizeAndIsolateProviderErrors()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-counter-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(
                tempDir,
                "1.0.0",
                skipEngineLogCollection: true,
                sessionId: "20260401_120000_0003");

            Assert.That(coordinator.FormatWatermarkCounters(), Is.Empty);

            var tick = 10;
            using var firstDynamic = coordinator.RegisterWatermarkCounter("Entities", () => tick.ToString(CultureInfo.InvariantCulture));
            coordinator.SetWatermarkCounter("DrawPool", 42L);
            coordinator.SetWatermarkCounter("PathSample", "/home/alice/work/save.dat");
            using var throwingCounter = coordinator.RegisterWatermarkCounter("Faulty", static () => throw new InvalidOperationException("bad provider"));

            tick = 25;
            var snapshot = coordinator.CaptureWatermarkCountersSnapshot();
            var formatted = coordinator.FormatWatermarkCounters();

            // 同名键覆盖后释放旧句柄不得误删新注册。
            using var replacement = coordinator.RegisterWatermarkCounter("Entities", static () => "99");
            firstDynamic.Dispose();
            var afterOldDispose = coordinator.CaptureWatermarkCountersSnapshot();

            var removed = coordinator.RemoveWatermarkCounter("DrawPool");
            var removedMissing = coordinator.RemoveWatermarkCounter("NonExistent");

            coordinator.ClearWatermarkCounters();

            Assert.Multiple(() =>
            {
                Assert.That(snapshot["Entities"], Is.EqualTo("25"));
                Assert.That(snapshot["DrawPool"], Is.EqualTo("42"));
                Assert.That(snapshot["PathSample"], Does.Contain("<USER_DIR>"));
                Assert.That(snapshot["Faulty"], Is.EqualTo("<error>"));
                Assert.That(formatted, Does.Contain("Entities: 25\nDrawPool: 42"));
                Assert.That(afterOldDispose["Entities"], Is.EqualTo("99"));
                Assert.That(removed, Is.True);
                Assert.That(removedMissing, Is.False);
                Assert.That(coordinator.CaptureWatermarkCountersSnapshot(), Is.Empty);
            });
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>验证并发挂接与释放全局崩溃处理器句柄在多线程竞态下无异常且不遗留订阅。</summary>
    [Test]
    public async Task AttachGlobalCrashHandlers_ConcurrentAttachAndDispose_Should_BeThreadSafe()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gf-diag-race-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(
                tempDir,
                "1.0.0",
                skipEngineLogCollection: true,
                sessionId: "20260401_120000_0009");
            var tasks = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
            {
                for (var i = 0; i < 20; i++)
                {
                    using var handle = coordinator.AttachGlobalCrashHandlers();
                    handle.Dispose();
                }
            }));

            await Task.WhenAll(tasks).ConfigureAwait(false);
            Assert.That(() => coordinator.Dispose(), Throws.Nothing);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
