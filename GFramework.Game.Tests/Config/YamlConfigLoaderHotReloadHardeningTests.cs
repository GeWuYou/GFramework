// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Threading;
using GFramework.Game.Config;
using GFramework.Game.Yaml.Config;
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

    /// <summary>
    ///     验证重复注册同名配置表会立即抛出 <see cref="InvalidOperationException" /> 而不是静默覆盖。
    /// </summary>
    [Test]
    public void RegisterTable_WhenTableNameIsDuplicated_ShouldThrowInvalidOperationException()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"gframework_yaml_dup_{Guid.NewGuid():N}");
        var loader = new YamlConfigLoader(rootPath)
            .RegisterTable<int, HotReloadMonsterStub>("monster", "monster", static config => config.Id);

        Assert.Multiple(() =>
        {
            Assert.Throws<InvalidOperationException>(() =>
                loader.RegisterTable<int, HotReloadMonsterStub>("monster", "monster2", static config => config.Id));
            Assert.Throws<InvalidOperationException>(() =>
                loader.RegisterTable(
                    new YamlConfigTableRegistrationOptions<int, HotReloadMonsterStub>(
                        "monster",
                        "monster3",
                        static config => config.Id)));
            Assert.That(loader.RegistrationCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证在同一配置根目录下注册多张表与多个 schema 时，热重载仅复用单个根目录监听器，避免耗尽 inotify 实例数。
    /// </summary>
    [Test]
    public async Task EnableHotReload_WithMultipleTablesUnderRoot_ShouldReuseSingleRootWatcher()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"gframework_yaml_rootwatch_{Guid.NewGuid():N}");
        try
        {
            var loader = await SeedMultipleTablesUnderRootAsync(rootPath, tableCount: 8).ConfigureAwait(false);
            var registry = new ConfigRegistry();
            await loader.LoadAsync(registry).ConfigureAwait(false);

            var reloaded = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var hotReload = loader.EnableHotReload(
                registry,
                onTableReloaded: tableName => reloaded.TrySetResult(tableName),
                debounceDelay: TimeSpan.FromMilliseconds(50));

            Assert.That(YamlConfigLoader.GetHotReloadWatcherCount(hotReload), Is.EqualTo(1));

            await File.WriteAllTextAsync(
                Path.Combine(rootPath, "table_3", "entry.yaml"),
                "id: 1\nname: Updated\nhp: 99\n").ConfigureAwait(false);

            var reloadedTable = await reloaded.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(reloadedTable, Is.EqualTo("table_3"));
                Assert.That(registry.GetTable<int, HotReloadMonsterStub>("table_3").Get(1).Hp, Is.EqualTo(99));
            });
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    private static async Task<YamlConfigLoader> SeedMultipleTablesUnderRootAsync(string rootPath, int tableCount)
    {
        Directory.CreateDirectory(Path.Combine(rootPath, "schemas"));
        var loader = new YamlConfigLoader(rootPath);
        for (var index = 0; index < tableCount; index++)
        {
            var tableName = string.Create(CultureInfo.InvariantCulture, $"table_{index}");
            var tableDir = Path.Combine(rootPath, tableName);
            Directory.CreateDirectory(tableDir);
            await File.WriteAllTextAsync(
                Path.Combine(tableDir, "entry.yaml"),
                "id: 1\nname: Entry\nhp: 10\n").ConfigureAwait(false);
            var schemaRelativePath = $"schemas/{tableName}.schema.json";
            await File.WriteAllTextAsync(
                Path.Combine(rootPath, schemaRelativePath),
                MonsterSchemaJson).ConfigureAwait(false);
            loader.RegisterTable<int, HotReloadMonsterStub>(
                tableName,
                tableName,
                schemaRelativePath,
                static config => config.Id);
        }

        return loader;
    }

    /// <summary>
    ///     验证被引用表热重载成功时，除触发变更的表外，所有受影响的依赖表也会收到 <c>onTableReloaded</c> 通知。
    /// </summary>
    [Test]
    public async Task EnableHotReload_WhenReferencedTableChanges_ShouldNotifyAllAffectedDependentTables()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"gframework_yaml_depnotify_{Guid.NewGuid():N}");
        try
        {
            await SeedDependentHotReloadFilesAsync(rootPath).ConfigureAwait(false);
            var loader = new YamlConfigLoader(rootPath)
                .RegisterTable<string, HotReloadItemStub>("item", "item", "schemas/item.schema.json",
                    static config => config.Id)
                .RegisterTable<int, HotReloadMonsterDropStub>("monster", "monster", "schemas/monster.schema.json",
                    static config => config.Id);
            var registry = new ConfigRegistry();
            await loader.LoadAsync(registry).ConfigureAwait(false);

            var notifiedTables = new ConcurrentQueue<string>();
            var bothNotified = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var hotReload = loader.EnableHotReload(
                registry,
                onTableReloaded: tableName =>
                {
                    notifiedTables.Enqueue(tableName);
                    if (notifiedTables.Contains("item", StringComparer.Ordinal) &&
                        notifiedTables.Contains("monster", StringComparer.Ordinal))
                    {
                        bothNotified.TrySetResult();
                    }
                },
                debounceDelay: TimeSpan.FromMilliseconds(50));

            await File.WriteAllTextAsync(
                Path.Combine(rootPath, "item", "potion.yaml"),
                "id: potion\nname: Super Potion\n").ConfigureAwait(false);

            await bothNotified.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(notifiedTables.ToArray(), Does.Contain("item"));
                Assert.That(notifiedTables.ToArray(), Does.Contain("monster"));
                Assert.That(registry.GetTable<string, HotReloadItemStub>("item").Get("potion").Name,
                    Is.EqualTo("Super Potion"));
            });
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    private static async Task SeedDependentHotReloadFilesAsync(string rootPath)
    {
        Directory.CreateDirectory(Path.Combine(rootPath, "item"));
        Directory.CreateDirectory(Path.Combine(rootPath, "monster"));
        Directory.CreateDirectory(Path.Combine(rootPath, "schemas"));

        await File.WriteAllTextAsync(
            Path.Combine(rootPath, "item", "potion.yaml"),
            "id: potion\nname: Potion\n").ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(rootPath, "monster", "slime.yaml"),
            "id: 1\nname: Slime\ndropItemId: potion\n").ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(rootPath, "schemas", "item.schema.json"),
            """
            {
              "type": "object",
              "required": ["id", "name"],
              "properties": {
                "id": { "type": "string" },
                "name": { "type": "string" }
              }
            }
            """).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(rootPath, "schemas", "monster.schema.json"),
            """
            {
              "type": "object",
              "required": ["id", "name", "dropItemId"],
              "properties": {
                "id": { "type": "integer" },
                "name": { "type": "string" },
                "dropItemId": {
                  "type": "string",
                  "x-gframework-ref-table": "item"
                }
              }
            }
            """).ConfigureAwait(false);
    }

    private const string MonsterSchemaJson =
        """
        {
          "type": "object",
          "required": ["id", "name"],
          "properties": {
            "id": { "type": "integer" },
            "name": { "type": "string" },
            "hp": { "type": "integer" }
          }
        }
        """;

    private sealed class HotReloadMonsterStub
    {
        /// <summary>获取或设置怪物标识。</summary>
        public int Id
        {
            get;
            set;
        }

        /// <summary>获取或设置怪物名称。</summary>
        public string Name
        {
            get;
            set;
        } = string.Empty;

        /// <summary>获取或设置怪物生命值。</summary>
        public int Hp
        {
            get;
            set;
        }
    }

    private sealed class HotReloadItemStub
    {
        /// <summary>获取或设置道具标识。</summary>
        public string Id
        {
            get;
            set;
        } = string.Empty;

        /// <summary>获取或设置道具名称。</summary>
        public string Name
        {
            get;
            set;
        } = string.Empty;
    }

    private sealed class HotReloadMonsterDropStub
    {
        /// <summary>获取或设置怪物标识。</summary>
        public int Id
        {
            get;
            set;
        }

        /// <summary>获取或设置怪物名称。</summary>
        public string Name
        {
            get;
            set;
        } = string.Empty;

        /// <summary>获取或设置掉落道具标识。</summary>
        public string DropItemId
        {
            get;
            set;
        } = string.Empty;
    }
}
