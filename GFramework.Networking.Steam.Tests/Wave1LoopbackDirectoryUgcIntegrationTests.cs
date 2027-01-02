// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Ugc;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests;

/// <summary>
///     基于临时磁盘目录验证 <see cref="LoopbackDirectoryUgcClient" /> 与 <see cref="LoopbackSteamPlatform.Ugc" />
///     的条目订阅、下载、查询、内容读取及路径穿越防御集成契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class Wave1LoopbackDirectoryUgcIntegrationTests
{
    private static readonly ulong[] ExpectedItem2001 = [2001UL];
    private static readonly ulong[] ExpectedItem4001 = [4001UL];
    private static readonly string[] ExpectedArenaTags = ["Map", "Coop"];
    private static readonly string[] ExpectedArenaFiles = ["maps/arena.json", "readme.txt"];
    private static readonly string[] ExpectedMapsFiles = ["maps/arena.json"];
    private static readonly string[] ExpectedCyclicFiles = ["real.txt"];

    /// <summary>
    ///     验证 <see cref="LoopbackDirectoryUgcClient" /> 完整生命周期：预置未安装条目、订阅、下载安装、
    ///     元数据查询、内容列表与文件读取、本地禁用过滤及取消订阅。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackDirectoryUgcClient_ShouldSupportSubscribeDownloadQueryAndContentRead()
    {
        var root = CreateTempDirectory("gframework-ugc-lifecycle-");
        try
        {
            var client = new LoopbackDirectoryUgcClient(root);
            var payload = Encoding.UTF8.GetBytes("{\"map\":\"arena_01\"}");
            client.SeedItem(
                publishedFileId: 2001UL,
                title: "Arena Pack",
                description: "Custom arena maps.",
                files: new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    ["maps/arena.json"] = payload,
                    ["readme.txt"] = Encoding.UTF8.GetBytes("hello"),
                },
                tags: ["Map", "Coop"],
                subscribed: false,
                installed: false);

            Assert.That(client.GetSubscribedItemIds(), Is.Empty);
            Assert.That(client.TryGetItemInstallInfo(2001UL, out _), Is.False);
            Assert.That(client.ReadContentFile(2001UL, "maps/arena.json").FailureKind, Is.EqualTo(SteamUgcFailureKind.NotInstalled));

            var sub = await client.SubscribeItemAsync(2001UL).ConfigureAwait(false);
            var download = await client.DownloadItemAsync(2001UL, highPriority: true).ConfigureAwait(false);
            var query = await client.QueryItemsAsync([2001UL, 2001UL, 9999UL]).ConfigureAwait(false);
            AssertInstalledAndReadable(client, payload, sub, download, query);

            Assert.That(client.SetItemLocallyDisabled(2001UL, disabled: true), Is.True);
            Assert.That(client.GetSubscribedItemIds(includeLocallyDisabled: false), Is.Empty);
            Assert.That(client.GetSubscribedItemIds(includeLocallyDisabled: true), Is.EqualTo(ExpectedItem2001));

            var unsub = await client.UnsubscribeItemAsync(2001UL).ConfigureAwait(false);
            var unknownSub = await client.SubscribeItemAsync(888888UL).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(unsub.Success, Is.True);
                Assert.That(client.GetSubscribedItemIds(includeLocallyDisabled: true), Is.Empty);
                Assert.That(unknownSub.FailureKind, Is.EqualTo(SteamUgcFailureKind.NotFound));
            });
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static void AssertInstalledAndReadable(
        LoopbackDirectoryUgcClient client,
        byte[] payload,
        SteamUgcOperationResult sub,
        SteamUgcOperationResult download,
        SteamUgcQueryResult query)
    {
        var files = client.ListContentFiles(2001UL);
        var subFiles = client.ListContentFiles(2001UL, "maps");
        var read = client.ReadContentFile(2001UL, "maps/arena.json");
        var missing = client.ReadContentFile(2001UL, "maps/missing.json");

        Assert.Multiple(() =>
        {
            Assert.That(sub.Success, Is.True);
            Assert.That(download.Success, Is.True);
            Assert.That(client.GetSubscribedItemIds(), Is.EqualTo(ExpectedItem2001));
            Assert.That(client.TryGetItemInstallInfo(2001UL, out var info), Is.True);
            Assert.That(info.IsInstalled, Is.True);
            Assert.That(info.SizeOnDiskBytes, Is.EqualTo((ulong)(payload.Length + 5)));
            Assert.That(query.Success, Is.True);
            Assert.That(query.Items, Has.Count.EqualTo(1));
            Assert.That(query.Items[0].Title, Is.EqualTo("Arena Pack"));
            Assert.That(query.Items[0].Tags, Is.EqualTo(ExpectedArenaTags));
            Assert.That(files, Is.EqualTo(ExpectedArenaFiles));
            Assert.That(subFiles, Is.EqualTo(ExpectedMapsFiles));
            Assert.That(read.Success, Is.True);
            Assert.That(read.Content, Is.EqualTo(payload));
            Assert.That(missing.FailureKind, Is.EqualTo(SteamUgcFailureKind.NotFound));
        });
    }

    /// <summary>
    ///     验证 <see cref="LoopbackDirectoryUgcClient" /> 严格拒绝各种路径穿越、盘符/流前缀与绝对路径，
    ///     且隐藏内部元数据文件不对外暴露。
    /// </summary>
    [Test]
    public void LoopbackDirectoryUgcClient_ShouldRejectPathTraversalInputs()
    {
        var root = CreateTempDirectory("gframework-ugc-security-");
        try
        {
            File.WriteAllText(Path.Combine(root, "outside-secret.txt"), "top-secret");
            var client = new LoopbackDirectoryUgcClient(root);
            _ = client.SeedItem(
                publishedFileId: 3001UL,
                title: "Safe Item",
                files: new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    ["safe/data.txt"] = Encoding.UTF8.GetBytes("ok"),
                });

            Assert.Throws<ArgumentException>(() => client.SeedItem(
                publishedFileId: 3002UL,
                title: "Bad Seed",
                files: new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    ["../escape.txt"] = [1],
                }));

            string[] invalidPaths =
            [
                "../outside-secret.txt",
                "safe/../../outside-secret.txt",
                @"..\outside-secret.txt",
                "/etc/passwd",
                "C:/secret.txt",
                "safe/file:ads.txt",
                ".",
                "..",
                "safe/\0bad.txt",
                string.Empty,
            ];

            foreach (var badPath in invalidPaths)
            {
                var readResult = client.ReadContentFile(3001UL, badPath);
                Assert.That(readResult.Success, Is.False, $"Expected rejection for '{badPath}'.");
                Assert.That(readResult.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest), $"Expected InvalidRequest for '{badPath}'.");
            }

            Assert.That(client.ListContentFiles(3001UL, ".."), Is.Empty);
            Assert.That(client.ReadContentFile(3001UL, ".gframework-ugc-item.json").FailureKind, Is.EqualTo(SteamUgcFailureKind.NotFound));
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    /// <summary>
    ///     验证 <see cref="LoopbackDirectoryUgcClient" /> 在文件系统支持符号链接时拒绝指向条目根目录外部的符号链接读取与枚举。
    /// </summary>
    [Test]
    public void LoopbackDirectoryUgcClient_ShouldRejectSymlinkEscape()
    {
        var root = CreateTempDirectory("gframework-ugc-symlink-");
        try
        {
            var outsideSecretPath = Path.Combine(root, "outside-secret.txt");
            File.WriteAllText(outsideSecretPath, "top-secret");

            var client = new LoopbackDirectoryUgcClient(root);
            var itemDir = client.SeedItem(
                publishedFileId: 3003UL,
                title: "Symlink Item",
                files: new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    ["safe.txt"] = Encoding.UTF8.GetBytes("ok"),
                });

            var escapeLinkPath = Path.Combine(itemDir, "escape-link.txt");
            if (TryCreateSymbolicLink(escapeLinkPath, outsideSecretPath))
            {
                var linkRead = client.ReadContentFile(3003UL, "escape-link.txt");
                Assert.Multiple(() =>
                {
                    Assert.That(linkRead.Success, Is.False);
                    Assert.That(linkRead.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
                    Assert.That(client.ListContentFiles(3003UL), Does.Not.Contain("escape-link.txt"));
                });
            }
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    /// <summary>
    ///     验证 <see cref="LoopbackDirectoryUgcClient" /> 拒绝通过符号链接元数据文件读取或覆写条目目录外的任意文件。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackDirectoryUgcClient_MetadataSymlink_ShouldNeverReadOrOverwriteOutsideFile()
    {
        var root = CreateTempDirectory("gframework-ugc-meta-symlink-");
        try
        {
            var outsideFile = Path.Combine(root, "outside-metadata-target.txt");
            await File.WriteAllTextAsync(outsideFile, "untouched-secret").ConfigureAwait(false);

            var itemDir = Path.Combine(root, "3004");
            Directory.CreateDirectory(itemDir);
            var metadataLink = Path.Combine(itemDir, ".gframework-ugc-item.json");
            if (!TryCreateSymbolicLink(metadataLink, outsideFile))
            {
                return;
            }

            var client = new LoopbackDirectoryUgcClient(root);
            var sub = await client.SubscribeItemAsync(3004UL).ConfigureAwait(false);
            var unsub = await client.UnsubscribeItemAsync(3004UL).ConfigureAwait(false);
            var disabled = client.SetItemLocallyDisabled(3004UL, disabled: true);
            Assert.Throws<IOException>(() => client.SeedItem(3004UL, "OverwriteAttempt"));

            var outsideContent = await File.ReadAllTextAsync(outsideFile).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(sub.Success, Is.False);
                Assert.That(sub.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
                Assert.That(unsub.Success, Is.False);
                Assert.That(unsub.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
                Assert.That(disabled, Is.False);
                Assert.That(outsideContent, Is.EqualTo("untouched-secret"));
            });
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    /// <summary>
    ///     验证 <see cref="LoopbackDirectoryUgcClient" /> 遇到指向条目根目录的循环目录符号链接时安全跳过，
    ///     不会触发无限递归且能准确返回真实文件列表与磁盘体积。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackDirectoryUgcClient_CyclicDirectorySymlink_ShouldTerminateCleanly()
    {
        var root = CreateTempDirectory("gframework-ugc-cyclic-");
        try
        {
            var client = new LoopbackDirectoryUgcClient(root);
            var itemDir = client.SeedItem(
                publishedFileId: 3005UL,
                title: "Cyclic Test",
                files: new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    ["real.txt"] = Encoding.UTF8.GetBytes("abc"),
                });

            var loopDirLink = Path.Combine(itemDir, "loop-to-root");
            if (!TryCreateDirectorySymbolicLink(loopDirLink, itemDir))
            {
                return;
            }

            var files = client.ListContentFiles(3005UL);
            var installed = client.TryGetItemInstallInfo(3005UL, out var info);
            var query = await client.QueryItemsAsync([3005UL]).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(files, Is.EqualTo(ExpectedCyclicFiles));
                Assert.That(installed, Is.True);
                Assert.That(info.SizeOnDiskBytes, Is.EqualTo(3UL));
                Assert.That(query.Success, Is.True);
                Assert.That(query.Items, Has.Count.EqualTo(1));
                Assert.That(query.Items[0].TotalFileSizeBytes, Is.EqualTo(3UL));
            });
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    /// <summary>
    ///     验证 <see cref="LoopbackSteamPlatform.Ugc" /> 与手工放置的无清单条目文件夹无缝集成，
    ///     并在平台未初始化时安全返回不可用结果。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackSteamPlatform_Ugc_ShouldRespectAvailabilityAndManualFolders()
    {
        var root = CreateTempDirectory("gframework-ugc-platform-");
        try
        {
            using var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = root,
                LocalSteamId = 76561198000040501UL,
                PersonaName = "WorkshopTester",
            });

            var preInit = await platform.Ugc.QueryItemsAsync([4001UL]).ConfigureAwait(false);
            Assert.That(preInit.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));

            platform.Initialize();
            var manualItemDir = Path.Combine(platform.MockUgc.RootDirectory, "4001");
            Directory.CreateDirectory(manualItemDir);
            await File.WriteAllTextAsync(Path.Combine(manualItemDir, "level.txt"), "level-data").ConfigureAwait(false);

            var query = await platform.Ugc.QueryItemsAsync([4001UL]).ConfigureAwait(false);
            var read = platform.Ugc.ReadContentFile(4001UL, "level.txt");

            Assert.Multiple(() =>
            {
                Assert.That(platform.Ugc.IsAvailable, Is.True);
                Assert.That(platform.Ugc.GetSubscribedItemIds(), Is.EqualTo(ExpectedItem4001));
                Assert.That(query.Success, Is.True);
                Assert.That(query.Items, Has.Count.EqualTo(1));
                Assert.That(query.Items[0].Title, Is.EqualTo("Item_4001"));
                Assert.That(read.Success, Is.True);
                Assert.That(Encoding.UTF8.GetString(read.Content!), Is.EqualTo("level-data"));
            });
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static string CreateTempDirectory(string prefix)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{prefix}{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private static bool TryCreateSymbolicLink(string linkPath, string targetPath)
    {
        try
        {
            File.CreateSymbolicLink(linkPath, targetPath);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    private static bool TryCreateDirectorySymbolicLink(string linkPath, string targetDirectory)
    {
        try
        {
            Directory.CreateSymbolicLink(linkPath, targetDirectory);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return false;
        }
    }
}
