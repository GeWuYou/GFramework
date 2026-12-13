---
title: "制作 Godot 小游戏"
description: "运行并拆解 Samples/DodgeTheCreeps 完整示例，涵盖玩家移动、刷怪碰撞、强类型 UI 路由、嵌套暂停、设置、存档与模组。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SceneRouter", "UiService", "UiRoute<TArgs>", "UiDialogRoute<TArgs, TResult>", "PauseStackManager", "GodotPauseHandler", "GodotFileStorage", "SaveRepository<T>"]
difficulty: "intermediate"
---

# 制作 Godot 小游戏 {#overview}

`Samples/DodgeTheCreeps` 是一个完整可玩的 Godot 4.8 .NET 街机小游戏，把实时玩家移动、刷怪、碰撞检测和计分接入了 GFramework 的类型化 UI 路由、嵌套暂停栈、设置预览与保存、版本化存档、内容包以及代码模组。先运行完整工程，再按下面顺序逐段查看接线。

```mermaid
flowchart TD
    App["DodgeApp (宿主与 ISceneRoot)"] --> Services["UiService + SceneRouter + PauseStackManager + SaveRepository"]
    App --> World["DodgeWorld (玩法场景)"]
    World --> Player["DodgePlayer (移动与动画)"]
    World --> Mobs["DodgeMob 刷怪与碰撞"]
    Services --> Routes["DodgeRoutes (主菜单 / HUD / 暂停 / 设置 / 内容 / 对话框)"]
    Services --> Storage["GodotFileStorage (user://dodge_the_creeps)"]
```

## 准备工具 {#prepare}

安装[仓库 SDK 和匹配的 Godot 4.8 .NET 编辑器](../getting-started/installation.md#requirements)。下列命令均从仓库根目录执行。

## 构建与启动 {#project}

```bash
dotnet build Samples/DodgeTheCreeps/DodgeTheCreeps.csproj -c Debug
godot --headless --editor --path Samples/DodgeTheCreeps --import
godot --path Samples/DodgeTheCreeps
```

![Dodge the Creeps 主菜单界面，包含开始新游戏、继续游戏、设置、内容管理与退出入口](/images/tutorials/dodge-the-creeps/menu.png)

## 素材 {#assets}

查看[素材与授权](https://github.com/GeWuYou/GFramework/blob/main/Samples/DodgeTheCreeps/ASSETS.md)。复用素材时请保留对应许可与署名。

## 玩家移动 {#player}

`DodgePlayer` 负责接收 Godot 原生方向输入、限制视口边界并驱动精灵动画，不直接耦合应用层流程编排。

<<< ../../../Samples/DodgeTheCreeps/Gameplay/DodgePlayer.cs#tutorial-movement{csharp}

## 敌人、碰撞与计分 {#world}

`DodgeWorld` 在玩法循环中推进计时器、依据当前内容目录刷怪与计分，并在碰撞发生时通知 `DodgeApp` 结束当前局并退役存档。

<<< ../../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-loop{csharp}

<<< ../../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-collision{csharp}

## 页面和窗口 {#routes}

`DodgeRoutes` 集中声明所有页面、HUD、模态窗口与强类型对话框的层级、输入拦截掩码和暂停策略。暂停页（`Layer = 20`）与设置窗（`Layer = 30`）均启用 `PauseWhileVisible = true` 与 `ContinueProcessingWhenPaused = true`。

<<< ../../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

## 装配服务 {#services}

在 `_Ready` 中，`DodgeApp` 创建绑定主线程的 `SynchronizationContextGameDispatcher`、挂载 `GodotUiRoot`、向共享 `PauseStackManager` 注册 `GodotPauseHandler`，并完成 `SceneRouter`、`UiService` 与 `GodotUiInputBridge` 的接线，最后启动异步初始化（`StartAsync`）。

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-services{csharp}

## 开始游戏 {#start-game}

菜单按钮不直接操作玩法节点，而是调用 `DodgeApp` 上的应用用例。`StartGameAsync(bool restore)` 会校验内容状态、按需加载并恢复存档快照、清空菜单 UI、通过 `SceneRouter` 切入 `"play"` 场景并显示 HUD。

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-start-game{csharp}

## 暂停与设置 {#pause-settings}

游玩中按 **Escape** 打开暂停页，再在其上叠加打开**设置**窗口。由于两个模态路由各自持有共享 `PauseStackManager` 中的一条暂停请求，关闭设置后暂停页仍保持暂停状态，直到返回游戏才恢复玩法。设置修改支持实时预览，确认保存前不会改写落盘偏好。

![Dodge the Creeps 设置窗口，展示音量、语言和按键绑定配置以及保存与取消操作](/images/tutorials/dodge-the-creeps/settings.png)

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.Settings.cs#tutorial-save-settings{csharp}

## 保存与继续 {#save-confirm}

保存操作捕获包含玩家坐标、场上敌人、计时器、竞技场 ID 与确定性随机数状态的独立快照，经 `SaveRepository<DodgeProgress>` 原子落盘并刷新主菜单「继续游戏」可用状态。完整快照与恢复细节见[实现存档](./save-system.md)。

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-save-game{csharp}

## 宿主关闭 {#shutdown}

退出流程中，`DodgeApp` 先取消生命周期令牌、等待所有已观测的异步动作完成，再依次停止 `UiService`、`SceneRouter` 并释放 `PauseStackManager` 与 `GodotFileStorage`，最后退出场景树。

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-shutdown{csharp}

## 自检与导出 {#export}

在仓库根目录执行无头自检以验证玩法、暂停、设置与跨进程存档恢复：

```bash
godot --headless --path Samples/DodgeTheCreeps -- --smoke
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
```

检查标准输出包含 `DODGE_SMOKE_RESULT PASS`，再使用首轮输出的标识执行 `--smoke-continue=<id>` 或 `--persistence-smoke-continue=<id>` 验证新进程读取。导出桌面构建时，安装对应 Godot 4.8 .NET 导出模板并在 Export 面板选择 **Windows Desktop** 或 **Linux Desktop**。

## 加入 DLC 与模组 {#content-extension}

在主菜单打开**内容**页面即可查看和切换内容包或已授权代码模组。运行[内容包](../game/content-packs.md)流程为游戏添加新竞技场、敌人和素材，或实现[代码模组契约](../game/code-mods.md)。务必保持内容 ID 稳定，确保已有存档能正确还原引用的配置记录。

![Dodge the Creeps 内容选择窗口，展示官方与扩展内容包及模组启用状态](/images/tutorials/dodge-the-creeps/content.png)

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "组织进阶 Godot 项目", "description": "将纯 C# 规则与用例抽离到引擎无关的 Core 工程并编写单元测试。", "href": "/tutorials/godot-advanced-project", "badge": "下一篇教程" },
  { "title": "实现存档", "description": "深入了解 DodgeProgress、SaveRepository 与 PrepareLoadAsync。", "href": "/tutorials/save-system", "badge": "存档" },
  { "title": "实现嵌套暂停菜单", "description": "验证暂停页与设置窗口如何独立持有暂停请求。", "href": "/tutorials/pause-system", "badge": "暂停" },
  { "title": "迁移版本化存档", "description": "拆解 DodgeProgressMigration 的 v1->v2 升级与 v3->v2 有损降级。", "href": "/tutorials/data-migration", "badge": "迁移" }
]' />
