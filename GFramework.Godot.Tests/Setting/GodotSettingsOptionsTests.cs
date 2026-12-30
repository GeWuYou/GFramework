// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Input;
using GFramework.Game.Runtime;
using GFramework.Game.Storage;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     验证 v5.4.0 <see cref="GodotSettingsOptions" /> 与
///     <see cref="GodotSettings.CreateModelWithOptions" />
///     对备份、只读损坏保护、版本迁移、作用域键位、本地化选项、无障碍回调与扩展节注册的统一装配契约，
///     以及既有 <see cref="GodotSettings.CreateModel" /> 可空重载无歧义兼容。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSettingsOptionsTests
{
    /// <summary>
    ///     验证选项对象重载能一次性注册全部原生应用器、默认键位快照、自定义本地化默认语言与宿主回调。
    /// </summary>
    [Test]
    public async Task CreateModel_WithGodotSettingsOptions_ShouldWireAllApplicatorsAndCustomHooks()
    {
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        string? appliedLocale = null;
        AccessibilitySettings? appliedAccessibility = null;
        var configureModelCalled = false;

        var options = CreateFullOptions(
            locale => appliedLocale = locale,
            data => appliedAccessibility = data,
            () => configureModelCalled = true);

        var model = GodotSettings.CreateModelWithOptions(
            storage,
            serializer,
            "user://settings_options.json",
            new InlineGameDispatcher(),
            options);
        await using (model.ConfigureAwait(false))
        {
            Assert.Multiple(() =>
            {
                Assert.That(configureModelCalled, Is.True);
                Assert.That(model.DebounceInterval, Is.EqualTo(TimeSpan.FromMilliseconds(120)));
                Assert.That(model.GetApplicator<GodotAudioSettings>(), Is.Not.Null);
                Assert.That(model.GetApplicator<GodotLocalizationSettings>(), Is.Not.Null);
                Assert.That(model.GetApplicator<GodotLocalizationSettings>()!.Options?.DefaultLanguage, Is.EqualTo("English"));
                Assert.That(model.GetApplicator<GodotInputBindingsSettings>(), Is.Not.Null);
                Assert.That(model.GetApplicator<GodotInputBindingsSettings>()!.ScopedApplicator, Is.Not.Null);
                Assert.That(model.GetApplicator<GodotGraphicsSettings>(), Is.Not.Null);
                Assert.That(model.GetApplicator<GodotAccessibilitySettings>(), Is.Not.Null);
                Assert.That(model.GetData<LocalizationSettings>().Language, Is.EqualTo("English"));
            });

            await model.InitializeAsync().ConfigureAwait(false);
            await model.GetApplicator<GodotLocalizationSettings>()!.ApplyAsync().ConfigureAwait(false);
            await model.GetApplicator<GodotAccessibilitySettings>()!.ApplyAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(appliedLocale, Is.EqualTo("en"));
                Assert.That(appliedAccessibility, Is.Not.Null);
                Assert.That(
                    model.GetApplicator<GodotInputBindingsSettings>()!.BindingStore.GetBindings("action_jump").Bindings,
                    Has.Count.EqualTo(1));
            });
        }
    }

    private static GodotSettingsOptions CreateFullOptions(
        Action<string> onLocaleApplied,
        Action<AccessibilitySettings> onAccessibilityApplied,
        Action onConfigureModel)
    {
        var defaultBinding = new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            "key:space",
            "Space");
        var defaultSnapshot = new InputBindingSnapshot([
            new InputActionBinding("action_jump", [defaultBinding]),
        ]);

        return new GodotSettingsOptions
        {
            AutoBackup = true,
            EnableEvents = true,
            DebounceInterval = TimeSpan.FromMilliseconds(120),
            Audio = new AudioBusMap(),
            LocalizationMap = new LocalizationMap(),
            LocalizationOptions = new LocalizationSettingsOptions { DefaultLanguage = "English" },
            ApplyGodotLocale = onLocaleApplied,
            DefaultBindingsSnapshot = defaultSnapshot,
            ScopedInputOptions = new ScopedInputBindingsApplicatorOptions { AllowedActions = ["action_jump"] },
            Graphics = new GodotGraphicsSettingsOptions { SkipWindowGeometry = true },
            AccessibilityCallback = onAccessibilityApplied,
            ConfigureModel = model =>
            {
                onConfigureModel();
                _ = model.GetData<AudioSettings>();
            },
        };
    }

    /// <summary>
    ///     验证开启 <see cref="GodotSettingsOptions.LatchReadOnlyOnCorruptLoad" /> 后，损坏文件不会阻塞启动，
    ///     且模型自动进入写保护态保留磁盘原文件不被默认设置覆盖。
    /// </summary>
    [Test]
    public async Task CreateModel_WithLatchReadOnlyOnCorruptLoad_ShouldProtectCorruptSettingsFile()
    {
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        const string key = "user://settings_corrupt.json";
        await storage.WriteSnapshotAsync(key, new StorageSnapshot("{broken_json"u8.ToArray())).ConfigureAwait(false);

        var model = GodotSettings.CreateModelWithOptions(
            storage,
            serializer,
            key,
            new InlineGameDispatcher(),
            new GodotSettingsOptions
            {
                LatchReadOnlyOnCorruptLoad = true,
                Audio = new AudioBusMap(),
            });
        await using (model.ConfigureAwait(false))
        {
            await model.InitializeAsync().ConfigureAwait(false);
            model.GetData<AudioSettings>().MasterVolume = 0.4f;
            await model.RequestSaveAsync().ConfigureAwait(false);
            var flush = await model.FlushOnShutdownAsync().ConfigureAwait(false);
            var remaining = await storage.ReadSnapshotAsync(key).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(model.IsWriteProtected, Is.True);
                Assert.That(model.HasSessionOnlyChanges, Is.True);
                Assert.That(flush.Succeeded, Is.True);
                Assert.That(flush.SkippedDueToWriteProtection, Is.True);
                Assert.That(remaining.ReadText(), Is.EqualTo("{broken_json"));
            });
        }
    }

    /// <summary>
    ///     验证 <see cref="GodotSettingsOptions.TargetVersion" /> 与 <see cref="GodotSettingsOptions.MigrationGraph" />
    ///     在加载旧版统一设置文件时自动执行版本迁移。
    /// </summary>
    [Test]
    public async Task CreateModel_WithMigrationGraphAndTargetVersion_ShouldMigrateLegacyDocument()
    {
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        const string key = "user://settings_migrated.json";
        const string legacyJson = """
            {
              "format": "inline-json",
              "version": 1,
              "sections": {
                "audio": { "MasterVolume": 0.45, "Version": 1 }
              }
            }
            """;
        await storage.WriteSnapshotAsync(key, new StorageSnapshot(Encoding.UTF8.GetBytes(legacyJson))).ConfigureAwait(false);

        var migrated = false;
        var graph = new SaveMigrationGraph([
            new SaveMigrationStep(
                fromVersion: 1,
                toVersion: 2,
                description: "Upgrade test settings document from v1 to v2.",
                convertAsync: (block, _) =>
                {
                    migrated = true;
                    return Task.FromResult(new SaveDataBlock { Version = 2, Data = block.Data });
                }),
        ]);

        var model = GodotSettings.CreateModelWithOptions(
            storage,
            serializer,
            key,
            new InlineGameDispatcher(),
            new GodotSettingsOptions
            {
                TargetVersion = 2,
                MigrationGraph = graph,
                Audio = new AudioBusMap(),
            });
        await using (model.ConfigureAwait(false))
        {
            await model.InitializeAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(migrated, Is.True);
                Assert.That(model.GetData<AudioSettings>().MasterVolume, Is.EqualTo(0.45f).Within(0.001f));
            });
        }
    }

    /// <summary>
    ///     验证既有 <see cref="GodotSettings.CreateModel" /> 在第 5 个参数显式传入 <see langword="null" /> 时仍可无歧义编译与运行。
    /// </summary>
    [Test]
    public async Task CreateModel_WithNullFifthArgument_ShouldRemainUnambiguous()
    {
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        // 刻意使用位置实参 null，回归验证既有 CreateModel 重载无编译歧义。
#pragma warning disable MA0003
        var model = GodotSettings.CreateModel(
            storage,
            serializer,
            "user://settings_legacy_null.json",
            new InlineGameDispatcher(),
            null);
#pragma warning restore MA0003
        await using (model.ConfigureAwait(false))
        {
            await model.InitializeAsync().ConfigureAwait(false);
            Assert.That(model.IsInitialized, Is.True);
        }
    }

    /// <summary>
    ///     验证同时提供既有 <see cref="InputBindingStore" /> 与 <see cref="GodotSettingsOptions.DefaultBindingsSnapshot" /> 时，
    ///     快照动作会合并进入默认基线，后续 <see cref="InputBindingStore.ApplyOverrides" /> 与 <see cref="InputBindingStore.ResetAll" /> 不会清除新增默认动作。
    /// </summary>
    [Test]
    public async Task CreateModelWithOptions_WithExistingInputStoreAndDefaults_ShouldPreserveDefaultsAfterApplyAndReset()
    {
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var existingStore = new InputBindingStore(new InputBindingSnapshot([]));
        var jumpBinding = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:space", "Space");
        var defaultSnapshot = new InputBindingSnapshot([new InputActionBinding("action_jump", [jumpBinding])]);

        var model = GodotSettings.CreateModelWithOptions(
            storage,
            serializer,
            "user://settings_input_defaults.json",
            new InlineGameDispatcher(),
            new GodotSettingsOptions
            {
                Input = existingStore,
                DefaultBindingsSnapshot = defaultSnapshot,
            });
        await using (model.ConfigureAwait(false))
        {
            await model.InitializeAsync().ConfigureAwait(false);

            // 模拟首次应用空覆盖表及重置全部键位：新增默认动作必须保留在默认基线中。
            var overrides = new Dictionary<string, InputBindingDescriptor>(
                model.GetData<InputBindingsSettings>().Overrides,
                StringComparer.Ordinal);
            existingStore.ApplyOverrides(overrides);
            Assert.That(existingStore.GetBindings("action_jump").Bindings, Has.Count.EqualTo(1));

            existingStore.ResetAll();
            Assert.That(existingStore.GetBindings("action_jump").Bindings, Has.Count.EqualTo(1));
        }

        // 若用户显式清空了某动作的绑定（当前为空列表但原默认非空），MergeDefaultSnapshot 不得擅自恢复默认键位。
        var customizedStore = new InputBindingStore(defaultSnapshot, new InputRebindOptions { SingleBindingPerAction = true });
        customizedStore.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["action_jump"] = new(InputDeviceKind.Unknown, InputBindingKind.Unbound, "unbound", string.Empty),
        });
        Assert.That(customizedStore.GetBindings("action_jump").Bindings, Is.Empty);

        customizedStore.MergeDefaultSnapshot(defaultSnapshot);
        Assert.Multiple(() =>
        {
            Assert.That(customizedStore.GetBindings("action_jump").Bindings, Is.Empty);
            Assert.That(customizedStore.ExportOverrides(), Contains.Key("action_jump"));
        });
    }
}
