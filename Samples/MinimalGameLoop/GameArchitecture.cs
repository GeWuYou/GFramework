// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Architectures;
using GFramework.Core.Events;
using GFramework.Core.State;
using GFramework.Gameplay.Timing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace MinimalGameLoop;

// #region game-architecture
/// <summary>
///     波次防御最小游戏循环的组合根。
///     只负责声明服务、输入缓冲与状态机拓扑，在 <see cref="Architecture.DestroyAsync" /> 时统一执行逆序停机与资源释放。
/// </summary>
internal sealed class GameArchitecture : Architecture
{
    /// <summary>声明本局游戏所需的服务与生命周期组件。</summary>
    /// <param name="services">当前架构独占的依赖注入服务集合。</param>
    protected override void ConfigureServices(IServiceCollection services)
    {
        // v4.0 起 GFramework.Core 不再默认绑定控制台日志，控制台宿主按需显式接入。
        services.AddLogging(builder => builder.AddSimpleConsole());

        // Architecture 已默认提供 IEventBus；TryAddSingleton 保证存在唯一实例级事件总线。
        services.TryAddSingleton<IEventBus, EventBus>();

        // 玩家状态、输入缓冲（0.20s 闪避容错窗口）与战斗服务均为普通类，无需继承框架基类。
        services.AddSingleton<PlayerState>();
        services.AddSingleton(_ => new InputBuffer(defaultDurationSeconds: 0.20));
        services.AddSingleton<CombatService>();

        // 状态对象通过标准构造注入获取依赖，再注册进受架构托管的 StateMachine。
        services.AddSingleton<ExploringState>();
        services.AddSingleton<CombatState>();
        services.AddSingleton<VictoryState>();
        services.AddSingleton<GameOverState>();

        services.AddComponent<IStateMachine>(sp =>
        {
            var machine = new StateMachine();
            machine.Register(sp.GetRequiredService<ExploringState>())
                .Register(sp.GetRequiredService<CombatState>())
                .Register(sp.GetRequiredService<VictoryState>())
                .Register(sp.GetRequiredService<GameOverState>());
            return machine;
        });
    }
}
// #endregion game-architecture
