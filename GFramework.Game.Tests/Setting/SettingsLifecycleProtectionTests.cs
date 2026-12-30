// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Setting;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Setting;

/// <summary>
///     验证 v5.4.0 设置生命周期增强：读取失败写保护锁存（<see cref="SettingsModel{TRepository}.ProtectExistingFileOnLoadFailure" />）、
///     AOT 零反射脱敏诊断快照与宿主退出阶段 <see cref="SettingsModel{TRepository}.FlushOnShutdownAsync" /> /
///     <see cref="SettingsSystem.FlushOnShutdownAsync" /> 重试冲刷。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SettingsLifecycleProtectionTests
{
    /// <summary>
    ///     验证开启 <see cref="SettingsModel{TRepository}.ProtectExistingFileOnLoadFailure" /> 后，
    ///     加载失败会自动锁存只读写保护、阻止后续写盘覆写并标记会话内修改，显式解除后恢复持久化。
    /// </summary>
    [Test]
    public async Task InitializeAsync_WithProtectExistingFileOnLoadFailure_ShouldLatchWriteProtectionAndSkipDiskOverwrite()
    {
        var repository = new ControllableSettingsRepository { ThrowOnLoad = new IOException("Simulated corrupt disk read.") };
        var model = new SettingsModel<ControllableSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: new InlineGameDispatcher())
        {
            ProtectExistingFileOnLoadFailure = true,
        };
        await using (model.ConfigureAwait(false))
        {
            var audio = model.GetData<AudioSettings>();
            await model.InitializeAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(model.IsInitialized, Is.True);
                Assert.That(model.IsWriteProtected, Is.True);
                Assert.That(model.HasSessionOnlyChanges, Is.False);
                Assert.That(model.LastLoadFailure, Is.InstanceOf<IOException>());
            });

            audio.MasterVolume = 0.35f;
            await model.SaveAllAsync().ConfigureAwait(false);
            await model.RequestSaveAsync().ConfigureAwait(false);
            await model.RequestSaveDebouncedAsync(TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(repository.SaveAllCount, Is.Zero);
                Assert.That(model.HasSessionOnlyChanges, Is.True);
            });

            await model.ClearWriteProtectionAsync(reloadFromStorage: false).ConfigureAwait(false);
            Assert.That(model.IsWriteProtected, Is.False);

            await model.SaveAllAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(repository.SaveAllCount, Is.EqualTo(1));
                Assert.That(model.HasSessionOnlyChanges, Is.False);
                Assert.That(model.LastLoadFailure, Is.Null);
            });
        }
    }

    /// <summary>
    ///     验证 <see cref="UnifiedSettingsDataRepository" /> 启用 <see cref="DataRepositoryOptions.LatchReadOnlyOnCorruptLoad" /> 时，
    ///     损坏主档触发的只读锁存会自动同步到 <see cref="SettingsModel{TRepository}.IsWriteProtected" /> 且原磁盘字节保持完好。
    /// </summary>
    [Test]
    public async Task UnifiedSettingsDataRepository_LatchReadOnlyOnCorruptLoad_ShouldPropagateWriteProtection()
    {
        var serializer = new ReflectionFreeTestSerializer();
        var storage = new InMemoryStorage(serializer);
        var corruptSnapshot = new StorageSnapshot("{corrupt_settings_payload"u8.ToArray());
        await storage.WriteSnapshotAsync("user://settings.json", corruptSnapshot).ConfigureAwait(false);

        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions
            {
                AutoBackup = false,
                EnableEvents = false,
                LatchReadOnlyOnCorruptLoad = true,
            },
            fileName: "user://settings.json");

        var model = new SettingsModel<UnifiedSettingsDataRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: new InlineGameDispatcher(),
            ownedResource: repository);
        await using (model.ConfigureAwait(false))
        {
            var audio = model.GetData<AudioSettings>();
            await model.InitializeAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(model.IsInitialized, Is.True);
                Assert.That(model.IsWriteProtected, Is.True);
                Assert.That(model.LastLoadFailure, Is.Not.Null);
            });

            audio.MasterVolume = 0.25f;
            await model.RequestSaveAsync().ConfigureAwait(false);
            var shutdown = await model.FlushOnShutdownAsync().ConfigureAwait(false);
            var diskAfter = await storage.ReadSnapshotAsync("user://settings.json").ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(model.HasSessionOnlyChanges, Is.True);
                Assert.That(shutdown.Succeeded, Is.True);
                Assert.That(shutdown.SkippedDueToWriteProtection, Is.True);
                Assert.That(shutdown.Attempts, Is.Zero);
                Assert.That(diskAfter.ReadText(), Is.EqualTo("{corrupt_settings_payload"));
            });
        }
    }

    /// <summary>
    ///     验证 <see cref="SettingsModel{TRepository}.FormatSanitizedDiagnosticJson" /> 零反射输出标准设置节、自定义回调与键级脱敏。
    /// </summary>
    [Test]
    public async Task CaptureDiagnosticSnapshot_ToSanitizedJson_ShouldSerializeBuiltInSectionsAndRedactConfiguredKeys()
    {
        var repository = new ControllableSettingsRepository();
        var model = new SettingsModel<ControllableSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: new InlineGameDispatcher());
        await using (model.ConfigureAwait(false))
        {
            model.GetData<AudioSettings>().MasterVolume = 0.6f;
            model.GetData<GraphicsSettings>().ResolutionWidth = 1600;
            model.GetData<LocalizationSettings>().Language = "en";
            model.GetData<AccessibilitySettings>().ReducedMotion = true;
            model.GetData<InputBindingsSettings>().Overrides["jump"] =
                new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:space", "Space");
            model.GetData<CustomDiagnosticSettings>().ProfileTag = "sensitive-tag";

            await model.InitializeAsync().ConfigureAwait(false);

            var redacted = new HashSet<string>(StringComparer.Ordinal) { "custom_diagnostic" };
            var json = model.FormatSanitizedDiagnosticJson(
                customSectionWriter: static (_, data, writer) =>
                {
                    writer.WriteStartObject();
                    writer.WriteString("profileTag", ((CustomDiagnosticSettings)data).ProfileTag);
                    writer.WriteEndObject();
                },
                redactedSectionKeys: redacted);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var sections = root.GetProperty("sections");

            Assert.Multiple(() =>
            {
                Assert.That(root.GetProperty("isInitialized").GetBoolean(), Is.True);
                Assert.That(root.GetProperty("isWriteProtected").GetBoolean(), Is.False);
                Assert.That(sections.GetProperty("audio").GetProperty("masterVolume").GetSingle(), Is.EqualTo(0.6f).Within(0.001f));
                Assert.That(sections.GetProperty("graphics").GetProperty("resolutionWidth").GetInt32(), Is.EqualTo(1600));
                Assert.That(sections.GetProperty("localization").GetProperty("language").GetString(), Is.EqualTo("en"));
                Assert.That(sections.GetProperty("accessibility").GetProperty("reducedMotion").GetBoolean(), Is.True);
                Assert.That(sections.GetProperty("input_bindings").GetProperty("overrideCount").GetInt32(), Is.EqualTo(1));
                Assert.That(sections.GetProperty("custom_diagnostic").GetString(), Is.EqualTo("[REDACTED]"));
            });
        }
    }

    /// <summary>
    ///     验证 <see cref="SettingsModel{TRepository}.FlushOnShutdownAsync" /> 与 <see cref="SettingsSystem.FlushOnShutdownAsync" />
    ///     能在瞬态写入失败后重试成功，且在持续失败并指定放弃挂起变更时允许干净释放。
    /// </summary>
    [Test]
    public async Task FlushOnShutdownAsync_ShouldRetryTransientErrors_AndDiscardWhenConfigured()
    {
        var transientRepo = new ControllableSettingsRepository { RemainingSaveFailures = 1 };
        var model = new SettingsModel<ControllableSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            transientRepo,
            dispatcher: new InlineGameDispatcher());
        await using (model.ConfigureAwait(false))
        {
            var system = new SettingsSystem(model, dispatcher: new InlineGameDispatcher());
            model.GetData<AudioSettings>().BgmVolume = 0.5f;
            await model.InitializeAsync().ConfigureAwait(false);

            // 触发一次将失败的合并写入请求（首次在退出重试前或退出首次尝试失败）。
            _ = model.RequestSaveDebouncedAsync(TimeSpan.FromSeconds(10));

            var result = await system.FlushOnShutdownAsync(
                maxAttempts: 3,
                retryDelay: TimeSpan.Zero,
                discardPendingOnFailure: false).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.Succeeded, Is.True);
                Assert.That(result.Attempts, Is.EqualTo(2));
                Assert.That(result.SkippedDueToWriteProtection, Is.False);
                Assert.That(result.LastError, Is.Null);
                Assert.That(transientRepo.SaveAllCount, Is.EqualTo(1));
            });
        }

        var persistentFailRepo = new ControllableSettingsRepository { RemainingSaveFailures = 10 };
        var failingModel = new SettingsModel<ControllableSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            persistentFailRepo,
            dispatcher: new InlineGameDispatcher());
        failingModel.GetData<AudioSettings>().SfxVolume = 0.4f;
        await failingModel.InitializeAsync().ConfigureAwait(false);
        _ = failingModel.RequestSaveDebouncedAsync(TimeSpan.FromSeconds(10));

        var failedResult = await failingModel.FlushOnShutdownAsync(
            maxAttempts: 2,
            retryDelay: TimeSpan.Zero,
            discardPendingOnFailure: true).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(failedResult.Succeeded, Is.False);
            Assert.That(failedResult.Attempts, Is.EqualTo(2));
            Assert.That(failedResult.LastError, Is.InstanceOf<IOException>());
        });

        // 已调用 DiscardPending，DisposeAsync 不应再次因挂起修订抛异常。
        await Assert.DoesNotThrowAsync(async () => await failingModel.DisposeAsync().ConfigureAwait(false))
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     验证 <see cref="SettingsDiagnosticSnapshot.ToSanitizedJson" /> 默认省略原始加载异常消息以防泄露本地绝对路径，
    ///     仅保留 <c>lastLoadFailureType</c> 并在显式传入 <c>includeFailureMessage: true</c> 时才输出详细消息。
    /// </summary>
    [Test]
    public async Task FormatSanitizedDiagnosticJson_ShouldOmitRawFailureMessageByDefault_AndIncludeOnlyWhenOptedIn()
    {
        const string secretPathMessage = "Failed reading /home/alice/private/settings.json";
        var repository = new ControllableSettingsRepository { ThrowOnLoad = new IOException(secretPathMessage) };
        var model = new SettingsModel<ControllableSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: new InlineGameDispatcher())
        {
            ProtectExistingFileOnLoadFailure = true,
        };
        await using (model.ConfigureAwait(false))
        {
            await model.InitializeAsync().ConfigureAwait(false);

            var sanitizedDefault = model.FormatSanitizedDiagnosticJson();
            using (var defaultDoc = JsonDocument.Parse(sanitizedDefault))
            {
                Assert.Multiple(() =>
                {
                    Assert.That(defaultDoc.RootElement.GetProperty("lastLoadFailureType").GetString(), Is.EqualTo("IOException"));
                    Assert.That(defaultDoc.RootElement.TryGetProperty("lastLoadFailureMessage", out _), Is.False);
                    Assert.That(sanitizedDefault, Does.Not.Contain("/home/alice/private"));
                });
            }

            var withMessage = model.FormatSanitizedDiagnosticJson(includeFailureMessage: true);
            using var optInDoc = JsonDocument.Parse(withMessage);
            Assert.That(optInDoc.RootElement.GetProperty("lastLoadFailureMessage").GetString(), Is.EqualTo(secretPathMessage));
        }
    }

    /// <summary>
    ///     验证保存请求在等待调度器捕获快照期间，若并发初始化失败并锁存写保护，
    ///     恢复执行时不会绕过写保护覆写底层仓库。
    /// </summary>
    [Test]
    public async Task SaveAllAsync_WhenInitLatchesWriteProtectionDuringDispatcherWait_ShouldSkipRepositoryWrite()
    {
        var loadGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var dispatcher = new GatedFirstInvokeDispatcher();
        var repository = new ControllableSettingsRepository
        {
            LoadGate = loadGate.Task,
            ThrowOnLoad = new IOException("Corrupt settings during concurrent save."),
        };

        var model = new SettingsModel<ControllableSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: dispatcher)
        {
            ProtectExistingFileOnLoadFailure = true,
        };
        await using (model.ConfigureAwait(false))
        {
            model.GetData<AudioSettings>().MasterVolume = 0.5f;
            var initTask = model.InitializeAsync();
            var saveTask = model.SaveAllAsync();

            await dispatcher.FirstInvokeEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            loadGate.TrySetResult();
            await initTask.ConfigureAwait(false);

            dispatcher.ReleaseFirstInvoke();
            await saveTask.ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(model.IsWriteProtected, Is.True);
                Assert.That(model.HasSessionOnlyChanges, Is.True);
                Assert.That(repository.SaveAllCount, Is.Zero);
            });
        }
    }

    /// <summary>
    ///     验证在仅模型层启用 <see cref="SettingsModel{TRepository}.ProtectExistingFileOnLoadFailure" />
    ///     而 <see cref="UnifiedSettingsDataRepository" /> 保持 <c>LatchReadOnlyOnCorruptLoad = false</c> 时，
    ///     调用 <see cref="SettingsModel{TRepository}.ClearWriteProtectionAsync(bool, CancellationToken)" /> 传入 <c>reloadFromStorage: false</c>
    ///     后下一次保存能够直接以当前内存设置覆写损坏磁盘文件。
    /// </summary>
    [Test]
    public async Task ClearWriteProtectionAsync_ModelOnlyLatchOnUnifiedRepository_ShouldAllowOverwriteWithMemorySettings()
    {
        var serializer = new ReflectionFreeTestSerializer();
        var storage = new InMemoryStorage(serializer);
        await storage.WriteSnapshotAsync("user://model_only.json", new StorageSnapshot("{corrupt_disk"u8.ToArray())).ConfigureAwait(false);

        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { AutoBackup = false, EnableEvents = false, LatchReadOnlyOnCorruptLoad = false },
            fileName: "user://model_only.json");

        var model = new SettingsModel<UnifiedSettingsDataRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: new InlineGameDispatcher(),
            ownedResource: repository)
        {
            ProtectExistingFileOnLoadFailure = true,
        };
        await using (model.ConfigureAwait(false))
        {
            var audio = model.GetData<AudioSettings>();
            await model.InitializeAsync().ConfigureAwait(false);
            Assert.That(model.IsWriteProtected, Is.True);

            audio.MasterVolume = 0.75f;
            await model.ClearWriteProtectionAsync(reloadFromStorage: false).ConfigureAwait(false);
            await model.SaveAllAsync().ConfigureAwait(false);

            var written = await storage.ReadSnapshotAsync("user://model_only.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(model.IsWriteProtected, Is.False);
                Assert.That(model.HasSessionOnlyChanges, Is.False);
                Assert.That(written.ReadText(), Does.Contain("0.75"));
            });
        }
    }

    /// <summary>
    ///     验证在未发生加载失败、未激活写保护的健康仓库上提前调用 <c>ClearWriteProtectionAsync(false)</c>
    ///     或 <c>ClearReadOnlyLatchAsync(false)</c> 时，不会跳过健康磁盘文件读取或覆盖既有设置。
    /// </summary>
    [Test]
    public async Task ClearWriteProtectionAsync_BeforeInitializeOnHealthyFile_ShouldPreserveDiskSettings()
    {
        var serializer = new ReflectionFreeTestSerializer();
        var storage = new InMemoryStorage(serializer);
        const string healthyJson = """
            {
              "format": "inline-json",
              "version": 1,
              "sections": {
                "audio": { "masterVolume": 0.42, "version": 1 }
              }
            }
            """;
        await storage.WriteSnapshotAsync("user://healthy.json", new StorageSnapshot(Encoding.UTF8.GetBytes(healthyJson))).ConfigureAwait(false);

        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { AutoBackup = false, EnableEvents = false, LatchReadOnlyOnCorruptLoad = false },
            fileName: "user://healthy.json");

        // 直接调用仓库解除未激活锁存，随后经由模型初始化，必须完整读出磁盘中的 0.42。
        await repository.ClearReadOnlyLatchAsync(reloadFromStorage: false).ConfigureAwait(false);

        var model = new SettingsModel<UnifiedSettingsDataRepository>(
            new DefaultSettingsLocationProvider(),
            repository,
            dispatcher: new InlineGameDispatcher(),
            ownedResource: repository);
        await using (model.ConfigureAwait(false))
        {
            var audio = model.GetData<AudioSettings>();
            await model.ClearWriteProtectionAsync(reloadFromStorage: false).ConfigureAwait(false);
            await model.InitializeAsync().ConfigureAwait(false);
            Assert.That(audio.MasterVolume, Is.EqualTo(0.42f).Within(0.001f));
        }
    }

    private sealed class GatedFirstInvokeDispatcher : IGameDispatcher
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _gated;
        public TaskCompletionSource FirstInvokeEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void ReleaseFirstInvoke() => _release.TrySetResult();

        public async Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _gated, 1) == 0)
            {
                FirstInvokeEntered.TrySetResult();
                await _release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            await callback().ConfigureAwait(false);
        }
    }

    private sealed class CustomDiagnosticSettings : ISettingsData, ICloneable
    {
        public string ProfileTag { get; set; } = string.Empty;
        public int Version { get; set; } = 1;
        public DateTime LastModified { get; set; } = DateTime.UtcNow;
        public void Reset() => ProfileTag = string.Empty;

        public void LoadFrom(ISettingsData source)
        {
            if (source is CustomDiagnosticSettings other)
            {
                ProfileTag = other.ProfileTag;
            }
        }

        public object Clone() => new CustomDiagnosticSettings { ProfileTag = ProfileTag, Version = Version };
    }

    private sealed class ControllableSettingsRepository : ISettingsDataRepository
    {
        public Task? LoadGate
        {
            get; set;
        }
        public Exception? ThrowOnLoad
        {
            get; set;
        }
        public int RemainingSaveFailures
        {
            get; set;
        }
        public int SaveAllCount
        {
            get; private set;
        }

        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData => Task.CompletedTask;

        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SaveAllAsync(IEnumerable<(IDataLocation location, IData data)> dataList, CancellationToken cancellationToken = default)
        {
            if (RemainingSaveFailures > 0)
            {
                RemainingSaveFailures--;
                throw new IOException("Simulated transient write lock.");
            }

            SaveAllCount++;
            return Task.CompletedTask;
        }

        public async Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default)
        {
            if (LoadGate is not null)
            {
                await LoadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            if (ThrowOnLoad is not null)
            {
                throw ThrowOnLoad;
            }

            return new Dictionary<string, IData>(StringComparer.Ordinal);
        }

        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }

    private sealed class ReflectionFreeTestSerializer : IRuntimeTypeSerializer
    {
        public string Serialize<T>(T value) => Serialize(value!, typeof(T));

        public T Deserialize<T>(string data) => (T)Deserialize(data, typeof(T));

        public string Serialize(object value, Type type)
        {
            if (value is AudioSettings audio)
            {
                return string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"masterVolume\":{audio.MasterVolume},\"version\":{audio.Version}}}");
            }

            return "{}";
        }

        public object Deserialize(string data, Type type)
        {
            if (type == typeof(AudioSettings))
            {
                using var doc = JsonDocument.Parse(data);
                var result = new AudioSettings();
                if (doc.RootElement.TryGetProperty("masterVolume", out var vol))
                {
                    result.MasterVolume = vol.GetSingle();
                }

                return result;
            }

            throw new NotSupportedException($"Unsupported test type '{type.FullName}'.");
        }
    }
}
