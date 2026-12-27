# Game storage

## 简体中文

用 `FileStorage` 将业务键映射到文件，用 `ScopedStorage.Create(inner, prefix)` 为共享存储分配前缀并精确保留底层快照能力（纯 `IStorage` 返回 `ScopedStorage`，支持 `IStorageBackup` 返回 `BackupScopedStorage`，同时支持 `IExclusiveSnapshotStorage` 返回 `ExclusiveBackupScopedStorage`）。读写示例与所有权说明见[文件存储指南](https://gewuyou.github.io/GFramework/zh-CN/game/storage.html)。

## English

Use `FileStorage` to map application keys to files and `ScopedStorage.Create(inner, prefix)` to assign prefixes within a shared store while faithfully preserving optional snapshot capabilities (`ScopedStorage` for plain `IStorage`, `BackupScopedStorage` for `IStorageBackup`, and `ExclusiveBackupScopedStorage` when `IExclusiveSnapshotStorage` is also supported). See the [file storage guide](https://gewuyou.github.io/GFramework/game/storage.html) for a read/write example and ownership rules.
