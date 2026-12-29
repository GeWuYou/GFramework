---
title: "5 分钟快速开始"
description: "在 5 分钟内运行 Samples/MinimalGameLoop，逐步拆解玩家血量与波次响应式状态、战斗事件 IDisposable 订阅、InputBuffer 闪避窗口、StateMachine 阶段流转与确定性关闭。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 10 控制台"
key_apis: ["Architecture", "AddComponent", "BindableProperty<T>", "IEventBus", "IStateMachine", "StateMachine", "InputBuffer", "InitializeAsync", "DestroyAsync"]
difficulty: "beginner"
---

# 5 分钟快速开始 {#overview}

学一个游戏框架最好的方式，不是读一堆抽象概念，而是先亲手跑通一个真正像游戏的最小闭环。

这篇 5 分钟上手指南带你运行仓库自带的 **`Samples/MinimalGameLoop`**——一个零引擎依赖的 3 波地牢生存小循环。不用装 Godot，也不用配数据库，只需要 .NET SDK，你就能看到 GFramework 最核心的四块拼图是怎么协同工作的。

::: info 在找纯非游戏 DI 宿主示例？
如果你不是在做游戏，而是想对比“纯 `.NET` 依赖注入容器”与“`Architecture` 组合根”的最小差异，仓库里仍然保留了 `Samples/MinimalApp`，详见 [第一个 C# 应用（7 步教程）](../tutorials/basic/index.md)。
:::

## 你将构建什么 {#what-you-build}

在这个 3 波战斗循环里，英雄初始拥有 **100 HP**，需要连续顶住 3 波怪物袭击：

- **响应式状态（`PlayerState`）**：用 `BindableProperty<int>` 托管 `Hp` 和 `Wave`，血量变化时 HUD 自动收到推送，不需要每帧轮询。
- **解耦事件总线（`IEventBus`）**：战斗结算发布 `PlayerDamagedEvent` 和 `WaveClearedEvent`，`CombatHud` 集中收集并在释放时按逆序回收所有 `IDisposable` 订阅句柄。
- **动作输入缓冲（`InputBuffer`）**：给玩家提供 **0.20 秒**的闪避容错窗口——提前 0.12 秒按下闪避能无伤躲开重击，提前 0.35 秒按则因超时失效而吃满伤害。
- **受托管状态机（`StateMachine`）**：严格守卫 `ExploringState` → `CombatState` → `ExploringState` / `VictoryState` / `GameOverState` 的合法流转，并在架构关闭时自动停止。

```mermaid
stateDiagram-v2
    [*] --> ExploringState: "BeginRunAsync()"
    ExploringState --> CombatState: "ResolveWaveAsync()"
    CombatState --> ExploringState: "存活且未满 3 波"
    CombatState --> VictoryState: "通过第 3 波"
    CombatState --> GameOverState: "HP 归零"
    VictoryState --> [*]
    GameOverState --> [*]
```

## 第 1 步：先运行 `MinimalGameLoop` {#run}

在仓库根目录执行以下命令（SDK 版本要求见 [环境与 SDK 要求](./installation.md#requirements) 与 `global.json`）：

```bash
dotnet run --project Samples/MinimalGameLoop -c Release
```

### 你会看到的运行输出

留意观察 3 个波次里血量、闪避判定、事件推送和状态机日志的先后顺序：

```text
[HUD] HP = 100/100
info: MinimalGameLoop.ExploringState[0]
      Entered ExploringState (from None)
--- Wave 1: Goblin Ambush (30 dmg, no dodge) ---
info: MinimalGameLoop.CombatState[0]
      Entered CombatState (from ExploringState)
[HUD] HP = 70/100
[Event] Took 30 damage. Remaining HP: 70
[Event] Wave 1/3 cleared (HP 70).
info: MinimalGameLoop.CombatState[0]
      Exited CombatState (to ExploringState)
info: MinimalGameLoop.ExploringState[0]
      Entered ExploringState (from CombatState)
--- Wave 2: Orc Heavy Strike (45 dmg, dodge buffered 0.12s early) ---
info: MinimalGameLoop.CombatService[0]
      Buffered 'dodge' input for 0.20s
info: MinimalGameLoop.CombatState[0]
      Entered CombatState (from ExploringState)
[Event] Dodged incoming hit! Remaining HP: 70
[Event] Wave 2/3 cleared (HP 70).
info: MinimalGameLoop.CombatState[0]
      Exited CombatState (to ExploringState)
info: MinimalGameLoop.ExploringState[0]
      Entered ExploringState (from CombatState)
--- Wave 3: Dungeon Boss (25 dmg, dodge buffered 0.35s early -> expired) ---
info: MinimalGameLoop.CombatService[0]
      Buffered 'dodge' input for 0.20s
info: MinimalGameLoop.CombatState[0]
      Entered CombatState (from ExploringState)
[HUD] HP = 45/100
[Event] Took 25 damage. Remaining HP: 45
[Event] Wave 3/3 cleared (HP 45).
info: MinimalGameLoop.CombatState[0]
      Exited CombatState (to VictoryState)
info: MinimalGameLoop.VictoryState[0]
      Entered VictoryState! All dungeon waves cleared.
Run finished in VictoryState with 45/100 HP.
```

特别注意 Wave 2：因为血量没有变化，`[HUD] HP = ...` 甚至**不会多余触发一次**；而 Wave 3 的闪避因为早按了 0.35 秒超出 0.20 秒窗口，英雄硬吃 25 点伤害后以 45/100 HP 险胜进入 `VictoryState`。

## 第 2 步：在 `GameArchitecture` 中装配游戏骨架 {#services}

打开 `Samples/MinimalGameLoop/GameArchitecture.cs`。`GameArchitecture` 是整个游戏的**唯一组合根**：`ConfigureServices` 只负责把普通服务和受托管组件登记进标准 DI 容器，这个阶段不解析实例、不触发副作用。

<<< ../../../Samples/MinimalGameLoop/GameArchitecture.cs#game-architecture{csharp}

看懂这里面的三个细节，你就吃透了一大半 GFramework：

1. **普通游戏类零继承负担**：`PlayerState`、`InputBuffer` 和 `CombatService` 都是普通 C# 类，靠标准构造函数注入拿依赖，直接用 `AddSingleton` 注册即可。
2. **显式控制台日志**：`GeWuYou.GFramework.Core` 不隐式携带控制台日志包，独立控制台宿主按需显式调用 `services.AddLogging(builder => builder.AddSimpleConsole())`；将来换到 Godot 时，这里换上 `GodotLoggerProvider` 就行，业务代码一行不用改。
3. **何时用 `AddComponent<T>`？**：只有像 `IStateMachine` 这样实现了生命周期接口、需要在启动时按序初始化并在关闭时逆序停止的组件，才用 `AddComponent<T>`；普通被动服务坚持用 `AddSingleton`。详见 [仅使用 Core 的生命周期示例](../core/architecture.md#core-only)。

## 第 3 步：响应式状态、战斗事件与安全退订 {#events}

再看 `Samples/MinimalGameLoop/CombatHud.cs`。在真实游戏里，这部分就是你的 Godot HUD 面板、血条动画或受击音效播放器。

<<< ../../../Samples/MinimalGameLoop/CombatHud.cs#combat-events{csharp}

为什么把 `Hp` 做成 `BindableProperty<int>`，而把“受到伤害 / 波次通关”做成 `IEventBus` 事件？

- **当前状态值**（血量、金币、当前波次）适合用 `BindableProperty<T>`：`RegisterWithInitValue` 会在绑定那一刻立刻把初始值推给 UI，而且只在值真正变化时才通知。
- **瞬间发生的事实**（闪避成功、吃到 30 点伤害、通过第 2 波）适合用 `IEventBus`：哪怕血量没变（比如闪避成功），事件依然能通知特效和音效系统播放“完美闪避”反馈。
- **永远成对保存并释放 `IDisposable`**：每次订阅返回的句柄都保存在字段里，在 `Dispose()` 中按注册逆序释放。这和你在 Godot 页面 `_ExitTree()` 里清理订阅的做法完全一致。

## 第 4 步：用状态机和输入缓冲驱动三波战斗 {#program}

最后看入口 `Samples/MinimalGameLoop/Program.cs`：创建 `GameArchitecture`，等待 `InitializeAsync()`，解析入口服务并绑定 `CombatHud`，驱动 3 波战斗，最后无论中途是否抛异常，都在 `finally` 中调用 `DestroyAsync()` 完成确定性停机。

<<< ../../../Samples/MinimalGameLoop/Program.cs#game-loop-entry{csharp}

在 `CombatService.ResolveWaveAsync` 里，核心逻辑同样非常直观：先切到 `CombatState`，调用 `inputBuffer.Advance(elapsedSeconds)` 推进缓冲计时器并尝试 `TryConsume("dodge")`，未闪避则扣血，发布 `PlayerDamagedEvent` 和 `WaveClearedEvent`，最后依据血量与波次数决定转入 `GameOverState`、`VictoryState` 或回到 `ExploringState`。

## 第 5 步：对照生命周期与状态流转 {#lifecycle}

把整个启动、运行与关闭过程串成一张时序图，方便你今后排查初始化或退出顺序问题：

```mermaid
sequenceDiagram
    participant Main as "Program.cs"
    participant Arch as "GameArchitecture"
    participant SM as "StateMachine (AddComponent)"
    participant Hud as "CombatHud (IDisposable)"
    participant Combat as "CombatService"

    Main->>Arch: "await InitializeAsync()"
    Arch->>Arch: "ConfigureServices() -> BuildServiceProvider()"
    Arch->>SM: "按 order 启动生命周期组件"
    Main->>Hud: "new CombatHud(playerState, eventBus)"
    Hud-->>Main: "立即推送初始 [HUD] HP = 100/100"
    Main->>Combat: "BeginRunAsync() -> ExploringState"
    Main->>Combat: "ResolveWaveAsync() x 3"
    Combat->>SM: "Exploring -> Combat -> ... -> VictoryState"
    Main->>Hud: "using 结束 -> 逆序 Dispose 3 个订阅句柄"
    Main->>Arch: "finally: await DestroyAsync()"
    Arch->>SM: "逆序停止 StateMachine"
    Arch->>Arch: "释放 DI 容器与日志工厂"
```

| 阶段 | 方法 | 职责与边界 |
| --- | --- | --- |
| 配置阶段 | `ConfigureServices(IServiceCollection)` | 只登记描述符和 `AddComponent<T>`，**禁止**在此阶段解析服务 |
| 启动阶段 | `InitializeAsync(CancellationToken)` | 校验描述符、一次性构建容器、按 `order` 升序启动所有组件，再回调 `OnStarted()` |
| 运行阶段 | `Services.GetRequiredService<T>()` | 仅在组合根或入口接线层使用；游戏服务之间全部通过构造函数注入协作 |
| 关闭阶段 | `DestroyAsync()` / `DisposeAsync()` | 先按启动逆序停止组件，再释放 DI 拥有的服务与日志工厂；重复调用幂等安全 |

## 第 6 步：在全新项目中复刻 {#new-project}

想在仓库外的新 `.NET 10` 项目里立刻搭出同样的游戏循环骨架？执行以下命令即可开始：

```bash
dotnet new console -n MyDungeonLoop
cd MyDungeonLoop
dotnet add package GeWuYou.GFramework.Core
dotnet add package GeWuYou.GFramework.Gameplay.Timing
dotnet add package Microsoft.Extensions.Logging.Console
```

然后按 `Samples/MinimalGameLoop` 的结构建立你的 `GameArchitecture`、`PlayerState`、`CombatService` 和状态类，用 `try / finally`（或 `await using`）包住 `DestroyAsync()`。等你准备加单元测试时，装上 `GeWuYou.GFramework.Testing` 就能用 `TestArchitectureHarness` 和 `EventRecorder<TEvent>` 直接断言每一波战斗结果。

## 常见踩坑 {#pitfalls}

- **忘记给独立控制台项目加 `Microsoft.Extensions.Logging.Console`**：`GFramework.Core` 不传递拉取控制台日志包。如果你没装它，编译 `AddSimpleConsole()` 会直接找不到扩展方法；补上包引用并在 `ConfigureServices` 里显式注册即可。
- **调用 `eventBus.Subscribe(...)` 或 `Hp.RegisterWithInitValue(...)` 后丢弃了返回的 `IDisposable`**：旧 HUD 销毁后回调还会继续执行，造成内存泄漏或访问已释放对象。如果装了 `GeWuYou.GFramework.Analyzers`，`GF_Life_002` 会在编译期立刻提醒你，并提供一键捕获句柄的 CodeFix。
- **在状态类里直接把 `StateMachine.ChangeToAsync` 乱跳到非法状态**：`StateBase.CanTransitionTo(IState target)` 是你的状态机守门员（例如 `VictoryState` 与 `GameOverState` 返回 `false`），务必把合法流转规则写在状态自身，而不是靠到处散落的 `if` 祈祷没人写错。
- **把 `Program.cs` 里的 `ConfigureAwait(false)` 直接抄进 Godot 节点**：纯控制台程序没有主线程同步上下文，用 `ConfigureAwait(false)` 没问题；但一旦代码进了 Godot 场景树节点或 UI 页面，请去掉它或改为 `ConfigureAwait(true)`，否则 `await` 后触碰节点会直接踩主线程雷。

## 下一步 {#next}

<NextStepCards :columns="2" :items='[{"badge":"Godot 4.8","title":"制作 Godot 小游戏","description":"把这套心智模型搬进 Godot 4.8：装配场景路由、异步加载、手柄桥接、存档与零引擎单测。","href":"/tutorials/godot-complete-project.html"},{"badge":"Godot 最小接线","title":"接入 Godot","description":"只需几分钟，把第一个强类型场景、UI 页面与资源目录挂进 Godot 4.8 节点树。","href":"/tutorials/godot-integration.html"},{"badge":"深入核心","title":"异步状态机（HFSM）","description":"学习层级父子状态、零反射载荷传递与可重入过渡队列。","href":"/core/state-machine.html"},{"badge":"纯 DI 参考","title":"第一个 C# 应用（7 步教程）","description":"如果你需要纯非游戏 DI 宿主参考，逐文件拆解 Samples/MinimalApp。","href":"/tutorials/basic/index.html"}]' />
