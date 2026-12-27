---
title: "文件存储与快照"
description: "用防路径逃逸的 FileStorage、严格遵循里氏替换的 ScopedStorage 家族与逐字节快照接口 IStorageBackup，安全管理磁盘与内存存储。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["FileStorage", "ScopedStorage", "BackupScopedStorage", "ExclusiveBackupScopedStorage", "InMemoryStorage", "IStorage", "IStorageBackup", "IExclusiveSnapshotStorage", "StorageSnapshot", "DocumentStorageExtensions"]
difficulty: "beginner"
---

# 文件存储与快照 {#overview}

直接用 `File.WriteAllText` 写游戏存档听起来只要一行代码，但真正上线后会迅速撞上三堵墙：玩家或模组传入一个 `../../other` 键名就把目录写穿了；两个系统同时读写同一个文件引发 `IOException` 或内容撕裂；最要命的是写到一半进程崩溃，目标文件直接变成 0 字节的空壳。

GFramework 的存储层把逻辑业务键（如 `"profile/score"`）映射到底层文件或内存缓冲区，把**路径逃逸防护、按键异步串行锁、临时文件原子替换、逐字节无损快照与零磁盘单元测试**统一下沉到这一层，让上层的[数据与版本化存档](./data.md)和[玩家设置](./setting.md)不必再关心操作系统文件细节。

## 何时使用与何时不要用 {#when-to-use}

- **什么时候直接使用存储层**：
  - 在组合根装配底层持久化后端（`FileStorage`、`GodotFileStorage`、`InMemoryStorage`）；
  - 用 `ScopedStorage.Create(inner, prefix)` 为不同子系统划分隔离目录前缀；
  - 需要与 Schema 无关的逐字节快照备份（`IStorageBackup`）或原子独占建档（`IExclusiveSnapshotStorage`）。
- **什么时候不要直接用底层 `IStorage` 拼逻辑**：
  - 如果你要做玩家多槽位存档、版本迁移或防损坏覆盖，请直接用[数据与版本化存档](./data.md)里的 `SaveRepository<TSaveData>` 或 `GuardedDocumentSlot<T>`，不要自己手写“先读再备份再覆盖”的多步骤文件操作。

## 存储实现选型 {#implementations}

| 实现类型 | 所属包 | 实现的核心接口 | 适用场景 |
| --- | --- | --- | --- |
| `FileStorage` | `GeWuYou.GFramework.Game` | `IFileStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage`、`IDisposable` | 桌面或服务端纯 .NET 宿主在指定根目录下读写本地文件 |
| `GodotFileStorage` | `GeWuYou.GFramework.Godot` | `IStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage` | Godot 4.8 宿主安全访问 `user://` 与 `res://` 路径（见[Godot 读写路径](../godot/storage.md)） |
| `InMemoryStorage` | `GeWuYou.GFramework.Game` | `IStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage` | 单元测试与无头模拟的零磁盘隔离（兼容 `user://` 键，且 `ISerializer` 可选） |
| `ScopedStorage` | `GeWuYou.GFramework.Game` | 仅 `IScopedStorage`（继承自 `IStorage`） | 为任意基础 `IStorage` 附加隔离前缀，不伪造不支持的快照接口 |
| `BackupScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage`、`IStorageBackup` | 底层支持无损快照时的作用域包装器（构造期校验） |
| `ExclusiveBackupScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage`、`IStorageBackup`、`IExclusiveSnapshotStorage` | 底层同时支持快照与原子独占建档时的完整能力包装器 |

## 严格里氏替换的 `ScopedStorage` 家族（v4.0） {#scoped-storage}

在早期版本里，作用域包装器如果统一声明实现 `IStorageBackup`，一旦底层传入的是一个仅实现 `IStorage` 的简单存储，调用方在类型检查通过后却会在运行期突然吃到 `NotSupportedException`——这违反了里氏替换原则（LSP）。

从 **v4.0** 起，`ScopedStorage` 拆分为能力精确匹配的继承层级：

```mermaid
flowchart TD
    Factory["ScopedStorage.Create(inner, prefix)"] --> CheckBackup{"inner is IStorageBackup?"}
    CheckBackup -->|是| CheckExcl{"inner is IExclusiveSnapshotStorage?"}
    CheckExcl -->|是| EBS["ExclusiveBackupScopedStorage<br/>(IScopedStorage + IStorageBackup + IExclusiveSnapshotStorage)"]
    CheckExcl -->|否| BS["BackupScopedStorage<br/>(IScopedStorage + IStorageBackup)"]
    CheckBackup -->|否| CheckExclOnly{"inner is IExclusiveSnapshotStorage?"}
    CheckExclOnly -->|是| EOS["内部排他作用域包装器<br/>(IScopedStorage + IExclusiveSnapshotStorage)"]
    CheckExclOnly -->|否| SS["ScopedStorage<br/>(仅 IScopedStorage)"]
```

- **推荐统一通过 `ScopedStorage.Create(inner, prefix)` 创建**：它会自动探测 `inner` 实际实现的接口并返回精确匹配的子类；后续调用 `.Scope("child")` 也会保持同等能力，不会中途降级或伪造接口。
- **直接 `new` 时构造期快速失败**：直接 `new ScopedStorage(inner, prefix)` 只暴露 `IScopedStorage`；直接 `new BackupScopedStorage(inner, prefix)` 或 `new ExclusiveBackupScopedStorage(inner, prefix)` 会在构造函数里立即校验底层能力，绝不在运行期才抛 `NotSupportedException`。

```csharp
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");

// FileStorage 同时支持 IStorageBackup 和 IExclusiveSnapshotStorage，
// 因此 Create(...) 返回的是 ExclusiveBackupScopedStorage
var profileStorage = ScopedStorage.Create(files, "profile");

await profileStorage.WriteAsync("high_score", 12800).ConfigureAwait(false);
int score = await profileStorage.ReadAsync<int>("high_score").ConfigureAwait(false);

// 嵌套子作用域同样保留快照与排他建档能力
var runStorage = profileStorage.Scope("active_run");
bool supportsBackup = runStorage is IStorageBackup; // true
```

::: tip 所有权边界：`ScopedStorage` 不负责释放底层存储
`ScopedStorage` 及其子类只是轻量视图包装，调用方仍持有并负责释放底层 `FileStorage`。
:::

## 零磁盘测试：`InMemoryStorage` {#in-memory-storage}

写存档、设置或迁移测试时，尽量别在本地临时目录来回建文件再删文件。`InMemoryStorage` 把所有数据保存为线程安全的不可变 UTF-8 字节副本，同时实现了 `IStorage`、`IStorageBackup` 和 `IExclusiveSnapshotStorage`，并沿用与 `FileStorage` 一致的键规范化和路径逃逸检查（也兼容 `user://settings.json` 风格的 Godot 键）。

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

// 仅用于原始快照（IStorageBackup）或 VersionedDocumentStore<T> 时，可以省略序列化器
var snapshotOnlyMemory = new InMemoryStorage();

// 需要调用 ReadAsync<T> / WriteAsync<T> 对象读写时，再传入 ISerializer
var typedMemory = new InMemoryStorage(new JsonSerializer());
await typedMemory.WriteAsync("profile/chapter", 4).ConfigureAwait(false);
```

::: info 注意：`InMemoryStorage` 不是 `IDisposable`
`InMemoryStorage` 纯内存实现不持有非托管句柄或锁管理器，因此没有实现 `IDisposable`——直接 `var memory = new InMemoryStorage();` 即可，不要写 `using var`。测试结束后调用 `memory.Clear()` 即可清空条目。
:::

<a id="snapshots" name="snapshots"></a>

## 保留原始快照并安全替换存档 {#snapshots}

当你要在版本升级前留存一份**绝不丢失任何未知字段**的原始存档副本，或者你自己已经通过 `System.Text.Json` 源生成拿到了 UTF-8 字节时，应该使用 `IStorageBackup` 的逐字节快照接口（`ReadSnapshotAsync`、`WriteSnapshotAsync`、`DeserializeSnapshot<T>`），而不是先反序列化成 DTO 再重新序列化。

```csharp
using System.Text;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
IStorageBackup snapshots = files;

const string saveKey = "profile/progress";
const string backupKey = "recovery/progress-v1-backup";

await snapshots.WriteSnapshotAsync(
    saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":2,"modExtra":"keep-me"}""")))
    .ConfigureAwait(false);

// 逐字节读取原始快照并完整留存，保留所有未知字段
StorageSnapshot original = await snapshots.ReadSnapshotAsync(saveKey).ConfigureAwait(false);
await snapshots.WriteSnapshotAsync(backupKey, original).ConfigureAwait(false);

// 再原子替换目标键
await snapshots.WriteSnapshotAsync(
    saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":3,"modExtra":"keep-me"}""")))
    .ConfigureAwait(false);
```

### 原子独占新建：`IExclusiveSnapshotStorage` {#exclusive-create}

很多游戏在首次建档时存在经典竞态：两个协程同时检查 `ExistsAsync` 返回 `false`，然后先后写入导致后写覆盖先写。

`IExclusiveSnapshotStorage` 提供 `TryCreateSnapshotAsync(key, snapshot, cancellationToken)`：只有当目标键**尚不存在**时才一次性原子创建（`FileStorage` 在底层利用操作系统 `FileMode.CreateNew` 语义）；如果目标已经存在，它返回 `false` 且绝不触碰原文件。`VersionedDocumentStore<T>` 在面对 `DocumentLoadStatus.Missing` 时会自动利用这项能力。

## 并发、原子性与 DI 注册边界 {#concurrency-and-di}

- **单次写入原子替换**：`FileStorage` 会先对规范化路径加按键异步锁，把完整字节写进同目录临时文件，再通过原子替换覆盖目标文件，避免读到写到一半的半截内容。
- **多步骤流程需要更高层协调**：路径锁只保护**单次**读或写。如果你自己写“读取 → 计算 → 备份 → 覆盖”，在读和写之间仍可能插入别的写入。多步骤事务请交给[数据与版本化存档](./data.md)中的 `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` 或 `SaveRepository<TSaveData>`。
- **DI 单例注册**：在组合根中，可以使用 `DocumentStorageExtensions.AddDocumentStorage(storage)` 把调用方持有的同一个存储单例同时注册为 `IStorage` 与 `IStorageBackup`，确保容器内所有文档存储共享同一把进程内按键闸门。

## 常见踩坑 {#common-pitfalls}

::: warning 坑 1：对同一目录反复 `new FileStorage(...)`
如果你在存档服务里 `new FileStorage("GameData", ...)`，又在设置服务里再 `new FileStorage("GameData", ...)`，两个实例各自持有独立的 `AsyncKeyLockManager`，它们之间无法互相串行化！正确做法是在组合根创建一个根 `FileStorage` 实例，再用 `ScopedStorage.Create(root, "saves")` 和 `ScopedStorage.Create(root, "settings")` 分别分发下去。
:::

- **坑 2：直接 `new ScopedStorage(files, "saves")` 后传给 `SaveRepository<T>`**
  在 v4.0 中，`new ScopedStorage(...)` 刻意只实现 `IScopedStorage`，不再实现 `IStorageBackup`。把它传给需要快照备份的 `SaveRepository<T>` 或 `VersionedDocumentStore<T>` 会立刻因缺少 `IStorageBackup` 而报错。请改用 `ScopedStorage.Create(files, "saves")`（或显式 `new BackupScopedStorage(...)` / `new ExclusiveBackupScopedStorage(...)`）。
- **坑 3：把磁盘原子替换误当成跨进程锁或防硬件掉电保证**
  同目录临时文件替换能防止“读到半截 JSON”，但它不是跨进程互斥锁；如果允许多个独立进程并发写同一目录，需要外层文件锁或独立子目录。
- **坑 4：无扩展名键混用扩展名参数**
  `FileStorage(rootPath, serializer, extension: ".json")` 会自动把不带扩展名的键补上 `.json` 后缀；若你的上层组件（例如 `SaveConfiguration.SaveFileName = "save.json"`）自己已经带了扩展名，记得保持统一约定，避免拼出 `save.json.json` 或找不到目标文件。

## 核心 API 速查 {#api-summary}

| 类型 | 命名空间 | 职责 |
| --- | --- | --- |
| `IStorage` | `GFramework.Core.Abstractions.Storage` | 类型化同步/异步读写、存在性检查、删除与目录查询 |
| `IStorageBackup` | `GFramework.Game.Abstractions.Storage` | 逐字节 `StorageSnapshot` 读写与 `DeserializeSnapshot<T>` |
| `IExclusiveSnapshotStorage` | `GFramework.Game.Abstractions.Storage` | 通过 `TryCreateSnapshotAsync` 实现键不存在时的原子独占新建 |
| `FileStorage` | `GFramework.Game.Storage` | 本地文件系统实现，内置防路径逃逸、按键异步锁与临时文件原子替换 |
| `ScopedStorage` | `GFramework.Game.Storage` | 基础前缀包装器；`ScopedStorage.Create(inner, prefix)` 自动选择精确匹配能力的子类 |
| `BackupScopedStorage` / `ExclusiveBackupScopedStorage` | `GFramework.Game.Storage` | 严格遵循里氏替换的快照/排他作用域子类，构造期校验底层能力 |
| `InMemoryStorage` | `GFramework.Game.Storage` | 线程安全的内存 UTF-8 存储，零磁盘测试与无头运行首选 |

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "数据与版本化存档", "description": "在 IStorageBackup 之上构建指纹守卫文档与多槽位版本化存档仓库。", "href": "/game/data", "badge": "持久化"},
  {"title": "Godot 读写路径", "description": "了解 GodotFileStorage 如何安全映射 user:// 与 res:// 路径。", "href": "/godot/storage", "badge": "Godot"},
  {"title": "JSON 序列化", "description": "配置基于 System.Text.Json 的 JsonSerializer 与源生成零反射序列化。", "href": "/game/serialization", "badge": "序列化"}
]' />
