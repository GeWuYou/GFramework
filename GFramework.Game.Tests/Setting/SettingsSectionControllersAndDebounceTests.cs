// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Input;
using GFramework.Game.Setting;
using NUnit.Framework;

namespace GFramework.Game.Tests.Setting;

/// <summary>
///     验证 v5.3.0 新增的 <see cref="SettingsModel{TRepository}.RequestSaveDebouncedAsync" /> 防抖落盘、
///     <see cref="InputBindingStore.RebindWithConflictSwap" /> 次键冲突互换、
///     <see cref="LocalizationSettingsOptions" /> 向后兼容默认值以及五个无头设置分组控制器契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SettingsSectionControllersAndDebounceTests
{
    /// <summary>验证默认 <see cref="LocalizationSettings" /> 保持历史默认语言 <c>"简体中文"</c>，且通过 <see cref="LocalizationSettingsOptions" /> 可自定义默认语言与重置目标。</summary>
    [Test]
    public void LocalizationSettings_ShouldPreserveLegacyDefaultAndSupportConfigurableOptions()
    {
        var legacy = new LocalizationSettings
        {
            Language = "English",
        };
        legacy.Reset();

        var customOptions = new LocalizationSettingsOptions
        {
            DefaultLanguage = "en",
            SupportedLanguages = ["en", "zh_CN", "ja"],
        };
        var custom = new LocalizationSettings(customOptions)
        {
            Language = "ja",
        };
        var cloned = (LocalizationSettings)custom.Clone();
        custom.Reset();
        cloned.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(legacy.DefaultLanguage, Is.EqualTo("简体中文"));
            Assert.That(legacy.Language, Is.EqualTo("简体中文"));
            Assert.That(custom.DefaultLanguage, Is.EqualTo("en"));
            Assert.That(custom.Language, Is.EqualTo("en"));
            Assert.That(cloned.DefaultLanguage, Is.EqualTo("en"));
            Assert.That(cloned.Language, Is.EqualTo("en"));
        });
    }

    /// <summary>验证 <see cref="InputBindingStore.RebindWithConflictSwap" /> 支持主/次键冲突互换且不在源动作遗留重复绑定。</summary>
    [Test]
    public void InputBindingStore_RebindWithConflictSwap_ShouldSwapSecondaryBindingsWithoutDuplicates()
    {
        var keyW = KeyBinding("key:87", "W");
        var keyUp = KeyBinding("key:4194320", "Up");
        var keyS = KeyBinding("key:83", "S");
        var keyDown = KeyBinding("key:4194322", "Down");

        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("move_up", [keyW, keyUp]),
            new InputActionBinding("move_down", [keyS, keyDown]),
        ]));

        // 将 move_up 主键(slot 0)改绑为 move_down 的次键 Down：move_up -> [Down, Up], move_down -> [S, W]。
        var swapPrimaryWithSecondary = store.RebindWithConflictSwap("move_up", keyDown, slotIndex: 0);
        Assert.Multiple(() =>
        {
            Assert.That(swapPrimaryWithSecondary.Changed, Is.True);
            Assert.That(swapPrimaryWithSecondary.SwappedActionName, Is.EqualTo("move_down"));
            Assert.That(store.GetBindings("move_up").Bindings.Select(static b => b.Code), Is.EqualTo((string[])["key:4194322", "key:4194320"]));
            Assert.That(store.GetBindings("move_down").Bindings.Select(static b => b.Code), Is.EqualTo((string[])["key:83", "key:87"]));
        });

        // 将 move_up 次键(slot 1)改绑为 move_down 的主键 S：move_up -> [Down, S], move_down -> [Up, W]。
        var swapSecondaryWithPrimary = store.RebindWithConflictSwap("move_up", keyS, slotIndex: 1);
        Assert.Multiple(() =>
        {
            Assert.That(swapSecondaryWithPrimary.Changed, Is.True);
            Assert.That(swapSecondaryWithPrimary.SwappedActionName, Is.EqualTo("move_down"));
            Assert.That(store.GetBindings("move_up").Bindings.Select(static b => b.Code), Is.EqualTo((string[])["key:4194322", "key:83"]));
            Assert.That(store.GetBindings("move_down").Bindings.Select(static b => b.Code), Is.EqualTo((string[])["key:4194320", "key:87"]));
        });

        // 同动作内部主次互换不产生重复项。
        var intraActionSwap = store.RebindWithConflictSwap("move_up", keyS, slotIndex: 0);
        Assert.Multiple(() =>
        {
            Assert.That(intraActionSwap.Changed, Is.True);
            Assert.That(store.GetBindings("move_up").Bindings.Select(static b => b.Code), Is.EqualTo((string[])["key:83", "key:4194322"]));
        });
    }

    /// <summary>验证高频防抖保存仅落盘一次且保留最新滑条数值，并验证 <see cref="SettingsModel{TRepository}.FlushAsync" /> 立即抢占落盘与 <see cref="SettingsModel{TRepository}.DiscardPending" /> 取消落盘。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SettingsModel_RequestSaveDebouncedAsync_ShouldCoalesceBurstAndHonorFlushAndDiscard()
    {
        var repository = new CountingSettingsRepository();
        await using var model = new SettingsModel<CountingSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository)
        {
            DebounceInterval = TimeSpan.FromMilliseconds(80),
        };
        var audio = model.GetData<AudioSettings>();

        Assert.Throws<ArgumentOutOfRangeException>(() => model.DebounceInterval = TimeSpan.FromMilliseconds(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.DebounceInterval = TimeSpan.MaxValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = model.RequestSaveDebouncedAsync(TimeSpan.MaxValue));

        var tasks = new List<Task>();
        for (var i = 1; i <= 15; i++)
        {
            audio.MasterVolume = i / 15f;
            tasks.Add(model.RequestSaveDebouncedAsync());
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repository.WriteCount, Is.EqualTo(1));
            Assert.That(repository.LastMasterVolume, Is.EqualTo(1.0f).Within(1e-4f));
        });

        // 长防抖窗口下调用 FlushAsync 应立即落盘而不等待窗口结束。
        audio.MasterVolume = 0.35f;
        var longDebounceTask = model.RequestSaveDebouncedAsync(TimeSpan.FromSeconds(30));
        await model.FlushAsync().ConfigureAwait(false);
        await longDebounceTask.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repository.WriteCount, Is.EqualTo(2));
            Assert.That(repository.LastMasterVolume, Is.EqualTo(0.35f).Within(1e-4f));
        });

        // DiscardPending 应取消尚未触发的防抖计时器并不再写盘。
        audio.MasterVolume = 0.12f;
        var discardedTask = model.RequestSaveDebouncedAsync(TimeSpan.FromSeconds(30));
        model.DiscardPending();
        await discardedTask.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        Assert.That(repository.WriteCount, Is.EqualTo(2));
    }

    /// <summary>验证音频与显示无头设置分组控制器的实时预览、几何变更判定、校验与提交契约。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task AudioAndDisplaySectionControllers_ShouldManageDraftPreviewValidationAndCommit()
    {
        var repository = new CountingSettingsRepository();
        await using var model = new SettingsModel<CountingSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository);

        var previewedVolumes = new List<float>();
        var audioController = new AudioSettingsSectionController(
            model,
            applyRuntimeAsync: (s, _) =>
            {
                previewedVolumes.Add(s.MasterVolume);
                return Task.CompletedTask;
            });
        await audioController.PreviewAsync(static s => s.MasterVolume = 0.4f).ConfigureAwait(false);
        Assert.That(audioController.IsDirty, Is.True);
        await audioController.RevertAsync().ConfigureAwait(false);
        Assert.That(previewedVolumes[^1], Is.EqualTo(1.0f).Within(1e-4f));

        audioController.SetMasterVolume(1.5f);
        audioController.SetBgmVolume(-0.2f);
        Assert.Multiple(() =>
        {
            Assert.That(audioController.Current.MasterVolume, Is.EqualTo(1.0f));
            Assert.That(audioController.Current.BgmVolume, Is.EqualTo(0.0f));
            Assert.That(audioController.Validate(), Is.Empty);
        });
        Assert.That(await audioController.CommitAsync().ConfigureAwait(false), Is.True);
        Assert.That(model.GetData<AudioSettings>().BgmVolume, Is.EqualTo(0.0f));

        var displayController = new DisplaySettingsSectionController(model);
        displayController.SetVSync(vsync: true);
        Assert.Multiple(() =>
        {
            Assert.That(displayController.IsDirty, Is.True);
            Assert.That(displayController.HasGeometryChanges, Is.False);
        });
        displayController.SetResolution(1600, 900);
        Assert.That(displayController.HasGeometryChanges, Is.True);
        Assert.Throws<ArgumentOutOfRangeException>(() => displayController.SetResolution(0, 720));
        Assert.Throws<ArgumentOutOfRangeException>(() => displayController.SetMaxFps(-10));
        Assert.That(await displayController.CommitAsync().ConfigureAwait(false), Is.True);
        Assert.That(model.GetData<GraphicsSettings>().ResolutionWidth, Is.EqualTo(1600));
    }

    /// <summary>验证控制设置分组控制器的主/次键冲突互换、脏态与提交回调契约。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task ControlsSectionController_ShouldSwapBindingsAndCommit()
    {
        var keyW = KeyBinding("key:87", "W");
        var keyS = KeyBinding("key:83", "S");
        var keyUp = KeyBinding("key:4194320", "Up");
        var bindingStore = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("move_up", [keyW, keyUp]),
            new InputActionBinding("move_down", [keyS]),
        ]));
        var controlsCommittedCount = 0;
        var controlsController = new ControlsSettingsSectionController(
            bindingStore,
            onCommittedAsync: (_, _) =>
            {
                controlsCommittedCount++;
                return Task.CompletedTask;
            });
        var swap = controlsController.RebindWithConflictSwap("move_down", keyUp, slotIndex: 0);
        Assert.Multiple(() =>
        {
            Assert.That(swap.Changed, Is.True);
            Assert.That(controlsController.IsDirty, Is.True);
        });
        Assert.That(await controlsController.CommitAsync().ConfigureAwait(false), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(controlsCommittedCount, Is.EqualTo(1));
            Assert.That(bindingStore.GetBindings("move_down").Bindings[0].Code, Is.EqualTo("key:4194320"));
            Assert.That(bindingStore.GetBindings("move_up").Bindings[1].Code, Is.EqualTo("key:83"));
        });
    }

    /// <summary>验证控制设置分组控制器在持久化回调失败时保留脏态以便重试，并支持副绑定全槽位导出与恢复往返。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task ControlsSectionController_ShouldRetryFailedCommitAndRoundTripSecondarySlotOverrides()
    {
        var keyW = KeyBinding("key:87", "W");
        var keyUp = KeyBinding("key:4194320", "Up");
        var keyI = KeyBinding("key:73", "I");
        var bindingStore = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("move_up", [keyW, keyUp]),
        ]));

        var callbackAttempts = 0;
        var shouldFail = true;
        var controller = new ControlsSettingsSectionController(
            bindingStore,
            onCommittedAsync: (_, _) =>
            {
                callbackAttempts++;
                if (shouldFail)
                {
                    throw new InvalidOperationException("Disk transiently unavailable");
                }

                return Task.CompletedTask;
            });

        // 仅修改副绑定 [W, Up] -> [W, I]：ExportAllSlotOverrides 必须捕获副键变更，而主绑定仍为 W。
        var rebindResult = controller.RebindWithConflictSwap("move_up", keyI, slotIndex: 1);
        var slotOverrides = controller.ExportAllSlotOverrides();
        Assert.Multiple(() =>
        {
            Assert.That(rebindResult.Changed, Is.True);
            Assert.That(controller.ExportOverrides(), Is.Empty);
            Assert.That(slotOverrides.ContainsKey("move_up"), Is.True);
            Assert.That(slotOverrides["move_up"].Select(static b => b.Code), Is.EqualTo((string[])["key:87", "key:73"]));
        });

        // 首次提交持久化失败时，IsDirty 必须保持 true，重试 CommitAsync 应重新调用回调并成功后归零。
        _ = Assert.ThrowsAsync<InvalidOperationException>(() => controller.CommitAsync());
        Assert.That(controller.IsDirty, Is.True);

        shouldFail = false;
        var retried = await controller.CommitAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(retried, Is.True);
            Assert.That(callbackAttempts, Is.EqualTo(2));
            Assert.That(controller.IsDirty, Is.False);
        });

        // 重置并重新应用全槽位覆盖，副绑定 I 完整还原。
        bindingStore.ResetAll();
        Assert.That(bindingStore.GetBindings("move_up").Bindings[1].Code, Is.EqualTo("key:4194320"));
        bindingStore.ApplyAllSlotOverrides(slotOverrides);
        Assert.That(bindingStore.GetBindings("move_up").Bindings.Select(static b => b.Code), Is.EqualTo((string[])["key:87", "key:73"]));
    }

    /// <summary>验证无障碍与语言两个无头设置分组控制器的白名单校验、重置与提交契约。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task AccessibilityAndLocalizationControllers_ShouldManageDraftResetAndCommit()
    {
        var repository = new CountingSettingsRepository();
        await using var model = new SettingsModel<CountingSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository);

        var accessibilityController = new AccessibilitySettingsSectionController(model);
        accessibilityController.SetReducedMotion(enabled: true);
        accessibilityController.SetUiScale(1.25f);
        accessibilityController.SetTextScaleIndex(2);
        Assert.That(accessibilityController.Validate(), Is.Empty);
        Assert.That(await accessibilityController.CommitAsync().ConfigureAwait(false), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(model.GetData<AccessibilitySettings>().ReducedMotion, Is.True);
            Assert.That(model.GetData<AccessibilitySettings>().UiScale, Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(model.GetData<AccessibilitySettings>().TextScaleIndex, Is.EqualTo(2));
        });

        var localeOptions = new LocalizationSettingsOptions
        {
            DefaultLanguage = "en",
            SupportedLanguages = ["en", "zh_CN", "ja"],
        };
        var localeController = new LocalizationSettingsSectionController(model, localeOptions);
        Assert.That(localeController.TrySetLanguage("fr"), Is.False);
        Assert.That(localeController.TrySetLanguage("ja"), Is.True);
        Assert.That(await localeController.CommitAsync().ConfigureAwait(false), Is.True);
        Assert.That(model.GetData<LocalizationSettings>().Language, Is.EqualTo("ja"));

        localeController.ResetToDefaults();
        Assert.That(localeController.Current.Language, Is.EqualTo("en"));
    }

    /// <summary>验证四个数据型设置分组控制器在 <c>CommitAsync</c> 失败时立即回滚活模型状态（防止被后续保存或 <c>RevertAsync</c> 残留污染），并支持干净重试或回滚。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task DataBackedSectionControllers_WhenCommitFails_ShouldRollbackLiveModelAndAllowRetryOrRevert()
    {
        var repository = new CountingSettingsRepository { FailSaves = true };
        await using var model = new SettingsModel<CountingSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository);

        await VerifyFailedCommitRollbackAndRetryAsync(
            model,
            repository,
            new SectionRollbackCase<AudioSettingsSectionController, float>(
                new AudioSettingsSectionController(model),
                static c => c.SetMasterVolume(0.25f),
                static c => c.IsDirty,
                static c => c.CommitAsync(),
                static c => c.RevertAsync(),
                static m => m.GetData<AudioSettings>().MasterVolume,
                1.0f,
                0.25f)).ConfigureAwait(false);

        await VerifyFailedCommitRollbackAndRetryAsync(
            model,
            repository,
            new SectionRollbackCase<DisplaySettingsSectionController, int>(
                new DisplaySettingsSectionController(model),
                static c => c.SetResolution(1280, 720),
                static c => c.IsDirty,
                static c => c.CommitAsync(),
                static c => c.RevertAsync(),
                static m => m.GetData<GraphicsSettings>().ResolutionWidth,
                1920,
                1280)).ConfigureAwait(false);

        await VerifyFailedCommitRollbackAndRetryAsync(
            model,
            repository,
            new SectionRollbackCase<AccessibilitySettingsSectionController, float>(
                new AccessibilitySettingsSectionController(model),
                static c => c.SetUiScale(1.35f),
                static c => c.IsDirty,
                static c => c.CommitAsync(),
                static c => c.RevertAsync(),
                static m => m.GetData<AccessibilitySettings>().UiScale,
                1.0f,
                1.35f)).ConfigureAwait(false);

        await VerifyFailedCommitRollbackAndRetryAsync(
            model,
            repository,
            new SectionRollbackCase<LocalizationSettingsSectionController, string>(
                new LocalizationSettingsSectionController(model),
                static c => _ = c.TrySetLanguage("English"),
                static c => c.IsDirty,
                static c => c.CommitAsync(),
                static c => c.RevertAsync(),
                static m => m.GetData<LocalizationSettings>().Language,
                "简体中文",
                "English")).ConfigureAwait(false);
    }

    /// <summary>验证共享同一 <see cref="SettingsModel{TRepository}" /> 的两个并发控制器在首个慢提交失败回滚时，绝不会擦除第二个控制器提交的新值。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task DataBackedSectionControllers_ConcurrentFailingCommit_ShouldSerializeAndNeverEraseNewerCommit()
    {
        var repository = new CountingSettingsRepository();
        await using var model = new SettingsModel<CountingSettingsRepository>(
            new DefaultSettingsLocationProvider(),
            repository);

        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondStarted = false;

        var controllerA = new AudioSettingsSectionController(
            model,
            applyRuntimeAsync: async (_, _) =>
            {
                firstEntered.TrySetResult();
                await releaseFirst.Task.ConfigureAwait(false);
                throw new InvalidOperationException("Slow runtime apply failed.");
            });
        var controllerB = new AudioSettingsSectionController(
            model,
            applyRuntimeAsync: (_, _) =>
            {
                secondStarted = true;
                return Task.CompletedTask;
            });

        controllerA.SetMasterVolume(0.2f);
        var commitATask = controllerA.CommitAsync();
        await firstEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        // 控制器 B 在控制器 A 尚在途时发起提交，必须等待 A 完成并回滚后再串行执行。
        controllerB.SetMasterVolume(0.75f);
        var commitBTask = controllerB.CommitAsync();
        Assert.That(secondStarted, Is.False);

        releaseFirst.TrySetResult();
        _ = Assert.ThrowsAsync<InvalidOperationException>(() => commitATask);
        var committedB = await commitBTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(secondStarted, Is.True);
            Assert.That(committedB, Is.True);
            Assert.That(model.GetData<AudioSettings>().MasterVolume, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(controllerA.IsDirty, Is.True);
            Assert.That(controllerB.IsDirty, Is.False);
        });
    }

    private static async Task VerifyFailedCommitRollbackAndRetryAsync<TController, TValue>(
        SettingsModel<CountingSettingsRepository> model,
        CountingSettingsRepository repository,
        SectionRollbackCase<TController, TValue> testCase)
    {
        repository.FailSaves = true;
        testCase.Mutate(testCase.Controller);
        _ = Assert.ThrowsAsync<InvalidOperationException>(() => testCase.CommitAsync(testCase.Controller));
        Assert.Multiple(() =>
        {
            Assert.That(testCase.ReadLiveValue(model), Is.EqualTo(testCase.ExpectedOriginal));
            Assert.That(testCase.IsDirty(testCase.Controller), Is.True);
        });

        // 取消回滚后，活模型与草稿均恢复到原值且脏态清零。
        await testCase.RevertAsync(testCase.Controller).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(testCase.ReadLiveValue(model), Is.EqualTo(testCase.ExpectedOriginal));
            Assert.That(testCase.IsDirty(testCase.Controller), Is.False);
        });

        // 再次编辑并先失败一次再重试成功，验证草稿完整保留且重试后写入活模型。
        testCase.Mutate(testCase.Controller);
        _ = Assert.ThrowsAsync<InvalidOperationException>(() => testCase.CommitAsync(testCase.Controller));
        Assert.That(testCase.ReadLiveValue(model), Is.EqualTo(testCase.ExpectedOriginal));

        repository.FailSaves = false;
        Assert.That(await testCase.CommitAsync(testCase.Controller).ConfigureAwait(false), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(testCase.ReadLiveValue(model), Is.EqualTo(testCase.ExpectedUpdated));
            Assert.That(testCase.IsDirty(testCase.Controller), Is.False);
        });
    }

    private sealed class SectionRollbackCase<TController, TValue>(
        TController controller,
        Action<TController> mutate,
        Func<TController, bool> isDirty,
        Func<TController, Task<bool>> commitAsync,
        Func<TController, Task> revertAsync,
        Func<SettingsModel<CountingSettingsRepository>, TValue> readLiveValue,
        TValue expectedOriginal,
        TValue expectedUpdated)
    {
        /// <summary>获取待验证的分组控制器实例。</summary>
        public TController Controller { get; } = controller;

        /// <summary>获取修改草稿的测试动作。</summary>
        public Action<TController> Mutate { get; } = mutate;

        /// <summary>获取读取控制器脏态的委托。</summary>
        public Func<TController, bool> IsDirty { get; } = isDirty;

        /// <summary>获取执行提交的委托。</summary>
        public Func<TController, Task<bool>> CommitAsync { get; } = commitAsync;

        /// <summary>获取执行回滚的委托。</summary>
        public Func<TController, Task> RevertAsync { get; } = revertAsync;

        /// <summary>获取读取活模型目标属性值的委托。</summary>
        public Func<SettingsModel<CountingSettingsRepository>, TValue> ReadLiveValue { get; } = readLiveValue;

        /// <summary>获取期望的原始提交值。</summary>
        public TValue ExpectedOriginal { get; } = expectedOriginal;

        /// <summary>获取期望的新提交值。</summary>
        public TValue ExpectedUpdated { get; } = expectedUpdated;
    }

    private static InputBindingDescriptor KeyBinding(string code, string displayName) =>
        new(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, code, displayName);

    private sealed class CountingSettingsRepository : ISettingsDataRepository
    {
        private int _writeCount;
        private float _lastMasterVolume;

        /// <summary>获取或设置是否模拟下一次保存抛出异常。</summary>
        public bool FailSaves
        {
            get; set;
        }

        /// <summary>获取累计写盘次数。</summary>
        public int WriteCount => Volatile.Read(ref _writeCount);

        /// <summary>获取最近一次保存的主音量值。</summary>
        public float LastMasterVolume => Volatile.Read(ref _lastMasterVolume);

        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData => Task.CompletedTask;

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            if (FailSaves)
            {
                throw new InvalidOperationException("Simulated repository save failure.");
            }

            Interlocked.Increment(ref _writeCount);
            var audio = dataList.Select(static item => item.data).OfType<AudioSettings>().FirstOrDefault();
            if (audio is not null)
            {
                Volatile.Write(ref _lastMasterVolume, audio.MasterVolume);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IDictionary<string, IData>>(new Dictionary<string, IData>(StringComparer.Ordinal));

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }
}
