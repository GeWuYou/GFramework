// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Game.Tests.Input;

/// <summary>
///     验证 <see cref="InputRebindOptions.AreActionsMutuallyExclusive" /> 在冲突互换与次级绑定裁剪中的上下文隔离语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InputBindingStoreMutualExclusionTests
{
    /// <summary>验证非互斥上下文的两个动作可共享同一主键而不触发互换，同上下文互斥动作仍正常互换。</summary>
    [Test]
    public void TrySetPrimaryBinding_Should_HonorAreActionsMutuallyExclusivePredicate()
    {
        var keyE = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:69", "E");
        var keyF = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:70", "F");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");

        var snapshot = new InputBindingSnapshot(
        [
            new InputActionBinding("combat_attack", [keyE]),
            new InputActionBinding("combat_dodge", [keyQ]),
            new InputActionBinding("ui_confirm", [keyF]),
        ]);

        var options = new InputRebindOptions
        {
            AreActionsMutuallyExclusive = static (a, b) =>
                a.StartsWith("combat_", StringComparison.Ordinal) == b.StartsWith("combat_", StringComparison.Ordinal),
        };
        var store = new InputBindingStore(snapshot, options);

        // 非互斥上下文：ui_confirm 绑定到 E 不应剥离或互换 combat_attack 的 E。
        var crossContext = store.TrySetPrimaryBinding("ui_confirm", keyE, swapIfTaken: true);
        // 互斥上下文：combat_dodge 绑定到 E 应与 combat_attack 互换。
        var sameContext = store.TrySetPrimaryBinding("combat_dodge", keyE, swapIfTaken: true);

        Assert.Multiple(() =>
        {
            Assert.That(crossContext.Changed, Is.True);
            Assert.That(crossContext.SwappedActionName, Is.Null);
            Assert.That(store.GetBindings("ui_confirm").Bindings[0].Code, Is.EqualTo("key:69"));
            Assert.That(sameContext.Changed, Is.True);
            Assert.That(sameContext.SwappedActionName, Is.EqualTo("combat_attack"));
            Assert.That(store.GetBindings("combat_dodge").Bindings[0].Code, Is.EqualTo("key:69"));
            Assert.That(store.GetBindings("combat_attack").Bindings[0].Code, Is.EqualTo("key:81"));
        });
    }

    /// <summary>验证目标按键被多个互斥动作同时占用时，拒绝存在歧义的 1 对 N 互换而不留下半冲突状态。</summary>
    [Test]
    public void TrySetPrimaryBinding_WithMultipleConflictingOwners_Should_RejectAmbiguousSwapWithoutMutating()
    {
        var keyE = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:69", "E");
        var keyP = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:80", "P");

        var snapshot = new InputBindingSnapshot(
        [
            new InputActionBinding("ctxA_interact", [keyE]),
            new InputActionBinding("ctxB_interact", [keyE]),
            new InputActionBinding("global_pause", [keyP]),
        ]);

        var options = new InputRebindOptions
        {
            AreActionsMutuallyExclusive = static (a, b) =>
                a.StartsWith("global_", StringComparison.Ordinal) || b.StartsWith("global_", StringComparison.Ordinal),
        };
        var store = new InputBindingStore(snapshot, options);

        var result = store.TrySetPrimaryBinding("global_pause", keyE, swapIfTaken: true);

        Assert.Multiple(() =>
        {
            Assert.That(result.Changed, Is.False);
            Assert.That(result.SwappedActionName, Is.Not.Null);
            Assert.That(store.GetBindings("global_pause").Bindings[0].Code, Is.EqualTo("key:80"));
            Assert.That(store.GetBindings("ctxA_interact").Bindings[0].Code, Is.EqualTo("key:69"));
            Assert.That(store.GetBindings("ctxB_interact").Bindings[0].Code, Is.EqualTo("key:69"));
        });
    }
}
