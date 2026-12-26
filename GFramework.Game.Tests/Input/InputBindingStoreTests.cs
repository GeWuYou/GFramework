// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Game.Tests.Input;

/// <summary>
///     验证默认输入绑定存储的重绑定、冲突交换与默认恢复行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InputBindingStoreTests
{
    /// <summary>
    ///     验证主绑定冲突时，会把原绑定交换回被占用动作。
    /// </summary>
    [Test]
    public void SetPrimaryBinding_WhenBindingOwnedByAnotherAction_SwapsBindings()
    {
        var store = CreateStore();
        var replacement = new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            "key:68",
            "D");

        store.SetPrimaryBinding("move_left", replacement);

        var moveLeft = store.GetBindings("move_left");
        var moveRight = store.GetBindings("move_right");

        Assert.Multiple(() =>
        {
            Assert.That(moveLeft.Bindings[0].Code, Is.EqualTo("key:68"));
            Assert.That(moveRight.Bindings[0].Code, Is.EqualTo("key:65"));
        });
    }

    /// <summary>
    ///     验证重置全部绑定时，会回退到初始化默认快照。
    /// </summary>
    [Test]
    public void ResetAll_Should_Restore_DefaultSnapshot()
    {
        var store = CreateStore();
        store.SetPrimaryBinding(
            "move_left",
            new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q"));

        store.ResetAll();
        var snapshot = store.ExportSnapshot();

        Assert.That(
            snapshot.Actions.Single(action => string.Equals(action.ActionName, "move_left", StringComparison.Ordinal)).Bindings[0].Code,
            Is.EqualTo("key:65"));
    }

    /// <summary>
    ///     验证查询不存在的动作时，不会把空条目写回当前快照。
    /// </summary>
    [Test]
    public void GetBindings_WhenActionMissing_Should_NotMutateSnapshot()
    {
        var store = CreateStore();

        var missingBindings = store.GetBindings("jump");
        var snapshot = store.ExportSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(missingBindings.ActionName, Is.EqualTo("jump"));
            Assert.That(missingBindings.Bindings, Is.Empty);
            Assert.That(snapshot.Actions.Any(action => string.Equals(action.ActionName, "jump", StringComparison.Ordinal)), Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="InputRebindOptions" /> 限制可重绑作用域与保留键，且冲突互换不误触非作用域动作（如内置 <c>ui_accept</c>）。
    /// </summary>
    [Test]
    public void TrySetPrimaryBinding_WithScopeAndReservedOptions_Should_EnforceRulesAndReturnStructuredResult()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keySpace = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:32", "Space");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194305", "Escape");

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("move_left", [keyA]),
                new InputActionBinding("move_right", [keyD]),
                new InputActionBinding("ui_accept", [keySpace]),
            ]),
            new InputRebindOptions
            {
                AllowedActions = ["move_left", "move_right"],
                IsReserved = static binding => string.Equals(binding.Code, "key:4194305", StringComparison.Ordinal),
            });

        var changeEvents = 0;
        store.BindingsChanged += (_, _) => changeEvents++;

        var disallowedAction = store.TrySetPrimaryBinding("ui_accept", keyA);
        var reservedKey = store.TrySetPrimaryBinding("move_left", keyEsc);
        var noOp = store.TrySetPrimaryBinding("move_left", keyA);
        var blockedNoSwap = store.TrySetPrimaryBinding("move_left", keyD, swapIfTaken: false);

        // Binding move_left to Space must NOT steal ui_accept because ui_accept is outside AllowedActions.
        var nonConflictingWithUi = store.TrySetPrimaryBinding("move_left", keySpace);
        var swapped = store.TrySetPrimaryBinding("move_left", keyD, swapIfTaken: true);

        Assert.Multiple(() =>
        {
            Assert.That(disallowedAction.Changed, Is.False);
            Assert.That(reservedKey.Changed, Is.False);
            Assert.That(noOp.Changed, Is.False);
            Assert.That(blockedNoSwap.Changed, Is.False);
            Assert.That(blockedNoSwap.SwappedActionName, Is.EqualTo("move_right"));
            Assert.That(nonConflictingWithUi.Changed, Is.True);
            Assert.That(nonConflictingWithUi.SwappedActionName, Is.Null);
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo("key:32"));
            Assert.That(swapped.Changed, Is.True);
            Assert.That(swapped.SwappedActionName, Is.EqualTo("move_right"));
            Assert.That(swapped.PreviousBinding?.Code, Is.EqualTo("key:32"));
            Assert.That(swapped.NewBinding.Code, Is.EqualTo("key:68"));
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:32"));
            Assert.That(changeEvents, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证 <see cref="InputBindingStore.MergeSnapshot" />、<see cref="InputBindingStore.ExportOverrides" />
    ///     与 <see cref="InputBindingStore.ApplyOverrides" /> 的非破坏性增量语义。
    /// </summary>
    [Test]
    public void MergeSnapshot_And_OverridesRoundTrip_Should_PreserveUnlistedActions()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keySpace = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:32", "Space");

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("move_left", [keyA]),
                new InputActionBinding("move_right", [keyD]),
                new InputActionBinding("ui_accept", [keySpace]),
            ]),
            new InputRebindOptions { AllowedActions = ["move_left", "move_right"] });

        store.MergeSnapshot(new InputBindingSnapshot([new InputActionBinding("move_left", [keyQ])]));
        var overrides = store.ExportOverrides();

        store.ResetAll();
        store.ApplyOverrides(overrides);

        Assert.Multiple(() =>
        {
            Assert.That(overrides.Count, Is.EqualTo(1));
            Assert.That(overrides["move_left"].Code, Is.EqualTo("key:81"));
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:81"));
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:68"));
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo("key:32"));
        });
    }

    /// <summary>
    ///     验证 <see cref="InputBindingStore.ApplyOverrides" /> 直接还原已保存的动作主绑定映射，
    ///     不会在按序应用时触发跨动作冲突互换导致先应用的动作被后续条目改写。
    /// </summary>
    [Test]
    public void ApplyOverrides_Should_RestoreSavedMappingWithoutCrossActionSwapCorruption()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyB = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:66", "B");
        var keyC = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:67", "C");

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("z", [keyA]),
                new InputActionBinding("b", [keyB]),
                new InputActionBinding("c", [keyC]),
            ]));

        _ = store.TrySetPrimaryBinding("z", keyB);
        _ = store.TrySetPrimaryBinding("c", keyA);

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("z").Bindings[0].Code, Is.EqualTo("key:66"));
            Assert.That(store.GetBindings("b").Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(store.GetBindings("c").Bindings[0].Code, Is.EqualTo("key:65"));
        });

        var exported = store.ExportOverrides();
        store.ResetAll();
        store.ApplyOverrides(exported);
        var reExported = store.ExportOverrides();

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("z").Bindings[0].Code, Is.EqualTo("key:66"));
            Assert.That(store.GetBindings("b").Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(store.GetBindings("c").Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(reExported.Count, Is.EqualTo(exported.Count));
            Assert.That(reExported["z"].Code, Is.EqualTo("key:66"));
            Assert.That(reExported["b"].Code, Is.EqualTo("key:65"));
            Assert.That(reExported["c"].Code, Is.EqualTo("key:65"));
        });
    }

    /// <summary>
    ///     验证 <see cref="InputBindingStore.ApplyOverrides" /> 在导入包含保留键的覆盖字典时原子拒绝本次导入，
    ///     既不将当前自定义键重置回默认值，也不触发 <see cref="InputBindingStore.BindingsChanged" />。
    /// </summary>
    [Test]
    public void ApplyOverrides_WhenOverrideContainsReservedKey_Should_PreserveExistingCustomBindings()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194305", "Escape");

        var store = new InputBindingStore(
            new InputBindingSnapshot([new InputActionBinding("move_left", [keyA])]),
            new InputRebindOptions
            {
                AllowedActions = ["move_left"],
                IsReserved = static binding => string.Equals(binding.Code, "key:4194305", StringComparison.Ordinal),
            });

        _ = store.TrySetPrimaryBinding("move_left", keyQ);

        var changeEvents = 0;
        store.BindingsChanged += (_, _) => changeEvents++;

        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["move_left"] = keyEsc,
        });

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:81"));
            Assert.That(changeEvents, Is.Zero);
        });
    }

    /// <summary>单键连续改绑不残留次键，交换后恢复默认映射，原有多键模式不受影响。</summary>
    [Test]
    public void SingleBindingDoesNotLeaveStaleOwners()
    {
        var original = CreateStore();
        var store = new InputBindingStore(original.ExportSnapshot(),
            new InputRebindOptions { SingleBindingPerAction = true });
        var key = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        original.SetPrimaryBinding("move_left", key);
        Assert.That(original.GetBindings("move_left").Bindings, Has.Count.EqualTo(2));
        store.SetPrimaryBinding("move_left", key);
        var result = store.TrySetPrimaryBinding("move_left", store.GetBindings("move_right").Bindings[0]);
        Assert.That(result.SwappedActionName, Is.EqualTo("move_right"));
        Assert.That(store.GetBindings("move_right").Bindings.Single(), Is.SameAs(key));
        var old = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        Assert.That(store.TrySetPrimaryBinding("move_right", old).SwappedActionName, Is.Null);
        Assert.That(store.GetBindings("move_left").Bindings.Single().Code, Is.EqualTo("key:68"));
        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal) { ["move_left"] = key });
        Assert.That(store.GetBindings("move_left").Bindings.Single(), Is.SameAs(key));
        store.ImportSnapshot(original.ExportSnapshot());
        Assert.That(store.TrySetPrimaryBinding("move_left", key).Changed, Is.True);
        Assert.That(store.GetBindings("move_left").Bindings.Single(), Is.SameAs(key));
        store.ResetAll();
        Assert.That(store.ExportOverrides(), Is.Empty);
    }

    /// <summary>只移除默认次键也必须导出差量；重新加载后保持单键，显式恢复时找回完整默认值。</summary>
    [Test]
    public void TrimOnlyOverrideSurvivesReload()
    {
        var primary = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var secondary = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:66", "B");
        var defaults = new InputBindingSnapshot([new InputActionBinding("open", [primary, secondary])]);
        var options = new InputRebindOptions { SingleBindingPerAction = true };
        var source = new InputBindingStore(defaults, options);
        Assert.That(source.ExportOverrides(), Is.Empty);
        Assert.That(source.TrySetPrimaryBinding("open", primary).Changed, Is.True);

        var restored = new InputBindingStore(defaults, options);
        restored.ApplyOverrides(source.ExportOverrides());
        Assert.That(restored.GetBindings("open").Bindings, Is.EqualTo([primary]));
        Assert.That(restored.ExportOverrides()["open"], Is.SameAs(primary));
        restored.ResetAll();
        Assert.That(restored.GetBindings("open").Bindings, Is.EqualTo([primary, secondary]));
        Assert.That(restored.ExportOverrides(), Is.Empty);
    }

    /// <summary>空作用域拒绝编辑；有限作用域内的单键操作不能删除无关动作的次绑定。</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void SingleKeyTrimmingRespectsAllowedActions(bool allowTarget)
    {
        var first = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var second = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:66", "B");
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("target", [first, second]),
            new InputActionBinding("other", [second, first]),
        ]);
        var store = new InputBindingStore(defaults, new InputRebindOptions
        {
            SingleBindingPerAction = true,
            AllowedActions = allowTarget ? ["target"] : [],
        });
        var changes = 0;
        store.BindingsChanged += (_, _) => changes++;
        Assert.That(store.TrySetPrimaryBinding("target", first).Changed, Is.EqualTo(allowTarget));
        Assert.That(changes, Is.EqualTo(allowTarget ? 1 : 0));
        Assert.That(store.GetBindings("target").Bindings, Has.Count.EqualTo(allowTarget ? 1 : 2));
        Assert.That(store.GetBindings("other").Bindings, Is.EqualTo([second, first]));
    }

    /// <summary>
    ///     验证 <see cref="InputBindingStore.ApplyOverrides" /> 在混合字典中跳过单条保留键而不是丢弃其余合法覆盖。
    /// </summary>
    [Test]
    public void ApplyOverrides_WhenMixedValidAndReserved_ShouldApplyValidEntries()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194305", "Escape");

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("move_left", [keyA]),
                new InputActionBinding("move_right", [keyD]),
            ]),
            new InputRebindOptions
            {
                AllowedActions = ["move_left", "move_right"],
                IsReserved = static binding => string.Equals(binding.Code, "key:4194305", StringComparison.Ordinal),
            });

        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["move_left"] = keyEsc,
            ["move_right"] = keyQ,
        });

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:81"));
        });
    }

    /// <summary>
    ///     验证混合导入跳过保留键时，保留该动作已有的自定义绑定而不是将其重置为默认值。
    /// </summary>
    [Test]
    public void ApplyOverrides_WhenMixedValidAndReserved_ShouldPreserveExistingCustomBindingOnSkippedAction()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keyE = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:69", "E");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194305", "Escape");

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("move_left", [keyA]),
                new InputActionBinding("move_right", [keyD]),
            ]),
            new InputRebindOptions
            {
                AllowedActions = ["move_left", "move_right"],
                IsReserved = static binding => string.Equals(binding.Code, "key:4194305", StringComparison.Ordinal),
            });

        _ = store.TrySetPrimaryBinding("move_left", keyQ);

        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["move_left"] = keyEsc,
            ["move_right"] = keyE,
        });

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:81"));
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:69"));
        });
    }

    /// <summary>
    ///     验证多键模式下与默认主绑定相同的冗余覆盖不会剥离其他动作的默认次绑定，
    ///     且 <see cref="InputBindingStore.ExportOverrides" /> 与重新加载保持严格往返一致。
    /// </summary>
    [Test]
    public void ApplyOverrides_MultiBinding_DefaultPrimaryOverride_PreservesDefaultSecondariesAndRoundTrips()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyC = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:67", "C");
        var keyX = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:88", "X");
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("a", [keyA, keyX]),
            new InputActionBinding("b", [keyX]),
            new InputActionBinding("c", [keyC, keyX]),
        ]);

        var store = new InputBindingStore(defaults);
        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["b"] = keyX,
        });

        var exported = store.ExportOverrides();
        var restored = new InputBindingStore(defaults);
        restored.ApplyOverrides(exported);

        string[] expectedA = ["key:65", "key:88"];
        string[] expectedC = ["key:67", "key:88"];
        Assert.Multiple(() =>
        {
            Assert.That(exported, Is.Empty);
            Assert.That(store.GetBindings("a").Bindings.Select(static b => b.Code), Is.EqualTo(expectedA));
            Assert.That(restored.GetBindings("a").Bindings.Select(static b => b.Code), Is.EqualTo(expectedA));
            Assert.That(restored.GetBindings("b").Bindings[0].Code, Is.EqualTo("key:88"));
            Assert.That(restored.GetBindings("c").Bindings.Select(static b => b.Code), Is.EqualTo(expectedC));
        });
    }

    /// <summary>
    ///     验证多键模式下 <see cref="InputBindingStore.ApplyOverrides" /> 会剥离其他允许动作中被占用的次级绑定，防止双触发遮蔽。
    /// </summary>
    [Test]
    public void ApplyOverrides_MultiBinding_ShouldPruneShadowedSecondaryBindings()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keyLeft = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194319", "Left");

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("move_left", [keyA, keyLeft]),
                new InputActionBinding("move_right", [keyD]),
            ]));

        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["move_right"] = keyLeft,
        });

        string[] expectedMoveLeft = ["key:65"];
        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:4194319"));
            Assert.That(store.GetBindings("move_left").Bindings.Select(static b => b.Code), Is.EqualTo(expectedMoveLeft));
        });
    }

    /// <summary>验证 AllowedDeviceKinds 为 null 或空集合时放行全部设备类型，非空时仅允许白名单内的设备类型。</summary>
    [Test]
    public void AllowedDeviceKinds_Should_AllowAllWhenNullOrEmptyAndFilterWhenSpecified()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var padA = new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.GamepadButton, "joy_btn:0", "A");
        var defaults = new InputBindingSnapshot([new InputActionBinding("jump", [keyA])]);

        var nullFilter = new InputBindingStore(defaults, new InputRebindOptions { AllowedDeviceKinds = null });
        var emptyFilter = new InputBindingStore(defaults, new InputRebindOptions { AllowedDeviceKinds = [] });
        var kbOnly = new InputBindingStore(defaults, new InputRebindOptions { AllowedDeviceKinds = [InputDeviceKind.KeyboardMouse] });

        var nullResult = nullFilter.TrySetPrimaryBinding("jump", padA);
        var emptyResult = emptyFilter.TrySetPrimaryBinding("jump", padA);
        var rejectedPad = kbOnly.TrySetPrimaryBinding("jump", padA);
        var acceptedKey = kbOnly.TrySetPrimaryBinding("jump", keyQ);

        kbOnly.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["jump"] = padA,
        });

        Assert.Multiple(() =>
        {
            Assert.That(nullResult.Changed, Is.True);
            Assert.That(emptyResult.Changed, Is.True);
            Assert.That(rejectedPad.Changed, Is.False);
            Assert.That(acceptedKey.Changed, Is.True);
            Assert.That(kbOnly.GetBindings("jump").Bindings[0].Code, Is.EqualTo("key:81"));
        });
    }

    private static InputBindingStore CreateStore()
    {
        return new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "move_left",
                    [
                        new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A"),
                    ]),
                new InputActionBinding(
                    "move_right",
                    [
                        new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D"),
                    ]),
            ]));
    }
}
