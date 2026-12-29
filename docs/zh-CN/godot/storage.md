---
title: "Godot 读写路径"
description: "区分 res:// 与 user:// 路径边界，使用 GodotFileStorage 执行原子 JSON 与原始字节快照写入，并安全导出本地诊断包。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotFileStorage", "StorageSnapshot", "IStorage"]
difficulty: "intermediate"
---

# Godot 读写路径 {#overview}

Godot 严格区分只读打包资产（`res://`）与可写用户数据（`user://`）。`GFramework.Godot.Storage.GodotFileStorage` 实现了全异步 `IStorage`（含一等 `ReadSnapshotAsync`、`WriteSnapshotAsync`、`TryCreateSnapshotAsync`）与 `IDisposable`，提供按键细粒度异步锁与「先写临时文件再原子替换」的安全落盘。

| 路径前缀 | 用途 | 读取支持 | 写入 / 删除 / 快照支持 |
| --- | --- | --- | --- |
| `res://` | 打包资源、随 PCK 发布的静态 JSON 表 | 支持（在首次 `await` 前于调用方的 Godot 线程同步通过 `FileAccess` 读取，需在导出预设中包含原始 JSON 文件） | **不支持** — 写入或删除抛出 `NotSupportedException`；快照 API 抛出 `ArgumentException` |
| `user://` | 玩家设置、存档槽位、备份与本地导出 | 支持（在首次 `await` 前经 `ProjectSettings.GlobalizePath` 解析为物理路径） | 支持 — 写入同目录临时文件后一次替换目标文件 |

::: warning 在 Godot 主线程发起 `user://` 与 `res://` 操作
`GodotFileStorage` 在**首次 `await` 之前**完成 `user://` 路径解析（`ProjectSettings.GlobalizePath`）与只读 `res://` 的 `FileAccess` / `DirAccess` 访问，绝不在 `ConfigureAwait(false)` 之后跨线程调用 Godot 原生文件 API。请从 Godot 主线程发起操作，并长期复用同一个 `GodotFileStorage` 实例，确保同一路径键的并发读写共用同一把锁。
:::

## 保存已有 JSON 格式 {#save-json}

将游戏已有的 `ISerializer` 传给 `GodotFileStorage`，沿用原有的 JSON 字段命名、转换器和其他配置；在组合根创建并长期持有该存储实例。如果仅使用原始字节快照（`ReadSnapshotAsync`、`WriteSnapshotAsync`、`TryCreateSnapshotAsync`，例如搭配 `VersionedDocumentStore<T>` 与源生成 JSON）、存在性检查、删除或目录列举接口，可直接省略序列化器（`new GodotFileStorage()`）。

```csharp
using GFramework.Godot.Storage;

using var storage = new GodotFileStorage(gameSerializer);
```

通过该共享实例直接写回已有的设置或进度 DTO：

```csharp
await storage.WriteAsync("user://settings/player.json", settings);
```

如果游戏已经生成完整的 JSON 字符串，请先编码为 UTF-8 字节并通过快照 API 写入，而不要传给 `WriteAsync<string>`（否则会被二次编码成 JSON 字符串值）。如果已有原始文件字节，直接传给 `StorageSnapshot`：

```csharp
using System.Text;
using GFramework.Core.Abstractions.Storage;

await storage.WriteSnapshotAsync(
    "user://settings/player.json",
    new StorageSnapshot(Encoding.UTF8.GetBytes(json)));
```

### 缺失文件与原子替换语义

- **自动建目录与原子替换**：写入会自动创建缺失的父目录，先在目标目录的临时文件中写完全部内容，再一次替换目标文件并保留指定文件名。原子替换仅覆盖单个文件，断电后能否保留数据取决于底层文件系统。
- **文件缺失行为**：目标文件或父目录不存在时，`ExistsAsync` 返回 `false`，`ReadAsync` 抛出 `FileNotFoundException`，`DeleteAsync` 直接成功返回；权限错误与非法 JSON 异常会直接抛给调用方。
- **无损备份与版本化存档**：需要逐字节保留原始文件用于备份时使用 `ReadSnapshotAsync` / `WriteSnapshotAsync`；存档槽位与版本迁移见[版本化文档与存档工作流](../game/data.md)。

## 本地诊断包示例 {#diagnostics-bundle}

当玩家在设置页导出存档写入失败的排查信息时，应基于严格字段白名单生成本地 ZIP 供玩家自行决定是否分享，而不要收集原始异常或环境信息：

| 条目 | 内容 | 采集方式 |
| --- | --- | --- |
| `summary.json` | 游戏版本、存档格式版本、附件状态 | 按字段白名单生成，以固定状态代码说明是否附带存档及是否超限。 |
| `events.jsonl` | 最近发生的操作与结果 | 环形缓冲区保留最近 200 条；每条仅含数值操作码、结果码与相对时间，并核对不超过 128 字节。 |
| `save.json` | 玩家主动选择附带的存档副本 | 默认关闭「附带存档」。导出前展示清单，确认后以有界字节读取选定槽位（示例上限 64 KiB + 1 哨兵字节用于检测超限），超限时跳过并在摘要中说明。 |

- 玩家取消时立即终止导出。确认后在目标目录中写入临时 ZIP，关闭归档后再移动到最终文件名；失败时清理临时文件并提示结果。
- 日志严格遵守白名单，避免打包原始异常对象、进程命令行、环境变量、身份令牌与本地用户目录；存档可能包含玩家输入文本，附带前务必明确提示。
- `ReadSnapshotAsync` 会读入完整文件，适合应用已知大小的存档备份（参见[快照与安全替换](../game/storage.md#snapshots)）；诊断附件应采用有界读取。

构建并导入[Godot 运行示例](./runtime-sample.md)后，可直接运行[本地诊断包示例](../../../Samples/GodotIntegration/GettingStarted/LocalDiagnosticsExample.cs)：

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --diagnostics-example
```

示例使用合成存档，在 `user://diagnostics-example/<运行标识>/` 生成并核对三份归档：`summary-only.zip`（默认导出）、`with-save.zip`（同意附带存档）以及 `oversized-save.zip`（记录附件超限）。

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotFileStorage` | `GFramework.Godot.Storage` | 从 Godot 主线程发起 `user://` 调用 | 实现 `IDisposable`；在宿主停止所有写入方后释放。 |
| `StorageSnapshot` | `GFramework.Core.Abstractions.Storage` | 线程安全不可变字节快照 | 用于无损备份与原始 UTF-8 快照读写。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "实现存档教程", "description": "结合 VersionedDocumentStore 与 GodotFileStorage 持久化可恢复快照。", "href": "/tutorials/save-system", "badge": "教程" },
  { "title": "应用 Godot 设置", "description": "直接通过 SettingsModel 协调设置文件的合并保存与退出刷新。", "href": "/godot/setting", "badge": "设置" },
  { "title": "通用存储与快照", "description": "深入了解原子替换、备份策略与独占快照创建。", "href": "/game/storage", "badge": "Game" },
  { "title": "迁移版本化存档", "description": "用 SaveMigrationGraph 定义升级与降级步骤。", "href": "/tutorials/data-migration", "badge": "迁移" }
]' />
