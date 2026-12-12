---
title: "文件存储"
description: "把业务键映射到文件，用作用域隔离子系统数据。"
---

# 文件存储 {#overview}

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
var profile = new ScopedStorage(files, "profile");

await profile.WriteAsync("score", 42);
int score = await profile.ReadAsync<int>("score");
```

`FileStorage` 在根目录下用相对键组织文件。将键定义为业务标识，用 `ScopedStorage` 给同一存储中的各子系统分配前缀。由创建者释放底层存储。

在单元测试或无头冒烟场景下需要完全隔离磁盘 I/O 时，可使用 `InMemoryStorage`。它同时实现 `IStorage` 与 `IStorageBackup`，提供线程安全的 UTF-8 快照存取、虚拟目录查询，并兼容 `user://settings.json` 等前缀键；仅使用快照接口时可省略序列化器参数。

<a id="snapshots" name="snapshots"></a>

## 保留原始快照并安全替换存档

在 .NET 工程中安装 `GeWuYou.GFramework.Game`，使用 `FileStorage` 和 `IStorageBackup`。该控制台示例创建初始存档，将原始字节备份到恢复文件，然后用已序列化的 JSON 替换存档。请在临时工程中运行，每次运行都会写入并替换同一组文件。

```csharp
using System.Text;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
IStorageBackup snapshots = files;

const string saveKey = "profile/progress";
const string recoveryKey = "recovery/progress-before-update";

await snapshots.WriteSnapshotAsync(saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":2,"extra":"keep me"}"""))).ConfigureAwait(false);
StorageSnapshot original = await snapshots.ReadSnapshotAsync(saveKey).ConfigureAwait(false);
await snapshots.WriteSnapshotAsync(recoveryKey, original).ConfigureAwait(false);

await snapshots.WriteSnapshotAsync(saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":3,"extra":"keep me"}"""))).ConfigureAwait(false);
```

预期 `GameData/recovery/progress-before-update.json` 保留等级 2，当前存档为等级 3。已有游戏可使用其配置好的序列化器读写对象。已有序列化文本、原始文件字节或需要保留 DTO 未知字段的逐字节备份时，使用快照。

同一个存档根目录应复用同一存储实例。`FileStorage` 对解析到同一路径的操作加锁，先将完整内容写入同目录的临时文件，再替换目标。路径锁只覆盖单次调用。如果其他写入在读取后、替换前完成，备份就不会包含这次更新。应用应为同一存档加锁，覆盖读取、备份、替换整个流程，并让所有对该存档的写入使用同一把应用层锁。等待写入完成并向调用方报告 I/O 错误。原子替换只涵盖一个文件，无法保证断电恢复。多个独立进程需要共享协调机制。

哪些存档过期、何时清理、备份保留多久、重置进度有什么含义，由游戏决定。只对业务策略选中的自有键调用 `DeleteAsync`。`SaveRepository<TSaveData>` 提供版本化槽位、迁移、确认和恢复流程。Godot 工程要使用 `user://` 或 `res://` 时，改用 `GeWuYou.GFramework.Godot` 的 `GodotFileStorage`，遵循其线程与路径约束。

保存进度和偏好时，在存储之上选择[数据仓库](../game/data.md)。原生路径映射见[Godot 存储](../godot/storage.md)。

## 按读取结果保存

保留 `VersionedDocumentStore<T>.LoadAsync` 的原始结果，传给同一文档的 `SaveGuardedAsync(value, original)`。缺失只允许新建，正常读取则核对指纹。损坏或版本不兼容时先保留原文件，用户明确同意重建后才传 `confirmRecovery: true`。读取失败必须先重试读取。若返回 Conflict，请重新读取并重新确认，保存成功后重新加载并保留完整结果，或用已保存的值和返回的新指纹构造 Valid 结果。首次创建后继续传 Missing 会被视为再次建档。

`services.AddDocumentStorage(storage)` 以同一实例提供 IStorage 与 IStorageBackup，调用者在文档停止后释放它。检查与写入只对同进程内使用同一存储实例、同一键的协调器串行化。跨进程或绕过协调器的写入需要后端另行提供互斥。
