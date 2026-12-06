---
title: "Godot 读写路径"
description: "为导出资源和玩家文件选择正确的存储路径。"
---

# Godot 读写路径 {#overview}

打包文件使用 `res://`，玩家设置、进度和备份使用 `user://`。`GodotFileStorage` 通过 Godot 文件 API 读取 `res://`，包括 PCK 中的文件。请在导出预设中包含原始 JSON 文件。对 `res://` 执行写入或删除会抛出 `NotSupportedException`，存档快照也拒绝资源路径。

## 保存已有 JSON 格式 {#save-json}

将游戏已有的 `ISerializer` 传给存储，沿用 JSON 字段命名、转换器和其他配置。在组合根创建并持有存储实例。

```csharp
using GFramework.Godot.Storage;

using var storage = new GodotFileStorage(gameSerializer);
```

设置界面保存编辑后的音量时，通过共享实例把现有的设置 DTO 写回原文件。

```csharp
await storage.WriteAsync("user://settings/player.json", settings);
```

如果游戏已经生成完整的 JSON 字符串，先将原文编码为 UTF-8，再通过快照 API 写入这些字节。将整段字符串交给 JSON 序列化器会把它编码成一个 JSON 字符串值。如果已有原始文件字节，直接传给 `StorageSnapshot`。

```csharp
using System.Text;
using GFramework.Game.Abstractions.Storage;

await storage.WriteSnapshotAsync(
    "user://settings/player.json",
    new StorageSnapshot(Encoding.UTF8.GetBytes(json)));
```

从 Godot 线程调用 `user://` 文件操作，存储会在首次等待前解析物理路径。持续读写时复用一个存储实例，使同一键的操作共用一把锁。存储先在目标目录的临时文件中写完全部 JSON，再一次替换目标文件。写入会创建所需的父目录并保留指定文件名。原子替换只覆盖单个文件，断电后能否保留数据取决于底层文件系统。

玩家文件或父目录不存在时，`ExistsAsync` 返回 `false`，`ReadAsync` 抛出 `FileNotFoundException`，`DeleteAsync` 直接完成。`Read(key, fallback)` 在文件缺失时返回默认值。访问失败和无效 JSON 的错误会传给调用方。备份若需保留原始字节，使用 `ReadSnapshotAsync` 和 `WriteSnapshotAsync`。存档槽位和迁移见[版本化存档仓库](../game/data.md)。

## 本地诊断包示例

例如，玩家从设置页导出存档写入失败的诊断。将以下数据写入本地 ZIP，由玩家决定是否分享。

| 条目 | 内容 | 采集方式 |
| --- | --- | --- |
| `summary.json` | 游戏版本、存档格式版本、操作及错误分类 | 按字段白名单生成。用「存档目录」等固定标签替换绝对路径，用稳定错误码表示异常。 |
| `events.jsonl` | 最近发生的操作与结果 | 以环形缓冲区保留最近 200 条结构化事件。给每条记录和总字节数设上限，例如每条 1 KiB、最多 200 KiB。仅序列化操作代码、结果代码和相对时间。 |
| `save.json` | 玩家主动选择附带的存档副本 | 默认关闭「附带存档」。导出前展示将包含的条目。确认后从应用选定的存档槽读取快照，大小超限时跳过，并在摘要中说明。 |

玩家取消时结束本次导出。确认后在选定目录中创建临时 ZIP，关闭归档并成功写完后再移动到最终文件名。失败时清理临时文件，向玩家显示失败结果。日志使用上述白名单，避免打包原始异常对象、进程命令行、环境变量、身份令牌和用户目录。存档可能包含玩家输入，附带前明确提示。

存档附件用同一存储实例的 `ReadSnapshotAsync` 保留原始文件字节。项目应在接受附件前应用大小限制，并在 ZIP 中使用固定条目名。ZIP 生成和玩家确认由项目负责，框架提供的原始字节读写见[快照与安全替换](../game/storage.md#snapshots)。
