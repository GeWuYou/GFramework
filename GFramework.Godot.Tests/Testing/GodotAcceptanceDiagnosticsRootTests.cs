// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Acceptance;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Testing;

/// <summary>
///     验证 <see cref="GodotAcceptance.CreateDiagnosticsRoot" /> 与 <see cref="GodotDiagnosticsRootScope" />
///     在隔离冒烟模式与常规模式下的目录隔离与自动清理生命周期。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotAcceptanceDiagnosticsRootTests
{
    /// <summary>验证隔离模式下创建唯一临时诊断根目录、可实例化协调器并在释放后自动递归删除。</summary>
    [Test]
    public void CreateDiagnosticsRoot_WhenIsolated_Should_IsolateTempDirAndAutoCleanup()
    {
        var acceptance = new GodotAcceptance(["--smoke"]);
        string isolatedPath;
        using (var scope = acceptance.CreateDiagnosticsRoot(tempDirectoryPrefix: "smoke_diag"))
        {
            isolatedPath = scope.RootDirectory;
            using var coordinator = scope.CreateCoordinator("1.0.0", sessionId: "20260401_130000_0001");
            coordinator.TryWriteArtifact("smoke.txt", "ok");

            Assert.Multiple(() =>
            {
                Assert.That(scope.IsIsolated, Is.True);
                Assert.That(scope.AutoCleanup, Is.True);
                Assert.That(Directory.Exists(isolatedPath), Is.True);
                Assert.That(Path.GetFileName(isolatedPath), Does.StartWith("smoke_diag-"));
                Assert.That(coordinator.RootDirectory, Is.EqualTo(isolatedPath));
            });
        }

        Assert.That(Directory.Exists(isolatedPath), Is.False);
    }

    /// <summary>验证非隔离模式下复用指定根目录且释放时不删除持久目录。</summary>
    [Test]
    public void CreateDiagnosticsRoot_WhenNonIsolated_Should_PreservePersistentRoot()
    {
        var persistentRoot = Path.Combine(Path.GetTempPath(), "gf-persist-diag-" + Guid.NewGuid().ToString("N"));
        try
        {
            var acceptance = new GodotAcceptance([]);
            var scope = acceptance.CreateDiagnosticsRoot(nonIsolatedRootDirectory: persistentRoot);
            Assert.Multiple(() =>
            {
                Assert.That(scope.IsIsolated, Is.False);
                Assert.That(scope.AutoCleanup, Is.False);
                Assert.That(scope.RootDirectory, Is.EqualTo(Path.GetFullPath(persistentRoot)));
                Assert.That(Directory.Exists(persistentRoot), Is.True);
            });

            scope.Dispose();
            scope.Dispose();
            Assert.Multiple(() =>
            {
                Assert.That(scope.IsDisposed, Is.True);
                Assert.That(Directory.Exists(persistentRoot), Is.True);
                Assert.That(() => scope.CreateCoordinator("1.0.0"), Throws.TypeOf<ObjectDisposedException>());
            });
        }
        finally
        {
            if (Directory.Exists(persistentRoot))
            {
                Directory.Delete(persistentRoot, recursive: true);
            }
        }
    }
}
