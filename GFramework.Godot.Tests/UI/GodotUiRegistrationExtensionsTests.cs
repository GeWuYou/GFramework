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
