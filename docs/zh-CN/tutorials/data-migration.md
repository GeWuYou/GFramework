---
title: "迁移版本化存档"
description: "用 SaveMigrationStep 与 SaveMigrationGraph 定义无损升级与有损降级步骤，确认风险变更后再安全提交。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0) / .NET"
key_apis: ["SaveMigrationStep", "SaveMigrationGraph", "SaveDataBlock", "JsonSaveDocumentCodec", "VersionedDocumentStore<T>", "GuardedSaveWorkflow"]
difficulty: "intermediate"
---

# 迁移版本化存档 {#overview}

随着玩法迭代、字段重构或玩家在测试分支与正式版之间切换，存档格式不可避免地会演进。与其在业务 DTO 中散落大量 `if (version < 2)` 兼容判断，不如把版本转换建模为纯数据变换步骤（`SaveMigrationStep`）并组合成 `SaveMigrationGraph`，再通过「先准备、按需确认、最后备份提交」的两阶段流程防止误覆盖原存档。

```mermaid
flowchart LR
    V1["v1 稀疏旧存档"] -- "无损升级步骤 (1 -> 2)" --> V2["v2 当前结构 (完整棋盘状态)"]
    V3["v3 未来 / 测试版存档"] -- "有损降级步骤 (3 -> 2, isLossy: true)" --> V2
    V2 --> Prepare["PrepareLoadAsync()"]
    Prepare --> Check{"需要玩家确认?"}
    Check -- "拒绝" --> Abort["保持磁盘原文件不变"]
    Check -- "确认" --> Commit["先留存原字节备份 -> CommitPreparedAsync()"]
```

## 前置条件与目标

- **前置条件**：已阅读[实现存档](./save-system.md)与[版本化存档仓库](../game/data.md)。
- **学习目标**：构建包含升级步骤（`1 -> 2`）与有损降级步骤（`3 -> 2`）的 `SaveMigrationGraph`，掌握 `PrepareLoadAsync` → 确认 → `CommitPreparedAsync` 安全提交流程。

## 定义转换 {#migration}

每条 `SaveMigrationStep` 对历史 `SaveDataBlock` 执行纯数据变换（不构造任何当前业务 DTO 或 Godot 节点），通过深拷贝 `JsonObject` 保持输入不可变，并返回标明目标版本号的新 `SaveDataBlock`。会丢弃字段的步骤（如 `3 -> 2` 降级丢弃不支持的未来模式）需显式标记 `isLossy: true`：

<<< ../../../Samples/DodgeTheCreeps/DodgeProgressMigration.cs{csharp}

::: warning 保持迁移步骤纯粹无副作用
切勿在 `SaveMigrationStep` 内原地修改 `block.Data`，也不要访问磁盘或引擎对象。始终在 `(JsonObject)block.Data.DeepClone()` 上变换并检查 `cancellationToken`，确保中途取消不会污染任何状态。
:::

## 准备并提交 {#commit}

将迁移图接入 `VersionedDocumentStore<T>` 或基于 `JsonSaveDocumentCodec` + `IStorage` 的存档存储后，按两个明确阶段执行加载：

1. **准备阶段（`PrepareLoadAsync`）**：读取槽位文件，在 `SaveMigrationGraph` 中查找从存档版本到当前版本的转换路径，并在内存中试运行迁移。此时磁盘文件尚未发生任何修改。
2. **检查与确认**：检查准备结果是否需要玩家确认（只要路径经过任一 `isLossy: true` 步骤或检测到内容包缺失即会触发）。若玩家拒绝，直接中止流程，原存档保持不动。
3. **提交阶段（`CommitPreparedAsync`）**：先为原存档字节建立无损备份，再原子替换写入新版本文档，并返回反序列化后的 `T` 快照供玩法恢复。

## 验证

在项目中重点覆盖以下三条路径（并参考 `Samples/DodgeTheCreeps` 的 `--persistence-smoke`）：
- **旧版升级（`v1 -> v2`）**：读取稀疏旧文档，补齐默认棋盘字段并成功提交。
- **有损降级（`v3 -> v2`）**：提交前触发确认；拒绝时磁盘 `v3` 文件逐字节不变，确认后自动留存原备份并落盘 `v2`。
- **缺失内容包**：提示恢复或备份而非在恢复场景时直接崩溃。

```bash
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "实现存档", "description": "回顾 DodgeProgress 快照设计与 JsonSaveDocumentCodec / VersionedDocumentStore 基础接入。", "href": "/tutorials/save-system", "badge": "存档" },
  { "title": "版本化存档仓库", "description": "深入了解 PrepareLoadAsync 返回结构、自动备份与多槽位策略。", "href": "/game/data", "badge": "参考指南" },
  { "title": "Godot 读写路径", "description": "了解 GodotFileStorage 如何通过 StorageSnapshot 保留原字节备份。", "href": "/godot/storage", "badge": "存储" }
]' />
