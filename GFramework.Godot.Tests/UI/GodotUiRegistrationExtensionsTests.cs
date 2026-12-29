// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 <see cref="GodotUiRegistrationExtensions" /> 的无参页面、无参对话框及 <see cref="PackedScene" /> 对话框注册重载与参数校验。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiRegistrationExtensionsTests
{
    /// <summary>
    ///     验证无参页面、无参对话框及场景化对话框的全部新增重载均可无歧义解析并完成路由登记。
    /// </summary>
    [Test]
    public void ParameterlessAndDialogSceneOverloads_Should_ResolveAndRegisterDistinctRoutes()
    {
        var registry = new UiRegistry();
        var scene = CreateManagedSceneShell();

        var controlRoute = new UiRoute("settings_panel");
        var dialogRoute = new UiDialogRoute<bool>("confirm_quit");
        var sceneRoute = new UiRoute("main_menu");
        var typedSceneRoute = new UiRoute("codex_page");
        var dialogSceneRoute = new UiDialogRoute<string, bool>("confirm_replace");
        var typedDialogSceneRoute = new UiDialogRoute<string, bool>("confirm_replace_typed");
        var parameterlessDialogSceneRoute = new UiDialogRoute<bool>("confirm_reset");
        var typedParameterlessDialogSceneRoute = new UiDialogRoute<bool>("confirm_reset_typed");

        registry.RegisterGodot(controlRoute, static _ => CreateManagedControlShell());
        registry.RegisterGodotDialog(dialogRoute, static _ => CreateManagedControlShell());
        registry.RegisterGodotScene(sceneRoute, scene);
        registry.RegisterGodotScene<Button>(typedSceneRoute, scene, static (_, _) => { });
        registry.RegisterGodotDialogScene(dialogSceneRoute, scene, static (_, _, _) => { });
        registry.RegisterGodotDialogScene<Button, string, bool>(typedDialogSceneRoute, scene, static (_, _, _) => { });
        registry.RegisterGodotDialogScene(parameterlessDialogSceneRoute, scene);
        registry.RegisterGodotDialogScene<Button, bool>(typedParameterlessDialogSceneRoute, scene, static (_, _) => { });

        // 重复注册同一路由键应触发注册表冲突，间接确认所有 8 条路由均已成功登记。
        Assert.Multiple(() =>
        {
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodot(controlRoute, static _ => CreateManagedControlShell()));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotDialog(dialogRoute, static _ => CreateManagedControlShell()));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotScene(sceneRoute, scene));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotScene<Button>(typedSceneRoute, scene, static (_, _) => { }));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotDialogScene(dialogSceneRoute, scene));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotDialogScene<Button, string, bool>(typedDialogSceneRoute, scene, static (_, _, _) => { }));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotDialogScene(parameterlessDialogSceneRoute, scene));
            Assert.Throws<InvalidOperationException>(() =>
                registry.RegisterGodotDialogScene<Button, bool>(typedParameterlessDialogSceneRoute, scene, static (_, _) => { }));
        });
    }

    /// <summary>
    ///     验证所有新增注册重载在缺少必需参数时立即抛出 <see cref="ArgumentNullException" />。
    /// </summary>
    [Test]
    public void RegistrationOverloads_WhenRequiredArgumentIsNull_Should_ThrowArgumentNullException()
    {
        var registry = new UiRegistry();
        var scene = CreateManagedSceneShell();
        var route = new UiRoute("menu");
        var dialogRoute = new UiDialogRoute<bool>("dialog");
        var argsDialogRoute = new UiDialogRoute<int, bool>("dialog_args");

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodot(route, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotDialog(dialogRoute, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotScene(route, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotScene<Button>(route, scene, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotDialogScene(argsDialogRoute, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotDialogScene<Button, int, bool>(argsDialogRoute, scene, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotDialogScene(dialogRoute, null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotDialogScene<Button, bool>(dialogRoute, scene, null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiRegistrationExtensions.RegisterGodotRetained(UiRegistry, string, Control, UiRouteOptions?, bool)" />
    ///     及其工厂重载支持显式声明控件所有权并完成参数校验与路由登记。
    /// </summary>
    [Test]
    public void RegisterGodotRetainedOverloads_Should_SupportOwnedAndNonOwnedControlsAndValidateArguments()
    {
        var registry = new UiRegistry();
        var ownedControl = CreateManagedControlShell();
        var callerOwnedControl = CreateManagedControlShell();

        var ownedKeyRoute = registry.RegisterGodotRetained("retained_owned_key", ownedControl, ownsControl: true);
        var callerOwnedRoute = new UiRoute("retained_caller_owned");
        var ownedTypedRoute = new UiRoute<int>("retained_owned_typed");
        var factoryRoute = new UiRoute("retained_factory");
        var factoryTypedRoute = new UiRoute<string>("retained_factory_typed");

        registry.RegisterGodotRetained(callerOwnedRoute, callerOwnedControl, onBind: null, ownsControl: false);
        registry.RegisterGodotRetained(ownedTypedRoute, ownedControl, onBind: static (_, _) => { }, ownsControl: true);
        registry.RegisterGodotRetained(factoryRoute, static _ => CreateManagedControlShell(), onRebind: static (_, _) => { }, ownsControl: true);
        registry.RegisterGodotRetained(factoryTypedRoute, static (_, _) => CreateManagedControlShell(), onRebind: static (_, _, _) => { }, ownsControl: false);

        Assert.Multiple(() =>
        {
            Assert.That(ownedKeyRoute.Options.RetainInstance, Is.True);
            Assert.That(ownedKeyRoute.Options.AllowMultiple, Is.False);
            Assert.Throws<InvalidOperationException>(() => registry.RegisterGodotRetained(callerOwnedRoute, callerOwnedControl));
            Assert.Throws<InvalidOperationException>(() => registry.RegisterGodotRetained(ownedTypedRoute, ownedControl));
            Assert.Throws<InvalidOperationException>(() => registry.RegisterGodotRetained(factoryRoute, static _ => CreateManagedControlShell()));
            Assert.Throws<InvalidOperationException>(() => registry.RegisterGodotRetained(factoryTypedRoute, static (_, _) => CreateManagedControlShell()));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotRetained(new UiRoute("null_factory"), (Func<UiViewContext, Control>)null!));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterGodotRetained(new UiRoute<int>("null_typed_factory"), (Func<int, UiViewContext, Control>)null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiView.TryDisposeControl" /> 对托管保留控件的释放与防重复释放保护。
    /// </summary>
    [Test]
    public void GodotUiView_TryDisposeControl_Owned_Should_FreeLiveOnlyOnceAndSkipInvalidOrQueued()
    {
        var restored = 0;
        var hidden = 0;
        var freed = 0;

        var freedLive = GodotUiView.TryDisposeControl(ownsControl: true, isValid: true, isQueuedForDeletion: false, () => restored++, () => hidden++, () => freed++);
        var freedQueued = GodotUiView.TryDisposeControl(ownsControl: true, isValid: true, isQueuedForDeletion: true, () => restored++, () => hidden++, () => freed++);
        var freedInvalid = GodotUiView.TryDisposeControl(ownsControl: true, isValid: false, isQueuedForDeletion: false, () => restored++, () => hidden++, () => freed++);

        var unusedFreed = 0;
        var unusedLive = GodotUiView.TryDisposeUnusedControl(isValid: true, isQueuedForDeletion: false, () => unusedFreed++);
        var unusedQueued = GodotUiView.TryDisposeUnusedControl(isValid: true, isQueuedForDeletion: true, () => unusedFreed++);
        var unusedInvalid = GodotUiView.TryDisposeUnusedControl(isValid: false, isQueuedForDeletion: false, () => unusedFreed++);

        Assert.Multiple(() =>
        {
            Assert.That((freedLive, freedQueued, freedInvalid), Is.EqualTo((true, false, false)));
            Assert.That((restored, hidden, freed), Is.EqualTo((0, 0, 1)));
            Assert.That((unusedLive, unusedQueued, unusedInvalid, unusedFreed), Is.EqualTo((true, false, false, 1)));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiView.TryDisposeControl" /> 对调用方持有控件仅恢复输入属性并隐藏，绝不执行原生释放。
    /// </summary>
    [Test]
    public void GodotUiView_TryDisposeControl_CallerOwned_Should_RestoreAndHideWithoutFreeing()
    {
        var restored = 0;
        var hidden = 0;
        var freed = 0;

        var freedLive = GodotUiView.TryDisposeControl(ownsControl: false, isValid: true, isQueuedForDeletion: false, () => restored++, () => hidden++, () => freed++);
        var freedInvalid = GodotUiView.TryDisposeControl(ownsControl: false, isValid: false, isQueuedForDeletion: false, () => restored++, () => hidden++, () => freed++);

        Assert.Multiple(() =>
        {
            Assert.That((freedLive, freedInvalid), Is.EqualTo((false, false)));
            Assert.That((restored, hidden, freed), Is.EqualTo((2, 1, 0)));
        });
    }

    /// <summary>创建仅用于参数守卫测试的无原生句柄 <see cref="PackedScene" /> 壳对象。</summary>
    private static PackedScene CreateManagedSceneShell()
    {
        var scene = (PackedScene)RuntimeHelpers.GetUninitializedObject(typeof(PackedScene));
#pragma warning disable CA1816 // Guard-only shell never acquires a Godot native handle.
        GC.SuppressFinalize(scene);
#pragma warning restore CA1816
        return scene;
    }

    /// <summary>创建仅用于签名绑定测试的无原生句柄 <see cref="Control" /> 壳对象。</summary>
    private static Control CreateManagedControlShell()
    {
        var control = (Control)RuntimeHelpers.GetUninitializedObject(typeof(Control));
#pragma warning disable CA1816 // Guard-only shell never acquires a Godot native handle.
        GC.SuppressFinalize(control);
#pragma warning restore CA1816
        return control;
    }
}
