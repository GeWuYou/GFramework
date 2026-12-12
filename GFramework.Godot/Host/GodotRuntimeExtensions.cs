// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Architectures;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Godot.Host;

/// <summary>显式组合宿主 UI、场景与可选转场，不接管业务依赖。</summary>
public static class GodotRuntimeExtensions
{
    /// <summary>注册调度器及统一停止的运行时模块。传入帷幕时启用转场。</summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="dispatcher">调度到宿主线程的实例。</param>
    /// <param name="routes">页面注册表。</param>
    /// <param name="uiRoot">借用的 UI 宿主。</param>
    /// <param name="scenes">场景工厂。</param>
    /// <param name="sceneRoot">借用的场景根。</param>
    /// <param name="curtain">非空时登记转场协调器。</param>
    /// <param name="skipAnimation">是否默认跳过动画。</param>
    /// <returns>包含运行时模块的原集合。</returns>
    /// <exception cref="InvalidOperationException">UI 或场景等服务已单独注册。</exception>
    /// <exception cref="ArgumentNullException">服务集合、调度器、路由、场景工厂或原生根节点为空引用。</exception>
    /// <remarks>在唯一组合根中配置一次。不得同时单独登记 UI 或场景服务，注册冲突不会留下部分服务。注册后由 GameRuntimeModule 按生命周期顺序停止各项服务。</remarks>
    public static IServiceCollection AddGodotGameRuntime(this IServiceCollection services,
        IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot,
        ISceneTransitionCurtain? curtain = null, bool skipAnimation = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        // 先在描述符副本上执行模块自身的校验。任一登记被拒绝时，调用方可继续使用原集合。
        IServiceCollection pending = new ServiceCollection();
        foreach (var descriptor in services)
        {
            pending.Add(descriptor);
        }

        pending.AddSingleton(dispatcher);
        pending.AddModule(new GameRuntimeModule(dispatcher, runtime =>
        {
            runtime.AddGameUi(routes, uiRoot, dispatcher);
            runtime.AddGameScenes(scenes, sceneRoot, dispatcher);
            if (curtain is not null)
            {
                runtime.AddSceneTransitionCoordinator(curtain, skipAnimation, dispatcher);
            }
        }));

        for (var index = services.Count; index < pending.Count; index++)
        {
            services.Add(pending[index]);
        }

        return services;
    }
}
