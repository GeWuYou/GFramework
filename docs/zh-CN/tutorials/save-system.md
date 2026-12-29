---
title: "实现存档"
description: "设计可确定性恢复的 IData 快照，通过 GodotFileStorage、JsonSaveDocumentCodec 与 SaveMigrationGraph 原子落盘，并在重启后安全继续。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["IData", "JsonSaveDocumentCodec", "SaveMigrationGraph", "VersionedDocumentStore<T>", "GuardedSaveWorkflow", "GodotFileStorage"]
difficulty: "intermediate"
---

# 实现存档 {#overview}

可靠的游戏存档不仅仅是把几个字段序列化到磁盘：你需要能确定性重建局面的独立快照、崩溃时也不会写坏文件的原子落盘、面向版本迁移与内容缺失的确认流程，以及一局结束后的清档规则。本教程基于 `Samples/DodgeTheCreeps` 拆解完整的保存与继续流程。

```mermaid
flowchart LR
    World["运行中玩法 (DodgeWorld)"] --> Capture["捕获快照 (DodgeProgress : IData)"]
    Capture --> Repo["JsonSaveDocumentCodec + DodgeSaveStore (VersionedDocumentStore / GuardedSaveWorkflow)"]
    Repo --> Storage["GodotFileStorage (user:// 原子替换写入)"]
    Storage --> Load["重启后调用 PrepareLoadAsync(slot)"]
    Load --> Decision{"需要迁移或确认?"}
    Decision -- "是" --> Confirm["弹窗确认 -> CommitPreparedAsync"]
    Decision -- "否" --> Restore["恢复玩法世界状态"]
    Confirm --> Restore
    Restore --> End["游戏结束 -> 退役该局存档槽位"]
```

## 前置条件与目标

- **前置条件**：了解 [Godot 读写路径](../godot/storage.md) 与 [Dodge the Creeps 完整示例](./godot-complete-project.md)。
- **学习目标**：定义实现 `IData` 的快照 DTO、通过零反射 `JsonSaveDocumentCodec` 与 `GodotFileStorage`（或 `VersionedDocumentStore<T>` / `GuardedSaveWorkflow`）保存、在重启后执行准备加载与提交，并用持久化自检验证跨进程读取。

## 定义快照 {#snapshot}

创建实现 `IData` 的纯数据 DTO，记录重建局面所需的全部状态。`DodgeProgress` 保存了玩家位置与朝向、当前竞技场 ID、分数与计分小数计时器、刷怪与保护计时器、确定性随机数种子/状态以及场上全部敌人的位置与速度：

<<< ../../../Samples/DodgeTheCreeps/DodgeProgress.cs{csharp}

::: tip 保持快照与引擎无关
快照中尽量只保存基本类型（`float`、`int`、`ulong`、`string`）和纯嵌套 DTO，避免直接序列化 Godot `Node` 引用或带引擎隐式状态的对象。这样既便于跨版本迁移，也方便在纯 C# 中做单元测试。
:::

## 创建仓库并保存 {#repository}

玩家存档必须使用 `GodotFileStorage` 配合 `user://` 路径（切勿写入 `res://`）。可在零反射 `JsonSaveDocumentCodec` 与 `SaveMigrationGraph` 之上封装薄游戏存档存储（如示例中的 `DodgeSaveStore`，或直接使用 `GFramework.Game.Data` 中的 `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` / `SaveCatalogStore<TEntry, TPayload>`）；保存时捕获快照、等待落盘完成后再清除脏状态并刷新「继续游戏」按钮：

<<< ../../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-save-game{csharp}

## 加载、恢复和清档 {#restore}

当玩家选择**继续游戏**时：
1. 调用 `PrepareLoadAsync` 读取存档并检测版本号与内容包依赖，先在内存中规划转换，**不**急于改写磁盘原文件。
2. 若准备结果提示存在有损迁移或缺失内容包需要玩家决定，弹出确认框；玩家拒绝时立即中止，不改动当前世界或磁盘文件。
3. 玩家确认后调用 `CommitPreparedAsync`（先留存无损原字节备份再写入新版本文档），并从成功结果中的 `DodgeProgress` 恢复世界。
4. 一局结束后（例如玩家碰撞死亡），按游戏规则退役该局存档槽位，避免已结束的对局在重启后仍可继续。

版本转换步骤编写方式见[迁移版本化存档](./data-migration.md)。

## 验证

在仓库根目录运行持久化无头自检，再用首轮输出的标识启动第二个进程验证跨进程恢复：

```bash
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke-continue=<printed-id>
```

确认两次运行均输出 `DODGE_SMOKE_RESULT PASS`，且玩家坐标、分数与竞技场状态被精确还原。

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "迁移版本化存档", "description": "使用 SaveMigrationGraph 定义升级与有损降级转换步骤。", "href": "/tutorials/data-migration", "badge": "下一篇教程" },
  { "title": "Godot 读写路径", "description": "回顾 res:// 与 user:// 边界以及原子快照写入。", "href": "/godot/storage", "badge": "存储" },
  { "title": "版本化存档仓库", "description": "了解多槽位管理、自动备份与模组数据持久化。", "href": "/game/data", "badge": "参考指南" }
]' />
