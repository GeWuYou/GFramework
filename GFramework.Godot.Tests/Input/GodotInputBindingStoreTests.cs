// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Setting;
using GFramework.Game.Storage;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using GFramework.Godot.UI;

namespace GFramework.Godot.Tests.Input;

/// <summary>
///     验证 Godot 输入绑定存储在纯托管后端上的动作快照、导入与冲突交换语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotInputBindingStoreTests
{
    /// <summary>Checks that swapping a chord only changes the action with that exact binding.</summary>
    [Test]
    public void SetPrimaryBindingSwapsOnlyTheMatchingChord()
    {
        var chordCode = new GodotKeyboardBinding(Key.Key1, GodotKeyboardBinding.MatchMode.Logical,
            KeyModifierMask.MaskShift).ToCode();
        var chord = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, chordCode,
            "Shift+1");
        var plain = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:49", "1");
        var previous = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:80", "P");
        var store = new GodotInputBindingStore(new FakeInputMapBackend(new InputBindingSnapshot(
        [
            new InputActionBinding("plain", [plain]),
            new InputActionBinding("chord", [chord]),
            new InputActionBinding("target", [previous]),
        ])));

        store.SetPrimaryBinding("target", chord);

        Assert.That(store.GetBindings("plain").Bindings, Is.EqualTo((InputBindingDescriptor[])[plain]));
        Assert.That(store.GetBindings("chord").Bindings, Is.EqualTo((InputBindingDescriptor[])[previous]));
        Assert.That(store.GetBindings("target").Bindings, Is.EqualTo((InputBindingDescriptor[])[chord, previous]));
    }

    /// <summary>
    ///     验证导出快照会反映后端提供的框架绑定描述。
    /// </summary>
    [Test]
    public void ExportSnapshot_Should_ReturnBackendBindings()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:13",
                            "Enter"),
                    ]),
            ]));

        var store = new GodotInputBindingStore(backend);
        var snapshot = store.ExportSnapshot();
        var acceptBindings = snapshot.Actions.Single(
            action => string.Equals(action.ActionName, "ui_accept", StringComparison.Ordinal));

        Assert.That(acceptBindings.Bindings[0].Code, Is.EqualTo("key:13"));
    }

    /// <summary>
    ///     验证导入快照后会把新绑定回写到后端，并能重新导出。
    /// </summary>
    [Test]
    public void ImportSnapshot_Should_UpdateBackendBindings()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:13",
                            "Enter"),
                    ]),
            ]));

        var store = new GodotInputBindingStore(backend);
        store.ImportSnapshot(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:32",
                            "Space"),
                    ]),
            ]));

        var snapshot = store.ExportSnapshot();
        var acceptBindings = snapshot.Actions.Single(
            action => string.Equals(action.ActionName, "ui_accept", StringComparison.Ordinal));

        Assert.That(acceptBindings.Bindings[0].Code, Is.EqualTo("key:32"));
    }

    /// <summary>
    ///     验证导入快照时，会清空快照中未出现动作的后端绑定。
    /// </summary>
    [Test]
    public void ImportSnapshot_WhenActionMissingFromSnapshot_Should_ClearBackendBindings()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:13",
                            "Enter"),
                    ]),
                new InputActionBinding(
                    "ui_cancel",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:27",
                            "Escape"),
                    ]),
            ]));

        var store = new GodotInputBindingStore(backend);
        store.ImportSnapshot(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:32",
                            "Space"),
                    ]),
            ]));

        var snapshot = store.ExportSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.Actions.Single(action => string.Equals(action.ActionName, "ui_accept", StringComparison.Ordinal)).Bindings[0].Code,
                Is.EqualTo("key:32"));
            Assert.That(
                snapshot.Actions.Single(action => string.Equals(action.ActionName, "ui_cancel", StringComparison.Ordinal)).Bindings,
                Is.Empty);
        });
    }

    /// <summary>
    ///     验证从纯托管绑定设置主绑定时，会保留 `Game` 层冲突交换语义。
    /// </summary>
    [Test]
    public void SetPrimaryBinding_WhenBindingTaken_SwapsBackendBindings()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "move_left",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:65",
                            "A"),
                    ]),
                new InputActionBinding(
                    "move_right",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:68",
                            "D"),
                    ]),
            ]));

        var store = new GodotInputBindingStore(backend);
        store.SetPrimaryBinding(
            "move_left",
            new InputBindingDescriptor(
                InputDeviceKind.KeyboardMouse,
                InputBindingKind.Key,
                "key:68",
                "D"));

        var snapshot = store.ExportSnapshot();
        var moveLeft = snapshot.Actions.Single(
            action => string.Equals(action.ActionName, "move_left", StringComparison.Ordinal));
        var moveRight = snapshot.Actions.Single(
            action => string.Equals(action.ActionName, "move_right", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(moveLeft.Bindings[0].Code, Is.EqualTo("key:68"));
            Assert.That(moveRight.Bindings[0].Code, Is.EqualTo("key:65"));
        });
    }

    /// <summary>
    ///     验证冲突交换主绑定时仅向后端写回发生变化的动作，不触碰无关动作。
    /// </summary>
    [Test]
    public void SetPrimaryBinding_WhenSwapping_ShouldOnlyWriteModifiedActionsToBackend()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "move_left",
                    [new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A")]),
                new InputActionBinding(
                    "move_right",
                    [new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D")]),
                new InputActionBinding(
                    "unrelated_action",
                    [new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:32", "Space")]),
            ]));

        var store = new GodotInputBindingStore(backend);
        store.SetPrimaryBinding(
            "move_left",
            new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D"));

        Assert.That(backend.UpdatedActions, Is.EquivalentTo((string[])["move_left", "move_right"]));
    }

    /// <summary>
    ///     验证无冲突重绑主绑定时仅向后端写回目标动作本身。
    /// </summary>
    [Test]
    public void SetPrimaryBinding_WithoutConflict_ShouldOnlyWriteTargetActionToBackend()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "move_left",
                    [new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A")]),
                new InputActionBinding(
                    "unrelated_action",
                    [new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:32", "Space")]),
            ]));

        var store = new GodotInputBindingStore(backend);
        store.SetPrimaryBinding(
            "move_left",
            new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q"));

        Assert.That(backend.UpdatedActions, Is.EqualTo((string[])["move_left"]));
    }

    /// <summary>
    ///     验证 <see cref="GodotInputMapBackend" /> 非破坏性替换绑定：保留非编解码事件（如触控/手势/自定义手柄事件）与动作死区，
    ///     不擦除整表事件，且 <see cref="GodotInputMapBackend.ResetAll" /> 能恢复运行期被擦除的默认动作。
    /// </summary>
    [Test]
    public void GodotInputMapBackend_ShouldPreserveNonCodecEventsAndDeadzone_AndRestoreErasedDefaultsOnResetAll()
    {
        var nativeMap = new FakeNativeInputMap();
        var keyJump = GodotInputBindingStore.LogicalKey(Key.Space);
        var keyAltJump = GodotInputBindingStore.LogicalKey(Key.J);
        var nonCodecTouch = new FakeNativeEvent(CodecBinding: null, Tag: "touch-jump-button");
        var nonCodecJoySpecial = new FakeNativeEvent(CodecBinding: null, Tag: "raw-joypad-special");

        nativeMap.SeedAction("jump", deadzone: 0.45f, [new FakeNativeEvent(keyJump, "key-space"), nonCodecTouch, nonCodecJoySpecial]);
        nativeMap.SeedAction("dash", deadzone: 0.35f, [new FakeNativeEvent(GodotInputBindingStore.LogicalKey(Key.Shift), "key-shift")]);

        var backend = GodotInputMapBackend.CreateForTesting(nativeMap);

        // 替换 jump 的编解码绑定时必须保留非编解码事件与原死区。
        backend.SetBindings("jump", [keyAltJump]);

        Assert.Multiple(() =>
        {
            Assert.That(nativeMap.ActionGetDeadzone("jump"), Is.EqualTo(0.45f));
            Assert.That(nativeMap.ActionGetEvents("jump").Select(static e => e.Tag), Does.Contain("touch-jump-button"));
            Assert.That(nativeMap.ActionGetEvents("jump").Select(static e => e.Tag), Does.Contain("raw-joypad-special"));
            Assert.That(backend.GetBindings("jump").Select(static b => b.Code), Is.EqualTo((string[])[keyAltJump.Code]));
        });

        // 运行期擦除默认动作 dash 并新增临时动作 temp_action，ResetAll 应恢复 dash（含死区与原键位）并删除 temp_action。
        nativeMap.EraseAction("dash");
        nativeMap.AddAction("temp_action", 0.2f);
        nativeMap.ActionSetDeadzone("jump", 0.9f);

        backend.ResetAll();

        Assert.Multiple(() =>
        {
            Assert.That(nativeMap.HasAction("dash"), Is.True);
            Assert.That(nativeMap.ActionGetDeadzone("dash"), Is.EqualTo(0.35f));
            Assert.That(backend.GetBindings("dash").Select(static b => b.Code), Is.EqualTo((string[])[GodotInputBindingStore.LogicalKey(Key.Shift).Code]));
            Assert.That(nativeMap.HasAction("temp_action"), Is.False);
            Assert.That(nativeMap.ActionGetDeadzone("jump"), Is.EqualTo(0.45f));
            Assert.That(nativeMap.ActionGetEvents("jump").Select(static e => e.Tag), Does.Contain("touch-jump-button"));
            Assert.That(nativeMap.ActionGetEvents("jump").Select(static e => e.Tag), Does.Contain("raw-joypad-special"));
            Assert.That(backend.GetBindings("jump").Select(static b => b.Code), Is.EqualTo((string[])[keyJump.Code]));
        });
    }

    private sealed record FakeNativeEvent(InputBindingDescriptor? CodecBinding, string Tag);

    private sealed class FakeNativeInputMap : GodotInputMapBackend.INativeInputMap<FakeNativeEvent>
    {
        private sealed class ActionState(float deadzone, List<FakeNativeEvent> events)
        {
            /// <summary>获取或设置动作死区值。</summary>
            public float Deadzone { get; set; } = deadzone;

            /// <summary>获取动作绑定的模拟事件列表。</summary>
            public List<FakeNativeEvent> Events { get; } = events;
        }

        private readonly Dictionary<string, ActionState> _actions = new(StringComparer.Ordinal);

        /// <summary>预置带死区与事件集合的测试动作。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <param name="deadzone">动作死区。</param>
        /// <param name="events">初始事件列表。</param>
        public void SeedAction(string actionName, float deadzone, IEnumerable<FakeNativeEvent> events) =>
            _actions[actionName] = new ActionState(deadzone, [.. events]);

        /// <inheritdoc />
        public IReadOnlyList<string> GetActions() => [.. _actions.Keys];

        /// <inheritdoc />
        public bool HasAction(string actionName) => _actions.ContainsKey(actionName);

        /// <inheritdoc />
        public void AddAction(string actionName, float deadzone = 0.2f) =>
            _actions[actionName] = new ActionState(deadzone, []);

        /// <inheritdoc />
        public void EraseAction(string actionName) => _actions.Remove(actionName);

        /// <inheritdoc />
        public float ActionGetDeadzone(string actionName) => _actions[actionName].Deadzone;

        /// <inheritdoc />
        public void ActionSetDeadzone(string actionName, float deadzone) => _actions[actionName].Deadzone = deadzone;

        /// <inheritdoc />
        public IReadOnlyList<FakeNativeEvent> ActionGetEvents(string actionName) => [.. _actions[actionName].Events];

        /// <inheritdoc />
        public void ActionEraseEvent(string actionName, FakeNativeEvent inputEvent) =>
            _actions[actionName].Events.Remove(inputEvent);

        /// <inheritdoc />
        public void ActionAddEvent(string actionName, FakeNativeEvent inputEvent) =>
            _actions[actionName].Events.Add(inputEvent);

        /// <inheritdoc />
        public bool TryCreateBinding(FakeNativeEvent inputEvent, out InputBindingDescriptor binding)
        {
            if (inputEvent.CodecBinding is not null)
            {
                binding = inputEvent.CodecBinding;
                return true;
            }

            binding = null!;
            return false;
        }

        /// <inheritdoc />
        public FakeNativeEvent CreateInputEvent(InputBindingDescriptor binding) =>
            new(binding, $"codec:{binding.Code}");
    }

    /// <summary>
    ///     验证重置全部绑定时，会移除运行时新增且默认快照中不存在的动作。
    /// </summary>
    [Test]
    public void ResetAll_WhenRuntimeActionIsNotInDefaults_Should_RemoveAction()
    {
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:13",
                            "Enter"),
                    ]),
            ]));

        var store = new GodotInputBindingStore(backend);
        store.ImportSnapshot(
            new InputBindingSnapshot(
            [
                new InputActionBinding(
                    "ui_accept",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:13",
                            "Enter"),
                    ]),
                new InputActionBinding(
                    "debug_toggle",
                    [
                        new InputBindingDescriptor(
                            InputDeviceKind.KeyboardMouse,
                            InputBindingKind.Key,
                            "key:192",
                            "QuoteLeft"),
                    ]),
            ]));

        store.ResetAll();

        var snapshot = store.ExportSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(
                snapshot.Actions.Any(action => string.Equals(action.ActionName, "ui_accept", StringComparison.Ordinal)),
                Is.True);
            Assert.That(
                snapshot.Actions.Any(action => string.Equals(action.ActionName, "debug_toggle", StringComparison.Ordinal)),
                Is.False);
        });
    }

    /// <summary>
    ///     验证受作用域与保留键保护的 <see cref="GodotInputBindingStore" /> 仅增量回写变更动作，并仅在真实变更时触发 <see cref="GodotInputBindingStore.BindingsChanged" />。
    /// </summary>
    [Test]
    public void ScopedRebind_Merge_And_Overrides_Should_WriteMinimalChangesAndRaiseEventsOnlyOnMutation()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keySpace = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:32", "Space");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194305", "Escape");

        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot(
            [
                new InputActionBinding("move_left", [keyA]),
                new InputActionBinding("move_right", [keyD]),
                new InputActionBinding("ui_accept", [keySpace]),
            ]));
        var store = new GodotInputBindingStore(
            backend,
            new InputRebindOptions
            {
                AllowedActions = ["move_left", "move_right"],
                IsReserved = static b => string.Equals(b.Code, "key:4194305", StringComparison.Ordinal),
            });

        var eventCount = 0;
        store.BindingsChanged += (_, _) => eventCount++;

        // Read-only queries must not fire BindingsChanged even though they sync from backend.
        _ = store.GetBindings("move_left");
        _ = store.ExportSnapshot();
        var rejected = store.TrySetPrimaryBinding("move_left", keyEsc);

        var applied = store.TrySetPrimaryBinding("move_left", keyQ);
        var exportedOverrides = store.ExportOverrides();
        store.ResetAll();
        store.ApplyOverrides(exportedOverrides);
        store.MergeSnapshot(new InputBindingSnapshot([new InputActionBinding("move_right", [keyA])]));

        Assert.Multiple(() =>
        {
            Assert.That(rejected.Changed, Is.False);
            Assert.That(applied.Changed, Is.True);
            Assert.That(exportedOverrides.Count, Is.EqualTo(1));
            Assert.That(exportedOverrides["move_left"].Code, Is.EqualTo("key:81"));
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:81"));
            Assert.That(store.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo("key:32"));
            Assert.That(backend.UpdatedActions, Does.Not.Contain("ui_accept"));
            Assert.That(eventCount, Is.EqualTo(4));
        });
    }

    /// <summary>
    ///     验证通过 <see cref="GodotInputBindingStore.MergeSnapshot" /> 临时新增的运行时动作，
    ///     在 <see cref="GodotInputBindingStore.ApplyOverrides" /> 恢复默认时也会从底层后端一并清理，不再回流复活。
    /// </summary>
    [Test]
    public void ApplyOverrides_WhenRuntimeMergedActionRemoved_Should_ResetRemovedActionInBackend()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyF9 = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194340", "F9");
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot([new InputActionBinding("move_left", [keyA])]));
        var store = new GodotInputBindingStore(backend);

        store.MergeSnapshot(new InputBindingSnapshot([new InputActionBinding("runtime_temp", [keyF9])]));
        Assert.That(store.GetBindings("runtime_temp").Bindings, Has.Count.EqualTo(1));

        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal));

        var snapshot = store.ExportSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Actions.Any(a => string.Equals(a.ActionName, "runtime_temp", StringComparison.Ordinal)), Is.False);
            Assert.That(backend.GetBindings("runtime_temp"), Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotInputBindingStore.ApplyOverrides" /> 遇到保留键时保持现有自定义绑定不变，
    ///     不回写后端也不触发 <see cref="GodotInputBindingStore.BindingsChanged" />。
    /// </summary>
    [Test]
    public void ApplyOverrides_WhenReservedKeyPresent_Should_PreserveCustomBindingWithoutBackendWrite()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keyEsc = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194305", "Escape");

        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot([new InputActionBinding("move_left", [keyA])]));
        var store = new GodotInputBindingStore(
            backend,
            new InputRebindOptions
            {
                AllowedActions = ["move_left"],
                IsReserved = static b => string.Equals(b.Code, "key:4194305", StringComparison.Ordinal),
            });

        _ = store.TrySetPrimaryBinding("move_left", keyQ);
        var writesBefore = backend.UpdatedActions.Count;
        var eventsAfterRebind = 0;
        store.BindingsChanged += (_, _) => eventsAfterRebind++;

        store.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["move_left"] = keyEsc,
        });

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:81"));
            Assert.That(backend.GetBindings("move_left")[0].Code, Is.EqualTo("key:81"));
            Assert.That(backend.UpdatedActions.Count, Is.EqualTo(writesBefore));
            Assert.That(eventsAfterRebind, Is.Zero);
        });
    }

    /// <summary>
    ///     验证单动作查询 <see cref="GodotInputBindingStore.GetBindings" /> 直接按动作名读取后端，不触发全表 <c>GetActionNames</c> 扫描。
    /// </summary>
    [Test]
    public void GetBindings_Should_QuerySingleActionWithoutScanningAllActions()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var backend = new FakeInputMapBackend(
            new InputBindingSnapshot([new InputActionBinding("move_left", [keyA])]));
        var store = new GodotInputBindingStore(backend);
        var scansAfterCtor = backend.GetActionNamesCalls;

        var binding = store.GetBindings("move_left");

        Assert.Multiple(() =>
        {
            Assert.That(binding.Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(backend.GetActionNamesCalls, Is.EqualTo(scansAfterCtor));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotInputBindingStore.PhysicalKey" />、<see cref="GodotInputBindingStore.TryGetPhysicalKey(InputBindingDescriptor?, out Key)" />
    ///     与 <see cref="GodotInputBindingStore.TryGetKey" /> 的构造、解析与非法键值拒绝契约。
    /// </summary>
    [Test]
    public void PhysicalKeyHelpers_Should_RoundTripAndRejectInvalidValues()
    {
        var physicalQ = GodotInputBindingStore.PhysicalKey(Key.Q);
        var physicalLeftShift = GodotInputBindingStore.PhysicalKey(Key.Shift, KeyLocation.Left);
        var logicalE = GodotInputBindingStore.LogicalKey(Key.E);

        Assert.Multiple(() =>
        {
            Assert.That(GodotInputBindingStore.TryGetPhysicalKey(physicalQ, out var qKey, out var qLoc), Is.True);
            Assert.That(qKey, Is.EqualTo(Key.Q));
            Assert.That(qLoc, Is.EqualTo(KeyLocation.Unspecified));
            Assert.That(GodotInputBindingStore.TryGetLogicalKey(physicalQ, out _), Is.False);
            Assert.That(GodotInputBindingStore.TryGetKey(physicalQ, out var anyQ), Is.True);
            Assert.That(anyQ, Is.EqualTo(Key.Q));

            Assert.That(GodotInputBindingStore.TryGetPhysicalKey(physicalLeftShift, out var shiftKey, out var shiftLoc), Is.True);
            Assert.That(shiftKey, Is.EqualTo(Key.Shift));
            Assert.That(shiftLoc, Is.EqualTo(KeyLocation.Left));
            Assert.That(GodotInputBindingStore.TryGetKey(physicalLeftShift, out _), Is.False);

            Assert.That(GodotInputBindingStore.TryGetPhysicalKey(logicalE, out _), Is.False);
            Assert.That(GodotInputBindingStore.TryGetKey(logicalE, out var anyE), Is.True);
            Assert.That(anyE, Is.EqualTo(Key.E));

            Assert.Throws<ArgumentOutOfRangeException>(() => GodotInputBindingStore.PhysicalKey(Key.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => GodotInputBindingStore.PhysicalKey(Key.Unknown));
            Assert.Throws<ArgumentOutOfRangeException>(() => GodotInputBindingStore.PhysicalKey(Key.Q, (KeyLocation)999));
        });
    }

    /// <summary>
    ///     验证启用 <see cref="GodotInputRebindOptions.AppendPhysicalKeyFallbackForLogicalKeys" /> 时：
    ///     读取自动折叠逻辑键伴生纯物理键、保留独立物理键与带位置物理键，且 <see cref="GodotInputBindingStore.EnsurePhysicalKeyFallbacks" /> 幂等补齐默认动作。
    /// </summary>
    [Test]
    public void PhysicalKeyFallbackMode_Should_FoldOnReadPreserveExplicitPhysicalAndEnsureIdempotently()
    {
        var nativeMap = new FakeNativeInputMap();
        var logicalQ = GodotInputBindingStore.LogicalKey(Key.Q);
        var physicalQ = GodotInputBindingStore.PhysicalKey(Key.Q);
        var logicalW = GodotInputBindingStore.LogicalKey(Key.W);
        var physicalE = GodotInputBindingStore.PhysicalKey(Key.E);
        var physicalLeftShift = GodotInputBindingStore.PhysicalKey(Key.Shift, KeyLocation.Left);
        var nonCodecEvent = new FakeNativeEvent(CodecBinding: null, Tag: "touch-button");

        nativeMap.SeedAction("action_paired", 0.25f, [new FakeNativeEvent(logicalQ, "log-q"), new FakeNativeEvent(physicalQ, "phys-q")]);
        nativeMap.SeedAction("action_default_only", 0.40f, [new FakeNativeEvent(logicalW, "log-w"), nonCodecEvent]);
        nativeMap.SeedAction("action_physical_only", 0.20f, [new FakeNativeEvent(physicalE, "phys-e"), new FakeNativeEvent(physicalLeftShift, "phys-lshift")]);
        nativeMap.SeedAction("ui_accept", 0.20f, [new FakeNativeEvent(GodotInputBindingStore.LogicalKey(Key.Enter), "log-enter")]);

        var options = new GodotInputRebindOptions
        {
            AllowedActions = ["action_paired", "action_default_only", "action_physical_only"],
            SingleBindingPerAction = true,
            AppendPhysicalKeyFallbackForLogicalKeys = true,
        };
        var store = new GodotInputBindingStore(GodotInputMapBackend.CreateForTesting(nativeMap, appendPhysicalKeyFallback: true), options);

        var bindingChangedCount = 0;
        store.BindingsChanged += (_, _) => bindingChangedCount++;

        using var labelCache = new GodotInputActionLabelCache(store);
        var ensuredFirst = store.EnsurePhysicalKeyFallbacks();
        var ensuredSecond = store.EnsurePhysicalKeyFallbacks();

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("action_paired").Bindings, Has.Count.EqualTo(1));
            Assert.That(store.GetBindings("action_paired").Bindings[0].Code, Is.EqualTo(logicalQ.Code));
            Assert.That(labelCache.GetAllLabels("action_paired"), Is.EqualTo((string[])["Q"]));
            Assert.That(store.GetBindings("action_physical_only").Bindings.Select(static b => b.Code), Is.EqualTo((string[])[physicalE.Code, physicalLeftShift.Code]));

            Assert.That(ensuredFirst, Is.EqualTo(1));
            Assert.That(ensuredSecond, Is.Zero);
            Assert.That(bindingChangedCount, Is.Zero);
            Assert.That(nativeMap.ActionGetDeadzone("action_default_only"), Is.EqualTo(0.40f));
            Assert.That(nativeMap.ActionGetEvents("action_default_only").Select(static e => e.Tag), Does.Contain("touch-button"));
            Assert.That(nativeMap.ActionGetEvents("action_default_only").Select(static e => e.CodecBinding?.Code), Does.Contain(GodotInputBindingStore.PhysicalKey(Key.W).Code));
            Assert.That(nativeMap.ActionGetEvents("ui_accept"), Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证启用物理键兜底模式后重绑修饰组合键、防重复展开以及 <see cref="GodotInputBindingStore.ResetAction" /> 恢复默认逻辑+物理对的完整闭环。
    /// </summary>
    [Test]
    public void PhysicalKeyFallbackMode_Should_RebindChordsDeduplicateAndRestoreOnReset()
    {
        var nativeMap = new FakeNativeInputMap();
        var logicalQ = GodotInputBindingStore.LogicalKey(Key.Q);
        var physicalQ = GodotInputBindingStore.PhysicalKey(Key.Q);
        var logicalCtrlRCode = new GodotKeyboardBinding(Key.R, GodotKeyboardBinding.MatchMode.Logical, KeyModifierMask.MaskCtrl).ToCode();
        var logicalCtrlR = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, logicalCtrlRCode, "Ctrl+R");
        var physicalCtrlRCode = new GodotKeyboardBinding(Key.R, GodotKeyboardBinding.MatchMode.Physical, KeyModifierMask.MaskCtrl).ToCode();

        nativeMap.SeedAction("action_paired", 0.25f, [new FakeNativeEvent(logicalQ, "log-q"), new FakeNativeEvent(physicalQ, "phys-q")]);
        var options = new GodotInputRebindOptions
        {
            AllowedActions = ["action_paired"],
            SingleBindingPerAction = true,
            AppendPhysicalKeyFallbackForLogicalKeys = true,
        };
        var store = new GodotInputBindingStore(GodotInputMapBackend.CreateForTesting(nativeMap, appendPhysicalKeyFallback: true), options);

        var rebindResult = store.TrySetPrimaryBinding("action_paired", logicalCtrlR);
        var rawPairedCodes = nativeMap.ActionGetEvents("action_paired").Select(static e => e.CodecBinding?.Code).ToArray();
        var expandedNoDup = GodotInputMapBackend.ExpandBindingsWithPhysicalFallback([logicalQ, physicalQ]);
        var overridesAfterRebind = store.ExportOverrides();
        store.ResetAction("action_paired");
        var resetCodes = nativeMap.ActionGetEvents("action_paired").Select(static e => e.CodecBinding?.Code).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(rebindResult.Changed, Is.True);
            Assert.That(rawPairedCodes, Is.EqualTo((string?[])[logicalCtrlRCode, physicalCtrlRCode]));
            Assert.That(overridesAfterRebind.Keys, Is.EqualTo((string[])["action_paired"]));
            Assert.That(expandedNoDup, Has.Count.EqualTo(2));
            Assert.That(resetCodes, Is.EqualTo((string?[])[logicalQ.Code, physicalQ.Code]));
        });
    }

    /// <summary>
    ///     验证启用物理键兜底模式后，逻辑键与互斥动作已占用的纯物理键（及反向场景）均参与冲突拒绝与自动互换，
    ///     且草稿事务与非互斥上下文共享语义一致。
    /// </summary>
    [Test]
    public void PhysicalKeyFallbackMode_Should_DetectAndSwapLogicalVersusPhysicalConflicts()
    {
        var nativeMap = new FakeNativeInputMap();
        var logicalQ = GodotInputBindingStore.LogicalKey(Key.Q);
        var physicalQ = GodotInputBindingStore.PhysicalKey(Key.Q);
        var logicalE = GodotInputBindingStore.LogicalKey(Key.E);
        var physicalE = GodotInputBindingStore.PhysicalKey(Key.E);

        nativeMap.SeedAction("phys_owner", 0.2f, [new FakeNativeEvent(physicalQ, "phys-q")]);
        nativeMap.SeedAction("target", 0.2f, [new FakeNativeEvent(logicalE, "log-e"), new FakeNativeEvent(physicalE, "phys-e")]);
        var options = new GodotInputRebindOptions
        {
            AllowedActions = ["phys_owner", "target"],
            SingleBindingPerAction = true,
            AppendPhysicalKeyFallbackForLogicalKeys = true,
        };
        var store = new GodotInputBindingStore(GodotInputMapBackend.CreateForTesting(nativeMap, appendPhysicalKeyFallback: true), options);

        var rejected = store.TrySetPrimaryBinding("target", logicalQ, swapIfTaken: false);
        var draft = store.CreateDraft();
        var draftRejected = draft.TrySetPrimaryBinding("target", logicalQ, swapIfTaken: false);
        var swapped = store.TrySetPrimaryBinding("target", logicalQ, swapIfTaken: true);
        var reverseRejected = store.RebindWithConflictSwap("phys_owner", physicalQ, slotIndex: 0, swapIfTaken: false);
        var reverseSwapped = store.RebindWithConflictSwap("phys_owner", physicalQ, slotIndex: 0, swapIfTaken: true);

        Assert.Multiple(() =>
        {
            Assert.That(rejected.Changed, Is.False);
            Assert.That(rejected.SwappedActionName, Is.EqualTo("phys_owner"));
            Assert.That(draftRejected.Changed, Is.False);
            Assert.That(draftRejected.SwappedActionName, Is.EqualTo("phys_owner"));

            Assert.That(swapped.Changed, Is.True);
            Assert.That(swapped.SwappedActionName, Is.EqualTo("phys_owner"));
            Assert.That(reverseRejected.Changed, Is.False);
            Assert.That(reverseRejected.SwappedActionName, Is.EqualTo("target"));

            Assert.That(reverseSwapped.Changed, Is.True);
            Assert.That(reverseSwapped.SwappedActionName, Is.EqualTo("target"));
            Assert.That(store.GetBindings("phys_owner").Bindings[0].Code, Is.EqualTo(physicalQ.Code));
            Assert.That(store.GetBindings("target").Bindings[0].Code, Is.EqualTo(logicalE.Code));
            Assert.That(nativeMap.ActionGetEvents("target").Select(static e => e.CodecBinding?.Code), Does.Not.Contain(physicalQ.Code));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotInputBindingStore.EnsurePhysicalKeyFallbacks" /> 跳过已被互斥动作显式占用的纯物理键，
    ///     同时允许非互斥输入上下文共享同一物理键兜底。
    /// </summary>
    [Test]
    public void PhysicalKeyFallbackMode_Should_RespectMutuallyExclusiveOwnersInEnsureAndRebind()
    {
        var nativeMap = new FakeNativeInputMap();
        var logicalQ = GodotInputBindingStore.LogicalKey(Key.Q);
        var physicalQ = GodotInputBindingStore.PhysicalKey(Key.Q);
        var logicalE = GodotInputBindingStore.LogicalKey(Key.E);

        nativeMap.SeedAction("combat_phys_q", 0.2f, [new FakeNativeEvent(physicalQ, "phys-q")]);
        nativeMap.SeedAction("combat_log_q", 0.2f, [new FakeNativeEvent(logicalQ, "log-q")]);
        nativeMap.SeedAction("menu_log_q", 0.2f, [new FakeNativeEvent(logicalE, "log-e")]);

        var options = new GodotInputRebindOptions
        {
            AllowedActions = ["combat_phys_q", "combat_log_q", "menu_log_q"],
            SingleBindingPerAction = true,
            AppendPhysicalKeyFallbackForLogicalKeys = true,
            AreActionsMutuallyExclusive = static (a, b) =>
                a.StartsWith("combat_", StringComparison.Ordinal) == b.StartsWith("combat_", StringComparison.Ordinal),
        };
        var store = new GodotInputBindingStore(GodotInputMapBackend.CreateForTesting(nativeMap, appendPhysicalKeyFallback: true), options);

        var ensured = store.EnsurePhysicalKeyFallbacks();
        var menuRebind = store.TrySetPrimaryBinding("menu_log_q", logicalQ, swapIfTaken: false);

        Assert.Multiple(() =>
        {
            // combat_log_q 的物理 Q 被互斥的 combat_phys_q 显式占用，不得静默注入；menu_log_q 原本绑定 E 会补齐 physicalE。
            Assert.That(ensured, Is.EqualTo(1));
            Assert.That(nativeMap.ActionGetEvents("combat_log_q").Select(static e => e.CodecBinding?.Code), Is.EqualTo((string?[])[logicalQ.Code]));
            Assert.That(menuRebind.Changed, Is.True);
            Assert.That(menuRebind.SwappedActionName, Is.Null);
            Assert.That(nativeMap.ActionGetEvents("menu_log_q").Select(static e => e.CodecBinding?.Code), Does.Contain(physicalQ.Code));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotInputBindingsSettings.ApplyAsync" /> 在启用 <see cref="ScopedInputBindingsApplicatorOptions" /> 且
    ///     存储自身 <c>AllowedActions == null</c> 时遵守应用器作用域（保护 <c>ui_*</c> 不被补齐），
    ///     同时验证多槽位模式下从逻辑键切换为显式物理键时不会残留被折叠的旧逻辑键。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task ScopedSettingsApplyAndMultiSlotPhysicalRebind_Should_PreserveScopeAndPhysicalIdentity()
    {
        var nativeMap = new FakeNativeInputMap();
        var logicalF5 = GodotInputBindingStore.LogicalKey(Key.F5);
        var logicalEnter = GodotInputBindingStore.LogicalKey(Key.Enter);
        var logicalQ = GodotInputBindingStore.LogicalKey(Key.Q);
        var physicalQ = GodotInputBindingStore.PhysicalKey(Key.Q);

        nativeMap.SeedAction("quick_save", 0.2f, [new FakeNativeEvent(logicalF5, "log-f5")]);
        nativeMap.SeedAction("ui_accept", 0.2f, [new FakeNativeEvent(logicalEnter, "log-enter")]);
        nativeMap.SeedAction("cast_skill", 0.2f, [new FakeNativeEvent(logicalQ, "log-q"), new FakeNativeEvent(physicalQ, "phys-q")]);

        var options = new GodotInputRebindOptions
        {
            AllowedActions = null,
            SingleBindingPerAction = false,
            AppendPhysicalKeyFallbackForLogicalKeys = true,
        };
        var store = new GodotInputBindingStore(GodotInputMapBackend.CreateForTesting(nativeMap, appendPhysicalKeyFallback: true), options);
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var repository = new UnifiedSettingsDataRepository(
            new InMemoryStorage(serializer),
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var model = new SettingsModel<UnifiedSettingsDataRepository>(new DefaultSettingsLocationProvider(), repository);
        var settings = new GodotInputBindingsSettings(model, store, new ScopedInputBindingsApplicatorOptions());

        await settings.ApplyAsync().ConfigureAwait(false);
        var switchToPhysical = store.TrySetPrimaryBinding("cast_skill", physicalQ);

        Assert.Multiple(() =>
        {
            Assert.That(nativeMap.ActionGetEvents("quick_save").Select(static e => e.CodecBinding?.Code), Does.Contain(GodotInputBindingStore.PhysicalKey(Key.F5).Code));
            Assert.That(nativeMap.ActionGetEvents("ui_accept").Select(static e => e.CodecBinding?.Code), Is.EqualTo((string?[])[logicalEnter.Code]));
            Assert.That(switchToPhysical.Changed, Is.True);
            Assert.That(store.GetBindings("cast_skill").Bindings.Select(static b => b.Code), Is.EqualTo((string[])[physicalQ.Code]));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotInputBindingsSettings.ApplyAsync" /> 在覆盖表为空时也能通过
    ///     <see cref="GodotInputBindingStore.EnsurePhysicalKeyFallbacks" /> 为默认逻辑键补齐物理键兜底，
    ///     并验证 <see cref="GodotImeKeyHelper.ShouldDeactivateWindowIme" /> 与 <see cref="GodotFocusHelper.ShouldDeactivateImeForFocusTarget" />。
    /// </summary>
    [Test]
    public async Task SettingsApplyAndImeHygieneHelpers_Should_EnsureFallbacksAndGuardHeadless()
    {
        var nativeMap = new FakeNativeInputMap();
        nativeMap.SeedAction("quick_save", 0.2f, [new FakeNativeEvent(GodotInputBindingStore.LogicalKey(Key.F5), "log-f5")]);

        var options = new GodotInputRebindOptions
        {
            AllowedActions = ["quick_save"],
            AppendPhysicalKeyFallbackForLogicalKeys = true,
        };
        var backend = GodotInputMapBackend.CreateForTesting(nativeMap, appendPhysicalKeyFallback: true);
        var store = new GodotInputBindingStore(backend, options);
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var model = new SettingsModel<UnifiedSettingsDataRepository>(new DefaultSettingsLocationProvider(), repository);
        var settings = new GodotInputBindingsSettings(model, store);

        await settings.ApplyAsync().ConfigureAwait(false);

        var codes = nativeMap.ActionGetEvents("quick_save").Select(static e => e.CodecBinding?.Code).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(codes, Does.Contain(GodotInputBindingStore.LogicalKey(Key.F5).Code));
            Assert.That(codes, Does.Contain(GodotInputBindingStore.PhysicalKey(Key.F5).Code));

            Assert.That(GodotImeKeyHelper.ShouldDeactivateWindowIme(displayServerName: null), Is.False);
            Assert.That(GodotImeKeyHelper.ShouldDeactivateWindowIme("   "), Is.False);
            Assert.That(GodotImeKeyHelper.ShouldDeactivateWindowIme("headless"), Is.False);
            Assert.That(GodotImeKeyHelper.ShouldDeactivateWindowIme("Headless"), Is.False);
            Assert.That(GodotImeKeyHelper.ShouldDeactivateWindowIme("x11"), Is.True);
            Assert.That(GodotImeKeyHelper.ShouldDeactivateWindowIme("Windows"), Is.True);

            Assert.That(GodotFocusHelper.ShouldDeactivateImeForFocusTarget(isTextInputControl: true), Is.False);
            Assert.That(GodotFocusHelper.ShouldDeactivateImeForFocusTarget(isTextInputControl: false), Is.True);
        });
    }

    /// <summary>
    ///     测试用的纯托管 InputMap 后端。
    /// </summary>
    /// <remarks>
    ///     初始化测试后端。
    /// </remarks>
    /// <param name="snapshot">初始快照。</param>
    private sealed class FakeInputMapBackend(InputBindingSnapshot snapshot) : IGodotInputMapBackend
    {
        private readonly Dictionary<string, List<InputBindingDescriptor>> _defaults = snapshot.Actions.ToDictionary(
                static action => action.ActionName,
                static action => action.Bindings.ToList(),
                StringComparer.Ordinal);
        private readonly Dictionary<string, List<InputBindingDescriptor>> _current = snapshot.Actions.ToDictionary(
                static action => action.ActionName,
                static action => action.Bindings.ToList(),
                StringComparer.Ordinal);

        /// <summary>
        ///     获取调用过 <see cref="GetActionNames" /> 的次数。
        /// </summary>
        public int GetActionNamesCalls
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetActionNames()
        {
            GetActionNamesCalls++;
            return [.. _current.Keys.Order(StringComparer.Ordinal)];
        }

        /// <inheritdoc />
        public IReadOnlyList<InputBindingDescriptor> GetBindings(string actionName)
        {
            return _current.TryGetValue(actionName, out var bindings) ? [.. bindings] : Array.Empty<InputBindingDescriptor>();
        }

        private readonly List<string> _updatedActions = [];

        /// <summary>
        ///     获取调用过 <see cref="SetBindings" /> 的动作名称记录。
        /// </summary>
        public List<string> UpdatedActions => _updatedActions;

        /// <inheritdoc />
        public void SetBindings(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)
        {
            _updatedActions.Add(actionName);
            _current[actionName] = [.. bindings];
        }

        /// <inheritdoc />
        public void ResetAction(string actionName)
        {
            if (_defaults.TryGetValue(actionName, out var bindings))
            {
                _current[actionName] = [.. bindings];
                return;
            }

            _current.Remove(actionName);
        }

        /// <inheritdoc />
        public void ResetAll()
        {
            _current.Clear();
            foreach (var pair in _defaults)
            {
                _current[pair.Key] = [.. pair.Value];
            }
        }
    }
}
