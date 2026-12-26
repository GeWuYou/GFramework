// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using Moq;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="UnifiedSettingsDataRepository" /> 的备份回退、空文档兜底与释放行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UnifiedSettingsDataRepositoryHardeningTests
{
    /// <summary>
    ///     验证主设置文件损坏且启用 <see cref="DataRepositoryOptions.AutoBackup" /> 时，仓库自动从 <c>.backup</c> 恢复数据。
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryCorruptAndBackupValid_ShouldRecoverFromBackup()
    {
        var serializer = new JsonSerializer();
        var backupFile = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["simple"] = serializer.Serialize(new TestSimpleData { Value = 77 }),
            },
        };

        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ExistsAsync("settings.json.backup")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json"))
            .ThrowsAsync(new InvalidOperationException("corrupt primary"));
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json.backup"))
            .ReturnsAsync(backupFile);

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            serializer,
            new DataRepositoryOptions { AutoBackup = true });

        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple"));
        Assert.That(loaded.Value, Is.EqualTo(77));
    }

    /// <summary>
    ///     验证主文件反序列化为 <see langword="null" /> 时不会留空缓存导致后续调用崩溃。
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryDeserializesNull_ShouldInitializeEmptyFile()
    {
        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json"))
            .ReturnsAsync((UnifiedSettingsFile)null!);

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            new JsonSerializer(),
            new DataRepositoryOptions { AutoBackup = false });

        var exists = await repo.ExistsAsync(new TestDataLocation("simple"));
        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple"));

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.False);
            Assert.That(loaded, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证主文件反序列化成功但 <c>Sections</c> 损坏为空时，仍会触发有效 <c>.backup</c> 恢复而非跳过备份直接失败。
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenPrimaryHasNullSectionsAndBackupValid_ShouldRecoverFromBackup()
    {
        var serializer = new JsonSerializer();
        var brokenPrimary = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = null!,
        };
        var backupFile = new UnifiedSettingsFile
        {
            Version = 1,
            Sections = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["simple"] = serializer.Serialize(new TestSimpleData { Value = 88 }),
            },
        };

        var storage = new Mock<IStorage>();
        storage.Setup(s => s.ExistsAsync("settings.json")).ReturnsAsync(value: true);
        storage.Setup(s => s.ExistsAsync("settings.json.backup")).ReturnsAsync(value: true);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json")).ReturnsAsync(brokenPrimary);
        storage.Setup(s => s.ReadAsync<UnifiedSettingsFile>("settings.json.backup")).ReturnsAsync(backupFile);

        using var repo = new UnifiedSettingsDataRepository(
            storage.Object,
            serializer,
            new DataRepositoryOptions { AutoBackup = true });

        var loaded = await repo.LoadAsync<TestSimpleData>(new TestDataLocation("simple"));
        Assert.That(loaded.Value, Is.EqualTo(88));
    }
}
