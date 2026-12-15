// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Game.Tests.Input;

/// <summary>
///     验证 <see cref="InputRebindOptions.ReservedBindings" /> 与 <see cref="InputBindingDraft" /> 事务提交/回滚语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InputBindingDraftTests
{
    /// <summary>验证 ReservedBindings 集合会阻止将保留键绑定到任意动作。</summary>
    [Test]
    public void InputBindingStore_Should_RejectBindingsListedInReservedBindings()
    {
        var keyE = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:E", "E");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:Escape", "Esc");
        var defaults = new InputBindingSnapshot([new InputActionBinding("interact", [keyE])]);

        var store = new InputBindingStore(defaults, new InputRebindOptions
        {
            ReservedBindings = [keyEsc],
        });

        var result = store.TrySetPrimaryBinding("interact", keyEsc);

        Assert.Multiple(() =>
        {
            Assert.That(result.Changed, Is.False);
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo("key:E"));
        });
    }

    /// <summary>验证草稿支持回滚与原子提交，提交时仅向父存储触发一次变更事件。</summary>
    [Test]
    public void InputBindingDraft_Should_SupportRollbackAndAtomicCommit()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:A", "A");
        var keyB = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:B", "B");
        var keyC = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:C", "C");
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("move_left", [keyA]),
            new InputActionBinding("move_right", [keyB]),
        ]);

        var store = new InputBindingStore(defaults, new InputRebindOptions { SingleBindingPerAction = true });
        var notifications = 0;
        store.BindingsChanged += (_, _) => notifications++;

        var draft = store.CreateDraft();
        Assert.That(draft.HasPendingChanges, Is.False);

        draft.TrySetPrimaryBinding("move_left", keyC);
        Assert.That(draft.HasPendingChanges, Is.True);
        Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:A"));

        draft.Rollback();
        Assert.That(draft.HasPendingChanges, Is.False);
        Assert.That(draft.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:A"));

        draft.TrySetPrimaryBinding("move_left", keyC);
        draft.TrySetPrimaryBinding("move_right", keyA);
        var committed = draft.Commit();

        Assert.Multiple(() =>
        {
            Assert.That(committed, Is.True);
            Assert.That(draft.HasPendingChanges, Is.False);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:C"));
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:A"));
        });
    }
}
