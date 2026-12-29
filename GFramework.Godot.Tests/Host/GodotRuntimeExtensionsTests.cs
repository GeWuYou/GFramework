// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Localization;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
using GFramework.Godot.Host;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using GFramework.Godot.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace GFramework.Godot.Tests.Host;

/// <summary>通过公开组合根检查容器解析、转场和重复装配，所有宿主对象均由测试借出。</summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotRuntimeExtensionsTests
{
    /// <summary>未配置帷幕时仍可独立解析调度器、页面和场景。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task RegistersRuntimeWithoutTransition()
    {
        var services = new ServiceCollection();
        var dispatcher = new InlineGameDispatcher();
        var configured = services.AddGodotGameRuntime(dispatcher, new UiRegistry(), Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>());
        Assert.That(configured, Is.SameAs(services));
        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        Assert.That(provider.GetRequiredService<IGameDispatcher>(), Is.SameAs(dispatcher));
        Assert.That(provider.GetRequiredService<IPauseStackManager>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IUiService>(), Is.SameAs(provider.GetRequiredService<IUiService>()));
        Assert.That(provider.GetRequiredService<ISceneRouter>(), Is.SameAs(provider.GetRequiredService<ISceneRouter>()));
        Assert.That(provider.GetService<ISceneTransitionCoordinator>(), Is.Null);
    }

    /// <summary>验证 AddGodotGameRuntime 支持显式关闭 wireInputBridge 并自动装配 IPauseStackManager。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task RegistersRuntimeWithWireInputBridgeDisabled()
    {
        var services = new ServiceCollection();
        services.AddGodotGameRuntime(
            new InlineGameDispatcher(),
            new UiRegistry(),
            Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(),
            Mock.Of<ISceneRoot>(),
            wireInputBridge: false);
        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        Assert.That(provider.GetService<IPauseStackManager>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IUiService>(), Is.Not.Null);
    }

    /// <summary>可选转场由同一容器管理，验收模式只跳过动画。</summary>
    /// <param name="skip">是否跳过帷幕动画。</param>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task RoutesTransitionThroughConfiguredCurtain(bool skip)
    {
        var curtain = new Mock<ISceneTransitionCurtain>();
        var services = new ServiceCollection();
        services.AddGodotGameRuntime(new InlineGameDispatcher(), new UiRegistry(), Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>(), curtain.Object, skip);
        var provider = services.BuildServiceProvider();
        await using var lifetime = provider.ConfigureAwait(false);
        var coordinator = provider.GetRequiredService<ISceneTransitionCoordinator>();
        var count = 0;
        await coordinator.RunAsync(_ =>
        {
            count++;
            return Task.CompletedTask;
        }).ConfigureAwait(false);
        Assert.That(count, Is.EqualTo(1));
        var times = skip ? Times.Never() : Times.Once();
        curtain.Verify(c => c.CloseAsync(It.IsAny<CancellationToken>()), times);
        curtain.Verify(c => c.OpenAsync(It.IsAny<CancellationToken>()), times);
    }

    /// <summary>拒绝重复注册时，保留现有调度器和服务集合，不残留部分登记。</summary>
    [Test]
    public void RejectsDuplicateWithoutChangingServices()
    {
        var dispatcher = new InlineGameDispatcher();
        var services = new ServiceCollection();
        void Register() => services.AddGodotGameRuntime(dispatcher, new UiRegistry(), Mock.Of<IUiHost>(),
            Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>());
        Register();
        var before = services.ToArray();
        Assert.Throws<InvalidOperationException>(Register);
        Assert.That(services, Is.EqualTo(before));

        services.Clear();
        services.AddGameScenes(Mock.Of<ISceneFactory>(), Mock.Of<ISceneRoot>(), dispatcher);
        var scenesOnly = services.ToArray();
        Assert.Throws<InvalidOperationException>(Register);
        Assert.That(services, Is.EqualTo(scenesOnly));
    }

    /// <summary>验收存储与可选设置应用器可在不启动引擎的条件下装配。</summary>
    [Test]
    public void CreatesOnlySelectedSettingsApplicators()
    {
        var mode = new GodotAcceptance(["--smoke"]);
        var serializer = new Game.Serializer.JsonSerializer();
        var model = GodotSettings.CreateModel(mode.CreateStorage(serializer), serializer, "settings.json",
            new InlineGameDispatcher(), audio: new AudioBusMap());
        Assert.That(model.GetApplicator<GodotAudioSettings>(), Is.Not.Null);
        Assert.That(model.GetApplicator<GodotGraphicsSettings>(), Is.Null);

        var all = GodotSettings.CreateModel(mode.CreateStorage(serializer), serializer, "all.json",
            new InlineGameDispatcher(), audio: new AudioBusMap(),
            localization: (new LocalizationMap(), new GodotLocalizationService()),
            input: Mock.Of<IInputBindingStore>(), graphics: new GodotGraphicsSettingsOptions());
        Assert.That(all.GetApplicator<GodotAudioSettings>(), Is.Not.Null);
        Assert.That(all.GetApplicator<GodotGraphicsSettings>(), Is.Not.Null);
        Assert.That(all.GetApplicator<GodotInputBindingsSettings>(), Is.Not.Null);
        Assert.That(all.GetApplicator<GodotLocalizationSettings>(), Is.Not.Null);
    }
}
