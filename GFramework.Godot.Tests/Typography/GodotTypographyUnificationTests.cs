// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Typography;

namespace GFramework.Godot.Tests.Typography;

/// <summary>
///     验证 <see cref="GodotLocaleFontStack" /> 与 <see cref="GodotTextScaleCoordinator{TRole, TPreset}" /> 的统一缩放联动、
///     任意基准像素字号解析、<see cref="GodotLabelSettingsAction" /> 克隆决策、<see cref="GodotFontRole.ConfirmDialogTitle" /> 窗口标题同步
///     以及可卸载生命周期信号追踪契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotTypographyUnificationTests
{
    /// <summary>
    ///     验证 <see cref="GodotTextScaleCoordinator{TRole, TPreset}.BindFontStack" /> 能够把档位缩放倍率同步至
    ///     <see cref="GodotLocaleFontStack" />，并在语言切换后回传 <see cref="GodotTextScaleCoordinator{TRole, TPreset}.FontStackSynced" />，
    ///     解绑或释放后停止联动。
    /// </summary>
    [Test]
    public void BindFontStack_Should_SynchronizeScaleAndLocaleEventsBidirectionally()
    {
        using var fontStack = new GodotLocaleFontStack();
        using var coordinator = GodotTextScaleCoordinator.CreateDefault(GodotTextScalePreset.Standard);
        var localization = new FakeLocalizationService("zh-CN");
        var syncedLocales = new List<string>();
        var scaleChanges = new List<float>();

        fontStack.TextScaleChanged += (_, e) => scaleChanges.Add(e.TextScale);
        coordinator.FontStackSynced += (_, e) => syncedLocales.Add(e.Locale);
        coordinator.BindFontStack(fontStack, applyToSceneTree: false);
        fontStack.Bind(localization);

        coordinator.SetPreset(GodotTextScalePreset.ExtraLarge, applyToSceneTree: false);
        localization.SetLocale("en-US");

        var expectedScale = coordinator.CurrentScaleFactor;
        var scaled16FromCoordinator = coordinator.ResolveSize(16);
        var scaled16FromFontStack = fontStack.ResolveScaledFontSize(16);

        coordinator.UnbindFontStack();
        localization.SetLocale("ja-JP");
        coordinator.SetPreset(GodotTextScalePreset.Compact, applyToSceneTree: false);

        Assert.Multiple(() =>
        {
            Assert.That(expectedScale, Is.GreaterThan(1.2f));
            Assert.That(fontStack.CurrentTextScale, Is.EqualTo(expectedScale).Within(0.001f));
            Assert.That(scaled16FromCoordinator, Is.EqualTo(scaled16FromFontStack));
            Assert.That(syncedLocales, Is.EqualTo(["zh-CN", "en-US"]));
            Assert.That(scaleChanges, Has.Count.EqualTo(1));
            Assert.That(fontStack.CurrentLocale, Is.EqualTo("ja-JP"));
            Assert.That(coordinator.BoundFontStack, Is.Null);
        });
    }

    /// <summary>
    ///     验证任意正整数基准像素字号重载在不同档位下的比例缩放、边界钳制与非法参数校验。
    /// </summary>
    [Test]
    public void ResolveSize_ArbitraryBaseFontSize_Should_ScaleClampAndValidate()
    {
        using var coordinator = GodotTextScaleCoordinator.CreateDefault(GodotTextScalePreset.Standard);

        var standard24 = coordinator.ResolveSize(24);
        var compact24 = coordinator.ResolveSize(24, GodotTextScalePreset.Compact);
        var large24 = coordinator.ResolveSize(24, GodotTextScalePreset.Large);
        var clampedMin = coordinator.ResolveSize(6, GodotTextScalePreset.Compact, minSize: 12, maxSize: 48);
        var clampedMax = coordinator.ResolveSize(90, GodotTextScalePreset.ExtraLarge, minSize: 12, maxSize: 48);

        coordinator.SetPreset(GodotTextScalePreset.Large, applyToSceneTree: false);
        var currentLarge24 = coordinator.ResolveSize(24);

        Assert.Multiple(() =>
        {
            Assert.That(standard24, Is.EqualTo(24));
            Assert.That(compact24, Is.LessThan(standard24));
            Assert.That(large24, Is.GreaterThan(standard24));
            Assert.That(currentLarge24, Is.EqualTo(large24));
            Assert.That(clampedMin, Is.EqualTo(12));
            Assert.That(clampedMax, Is.EqualTo(48));
            Assert.Throws<ArgumentOutOfRangeException>(() => coordinator.ResolveSize(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => coordinator.ResolveSize(-8));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotTextScaleCoordinator.DecideLabelSettingsAction" /> 在共享资源上首次强制克隆、
    ///     已隔离所有权时就地复用、未配置时回退至主题覆写。
    /// </summary>
    [Test]
    public void DecideLabelSettingsAction_Should_ProtectSharedLabelSettings()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                GodotTextScaleCoordinator.DecideLabelSettingsAction(hasLabelSettings: false, isAlreadyOwned: false),
                Is.EqualTo(GodotLabelSettingsAction.UseThemeOverrides));
            Assert.That(
                GodotTextScaleCoordinator.DecideLabelSettingsAction(hasLabelSettings: false, isAlreadyOwned: true),
                Is.EqualTo(GodotLabelSettingsAction.UseThemeOverrides));
            Assert.That(
                GodotTextScaleCoordinator.DecideLabelSettingsAction(hasLabelSettings: true, isAlreadyOwned: false),
                Is.EqualTo(GodotLabelSettingsAction.CloneAndMutate));
            Assert.That(
                GodotTextScaleCoordinator.DecideLabelSettingsAction(hasLabelSettings: true, isAlreadyOwned: true),
                Is.EqualTo(GodotLabelSettingsAction.MutateOwned));
        });
    }

    /// <summary>
    ///     验证默认工厂启用了 <see cref="GodotFontRole.ConfirmDialogTitle" /> 与窗口/弹窗标题主题类型同步，
    ///     且标题字号随全局档位一致缩放并支持自定义覆盖。
    /// </summary>
    [Test]
    public void WindowTitleSync_Should_DefaultToConfirmDialogTitleAndScaleWithPresets()
    {
        using var coordinator = GodotTextScaleCoordinator.CreateDefault(GodotTextScalePreset.Standard);

        var standardTitle = coordinator.ResolveWindowTitleSize();
        var largeTitle = coordinator.ResolveWindowTitleSize(GodotTextScalePreset.Large);
        var extraLargeTitle = coordinator.ResolveWindowTitleSize(GodotTextScalePreset.ExtraLarge);

        Assert.Multiple(() =>
        {
            Assert.That(coordinator.WindowTitleRole, Is.EqualTo(GodotFontRole.ConfirmDialogTitle));
            Assert.That(coordinator.WindowTitleThemeTypes, Is.EqualTo(["Window", "AcceptDialog", "ConfirmationDialog"]));
            Assert.That(standardTitle, Is.EqualTo(20));
            Assert.That(largeTitle, Is.GreaterThan(standardTitle));
            Assert.That(extraLargeTitle, Is.GreaterThan(largeTitle));
        });

        coordinator.ConfigureWindowTitleSync(GodotFontRole.Title, ["CustomDialog"]);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.WindowTitleRole, Is.EqualTo(GodotFontRole.Title));
            Assert.That(coordinator.WindowTitleThemeTypes, Is.EqualTo(["CustomDialog"]));
            Assert.That(coordinator.ResolveWindowTitleSize(), Is.EqualTo(26));
        });
    }

    /// <summary>
    ///     验证 <see cref="TrackedNodeLifecycleController" /> 的幂等绑定、重入树重应用、
    ///     标记待释放时自动退订以及 <see cref="IDisposable.Dispose" /> 完整卸载全部事件处理器。
    /// </summary>
    [Test]
    public void TrackedNodeLifecycleController_Should_DetachWithoutLeakingHandlers()
    {
        var exitingHandlers = new List<Action>();
        var enteredHandlers = new List<Action>();
        var queuedForDeletion = false;
        var removedCount = 0;
        var reenteredCount = 0;

        var controller = new TrackedNodeLifecycleController(
            h => exitingHandlers.Add(h),
            h => exitingHandlers.Remove(h),
            h => enteredHandlers.Add(h),
            h => enteredHandlers.Remove(h),
            () => queuedForDeletion,
            () => removedCount++,
            () => reenteredCount++);

        controller.Attach();
        controller.Attach();
        Assert.Multiple(() =>
        {
            Assert.That(controller.IsBound, Is.True);
            Assert.That(exitingHandlers, Has.Count.EqualTo(1));
            Assert.That(enteredHandlers, Has.Count.EqualTo(1));
        });

        // 临时移出场景树（未删除）：应从活跃集合移除但保留重入监听。
        exitingHandlers[0]();
        enteredHandlers[0]();
        Assert.Multiple(() =>
        {
            Assert.That(removedCount, Is.EqualTo(1));
            Assert.That(reenteredCount, Is.EqualTo(1));
            Assert.That(exitingHandlers, Has.Count.EqualTo(1));
        });

        // 标记待释放并退出场景树：应自动退订全部事件处理器，避免闭包泄漏。
        queuedForDeletion = true;
        exitingHandlers[0]();
        Assert.Multiple(() =>
        {
            Assert.That(removedCount, Is.EqualTo(2));
            Assert.That(controller.IsBound, Is.False);
            Assert.That(exitingHandlers, Is.Empty);
            Assert.That(enteredHandlers, Is.Empty);
        });

        // 重新绑定后调用 Dispose 也应立即退订并阻止再次绑定。
        queuedForDeletion = false;
        controller.Attach();
        Assert.That(exitingHandlers, Has.Count.EqualTo(1));

        controller.Dispose();
        controller.Attach();
        Assert.Multiple(() =>
        {
            Assert.That(controller.IsBound, Is.False);
            Assert.That(exitingHandlers, Is.Empty);
            Assert.That(enteredHandlers, Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLocaleFontStack.SetTextScale" /> 正确夹取异常与越界倍率，且在释放后断开本地化订阅。
    /// </summary>
    [Test]
    public void GodotLocaleFontStack_SetTextScaleAndDispose_Should_ClampAndUnbindCleanly()
    {
        var localization = new FakeLocalizationService("zh-CN");
        var stack = new GodotLocaleFontStack();
        stack.Bind(localization);

        stack.SetTextScale(0.2f, applyToControls: false);
        var minScale = stack.CurrentTextScale;
        stack.SetTextScale(4.0f, applyToControls: false);
        var maxScale = stack.CurrentTextScale;
        stack.SetTextScale(float.NaN, applyToControls: false);
        var fallbackScale = stack.CurrentTextScale;

        stack.Dispose();
        localization.SetLocale("en-US");

        Assert.Multiple(() =>
        {
            Assert.That(minScale, Is.EqualTo(0.75f));
            Assert.That(maxScale, Is.EqualTo(1.75f));
            Assert.That(fallbackScale, Is.EqualTo(1.0f));
            Assert.That(stack.CurrentLocale, Is.EqualTo("zh-CN"));
        });
    }

    /// <summary>
    ///     用于单元测试的最小本地化服务替身。
    /// </summary>
    private sealed class FakeLocalizationService(string initialLocale) : ILocalizationService
    {
        /// <inheritdoc />
        public string CurrentLocale { get; private set; } = initialLocale;

        /// <inheritdoc />
        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;

        /// <inheritdoc />
        public IReadOnlyList<string> AvailableLocales => ["zh-CN", "en-US", "ja-JP"];

        /// <inheritdoc />
        public event EventHandler<LocaleChangedEventArgs>? LocaleChanged;

        /// <inheritdoc />
        public string NormalizeLocale(string? locale) => locale ?? string.Empty;

        /// <inheritdoc />
        public bool SetLocale(string? locale)
        {
            var normalized = NormalizeLocale(locale);
            var previous = CurrentLocale;
            if (string.Equals(previous, normalized, StringComparison.Ordinal))
            {
                return false;
            }

            CurrentLocale = normalized;
            LocaleChanged?.Invoke(this, new LocaleChangedEventArgs(previous, normalized, CurrentCulture));
            return true;
        }

        /// <inheritdoc />
        public string Get(string? key, params object?[] arguments) => key ?? string.Empty;

        /// <inheritdoc />
        public string Get(LocalizedMessage? message) => message?.Key ?? string.Empty;

        /// <inheritdoc />
        public string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments) =>
            count == 1 ? singularKey : pluralKey;

        /// <inheritdoc />
        public bool TryGet(string key, out string text)
        {
            text = key;
            return true;
        }

        /// <inheritdoc />
        public void RegisterFormatter(string name, ILocalizationFormatter formatter)
        {
        }

        /// <inheritdoc />
        public ILocalizationFormatter? GetFormatter(string name) => null;
    }
}
