// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Godot.Acceptance;
using GFramework.Godot.Storage;

namespace GFramework.Godot.Tests.Storage;

/// <summary>
///     验证 v5.4.0 <see cref="GodotFileStorageOptions" />、<see cref="GodotRelativeKeyRoot" />、
///     <see cref="GodotFileStorage.ForUserData" />、一次性 CWD 写入告警以及
///     <see cref="GodotAcceptance.CreateStorage()" /> 默认归属 <c>user://</c> 的行为契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotFileStorageOptionsTests
{
    private string _root = null!;

    /// <summary>准备独立临时根目录。</summary>
    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "gframework-godot-storage-opts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    /// <summary>清理独立临时根目录。</summary>
    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    /// <summary>
    ///     验证 <see cref="GodotRelativeKeyRoot.UserData" /> 会将裸相对键自动重定向至 <c>user://</c> 用户数据根目录。
    /// </summary>
    [Test]
    public async Task RelativeKeyRoot_UserData_ShouldRouteBareKeysUnderUserRoot()
    {
        var userDir = Path.Combine(_root, "user_data");
        using var storage = new GodotFileStorage(
            serializer: null,
            lockManager: null,
            globalizePath: _ => userDir,
            cacheUserRoot: true,
            options: new GodotFileStorageOptions { RelativeKeyRoot = GodotRelativeKeyRoot.UserData });

        await storage.WriteSnapshotAsync("saves/active_run.json", new StorageSnapshot("{\"ok\":true}"u8.ToArray()))
            .ConfigureAwait(false);

        var expectedFile = Path.Combine(userDir, "saves", "active_run.json");
        Assert.Multiple(() =>
        {
            Assert.That(storage.RelativeKeyRoot, Is.EqualTo(GodotRelativeKeyRoot.UserData));
            Assert.That(File.Exists(expectedFile), Is.True);
            Assert.That(File.ReadAllText(expectedFile), Is.EqualTo("{\"ok\":true}"));
        });

        var roundTrip = await storage.ReadSnapshotAsync("saves/active_run.json").ConfigureAwait(false);
        Assert.That(roundTrip.ReadText(), Is.EqualTo("{\"ok\":true}"));
    }

    /// <summary>
    ///     验证 <see cref="GodotRelativeKeyRoot.Reject" /> 拒绝裸相对键，但仍允许 <c>user://</c> 与根物理路径。
    /// </summary>
    [Test]
    public async Task RelativeKeyRoot_Reject_ShouldThrowForBareRelativeKeys_AndAllowUserAndRootedPaths()
    {
        var userDir = Path.Combine(_root, "user_data");
        var physicalFile = Path.Combine(_root, "explicit.json");
        using var storage = new GodotFileStorage(
            serializer: null,
            lockManager: null,
            globalizePath: _ => userDir,
            cacheUserRoot: true,
            options: new GodotFileStorageOptions { RelativeKeyRoot = GodotRelativeKeyRoot.Reject });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            storage.WriteSnapshotAsync("bare_save.json", new StorageSnapshot("{}"u8.ToArray()))).ConfigureAwait(false);

        await storage.WriteSnapshotAsync("user://explicit_user.json", new StorageSnapshot("u"u8.ToArray())).ConfigureAwait(false);
        await storage.WriteSnapshotAsync(physicalFile, new StorageSnapshot("p"u8.ToArray())).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(Path.Combine(userDir, "explicit_user.json")), Is.EqualTo("u"));
            Assert.That(File.ReadAllText(physicalFile), Is.EqualTo("p"));
        });
    }

    /// <summary>
    ///     验证默认 <see cref="GodotRelativeKeyRoot.ProcessWorkingDirectory" /> 模式在多次裸相对键写入时仅发出一次诊断告警。
    /// </summary>
    [Test]
    public async Task RelativeKeyRoot_ProcessWorkingDirectory_ShouldWarnOnceOnBareRelativeWrites()
    {
        var warnings = new List<string>();
        var bareKey1 = $"gf_cwd_warn_test_{Guid.NewGuid():N}_a.tmp";
        var bareKey2 = $"gf_cwd_warn_test_{Guid.NewGuid():N}_b.tmp";
        var full1 = Path.GetFullPath(bareKey1);
        var full2 = Path.GetFullPath(bareKey2);

        using var storage = new GodotFileStorage(
            serializer: null,
            lockManager: null,
            globalizePath: _ => _root,
            cacheUserRoot: true,
            options: new GodotFileStorageOptions
            {
                RelativeKeyRoot = GodotRelativeKeyRoot.ProcessWorkingDirectory,
                WarnOnProcessWorkingDirectoryWrite = true,
                WarningSink = warnings.Add,
            });

        try
        {
            await storage.WriteSnapshotAsync(bareKey1, new StorageSnapshot("1"u8.ToArray())).ConfigureAwait(false);
            await storage.WriteSnapshotAsync(bareKey2, new StorageSnapshot("2"u8.ToArray())).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(warnings, Has.Count.EqualTo(1));
                Assert.That(warnings[0], Does.Contain("user://"));
                Assert.That(File.Exists(full1), Is.True);
                Assert.That(File.Exists(full2), Is.True);
            });
        }
        finally
        {
            if (File.Exists(full1))
            {
                File.Delete(full1);
            }

            if (File.Exists(full2))
            {
                File.Delete(full2);
            }
        }
    }

    /// <summary>
    ///     验证 <see cref="GodotFileStorage.ForUserData" /> 与非隔离模式 <see cref="GodotAcceptance.CreateStorage()" />
    ///     均默认采用 <see cref="GodotRelativeKeyRoot.UserData" /> 策略。
    /// </summary>
    [Test]
    public void ForUserDataAndAcceptanceCreateStorage_ShouldDefaultToUserDataRoot()
    {
        using var direct = GodotFileStorage.ForUserData();
        var nonIsolated = new GodotAcceptance([]);
        using var acceptanceStorage = (GodotFileStorage)nonIsolated.CreateStorage();

        Assert.Multiple(() =>
        {
            Assert.That(direct.RelativeKeyRoot, Is.EqualTo(GodotRelativeKeyRoot.UserData));
            Assert.That(acceptanceStorage.RelativeKeyRoot, Is.EqualTo(GodotRelativeKeyRoot.UserData));
        });
    }

    /// <summary>
    ///     验证既有 <see cref="GodotFileStorage(GFramework.Core.Abstractions.Serializer.ISerializer?, GFramework.Core.Abstractions.Concurrency.IAsyncKeyLockManager?)" />
    ///     传入 <see langword="null" /> 无重载歧义，且 <see cref="GodotFileStorage.Create" /> 工厂正确应用配置选项。
    /// </summary>
    [Test]
    public void ConstructorsWithNullAndCreateFactory_ShouldRemainUnambiguous()
    {
        // 刻意使用位置实参 null，回归验证既有构造函数重载无编译歧义。
#pragma warning disable MA0003
        using var singleNull = new GodotFileStorage(null);
        using var doubleNull = new GodotFileStorage(null, null);
#pragma warning restore MA0003
        using var created = GodotFileStorage.Create(new GodotFileStorageOptions { RelativeKeyRoot = GodotRelativeKeyRoot.Reject });

        Assert.Multiple(() =>
        {
            Assert.That(singleNull.RelativeKeyRoot, Is.EqualTo(GodotRelativeKeyRoot.ProcessWorkingDirectory));
            Assert.That(doubleNull.RelativeKeyRoot, Is.EqualTo(GodotRelativeKeyRoot.ProcessWorkingDirectory));
            Assert.That(created.RelativeKeyRoot, Is.EqualTo(GodotRelativeKeyRoot.Reject));
        });
    }
}
