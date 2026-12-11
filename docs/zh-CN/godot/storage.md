---
title: "Godot 读写路径"
description: "为导出资源和玩家文件选择正确的存储路径。"
---

# Godot 读写路径 {#overview}

打包文件使用 `res://`，玩家设置、进度和备份使用 `user://`。`GodotFileStorage` 通过 Godot 文件 API 读取 `res://`，包括 PCK 中的文件。请在导出预设中包含原始 JSON 文件。对 `res://` 执行写入或删除会抛出 `NotSupportedException`，存档快照也拒绝资源路径。

## 保存已有 JSON 格式 {#save-json}

将游戏已有的 `ISerializer` 传给存储，沿用 JSON 字段命名、转换器和其他配置。在组合根创建并持有存储实例。如果仅使用原始字节快照（`ReadSnapshotAsync` / `WriteSnapshotAsync`，例如搭配 `VersionedDocumentStore<T>` 与源生成 JSON）、存在性检查、删除或目录接口，可直接省略序列化器（`new GodotFileStorage()`）。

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

从 Godot 线程调用 `user://` 文件与目录操作，存储会在首次等待前解析物理路径，并在托管文件系统上执行读写与目录列举。持续读写时复用一个存储实例，使同一键的操作共用一把锁。存储先在目标目录的临时文件中写完全部 JSON，再一次替换目标文件。写入会创建所需的父目录并保留指定文件名。原子替换只覆盖单个文件，断电后能否保留数据取决于底层文件系统。

玩家文件或父目录不存在时，`ExistsAsync` 返回 `false`，`ReadAsync` 抛出 `FileNotFoundException`，`DeleteAsync` 直接完成。`Read(key, fallback)` 在文件缺失时返回默认值。访问失败和无效 JSON 的错误会传给调用方。备份若需保留原始字节，使用 `ReadSnapshotAsync` 和 `WriteSnapshotAsync`。存档槽位和迁移见[版本化存档仓库](../game/data.md)。

## 本地诊断包示例

例如，玩家从设置页导出存档写入失败的诊断。将以下数据写入本地 ZIP，由玩家决定是否分享。

| 条目 | 内容 | 采集方式 |
| --- | --- | --- |
| `summary.json` | 游戏版本、存档格式版本、附件状态 | 按字段白名单生成。以固定状态代码说明是否附带及超限。 |
| `events.jsonl` | 最近发生的操作与结果 | 缓冲区保留最近 200 条。每条只包含数值操作代码、结果代码和相对时间，并核对在 128 字节以内。 |
| `save.json` | 玩家主动选择附带的存档副本 | 默认关闭「附带存档」。导出前展示将包含的条目。确认后从应用选定的存档槽读入有界字节。示例上限为 64 KiB，超限时跳过，并在摘要中说明。 |

玩家取消时结束本次导出。确认后在选定目录中创建临时 ZIP，关闭归档并成功写完后再移动到最终文件名。失败时清理临时文件，向玩家显示失败结果。日志使用上述白名单，避免打包原始异常对象、进程命令行、环境变量、身份令牌和用户目录。存档可能包含玩家输入，附带前明确提示。

示例在读取中只允许读到 64 KiB 加一个字节，用最后一个字节识别超限。附件保留原始字节，ZIP 使用固定条目名。`ReadSnapshotAsync` 会读入完整文件，适用于应用已知大小的存档快照或备份。诊断附件用示例中的有界读取。ZIP 生成和玩家确认由项目负责。框架的快照接口见[快照与安全替换](../game/storage.md#snapshots)。

运行 [本地诊断包示例](../../../Samples/GodotIntegration/GettingStarted/LocalDiagnosticsExample.cs)。完成 [Godot 示例的构建和资源导入](../../../Samples/GodotIntegration/README.md) 后执行：

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --diagnostics-example
```

示例使用合成存档，在 `user://diagnostics-example/<运行标识>/` 生成三份 ZIP 并重新读取核对。`summary-only.zip` 对应默认导出，`with-save.zip` 包含已同意附带的存档，`oversized-save.zip` 仅记录附件超限。
