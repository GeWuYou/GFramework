// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Setting;
using GFramework.Game.Storage;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using JsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     验证 <see cref="GodotInputBindingsSettings" /> 将 <see cref="InputBindingsSettings" /> 与
///     <see cref="GodotInputBindingStore" /> 接入 <see cref="SettingsModel{TRepository}" /> / <see cref="SettingsSystem" /> 的完整闭环。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotInputBindingsSettingsTests
{
    /// <summary>
    ///     验证 <see cref="GodotInputBindingsSettings.ApplyAsync" />、<see cref="GodotInputBindingsSettings.SyncFromStore" /> 与
    ///     <see cref="GodotInputBindingsSettings.Reset" /> 在受作用域保护的 <see cref="GodotInputBindingStore" /> 上完整往返。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task InputBindingsSettings_Should_RoundTripThroughSettingsSystemAndGodotInputBindingStore()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var keyD = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:68", "D");
        var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
        var keySpace = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:32", "Space");

        var initialSnapshot = new InputBindingSnapshot(
        [
            new InputActionBinding("move_left", [keyA]),
            new InputActionBinding("move_right", [keyD]),
            new InputActionBinding("ui_accept", [keySpace]),
        ]);
        var rebindOptions = new InputRebindOptions { AllowedActions = ["move_left", "move_right"] };

        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var (store, model, applicator, system) = CreateSettingsStack(storage, serializer, initialSnapshot, rebindOptions);

        var rebindResult = store.TrySetPrimaryBinding("move_left", keyQ);
        applicator.SyncFromStore();
        await system.RequestSaveAsync().ConfigureAwait(false);
        await system.FlushAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(rebindResult.Changed, Is.True);
            Assert.That(applicator.BindingStore, Is.SameAs(store));
            Assert.That(applicator.DataType, Is.EqualTo(typeof(InputBindingsSettings)));
            Assert.That(model.GetData<InputBindingsSettings>().Overrides["move_left"].Code, Is.EqualTo("key:81"));
        });

        // 在全新后端与设置模型中加载并应用，验证覆盖自动还原且不触碰非作用域内置动作。
        var (reloadedStore, reloadedModel, _, reloadedSystem) =
            CreateSettingsStack(storage, serializer, initialSnapshot, rebindOptions);

        await reloadedModel.InitializeAsync().ConfigureAwait(false);
        await reloadedSystem.ApplyAllAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(reloadedStore.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:81"));
            Assert.That(reloadedStore.GetBindings("move_right").Bindings[0].Code, Is.EqualTo("key:68"));
            Assert.That(reloadedStore.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo("key:32"));
        });

        // 通过 SettingsSystem 重置全部设置应恢复默认绑定。
        await reloadedSystem.ResetAllAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(reloadedModel.GetData<InputBindingsSettings>().Overrides, Is.Empty);
            Assert.That(reloadedStore.GetBindings("move_left").Bindings[0].Code, Is.EqualTo("key:65"));
            Assert.That(reloadedStore.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo("key:32"));
        });
    }

    /// <summary>空目标接收已占用的按键后，保存并加载不能使原拥有者重新获得该键。</summary>
    /// <returns>验证差量写入、加载与重置的任务。</returns>
    [Test]
    public async Task EmptyOwnerSurvivesSerializedSingleKeySwap()
    {
        var first = GodotInputBindingStore.LogicalKey(global::Godot.Key.A);
        var second = GodotInputBindingStore.LogicalKey(global::Godot.Key.D);
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("target", []),
            new InputActionBinding("owner", [first, second]),
        ]);
        var options = new InputRebindOptions { SingleBindingPerAction = true, AllowedActions = ["target", "owner"] };
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var (store, _, applicator, system) = CreateSettingsStack(storage, serializer, defaults, options);
        Assert.That(store.TrySetPrimaryBinding("target", first).SwappedActionName, Is.EqualTo("owner"));
        Assert.That(store.GetBindings("owner").Bindings, Is.Empty);
        applicator.SyncFromStore();
        await system.SaveAllAsync().ConfigureAwait(false);

        var (loaded, model, _, restored) = CreateSettingsStack(storage, serializer, defaults, options);
        await model.InitializeAsync().ConfigureAwait(false);
        await restored.ApplyAllAsync().ConfigureAwait(false);
        Assert.That(loaded.GetBindings("target").Bindings.Single().Code, Is.EqualTo(first.Code));
        Assert.That(loaded.GetBindings("owner").Bindings, Is.Empty);
        await restored.ResetAllAsync().ConfigureAwait(false);
        Assert.That(loaded.GetBindings("target").Bindings, Is.Empty);
        Assert.That(loaded.GetBindings("owner").Bindings, Is.EqualTo([first, second]));
    }

    private static (
        GodotInputBindingStore Store,
        SettingsModel<UnifiedSettingsDataRepository> Model,
        GodotInputBindingsSettings Applicator,
        SettingsSystem System) CreateSettingsStack(
            InMemoryStorage storage,
            JsonSerializer serializer,
            InputBindingSnapshot initialSnapshot,
            InputRebindOptions? options)
    {
        var backend = new FakeInputMapBackend(initialSnapshot);
        var store = new GodotInputBindingStore(backend, options);
        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var model = new SettingsModel<UnifiedSettingsDataRepository>(new DefaultSettingsLocationProvider(), repository);
        var applicator = new GodotInputBindingsSettings(model, store);
        model.RegisterApplicator(applicator);
        return (store, model, applicator, new SettingsSystem(model));
    }

    /// <summary>
    ///     验证预取消的 <see cref="CancellationToken" /> 在写入存储前拒绝 <see cref="GodotInputBindingsSettings.ApplyAsync" />。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task ApplyAsync_WhenCanceled_Should_ThrowOperationCanceledException()
    {
        var keyA = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:65", "A");
        var backend = new FakeInputMapBackend(new InputBindingSnapshot([new InputActionBinding("move_left", [keyA])]));
        var store = new GodotInputBindingStore(backend);
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var model = new SettingsModel<UnifiedSettingsDataRepository>(new DefaultSettingsLocationProvider(), repository);
        var applicator = new GodotInputBindingsSettings(model, store);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        var canceled = await Assert.ThrowsAsync<OperationCanceledException>(() => applicator.ApplyAsync(cts.Token))
            .ConfigureAwait(false);
        Assert.That(canceled, Is.Not.Null);
    }

    /// <summary>
    ///     测试用纯托管 <see cref="IGodotInputMapBackend" /> 实现。
    /// </summary>
    /// <param name="snapshot">默认输入快照。</param>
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

        /// <inheritdoc />
        public IReadOnlyList<string> GetActionNames() => [.. _current.Keys.Order(StringComparer.Ordinal)];

        /// <inheritdoc />
        public IReadOnlyList<InputBindingDescriptor> GetBindings(string actionName) =>
            _current.TryGetValue(actionName, out var bindings) ? [.. bindings] : Array.Empty<InputBindingDescriptor>();

        /// <inheritdoc />
        public void SetBindings(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)
        {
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
