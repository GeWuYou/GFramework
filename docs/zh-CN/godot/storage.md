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
