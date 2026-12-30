---
title: "制作 Godot 小游戏"
description: "以 Godot 官方教程的实战方式，结合 Samples/DodgeTheCreeps 与 GFramework v5.0 完整能力，搭建场景路由、GodotGameStrict 护栏、后台异步加载、手柄输入桥接、安全区、设置、版本化存档与零 Godot 单元测试。"
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Testing"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SceneRouter", "UiService", "GodotThreadedResourceLoader", "GodotUiInputBridge", "GodotSafeAreaContainer", "PauseStackManager", "ISettingsSystem", "ScopedStorage", "VersionedDocumentStore<T>", "GuardedDocumentSlot<T>", "TestArchitectureHarness", "ManualTimeSource", "InMemoryStorage"]
difficulty: "intermediate"
---

# 制作 Godot 小游戏 {#overview}

在这篇教程里，我们会像 Godot 官方的“你的第一个 2D 游戏”一样，带你从头理顺一个**真实可发布**的 Godot 4.8 `.NET` 游戏骨架。我们会以仓库中完整可玩的街机小游戏 `Samples/DodgeTheCreeps` 为主线，同时把 **GFramework v5.0** 补齐的生产级能力——`GeWuYou.GFramework.Godot.All` 一键装包与 `GodotGameStrict` / `GodotStrict` 护栏、后台多线程场景加载、手柄焦点恢复与动态字形、异形屏安全区、设置按类型精细重置、全异步快照存档，以及零 Godot 毫秒级单元测试——一步步串成你下一个项目可以直接套用的蓝图。

## 第一条铁律：Godot 与 GFramework 各自管什么？ {#boundary}

开始写代码前，先记住这句最省心的分工原则：

> **Godot 管场景、物理和渲染；GFramework 管状态、流程、存档、输入手感和可测试逻辑。**

当你每次犹豫“这段代码该写成 Godot `Node` 脚本，还是写进 GFramework 服务？”时，看一眼下面这张职责图就清楚了：

```mermaid
flowchart TD
    subgraph GodotTree["Godot 场景树（表现、物理、每帧更新）"]
        World["DodgeWorld（刷怪节点与碰撞信号）"]
        Player["DodgePlayer（_Process 移动、边界钳制、动画）"]
        SafeArea["GodotSafeAreaContainer（HUD 刘海与圆角留白）"]
    end

    subgraph Host["组合根宿主（DodgeApp / GodotGameHost）"]
        Services["SceneRouter + UiService + PauseStackManager"]
        Input["GodotUiInputBridge（返回键 / 焦点恢复 / 手柄字形 / 摇杆死区）"]
        Loader["GodotThreadedResourceLoader（后台异步场景与叠加加载）"]
    end

    subgraph DataAndTest["数据、持久化与纯 C# 测试（引擎无关）"]
        Storage["GodotFileStorage -> ScopedStorage -> VersionedDocumentStore / GuardedSaveWorkflow"]
        Settings["ISettingsSystem.ResetAsync<T>（纯数据与应用器分离）"]
        Tests["GeWuYou.GFramework.Testing（TestArchitectureHarness / ManualTimeSource / InMemoryStorage）"]
    end

    Player -->|"输入与碰撞事实"| World
    World -->|"只发事件/回调，不直接切菜单"| Services
    Services --> SafeArea
    Input --> Services
    Loader --> Services
    Services --> Storage
    Services --> Settings
    Tests -.->|"零引擎毫秒级验证"| DataAndTest
```

## 第 1 步：准备工程与编译期护栏 {#prepare}

如果你是从零建一个自己的 Godot 4.8 `.NET` 游戏工程，装包只需要一行命令（环境前置要求见 [安装与选包](../getting-started/installation.md#requirements)）：

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

然后在你的游戏 `.csproj` 里开启 **`GodotGameStrict`**（或 `GodotStrict`）静态分析器预设：

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.0.0" />
  </ItemGroup>
</Project>
```

**为什么从第 1 天就开 `GodotGameStrict` / `GodotStrict`？** 因为它会在你敲代码时就把最容易线上暴雷的问题直接标红：忘记保存事件/暂停 `IDisposable` 句柄（`GF_Life_002`）、裸调资源租约（`GF_Life_001`）、在 Godot 节点异步方法里误写 `.ConfigureAwait(false)`（`GF_Life_003`）、把 `IServiceProvider` 当全局服务定位器乱传（`GF_Arch_002`）、运行时反射（`GF_Reflect_001`）、非确定性时钟/随机（`GF_Det_001`），以及在 `_Process` 热路径里无意间用 LINQ 或 `new List` 造成 GC 卡顿（`GF_Godot_004`）。其中 7 类高频问题还支持 IDE 一键 CodeFix 自动修复。

## 第 2 步：先运行完整可玩示例 {#project}

先亲眼看看整套架构跑起来是什么体验。在仓库根目录执行以下命令，启动完整可玩的 `Samples/DodgeTheCreeps`：

```bash
dotnet build Samples/DodgeTheCreeps/DodgeTheCreeps.csproj -c Debug
godot --headless --editor --path Samples/DodgeTheCreeps --import
godot --path Samples/DodgeTheCreeps
```

![Dodge the Creeps 主菜单界面，包含开始新游戏、继续游戏、设置、内容管理与退出入口](/images/tutorials/dodge-the-creeps/menu.png)

试着点“开始新游戏”，游玩几秒后按 **Escape** 暂停，在暂停菜单上再打开**设置**，接着点“保存”并退回主菜单，看看“继续游戏”按钮是如何自动亮起来的。下面我们逐层拆解背后的接线。

## 第 3 步：把高频移动和碰撞留在 Godot 节点里 {#player}

很多刚用架构框架的开发者容易过度设计——把玩家每帧按方向键移动也包成事件或命令。**千万别这么做。**

### 玩家移动 {#player-movement}

看看 `DodgePlayer`：它就是一个老老实实的 Godot 节点，直接读取输入、移动位置、限制视口边界、播放动画，对主菜单、存档或 UI 路由一无所知：

<<< ../../../Samples/DodgeTheCreeps/Gameplay/DodgePlayer.cs#tutorial-movement{csharp}

### 刷怪、碰撞与计分 {#world}

`DodgeWorld` 同样专注在“这一局玩法本身”：推进计时器、从当前内容目录刷怪、累加分数，撞到敌人时触发 `RunEnded` 通知宿主去处理结束页面和存档退役，而不是自己在节点里硬写“弹窗 + 删档 + 切菜单”：

<<< ../../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-loop{csharp}

<<< ../../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-collision{csharp}

## 第 4 步：组合根、场景路由与强类型 UI {#services}

把“玩法节点”和“应用流程”解耦之后，谁来管菜单、弹窗、场景切换和暂停？答案是**唯一的组合根**（在 `DodgeTheCreeps` 中是根节点 `DodgeApp`，在你自己的新项目中也可以直接继承 `GodotGameHost`）。

### 集中声明所有页面与模态路由 {#routes}

在 `DodgeRoutes` 里，我们把主菜单、HUD、暂停、设置、二次确认弹窗全部定义成**强类型路由**。注意看层级（`Layer`）、输入屏蔽（`BlocksWorldActionInput`）和暂停策略（`PauseWhileVisible`）全部集中在一处，打开任何一个界面都不会出现“弹窗背后角色还在挨打”的尴尬：

<<< ../../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

### 在 `_Ready` 中装配核心服务 {#compose}

在 `_Ready` 里，宿主只做一次接线：捕获 Godot 主线程 `SynchronizationContext` 构造 `SynchronizationContextGameDispatcher`、挂载 `GodotUiRoot`、向共享 `PauseStackManager` 注册 `GodotPauseHandler`，再把 `SceneRouter`、`UiService` 和 `GodotUiInputBridge` 连起来：

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-services{csharp}

### 用用例驱动开局 {#start-game}

主菜单的“新游戏”和“继续游戏”按钮绝不直接 `ChangeSceneToFile`，而是调用组合根上的应用用例 `StartGameAsync(bool restore)`——先校验内容状态、按需读取存档快照、清空菜单、通过 `SceneRouter` 切入 `"play"` 场景，最后拉起 HUD：

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-start-game{csharp}

## 第 5 步：后台异步加载场景（`GodotThreadedResourceLoader`） {#threaded-loading}

当你的关卡从简单小游戏长成带大量贴图、TileMap 和音效的大地图时，同步 `ResourceLoader.Load` 会让画面冻住一两秒。

在 GFramework 中，直接使用 **`GodotThreadedResourceLoader`** 封装 Godot 原生 `ResourceLoader.LoadThreaded*`。它会自动提供**单调不回退**的 `GodotThreadedLoadProgress` 进度回调、支持 `CancellationToken` 取消，并且**始终在等待期间保留 Godot 主线程同步上下文**（绝不会把 `AddChild` 切到线程池去）：

```csharp
using GFramework.Godot.Data;
using Godot;

var loader = new GodotThreadedResourceLoader();
var progress = new Progress<GodotThreadedLoadProgress>(
    p => loadingBar.Value = p.Progress * 100.0);

// 1. 后台加载大型关卡资源，同时平滑刷新进度条
var levelScene = await loader.LoadAsync<PackedScene>(
    "res://scenes/world/chapter_01.tscn",
    progress,
    useSubThreads: true,
    cancellationToken: ct).ConfigureAwait(true);

// 2. 或以叠加方式（Additive）把子场景/HUD 挂载到指定节点，不替换当前主场景
Node hudOverlay = await loader.LoadSceneAdditiveAsync(
    "res://scenes/ui/hud_overlay.tscn",
    hudHost,
    progress,
    cancellationToken: ct).ConfigureAwait(true);
```

::: tip 什么时候用 `SceneRouter`，什么时候配 `GodotThreadedResourceLoader`？
`SceneRouter` 负责“主场景之间的切换状态机与生命周期清理”；当某个目标场景或叠加子场景体积很大、需要加载进度条时，把 `GodotThreadedResourceLoader` 放到你的场景工厂或转场步骤里预加载资源即可，两者完美互补。
:::

## 第 6 步：手柄焦点恢复、动态字形与安全区适配 {#input-safe-area}

让一个 Godot 游戏从“能跑”升级到“像商业作品一样顺手”，最容易被忽略但玩家体感最明显的两件事就是**手柄/键鼠无缝切换**和**异形屏安全区**。

### `GodotUiInputBridge`：一次配齐返回键、焦点恢复、字形与摇杆死区 {#input-bridge}

`GodotUiInputBridge` 不再只是监听一个 `ui_cancel` 返回键。把它挂进场景树（或交给 `AddGodotGameRuntime(..., GodotRuntimeOptions)` 自动装配）后，顺手就能获得：

- **自动焦点恢复**：当玩家用鼠标点空白处丢掉焦点、随后又拿起手柄按方向键时，自动把焦点拉回上一个有效控件或 `FocusRecoveryFallback`，再也不会“手柄在菜单里按不动”。
- **实时控制器家族检测与动态按键字形**：自动区分 `KeyboardMouse`、`Xbox`、`PlayStation`、`Nintendo`、`SteamDeck` 与 `GenericGamepad`，随时刷新界面上的按键图标提示。
- **径向摇杆死区与响应曲线**：用 `ShapeStick` / `ShapeAxis` 过滤老旧手柄漂移。

```csharp
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.UI;
using Godot;

var inputBridge = new GodotUiInputBridge
{
    Service = _ui,
    RunAction = RunAction,
    UnhandledCancelAsync = () => _world is { IsRunning: true }
        ? _ui.ShowAsync(DodgeRoutes.Pause, _world.Score, _lifetime.Token)
        : Task.CompletedTask,
    EnableFocusRecovery = true,
    FocusRecoveryFallback = () => primaryMenuButton,
    StickInnerDeadzone = 0.2f,
    StickOuterThreshold = 0.95f,
    StickResponseExponent = 1.5f,
};

// 为特定动作注册不同手柄布局家族的按键图标键（未注册时自动回退为 "{family}.{action}"，如 "ps.ui_accept"）
inputBridge.GlyphResolver
    .RegisterDefaultGlyph("ui_accept", "kbm.enter")
    .RegisterGlyph("ui_accept", ControllerGlyphFamily.Xbox, "xbox.a")
    .RegisterGlyph("ui_accept", ControllerGlyphFamily.PlayStation, "ps.cross");

inputBridge.DeviceChanged += (_, _) =>
{
    confirmPromptIconKey = inputBridge.ResolveGlyphKey("ui_accept");
};
inputBridge.ActiveControllerFamilyChanged += (_, _) =>
{
    confirmPromptIconKey = inputBridge.ResolveGlyphKey("ui_accept");
};

AddChild(inputBridge);

// 读取左摇杆并套用死区与非线性手感曲线
var rawStick = Input.GetVector("move_left", "move_right", "move_up", "move_down");
var shapedMove = inputBridge.ShapeStick(rawStick);
```

### `GodotSafeAreaContainer`：异形屏与刘海屏自适应 {#safe-area}

如果你的游戏要上手机、平板或 Steam Deck 等带刘海/圆角/系统手势条的屏幕，把 HUD 根节点套进 **`GodotSafeAreaContainer`** 即可。它继承自 `MarginContainer`，会自动读取 `DisplayServer.GetDisplaySafeArea()` 并监听视口尺寸变化实时刷新四边留白，同时允许你叠加设计稿自身的额外内边距：

```csharp
using GFramework.Godot.UI;

var safeArea = new GodotSafeAreaContainer
{
    Name = "HudSafeArea",
    ExtraPadding = SafeAreaInsets.Uniform(16),
    ApplyTop = true,
    ApplyBottom = true,
};
safeArea.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
hudRoot.AddChild(safeArea);
```

## 第 7 步：嵌套暂停、设置与按类型精细重置 {#pause-settings}

回到 `DodgeTheCreeps`：游玩中按 **Escape** 打开暂停菜单，再从暂停菜单上点开**设置**。因为暂停页和设置页各自从同一个 `PauseStackManager` 租借一条独立的暂停请求，当你关掉设置回到暂停菜单时，游戏依然稳稳保持暂停；只有连暂停菜单也关掉，时间才会恢复流动。

![Dodge the Creeps 设置窗口，展示音量、语言和按键绑定配置以及保存与取消操作](/images/tutorials/dodge-the-creeps/settings.png)

在 `DodgeApp.Settings.cs` 里，修改设置时先编辑草稿并实时预览，确认后才原子写盘，写盘失败自动回滚原生音频/窗口状态：

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.Settings.cs#tutorial-save-settings{csharp}

当你接入标准 `ISettingsSystem`（将纯设置数据 `ISettingsData` 与 Godot 应用器如 `GodotAudioSettings` 解耦）时，`ResetAsync<T>` 的泛型约束仅为 `where T : class, ISettingsData, new()`。这意味着玩家在设置界面点“恢复音频默认”时，你可以**只重置某一项纯数据设置**，系统会自动找出所有关联的应用器并立刻重新生效，不再牵连画质或按键绑定：

```csharp
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

// 直接按纯数据类精细重置，已注册的 GodotAudioSettings 等应用器会自动重新应用
await settingsSystem.ResetAsync<AudioSettings>(ct).ConfigureAwait(true);
await settingsSystem.SaveAllAsync(ct).ConfigureAwait(true);
```

## 第 8 步：版本化存档与带备份能力的 `ScopedStorage` {#save-confirm}

存档系统最怕两件事：写到一半断电把旧档写坏，或者大版本升级数据结构后玩家旧档直接报废。`DodgeTheCreeps` 通过基于 `JsonSaveDocumentCodec`、`SaveMigrationGraph` 与 `IStorage` 的 `DodgeSaveStore` 原子保存快照，并在主菜单自动刷新“继续游戏”状态：

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-save-game{csharp}

如果你的游戏把不同档案或槽位隔离在子目录里（例如按账号或周目隔离 `profiles/p1`），只需用 **`new ScopedStorage(rootStorage, prefix)`** 包装根存储即可——自 v5.0 起，无损快照与原子独占建档已作为一等方法直接定义在 `IStorage` 上，`ScopedStorage` 会自动完整透传：

```csharp
using System.Text.Json;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using GFramework.Godot.Storage;
using GameJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

using var rootStorage = new GodotFileStorage(new GameJsonSerializer(MySaveJsonContext.Default));

// ScopedStorage 自动透传 IStorage 上的一等 ReadSnapshotAsync / WriteSnapshotAsync / TryCreateSnapshotAsync
var profileStorage = new ScopedStorage(rootStorage, "user://my_game/profile_1");

using var slot = new GuardedDocumentSlot<MySaveData>(
    profileStorage,
    "slots/slot_1.json",
    static data => JsonSerializer.SerializeToUtf8Bytes(data, MySaveJsonContext.Default.MySaveData),
    static bytes => JsonSerializer.Deserialize(bytes.Span, MySaveJsonContext.Default.MySaveData) is { } parsed
        ? DocumentParseResult.Valid(parsed)
        : DocumentParseResult.Corrupt<MySaveData>("Null payload."));
```

想深入查看多版本存档升级（v1 → v2）与有损降级保护，请继续阅读 [实现存档](./save-system.md) 与 [迁移版本化存档](./data-migration.md)。

## 第 9 步：确定性宿主关闭与无头冒烟自检 {#shutdown}

### 优雅退出流程 {#shutdown-flow}

玩家点窗口右上角关闭按钮时，绝不能粗暴退出进程，否则可能截断正在落盘的存档或让音频线程报错。看看 `DodgeApp.RequestQuit` 的收尾顺序：先取消生命周期令牌、等待所有在途异步任务完成、按序停止 UI / 场景 / 模组、释放暂停栈与存储，最后再退出场景树：

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-shutdown{csharp}

### 无头冒烟与导出 {#export}

在仓库根目录用无头模式跑一遍冒烟测试，几秒钟就能验证真实场景树里的玩法、暂停、设置与跨进程读档：

```bash
godot --headless --path Samples/DodgeTheCreeps -- --smoke
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
```

看到标准输出打印 `DODGE_SMOKE_RESULT PASS` 后，把首轮输出的 ID 传给 `--smoke-continue=<id>` 或 `--persistence-smoke-continue=<id>`，即可验证全新进程读档恢复。导出桌面版时，安装匹配的 Godot 4.8 `.NET` 导出模板并在 Export 面板选择 **Windows Desktop** 或 **Linux Desktop** 即可。

## 第 10 步：不启动 Godot，毫秒级测试核心逻辑 {#unit-testing}

前面一直说“把规则留在纯 C# 里，不启动 Godot 就能测”。新建一个普通测试工程并装上 **`GeWuYou.GFramework.Testing`**，你甚至不需要自己手写假时钟、假存储或事件监听样板：

```bash
dotnet add package GeWuYou.GFramework.Testing
```

下面这段测试完全不依赖 Godot 运行时，演示了如何组合 **`TestArchitectureHarness`**、**`ManualTimeSource`**、故障注入 **`InMemoryStorage`** 和 **`EventRecorder<TEvent>`** 来验证一条“冷却计时 + 存档写入失败不丢脏状态”的核心规则：

```csharp
using System;
using System.IO;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Storage;
using GFramework.Gameplay.Timing;
using GFramework.Testing.Architectures;
using GFramework.Testing.Storage;
using GFramework.Testing.Time;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

[TestFixture]
[Category("Integration")]
public sealed class GameplayRuleTests
{
    private readonly record struct WaveClearedEvent(int WaveNumber);

    [Test]
    public async Task WaveCooldownEventAndDiskFullFailure_BehaveDeterministically()
    {
        // 1. 准备可控的假时钟与可注入磁盘故障的内存存储
        var clock = new ManualTimeSource();
        var storage = new InMemoryStorage();

        // 2. 一行启动静默日志的隔离 Architecture，结束时自动释放
        await using var harness = await TestArchitectureHarness.CreateStartedAsync(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IStorage>(storage);
        });

        // 3. 零样板录制总线事件并断言载荷
        using var waveEvents = harness.RecordEvents<WaveClearedEvent>();
        harness.EventBus.Publish(new WaveClearedEvent(WaveNumber: 3));
        Assert.That(waveEvents.Single().WaveNumber, Is.EqualTo(3));

        // 4. 精确推进 60 帧（1 秒），验证 1.0 秒冲刺冷却准时就绪
        var cooldowns = new CooldownSet<string>(StringComparer.Ordinal);
        cooldowns.Start("dash", durationSeconds: 1.0);
        Assert.That(cooldowns.IsReady("dash"), Is.False);

        var elapsedBefore = clock.CurrentTime;
        clock.StepFrames(count: 60, dt: 1.0 / 60.0);
        cooldowns.Tick(clock.CurrentTime - elapsedBefore);
        Assert.That(cooldowns.IsReady("dash"), Is.True);

        // 5. 注入一次“磁盘满”写入异常，验证未保存的脏状态得以保留且不会写入半成品文件
        storage.FailNext(StorageOperation.Write, new IOException("Disk full"), keyFilter: "slot_1.json");
        var hasUnsavedProgress = true;

        await Assert.ThrowsAsync<IOException>(async () =>
        {
            await storage.WriteAsync("slot_1.json", "{\"wave\":3}");
            hasUnsavedProgress = false;
        });

        Assert.That(hasUnsavedProgress, Is.True);
        Assert.That(await storage.ExistsAsync("slot_1.json"), Is.False);
    }
}
```

想了解如何把游戏拆成 `Core` + `Godot` + `Tests` 三个工程并结合无头自检做双层验收，继续阅读 [组织进阶 Godot 项目](./godot-advanced-project.md) 和 [测试游戏规则与用例](./unit-testing.md)。

## 扩展阅读：素材与 DLC / 模组 {#content-extension}

- **示例素材授权**：查看 `Samples/DodgeTheCreeps` 的 [素材与授权](https://github.com/GeWuYou/GFramework/blob/main/Samples/DodgeTheCreeps/ASSETS.md)，复用素材时请保留对应许可与署名。
- **DLC 与模组扩展**：在主菜单打开**内容**页面即可切换内容包或已授权代码模组。你可以按 [内容包](../game/content-packs.md) 为游戏新增竞技场与敌人，或通过 [代码模组契约](../game/code-mods.md) 暴露可控的扩展点。请始终保持内容 ID 稳定，确保旧存档能正确还原引用的配置。

![Dodge the Creeps 内容选择窗口，展示官方与扩展内容包及模组启用状态](/images/tutorials/dodge-the-creeps/content.png)

## 常见踩坑 {#pitfalls}

1. **在 Godot 节点或 UI 异步方法里写了 `.ConfigureAwait(false)`**：`await` 恢复后会掉到线程池线程，紧接着访问 `Label.Text`、`AddChild` 或 `QueueFree` 会随机崩溃或静默失效。在 Godot 宿主侧统一使用 `.ConfigureAwait(true)`（或省略），开启 `GodotStrict` 后 `GF_Life_003` 会自动替你拦截并提供一键修复。
2. **订阅了 `IEventBus`、`BindableProperty<T>` 或申请了暂停请求却忘了保存并释放 `IDisposable` 句柄**：场景退出后旧对象不仅无法被 GC 回收，还会继续响应下一次事件，直接抛出 `ObjectDisposedException`。把所有句柄收进 `_subscriptions` 列表并在 `_ExitTree` / `Dispose` 中统一释放（`GF_Life_002` 会检查裸丢弃调用）。
3. **把每帧角色移动、相机平滑或输入轮询塞进 CQRS 命令或事件总线**：高频帧级操作直接留在 Godot `_Process`/`_PhysicsProcess`（或 Arch ECS 系统）中；只把“开始新局”“开宝箱”“存档”“切换界面”这类有明确业务边界的动作放进应用用例或 CQRS。
4. **对同一 `user://` 目录创建多个 `GodotFileStorage` 实例**：每个实例持有独立的按键锁管理器，无法互相串行化。请在组合根只创建一个共享 `GodotFileStorage`，再用 `new ScopedStorage(rootStorage, "saves")` / `new ScopedStorage(rootStorage, "settings")` 分发前缀视图。

## 下一步 {#next}

<NextStepCards :columns="2" :items='[
  { "title": "组织进阶 Godot 项目", "description": "将纯 C# 规则与用例抽离到独立 Core 工程，配合测试工程实现零引擎 CI。", "href": "/tutorials/godot-advanced-project", "badge": "下一篇教程" },
  { "title": "实现存档", "description": "深入了解 DodgeProgress、JsonSaveDocumentCodec 与原子快照恢复流程。", "href": "/tutorials/save-system", "badge": "存档" },
  { "title": "实现嵌套暂停菜单", "description": "验证暂停页与设置窗口如何独立持有 PauseStackManager 暂停请求。", "href": "/tutorials/pause-system", "badge": "暂停" },
  { "title": "测试游戏规则与用例", "description": "把 GeWuYou.GFramework.Testing 单元测试与 Godot 无头冒烟串成完整验收体系。", "href": "/tutorials/unit-testing", "badge": "测试" }
]' />
