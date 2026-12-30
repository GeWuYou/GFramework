// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;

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
