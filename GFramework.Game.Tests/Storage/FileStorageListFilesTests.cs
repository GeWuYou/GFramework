// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;
using NUnit.Framework;

namespace GFramework.Game.Tests.Storage;

/// <summary>
///     验证 <see cref="FileStorage.ListFilesAsync" /> 返回的键名不触发扩展名双重拼接回归，
///     并能直接回传至 <see cref="FileStorage.ExistsAsync" />、<see cref="FileStorage.ReadSnapshotAsync" /> 与
///     <see cref="FileStorage.DeleteAsync" /> 完成闭环操作。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class FileStorageListFilesTests
{
    private string _tempRoot = null!;

    /// <summary>创建隔离的临时测试目录。</summary>
    [SetUp]
    public void SetUp()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "gframework-filestorage-list", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    /// <summary>清理临时测试目录。</summary>
    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    /// <summary>验证配置 <c>.json</c> 扩展名时，<c>ListFilesAsync</c> 剥离单层存储后缀并忽略临时文件，回传读写删无扩展名翻倍。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task ListFilesAsync_WithJsonExtension_Should_RoundTripKeysWithoutDoublingExtension()
    {
        using var storage = new FileStorage(_tempRoot, extension: ".json");
        await storage.WriteSnapshotAsync("saves/slot_1", new StorageSnapshot("payload-1"u8.ToArray()))
            .ConfigureAwait(false);
        await storage.WriteSnapshotAsync("saves/slot_2.json", new StorageSnapshot("payload-2"u8.ToArray()))
            .ConfigureAwait(false);

        // 模拟同目录遗留的原子写入临时文件与其他非存储文件，列举时不应误报为合法存储键。
        await File.WriteAllTextAsync(Path.Combine(_tempRoot, "saves", "slot_1.json.abc.tmp"), "tmp")
            .ConfigureAwait(false);
        await File.WriteAllTextAsync(Path.Combine(_tempRoot, "saves", "notes.txt"), "ignore")
            .ConfigureAwait(false);

        var listed = await storage.ListFilesAsync("saves").ConfigureAwait(false);
        Assert.That(listed, Is.EqualTo((string[])["slot_1", "slot_2.json"]));

        foreach (var fileKey in listed)
        {
            var fullKey = $"saves/{fileKey}";
            var exists = await storage.ExistsAsync(fullKey).ConfigureAwait(false);
            var snapshot = await storage.ReadSnapshotAsync(fullKey).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(exists, Is.True);
                Assert.That(snapshot.ReadText(), Does.StartWith("payload-"));
            });

            await storage.DeleteAsync(fullKey).ConfigureAwait(false);
            Assert.That(await storage.ExistsAsync(fullKey).ConfigureAwait(false), Is.False);
        }

        Assert.That(await storage.ListFilesAsync("saves").ConfigureAwait(false), Is.Empty);
    }

    /// <summary>验证空扩展名模式下 <c>ListFilesAsync</c> 完整保留原始文件名且与 <see cref="ScopedStorage" /> 兼容。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task ListFilesAsync_WithEmptyExtensionAndScopedStorage_Should_ReturnExactKeys()
    {
        using var storage = new FileStorage(_tempRoot, extension: string.Empty);
        var scoped = new ScopedStorage(storage, "profiles");
        await scoped.WriteSnapshotAsync("alpha.json", new StorageSnapshot(Encoding.UTF8.GetBytes("A")))
            .ConfigureAwait(false);
        await scoped.WriteSnapshotAsync("beta.bin", new StorageSnapshot(Encoding.UTF8.GetBytes("B")))
            .ConfigureAwait(false);

        var listed = await scoped.ListFilesAsync().ConfigureAwait(false);
        Assert.That(listed, Is.EqualTo((string[])["alpha.json", "beta.bin"]));

        var alpha = await scoped.ReadSnapshotAsync(listed[0]).ConfigureAwait(false);
        Assert.That(alpha.ReadText(), Is.EqualTo("A"));
    }
}
