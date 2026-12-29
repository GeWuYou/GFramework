// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Storage;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using Godot;

namespace GFramework.Godot.Tests.Setting;

/// <summary>Godot 设置工厂与旧值适配边界测试（合并写盘与关闭生命周期已并入 <c>SettingsModel</c> 并在 <c>GFramework.Game.Tests</c> 中覆盖）。</summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSettingsRuntimeTests
{
    /// <summary>验证 <see cref="GodotSettings.CreateModel" /> 返回可异步释放的设置模型并完成初始化、合并写盘与关闭清理。</summary>
    /// <returns>验证完成后的任务。</returns>
    [Test]
    public async Task CreateModel_RoundTripsSaveAndDisposesCleanly()
    {
        var serializer = GodotTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        await using var model = GodotSettings.CreateModel(
            storage,
            serializer,
            "user://settings.json",
            new InlineGameDispatcher());

        var audio = model.GetData<AudioSettings>();
        await model.InitializeAsync().ConfigureAwait(false);
        Assert.That(model.IsAcceptingChanges, Is.True);

        audio.MasterVolume = 0.65f;
        await model.RequestSaveAsync().ConfigureAwait(false);
        await model.StopAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(model.IsAcceptingChanges, Is.False);
            Assert.That(storage.TryGetSnapshot("user://settings.json", out _), Is.True);
        });
    }

    /// <summary>旧格式只接受可无损往返的逻辑键，显示数据也保持同一实例。</summary>
    [Test]
    public void AdaptsLegacyValuesWithoutEngine()
    {
        var descriptor = GodotInputBindingStore.LogicalKey(Key.A);
        Assert.That(GodotInputBindingStore.TryGetLogicalKey(descriptor, out var key), Is.True);
        Assert.That(key, Is.EqualTo(Key.A));
        Assert.Throws<ArgumentOutOfRangeException>(() => GodotInputBindingStore.LogicalKey(Key.None));
        foreach (var code in new[] { "invalid", "key:65:1:0:0", "key:0" })
        {
            var invalid = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, code, "A");
            Assert.That(GodotInputBindingStore.TryGetLogicalKey(invalid, out _), Is.False);
        }

        var graphics = new GraphicsSettings { Fullscreen = true };
        var adapter = GodotGraphicsSettings.ForData(graphics);
        Assert.That(adapter.Data, Is.SameAs(graphics));
        adapter.Reset();
        Assert.That(graphics.Fullscreen, Is.EqualTo(new GraphicsSettings().Fullscreen));
    }
}
