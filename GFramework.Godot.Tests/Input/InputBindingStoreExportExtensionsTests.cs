// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Text.Json;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Godot.Input;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Input;

/// <summary>
///     验证 <see cref="InputBindingStoreExportExtensions.ExportSanitizedJson(IInputBindingStore, bool, IReadOnlySet{string}?)" /> 的排序、过滤与控制字符净化语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InputBindingStoreExportExtensionsTests
{
    /// <summary>验证导出结果按动作名排序、剥离控制字符并遵循白名单过滤。</summary>
    [Test]
    public void ExportSanitizedJson_Should_SortSanitizeAndFilterActions()
    {
        var snapshot = new InputBindingSnapshot([
            new InputActionBinding("z_jump", [
                new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:Space\n\r", "Space\tKey"),
            ]),
            new InputActionBinding("a_attack", [
                new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.GamepadAxis, "joy-axis:0:1", "Left Stick", 1.0f),
            ]),
            new InputActionBinding("internal_debug", [
                new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:F12", "F12"),
            ]),
        ]);
        var store = new InputBindingStore(snapshot);

        var allowed = new HashSet<string>(System.StringComparer.Ordinal) { "z_jump", "a_attack" };
        var json = store.ExportSanitizedJson(indented: false, allowedActions: allowed);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.That(root.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(1));
        Assert.That(root.GetProperty("actionCount").GetInt32(), Is.EqualTo(2));

        var actions = root.GetProperty("actions");
        Assert.That(actions[0].GetProperty("action").GetString(), Is.EqualTo("a_attack"));
        Assert.That(actions[0].GetProperty("bindings")[0].GetProperty("axisDirection").GetSingle(), Is.EqualTo(1.0f));
        Assert.That(actions[1].GetProperty("action").GetString(), Is.EqualTo("z_jump"));
        Assert.That(actions[1].GetProperty("bindings")[0].GetProperty("code").GetString(), Is.EqualTo("key:Space"));
        Assert.That(actions[1].GetProperty("bindings")[0].GetProperty("label").GetString(), Is.EqualTo("SpaceKey"));
    }
}
