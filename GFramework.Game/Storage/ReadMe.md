# Game storage

## 简体中文

用 `FileStorage` 将业务键映射到全异步文件存储，用 `ScopedStorage.Create(inner, prefix)` 为共享 `IStorage` 分配隔离前缀，直接继承一等快照读写（`ReadSnapshotAsync` / `WriteSnapshotAsync` / `TryCreateSnapshotAsync`）与取消令牌支持。读写示例与所有权说明见[文件存储指南](https://gewuyou.github.io/GFramework/zh-CN/game/storage.html)。

## English

Use `FileStorage` to map application keys to async-only file storage and `ScopedStorage.Create(inner, prefix)` to assign isolated prefixes within a shared `IStorage`, directly preserving first-class snapshot I/O (`ReadSnapshotAsync` / `WriteSnapshotAsync` / `TryCreateSnapshotAsync`) and cancellation support. See the [file storage guide](https://gewuyou.github.io/GFramework/game/storage.html) for a read/write example and ownership rules.
