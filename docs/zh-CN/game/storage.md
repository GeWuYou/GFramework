---
title: "文件存储"
description: "将业务键映射到文件，用 ScopedStorage 隔离子系统，通过 IStorageBackup 保留逐字节快照，并用 InMemoryStorage 实现零磁盘测试。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["FileStorage", "ScopedStorage", "BackupScopedStorage", "ExclusiveBackupScopedStorage", "InMemoryStorage", "IStorage", "IStorageBackup", "IExclusiveSnapshotStorage", "StorageSnapshot", "DocumentStorageExtensions"]
difficulty: "beginner"
---

# 文件存储 {#overview}

存储层将逻辑业务键（如 `"profile/score"`）映射到物理文件或内存缓冲区，并统一提供防路径逃逸、按键异步锁与原子替换能力。持久化版本化存档与玩家偏好时优先选择[数据与版本化存档](./data.md)；需要底层键值存储、逐字节备份或在组合根装配后端时直接使用存储层。

## 存储实现选型

| 实现类型 | 所属包 | 实现接口 | 适用场景 |
| --- | --- | --- | --- |
| `FileStorage` | `GeWuYou.GFramework.Game` | `IFileStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage`、`IDisposable` | 桌面或服务端 .NET 宿主在本地根目录下管理文件 |
| `ScopedStorage` | `GeWuYou.GFramework.Game` | 仅 `IScopedStorage`（`IStorage`） | 为任意基础 `IStorage` 分配隔离前缀（如 `"profile"`），不伪造快照备份接口 |
| `BackupScopedStorage` / `ExclusiveBackupScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage`、`IStorageBackup`（排他子类额外实现 `IExclusiveSnapshotStorage`） | 通过 `ScopedStorage.Create(inner, prefix)` 创建，严格按底层能力透传无损快照与独占新建，绝不在运行期抛出 `NotSupportedException` |
| `InMemoryStorage` | `GeWuYou.GFramework.Game` | `IStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage` | 单元测试与无头冒烟运行时的零磁盘隔离（兼容 `user://` 前缀键） |
| `GodotFileStorage` | `GeWuYou.GFramework.Godot` | `IStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage` | Godot 4.8 宿主访问 `user://` 与 `res://` 路径（见[Godot 存储](../godot/storage.md)） |

## 基础类型读写与作用域隔离

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
var profile = ScopedStorage.Create(files, "profile");

await profile.WriteAsync("score", 42).ConfigureAwait(false);
int score = await profile.ReadAsync<int>("score").ConfigureAwait(false);
```

- `FileStorage` 在根目录下按相对键组织文件，自动拒绝越出根目录的路径逃逸。
- 推荐使用 `ScopedStorage.Create(inner, prefix)` 为各子系统划分前缀，按底层实际能力返回 `ScopedStorage`、`BackupScopedStorage` 或 `ExclusiveBackupScopedStorage`；直接 `new ScopedStorage(...)` 仅实现 `IScopedStorage`。
- 创建者持有并释放底层 `FileStorage`（以及其内部创建的 `AsyncKeyLockManager`，除非显式注入了外部锁管理器）。

在单元测试或无头冒烟场景下需要完全隔离磁盘 I/O 时，使用 `InMemoryStorage`。它提供线程安全的 UTF-8 快照存取、虚拟目录查询，并兼容 `user://settings.json` 等前缀键；仅使用快照接口时可省略 `ISerializer` 参数：

```csharp
using GFramework.Game.Storage;

var memory = new InMemoryStorage(); // 仅用于原始快照或 VersionedDocumentStore<T> 时无需传入序列化器
```

<a id="snapshots" name="snapshots"></a>

## 保留原始快照并安全替换存档

`IStorageBackup` 提供与 Schema 无关的逐字节快照接口（`ReadSnapshotAsync`、`WriteSnapshotAsync`、`DeserializeSnapshot<T>`）。当你已有序列化文本/字节，或需要在不丢失 DTO 未知字段的前提下留存逐字节备份时使用快照接口。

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

在临时目录运行后，`GameData/recovery/progress-before-update.json` 完整保留等级 `2` 与 `"extra":"keep me"` 字段，而 `GameData/profile/progress.json` 更新为等级 `3`。

### 原子独占新建（`IExclusiveSnapshotStorage`）

`IExclusiveSnapshotStorage` 提供 `TryCreateSnapshotAsync(key, snapshot, cancellationToken)`：仅当目标键尚不存在时一次性原子创建文档（物理文件存储基于操作系统 `FileMode.CreateNew` 语义），若目标已存在则返回 `false` 且绝不覆盖现有内容。`VersionedDocumentStore<T>` 在针对 `Missing` 结果调用 `SaveGuardedAsync` 时会自动利用该能力。

## 并发、原子性与清理边界

- **同一根目录复用同一实例**：`FileStorage` 对解析到同一路径的单次操作加锁，先将完整载荷写入同目录临时文件，再原子替换目标文件。
- **多步骤流程需要外层协调**：路径锁仅覆盖单次调用；如果其他写入发生在读取与替换之间，备份将遗漏该次修改。读取-备份-替换等多步流程应使用 `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>`、`SaveRepository<TSaveData>` 或应用层统一锁。
- **断电与跨进程边界**：原子文件替换仅针对单文件操作，无法保证突然断电后的磁盘持久性；多个独立进程并发写同一目录需借助外部进程间锁协调。
- **业务自有保留策略**：哪些存档过期、备份保留份数以及重置进度的语义均由游戏定义，仅对业务策略选中的自有键调用 `DeleteAsync`。

## 按读取结果保存与 DI 注册

使用 `VersionedDocumentStore<T>` 写入文档时：

1. 将 `LoadAsync` 返回的完整 `DocumentLoadResult<T>` 传给 `SaveGuardedAsync(value, original)`。
2. `Missing` 仅允许新建（底层支持 `IExclusiveSnapshotStorage` 时原子独占创建）；首次创建后继续传入 `Missing` 会被判定为冲突。
3. `Corrupt` 与 `IncompatibleVersion` 会保留原文件，直到玩家明确同意后显式传入 `confirmRecovery: true`。遇到 `ReadFailed` 必须先重试 `LoadAsync`。
4. 若返回 `DocumentSaveStatus.Conflict`，请重新读取并重新确认；返回 `Saved` 后保留新的指纹（或直接使用 `GuardedDocumentSlot<T>` 自动维护观察状态）。

在 DI 中可通过 `services.AddDocumentStorage(storage)`（位于 `GFramework.Game.Data.DocumentStorageExtensions`）将同一调用方持有的存储实例同时注册为 `IStorage` 与 `IStorageBackup`。检查与写入互斥仅对同进程内共享该存储实例与相同键的协调器生效；所有文档停止后由调用方释放存储实例。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `IStorage` | `GFramework.Core.Abstractions.Storage` | 类型化同步/异步读写、存在性检查、删除与目录查询 | 线程安全性由具体实现定义 |
| `IStorageBackup` | `GFramework.Game.Abstractions.Storage` | 无损 `StorageSnapshot` 读写与 `DeserializeSnapshot<T>` | 纳入按键锁串行化；原子替换目标文件 |
| `IExclusiveSnapshotStorage` | `GFramework.Game.Abstractions.Storage` | 通过 `TryCreateSnapshotAsync` 实现不存在时原子新建 | 消除 `Missing` 键的首次建档竞态 |
| `FileStorage` | `GFramework.Game.Storage` | 本地文件系统实现，带临时文件原子替换与防路径逃逸 | 按键异步锁；由调用方释放实例 |
| `ScopedStorage` | `GFramework.Game.Storage` | 仅实现 `IScopedStorage` 的基础前缀包装；通过 `Create(inner, prefix)` 精确选择能力子类 | 不释放内部包装的底层存储 |
| `BackupScopedStorage` / `ExclusiveBackupScopedStorage` | `GFramework.Game.Storage` | 严格遵循里氏替换的作用域子类，分别透传 `IStorageBackup` 与 `IExclusiveSnapshotStorage` | 构造期校验底层能力；嵌套 `Scope(...)` 保持同等能力 |
| `InMemoryStorage` | `GFramework.Game.Storage` | 基于互斥锁的内存 UTF-8 存储，用于测试与无头运行 | 线程安全；支持 `user://` 键；`ISerializer` 可选 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "数据与版本化存档", "description": "在 IStorageBackup 之上构建指纹守卫文档或多槽位存档仓库。", "href": "/game/data", "badge": "持久化"},
  {"title": "JSON 序列化", "description": "配置基于 System.Text.Json 的 JsonSerializer，或了解源生成委托。", "href": "/game/serialization", "badge": "序列化"},
  {"title": "Godot 存储", "description": "使用 GodotFileStorage 安全映射 user:// 与 res:// 路径。", "href": "/godot/storage", "badge": "Godot"}
]' />
