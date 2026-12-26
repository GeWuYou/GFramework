// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Threading;
using GFramework.Game.Config;
using NUnit.Framework;

namespace GFramework.Game.Tests.Config;

/// <summary>
///     验证 <see cref="YamlConfigLoader" /> 热重载在高频连续写入与并发释放下的令牌与门锁生命周期安全性。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class YamlConfigLoaderHotReloadHardeningTests
{
    /// <summary>
    ///     验证在极短防抖下连续爆发修改配置并立即释放热重载会话时，不会触发 <see cref="ObjectDisposedException" />。
    /// </summary>
    [Test]
    public async Task EnableHotReload_BurstWritesFollowedByDispose_ShouldNotReportObjectDisposedException()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"gframework_yaml_hr_{Guid.NewGuid():N}");
        var monsterDir = Path.Combine(rootPath, "monster");
        Directory.CreateDirectory(monsterDir);
        var yamlPath = Path.Combine(monsterDir, "slime.yaml");
        await File.WriteAllTextAsync(yamlPath, "id: 1\nname: Slime\nhp: 10\n").ConfigureAwait(false);

        try
        {
            var loader = new YamlConfigLoader(rootPath)
                .RegisterTable<int, HotReloadMonsterStub>("monster", "monster", static config => config.Id);
            var registry = new ConfigRegistry();
            await loader.LoadAsync(registry).ConfigureAwait(false);

            var failures = new ConcurrentQueue<Exception>();
            var hotReload = loader.EnableHotReload(
                registry,
                onTableReloadFailed: (_, ex) => failures.Enqueue(ex),
                debounceDelay: TimeSpan.FromMilliseconds(5));

            try
            {
                for (var i = 0; i < 15; i++)
                {
                    var content = string.Create(CultureInfo.InvariantCulture, $"id: 1\nname: Slime\nhp: {20 + i}\n");
                    await File.WriteAllTextAsync(yamlPath, content).ConfigureAwait(false);
                    await Task.Delay(2).ConfigureAwait(false);
                }
            }
            finally
            {
                hotReload.Dispose();
                hotReload.Dispose();
            }

            using var drainTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await YamlConfigLoader.WaitForHotReloadIdleAsync(hotReload, drainTimeout.Token).ConfigureAwait(false);
            Assert.That(failures.OfType<ObjectDisposedException>(), Is.Empty);
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    private sealed class HotReloadMonsterStub
    {
        public int Id
        {
            get;
            set;
        }

        public string Name
        {
            get;
            set;
        } = string.Empty;

        public int Hp
        {
            get;
            set;
        }
    }
}
