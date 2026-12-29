---
title: "v5.0.0 迁移指南"
description: "GFramework v5.0.0 全量破坏性变更清单、net10.0 单一目标框架、零反射 NativeAOT 边界、全异步存储与设置重构、源码生成器后初始化特性、97 条统一 GF_<Module>_<NNN> 诊断 ID 映射表与快速升级检查表。"
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Game.Modding"
  - "GeWuYou.GFramework.Game.Yaml"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.Acceptance"
  - "GeWuYou.GFramework.Godot.All"
  - "GeWuYou.GFramework.Networking"
  - "GeWuYou.GFramework.Core.SourceGenerators"
  - "GeWuYou.GFramework.Game.SourceGenerators"
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Analyzers"
host: ".NET 10 & Godot 4.8 .NET"
key_apis:
  - "IStorage"
  - "StorageSnapshot"
  - "UnifiedSettingsDataRepository"
  - "SettingsModel"
  - "GodotSettingsShell"
  - "AddCqrsRequestHandler"
  - "GodotRuntimeOptions"
  - "GodotGameStrict"
difficulty: "intermediate"
---

# GFramework v5.0.0 迁移指南 {#overview}

GFramework `v5.0.0` 是一次面向 **.NET 10 单一基线、彻底零反射 NativeAOT 纯净化、全异步持久化、清晰模块边界与统一工具链** 的主版本架构演进。本版本清理了全部历史 `[Obsolete]` 兼容壳，将所有运行时与抽象契约包收敛到 `net10.0`，消除了 CQRS、JSON 序列化、设置持久化与网络模块中的运行时反射回退，统一了 97 条分析器与源码生成器诊断 ID，并将全部源码生成器特性切换为零运行时 DLL 的 `RegisterPostInitializationOutput` 模式。

> 如果你是从 `v3.x` 跨版本升级，请先阅读 [v4.0.0 迁移指南](./migration-v4.md)，再按本页完成 `v5.0.0` 升级。

## 快速升级清单 {#upgrade-checklist}

将所有 GFramework 包升级至 `5.0.0` 后，按以下清单逐项核对即可完成迁移：

- [ ] **升级到 `.NET 10` SDK**：将消费工程 `<TargetFramework>` 升级为 `net10.0`（推荐 SDK `10.0.403` 及以上），并同步 Godot 4.8 `.NET`。
- [ ] **按需补齐拆出的独立包**：使用 YAML 配置的工程显式引用 `GeWuYou.GFramework.Game.Yaml` / `GeWuYou.GFramework.Godot.Yaml`；使用代码模组宿主的工程引用 `GeWuYou.GFramework.Game.Modding`；使用验收探测与调试控制台的工程引用 `GeWuYou.GFramework.Godot.Acceptance`（或直接通过 `GeWuYou.GFramework.Godot.All` 引入）。
- [ ] **迁移 `IStorage` 为全异步调用**：将已移除的同步方法（`Exists`/`Read`/`Write`/`Delete`）迁移为带 `CancellationToken` 的异步方法，并将 `StorageSnapshot` 命名空间更新为 `GFramework.Core.Abstractions.Storage`。
- [ ] **补齐零反射 `JsonTypeInfo` / `JsonSerializerContext`**：为 `JsonSerializer`、`JsonSaveDocumentCodec`、`EmbeddedRules.ReadJson<T>` 与 `JsonPacketCodec<TEnvelope>` 传入源码生成的 `JsonSerializerContext` 或 `JsonTypeInfo<T>`。
- [ ] **移除反射式 CQRS 扫描**：将 `AddCqrsHandlersFromAssembly` / `CqrsRuntimeModule(params Assembly[])` 替换为 `GeWuYou.GFramework.Cqrs.SourceGenerators` 生成的 `AddCqrsHandlers(CqrsRegistration.CreateRegistry())`，或使用 `AddCqrsRequestHandler<...>()` 等显式强类型注册 API。
- [ ] **更新设置系统与 `GodotSettingsShell`**：将 `GodotSettingsRuntime` 合并写盘生命周期迁移至实现 `IAsyncDisposable` 的 `SettingsModel<TRepository>`；为自定义 `IGameSettingsSection` 实现补齐 `RefreshLocalizedTexts()` 与 `HandleCancelInput()`。
- [ ] **更新 `.editorconfig` / `#pragma` 中的旧诊断 ID**：对照下文 [97 条诊断 ID 规范化映射表](#diagnostic-id-normalization)，批量替换 51 个已重命名的 `GF_*` 诊断 ID，并可按需启用 `<GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>`。
- [ ] **移除对 `*.SourceGenerators.Abstractions` 的任何直接引用**：Core 与 Godot 源码生成器现已通过 `RegisterPostInitializationOutput` 自动注入 `internal` 特性，原命名空间保持不变但不再产出任何运行时 DLL。
- [ ] **升级开发工具链（如使用）**：通过 `pip install -e tools/gframework-game-tools` 安装 `gframework-game-tools v2.0.0`，使用 `game_tools.toml` 与 `gft` CLI 替代旧版手写脚本入口。

---

## 一、基础平台、分层与包拆分（Wave A） {#wave-a}

### 1.1 全量统一为 `net10.0` 单目标框架 {#net10-baseline}

- **变更内容**：全部运行时包、5 个 `*.Abstractions` 契约包、测试包与示例工程统一收敛为单一 `net10.0` 目标框架；移除 `net8.0`/`net9.0`/`netstandard2.1` 多目标编译条件、`IsExternalInit` 垫片及所有 `NET9_0_OR_GREATER` 条件分支。
- **例外**：Roslyn 源码生成器与分析器包（`*.SourceGenerators`、`GeWuYou.GFramework.Analyzers`）继续保持 `netstandard2.0` 以兼容 Roslyn 编译器宿主。
- **迁移操作**：在 `.csproj` 中将 `<TargetFramework>` 调整为 `net10.0`。

### 1.2 历史废弃 API 与兼容垫片清理 {#legacy-removals}

v5.0.0 彻底移除了 v4.x 周期中标记为 `[Obsolete]` 的旧入口与兼容垫片：

| 已移除 API | 替代方案 |
| --- | --- |
| `BindableProperty<T>.Comparer` | 通过构造函数传入 `IEqualityComparer<T>` |
| `AbstractArchitecture`、`IGodotModule`、`ArchitectureAnchor` | 使用 `Architecture`、`IArchitectureModule` 与 `GodotGameHost` |
| `GuardedSaveWorkflow` 旧槽位兼容别名 | 使用 `GuardedSaveWorkflow` 或 `GuardedSaveWorkflow<TProfile, TCheckpoint>` 的命名槽位 API |
| 7 参数旧版 `AddGodotGameRuntime(...)` | 使用带 `GodotRuntimeOptions` 的新版 `AddGodotGameRuntime(...)` |
| 静态 `GodotAudioSettings.Apply(...)` | 通过 DI 注入的设置应用器实例执行应用 |
| 空标记接口 `ISettingsSection` | 直接实现 `ISettingsData` / `IGameSettingsSection` |
| 4 个旧源码生成器基类 | 使用当前增量生成器管线 |

### 1.3 Core 依赖分层与命名空间对齐 {#layering-namespaces}

- **消除 Core 反向依赖**：`ISimulationTimingSink`、`SimulationTimingScope` 与 `NullSimulationTimingSink` 上移至 `GFramework.Core.Abstractions.Diagnostics`；`GFramework.Core` 不再引用 `GFramework.Gameplay.Common` 或 `GFramework.Gameplay.Timing`，并移除相应的 `TypeForwardedTo` 转发。
- **命名空间与包名严格对齐**：
  - `GFramework.Gameplay.Timing` 内类型统一归属 `GFramework.Gameplay.Timing` 命名空间；`InputBuffer<TAction>` 密封化，非泛型 `InputBuffer` 通过组合委托而非继承实现。
  - `GFramework.Game.Yaml` 与 `GFramework.Godot.Yaml` 的命名空间分别对齐为 `GFramework.Game.Yaml.*` 与 `GFramework.Godot.Yaml.*`。
  - `GFramework.Godot` 相关包移除对 `Abstractions` 的 `PrivateAssets="all"` 限制，避免消费项目手动补引抽象包。

### 1.4 独立拆分 `Godot.Acceptance` 与 `Game.Modding` 及元包重塑 {#package-splits}

- **新增 `GeWuYou.GFramework.Godot.Acceptance`**：将验收驱动、调试控制台与 UI 可读性探针（`GodotAcceptance`、`AddGodotAcceptance(...)`、`GodotDevScriptRunner`、`GodotDebugConsoleOverlay`、`GodotUiReadabilityProbe`、`UiReadabilityAnalyzer`）从 `GFramework.Godot` 独立拆包至 `GFramework.Godot.Acceptance` 命名空间，减少正式游戏客户端体积。
- **新增 `GeWuYou.GFramework.Game.Modding`**：将代码模组宿主（`GameModHost`、`GameModHostOptions`、`CodeModAdmission`、`GameModException`）从 `GFramework.Game` 拆出，使不需要代码模组的纯 AOT 游戏彻底隔离 `AssemblyLoadContext` 动态加载代码。
- **元包依赖重塑**：
  - `GeWuYou.GFramework` 聚合 `Core`、`Cqrs`、`Cqrs.Abstractions` 与 `Game`，**不再默认传递 `GeWuYou.GFramework.Game.Yaml`（`YamlDotNet`）**，保持默认 AOT 洁净。
  - `GeWuYou.GFramework.Godot.All` 聚合 `Godot`、`Godot.Acceptance`、`Godot.Vfx`、`Godot.Networking`、`Game.SourceGenerators`、`Godot.SourceGenerators` 与 `Analyzers`（通过 `buildTransitive` 自动传递 Schema 与 Godot 项目收集），同样不再默认传递 `Godot.Yaml`。

### 1.5 `gframework-game-tools v2.0.0` 安装包与 `gft` CLI {#game-tools-v2}

- **打包与入口升级**：`tools/gframework-game-tools` 升级为标准的 Python 3.11+ 可安装 wheel（`pyproject.toml`），提供统一的声明式 `gft` CLI 与 `game_tools.toml` 配置文件。
- **核心改进**：支持固定版本的 `.NET`/Godot 工具链解析、Linux Xvfb 隔离验收与截图审计、Windows Job Object + POSIX 进程组全进程树清理、导出预设映射与版本盖章、多域 `.po` 本地化卫生门禁及自动打标发布。详见[开发工具集](../tools/index.md)。

---

## 二、全异步存储、零反射 AOT 与设置重构（Wave B） {#wave-b}

### 2.1 `IStorage` 纯异步化与 `StorageSnapshot` 一等能力 {#async-storage}

- **移除同步方法与阻塞包装**：`IStorage` 移除 `Exists`、`Read`、`Write`、`Delete` 全部同步方法以及实现中的 `.GetAwaiter().GetResult()` 包装；所有异步方法均补充 `CancellationToken cancellationToken = default`。
- **一等快照原语**：`ReadSnapshotAsync`、`WriteSnapshotAsync` 与 `TryCreateSnapshotAsync` 成为 `IStorage` 一等能力，`StorageSnapshot` 迁移至 `GFramework.Core.Abstractions.Storage` 命名空间。
- **简化存储抽象**：移除 `IStorageBackup`、`IExclusiveSnapshotStorage`、`BackupScopedStorage` 与 `ExclusiveBackupScopedStorage`；`ScopedStorage`、`FileStorage`、`GodotFileStorage`、`InMemoryStorage` 与 `SteamCloudStorage` 统一实现精简后的全异步契约。

**迁移前（v4.x）**：

```csharp
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;

if (storage.Exists("slot1.json"))
{
    var text = storage.Read("slot1.json");
}
var scoped = ScopedStorage.Create(innerStorage, "profiles/p1");
```

**迁移后（v5.0.0）**：

```csharp
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;

if (await storage.ExistsAsync("slot1.json", cancellationToken))
{
    var snapshot = await storage.ReadSnapshotAsync("slot1.json", cancellationToken);
}
var scoped = new ScopedStorage(innerStorage, "profiles/p1");
```

### 2.2 移除 `DataRepository` / `SaveRepository` 并统一零反射序列化 {#zero-reflection-data}

- **移除零采纳仓储壳**：移除 `IDataRepository`、`DataRepository`、`ISaveRepository<T>`、`SaveRepository<T>` 及其专属配套类型（`SaveConfiguration`、`SaveRepositoryOptions<T>`、`PreparedSave<T>`、`SaveCommitResult<T>`、`SavePreparationState`、`SavePreparationRequiredException<T>`、`ContentSaveOptions`、`ContentSaveReport`、`ContentSaveIssue`、`ContentSaveIssueKind`、`ModSavePolicy`、`ModSaveSession`、`ModSaveScope`）。`ISettingsDataRepository` 不再继承 `IDataRepository`。请统一使用 `VersionedDocumentStore<T>`、`GuardedSaveWorkflow` 与 `SaveCatalogStore<TEntry, TPayload>`。
- **零反射 JSON 边界**：
  - `JsonSerializer` 与 `JsonSaveDocumentCodec` 移除无参反射构造函数和反射回退，要求显式传入 `IJsonTypeInfoResolver`（推荐源生成 `JsonSerializerContext`）或绑定解析器的 `JsonSerializerOptions` / `JsonTypeInfo<T>`。
  - `SettingsSnapshotCloner.Create(Type)` 移除 `Activator.CreateInstance` 反射激活；自定义设置类请实现 `ICloneable`（或使用 `[GenerateSettingsData]` 自动生成），或通过泛型 `GetData<T>()` 注册。
  - `EmbeddedRules` 移除反射 `ReadJson<T>(..., JsonSerializerOptions?)` 与 `ReadJsonWithTypeInfo<T>`，统一为 `ReadJson<T>(Assembly, string, JsonTypeInfo<T>, Action<T>?)`。

### 2.3 单层 UTF-8 设置持久层、`SettingsModel` 合并与 `GodotSettingsShell` 重写 {#settings-overhaul}

- **单层 UTF-8 设置格式**：`UnifiedSettingsDataRepository` 改为单层 UTF-8 JSON（`{"version":1,"sections":{...}}`），通过 `VersionedDocumentStore` + `SaveMigrationGraph` 完成版本迁移，消除双层 JSON 字符串转义与同步 `_lock.Wait()`。移除 `UnifiedSettingsFile`、同步 `ClearReadOnlyLatch`（改为异步 `ClearReadOnlyLatchAsync`）、`ISettingsMigration`、`VersionedMigrationRunner` 以及 `SettingsModel.RegisterMigration` / `SettingsModel.ApplyAllAsync`（统一由 `SettingsSystem.ApplyAllAsync` 编排）。
- **生命周期并入 `SettingsModel<TRepository>`**：移除 `GodotSettingsRuntime`，将其合并写盘、停止、丢弃挂起变更与 `IAsyncDisposable` 异步释放生命周期收口至 `SettingsModel<TRepository>`。
- **`GodotSettingsShell` 重写**：支持跨分组共享 `SettingsDraftController<TDraft>`，全部控件推迟到 `_Ready()` 构建并在 `_ExitTree()` 自动解绑，彻底消除 `async void` 信号处理器；`IGameSettingsSection` 新增 `RefreshLocalizedTexts()` 与 `HandleCancelInput()`；`SettingsRowFactory` 各行工厂方法返回包含 `Label` 句柄的元组。

### 2.4 CQRS 移除反射回退与显式强类型注册 {#cqrs-aot}

- **彻底清除 AOT/裁剪抑制**：移除 `GFramework.Cqrs` 与 `GFramework.Cqrs.Abstractions` 中的反射程序集扫描、动态泛型委托构造与多态槽位反射回退，清除全部 49 处 `RequiresUnreferencedCode` / `RequiresDynamicCode` / `UnconditionalSuppressMessage` 标记。
- **已移除 API**：
  - `CqrsRuntimeModule(params Assembly[])`（改用 `CqrsRuntimeModule()` 或 `CqrsRuntimeModule(params ICqrsHandlerRegistry[])`）
  - `AddCqrsHandlersFromAssembly` / `AddCqrsHandlersFromAssemblies`
  - `CqrsReflectionFallbackAttribute`、`ICqrsHandlerRegistrar`、`ICqrsRegistrationService`、`CqrsRuntimeFactory.CreateHandlerRegistrar`、`CqrsRuntimeFactory.CreateRegistrationService`
  - `CqrsRequestInvokerDescriptor` / `CqrsStreamInvokerDescriptor` / `CqrsNotificationInvokerDescriptor` 的 `MethodInfo` 构造函数（改用泛型静态工厂 `Create<...>(...)` / `CreateDirect<...>(...)`）
- **迁移方式**：使用 `GeWuYou.GFramework.Cqrs.SourceGenerators` 生成的 `AddCqrsHandlers(CqrsRegistration.CreateRegistry())`，或调用新增的显式零反射注册扩展：
  - `services.AddCqrsRequestHandler<TRequest, TResponse, THandler>()`
  - `services.AddCqrsNotificationHandler<TNotification, THandler>()`
  - `services.AddCqrsStreamRequestHandler<TRequest, TResponse, THandler>()`
- **编译期错误 `GF_Cqrs_001`**：`CqrsHandlerRegistryGenerator` 不再发射反射回退特性；若具体处理器或其消息类型不可访问（如 `private`/`protected` 嵌套类），编译期直接报告 `GF_Cqrs_001` 错误。

### 2.5 网络与 Godot 源码生成 JSON AOT 纯净化 {#networking-godot-aot}

- `GFramework.Networking` 与 `GFramework.Cqrs` 正式启用 `<IsAotCompatible>true</IsAotCompatible>` 与 `<IsTrimmable>true</IsTrimmable>`。
- `LoopbackSteamPlatform`、`LoopbackSteamSocketsBackend`、`GodotDiagnosticEnvironmentCollector` 与 `GodotLoggerSettingsLoader` 全部迁移至源码生成 `JsonSerializerContext`（零运行时反射 JSON）。

---

## 三、Godot 运行时收口、分析器与源码生成器升级（Wave C） {#wave-c}

### 3.1 Godot 宿主、UI、音频与扩展清理 {#godot-runtime-cleanup}

- **`GodotRuntimeOptions` 与 UI 输入桥接装配**：`AddGodotGameRuntime(..., GodotRuntimeOptions? options = null)` 新增 `GodotRuntimeOptions`（默认 `WireUiInputBridge = true`，通过 `GodotUiInputBridgeOptions UiInputBridge` 配置导航动作与选项）；同步提供 `IGodotUiInputBridgeAccessor`（`Current`、`IsAttached`）、`IGodotHostActionBoundary`、`GodotUiRoot.InputBridge`、`GodotGameHost.UiInputBridge`，以及 `GodotUiInputBridge.NavigationActions`、`ApplyOptions` 与 `_ExitTree()` 自动清理。
- **保留态 UI（Retained UI）释放收口**：`UiRegistry.RegisterRetained(..., onDisposeUnused, onDisposeOnStop)` 支持登记未使用及停机时的释放回调，由 `UiService.StopAsync()` 统一回收归属的保留态实例；Godot 端 `RegisterGodotRetained(..., bool ownsControl = false)` 提供预创建实例重载与懒工厂重载（默认 `ownsControl = true`），并由 `GodotUiView.OwnsControl` 明确控件所有权，避免场景树退出后悬挂订阅或节点泄漏。
- **`AudioBusMap` 与 `GodotAudioServiceOptions` 统一**：将 `AudioBusMap.DefaultSilentDb` 收敛为 `-72f` dB，开放可变属性 `ManageAmbientBus { get; set; }`，补齐 `UiTargets` / `AmbientTargets`、`GetEffective*`、`GetPrimary*BusName()`、`ToAudioServiceOptions()` 与完整 `Reset()`；`GodotAudioServiceOptions` 同步提供 `FromBusMap`、`ApplyBusMap` 与 `Reset()`。
- **`NodeExtensions` 精简清理与取消支持**：移除 10 个过时或非安全扩展方法（`QueueFreeX`、`FreeX`、`FindChildX<T>`、`AddChildXAsync`、`GetParentX<T>`、`GetRootNodeX`、`PrintTreeX`、`LogNodePath`、`WaitUntilReady(Action)`、`Paused(bool)`），并为 `WaitUntilReadyAsync` 补充 `CancellationToken` 参数。

### 3.2 源码生成器统一切换为 `RegisterPostInitializationOutput` {#post-init-attributes}

- **变更原因**：过去 `GFramework.Core.SourceGenerators` 与 `GFramework.Godot.SourceGenerators` 分别依赖伴生程序集 `GFramework.Core.SourceGenerators.Abstractions.dll` 与 `GFramework.Godot.SourceGenerators.Abstractions.dll`，导致构建输出目录附带纯编译期特性 DLL，增加了裁剪/AOT 噪音。
- **v5.0.0 行为**：与 `GFramework.Game.SourceGenerators` 一致，Core 与 Godot 源码生成器现在全部通过 `RegisterPostInitializationOutput` 直接向编译期注入 `internal` 特性源码（附带 `[Conditional]` 与 `[GeneratedCode]`），**零运行时 DLL，零构建输出残留**。
- **受影响的 10 个编译期类型（原命名空间保持不变）**：
  - `GFramework.Core.SourceGenerators`：`PriorityAttribute`（`GFramework.Core.SourceGenerators.Abstractions.Bases`）、`GenerateEnumExtensionsAttribute`（`GFramework.Core.SourceGenerators.Abstractions.Enums`）
  - `GFramework.Godot.SourceGenerators`：`AutoLoadAttribute`、`BindNodeSignalAttribute`、`GetNodeAttribute`、`NodeLookupMode`、`SceneTreeAttribute`（`GFramework.Godot.SourceGenerators.Abstractions`），以及 `AutoRegisterExportedCollectionsAttribute`、`AutoSceneAttribute`、`RegisterExportedCollectionAttribute`（`GFramework.Godot.SourceGenerators.Abstractions.UI`）
- **迁移操作**：业务代码中的 `using` 指令与特性标注语法**无需修改**；仅需从项目中删除任何对旧 `GFramework.Core.SourceGenerators.Abstractions` 或 `GFramework.Godot.SourceGenerators.Abstractions` 项目/DLL 的直接引用。注意由于特性变为 `internal`，请确保每个使用特性的项目都直接引用对应的生成器包，而不要试图从依赖库传递继承特性类型。

### 3.3 97 条诊断 ID 全量规范化为 `GF_<Module>_<NNN>` {#diagnostic-id-normalization}

v5.0.0 将仓库全部 97 条 Roslyn 分析器与源码生成器诊断 ID 统一为严格的 `GF_<Module>_<NNN>` 两段式命名（零重号、零编号断层、每模块严格 `001..N` 连续编号），修复了旧版 `GF_Common_Class_*`、`GF_Priority_Usage_001`、`GF_Godot_GetNode_*` 等多段混用及 `GF_AutoBehavior_003` 空洞问题。

#### 已重命名的 51 条诊断 ID 对照表 {#diagnostic-id-mapping}

请在项目的 `.editorconfig`、`Directory.Build.props`、`#pragma warning disable` 与 `[SuppressMessage]` 中按以下映射更新：

| 旧诊断 ID（v4.x） | 新诊断 ID（v5.0.0） | 所属包 | 说明 |
| --- | --- | --- | --- |
| `GF_Common_Class_001` | `GF_Common_001` | `SourceGenerators.Common` | 目标类未声明为 `partial` |
| `GF_Common_Class_002` | `GF_Common_002` | `SourceGenerators.Common` | 生成方法名与类中已有零参方法冲突 |
| `GF_Common_Trace_001` | `GF_Common_003` | `SourceGenerators.Common` | 源码生成器跟踪诊断信息（`Info`） |
| `GF_Priority_Usage_001` | `GF_Priority_006` | `Core.SourceGenerators` | 对 `IPrioritized` 服务调用 `GetAll<T>()` 时建议改用 `GetAllByPriority<T>()`（`Info`） |
| `GF_AutoBehavior_001` | `GF_GodotAutoScene_001` | `Godot.SourceGenerators` | `[AutoScene]` 不支持嵌套类 |
| `GF_AutoBehavior_002` | `GF_GodotAutoScene_002` | `Godot.SourceGenerators` | `[AutoScene]` 目标类必须继承兼容的 Godot 基类（`Godot.Node`） |
| `GF_AutoBehavior_004` | `GF_GodotAutoScene_003` | `Godot.SourceGenerators` | `[AutoScene]` 特性参数无效（同时填补原 `003` 编号空洞） |
| `GF_AutoExport_001` | `GF_GodotAutoExport_001` | `Godot.SourceGenerators` | `[AutoRegisterExportedCollections]` 不支持嵌套类 |
| `GF_AutoExport_002` | `GF_GodotAutoExport_002` | `Godot.SourceGenerators` | 导出集合引用的注册表成员在宿主类型上不存在 |
| `GF_AutoExport_003` | `GF_GodotAutoExport_003` | `Godot.SourceGenerators` | 注册表成员上未找到与集合元素类型兼容的注册方法 |
| `GF_AutoExport_004` | `GF_GodotAutoExport_004` | `Godot.SourceGenerators` | 被标记为导出集合的成员不是可枚举类型 |
| `GF_AutoExport_005` | `GF_GodotAutoExport_005` | `Godot.SourceGenerators` | 导出集合未暴露泛型可枚举元素类型，无法安全推导元素类型 |
| `GF_AutoExport_006` | `GF_GodotAutoExport_006` | `Godot.SourceGenerators` | 导出集合成员必须是实例字段或可读非索引器实例属性 |
| `GF_AutoExport_007` | `GF_GodotAutoExport_007` | `Godot.SourceGenerators` | 注册表成员必须是实例字段或可读非索引器实例属性 |
| `GF_AutoExport_008` | `GF_GodotAutoExport_008` | `Godot.SourceGenerators` | `[RegisterExportedCollection]` 构造参数无效（需提供字符串注册表成员名与方法名） |
| `GF_Godot_GetNode_001` | `GF_GodotGetNode_001` | `Godot.SourceGenerators` | `[GetNode]` 不支持嵌套类 |
| `GF_Godot_GetNode_002` | `GF_GodotGetNode_002` | `Godot.SourceGenerators` | `[GetNode]` 字段不能为 `static` |
| `GF_Godot_GetNode_003` | `GF_GodotGetNode_003` | `Godot.SourceGenerators` | `[GetNode]` 字段不能为 `readonly` |
| `GF_Godot_GetNode_004` | `GF_GodotGetNode_004` | `Godot.SourceGenerators` | `[GetNode]` 字段类型必须继承 `Godot.Node` |
| `GF_Godot_GetNode_005` | `GF_GodotGetNode_005` | `Godot.SourceGenerators` | 未提供路径且无法从字段名推导节点路径 |
| `GF_Godot_GetNode_006` | `GF_GodotGetNode_006` | `Godot.SourceGenerators` | 自定义 `_Ready()` 未调用 `__InjectGetNodes_Generated()` |
| `GF_Godot_GetNode_007` | `GF_GodotGetNode_007` | `Godot.SourceGenerators` | 关联 `.tscn` 场景中未找到必填 `[GetNode]` 目标节点路径 |
| `GF_Godot_GetNode_008` | `GF_GodotGetNode_008` | `Godot.SourceGenerators` | `[GetNode]` 字段类型与关联 `.tscn` 场景中的节点类型不匹配 |
| `GF_Godot_BindNodeSignal_001` | `GF_GodotBindNodeSignal_001` | `Godot.SourceGenerators` | `[BindNodeSignal]` 不支持嵌套类 |
| `GF_Godot_BindNodeSignal_002` | `GF_GodotBindNodeSignal_002` | `Godot.SourceGenerators` | `[BindNodeSignal]` 处理方法不能为 `static` |
| `GF_Godot_BindNodeSignal_003` | `GF_GodotBindNodeSignal_003` | `Godot.SourceGenerators` | 引用的节点字段在宿主类上不存在 |
| `GF_Godot_BindNodeSignal_004` | `GF_GodotBindNodeSignal_004` | `Godot.SourceGenerators` | 引用的节点字段必须是实例字段 |
| `GF_Godot_BindNodeSignal_005` | `GF_GodotBindNodeSignal_005` | `Godot.SourceGenerators` | 引用的字段类型必须继承 `Godot.Node` |
| `GF_Godot_BindNodeSignal_006` | `GF_GodotBindNodeSignal_006` | `Godot.SourceGenerators` | 目标节点字段上不存在指定的 CLR 信号事件 |
| `GF_Godot_BindNodeSignal_007` | `GF_GodotBindNodeSignal_007` | `Godot.SourceGenerators` | 回调方法签名与事件委托不兼容 |
| `GF_Godot_BindNodeSignal_008` | `GF_GodotBindNodeSignal_008` | `Godot.SourceGenerators` | 自定义 `_Ready()` 未调用 `__BindNodeSignals_Generated()` |
| `GF_Godot_BindNodeSignal_009` | `GF_GodotBindNodeSignal_009` | `Godot.SourceGenerators` | 自定义 `_ExitTree()` 未调用 `__UnbindNodeSignals_Generated()` |
| `GF_Godot_BindNodeSignal_010` | `GF_GodotBindNodeSignal_010` | `Godot.SourceGenerators` | `[BindNodeSignal]` 构造参数无效（必须为非空字符串字面量） |
| `GF_Godot_Project_001` | `GF_GodotProject_001` | `Godot.SourceGenerators` | 标注 `[AutoLoad]` 的类型必须继承 `Godot.Node` |
| `GF_Godot_Project_002` | `GF_GodotProject_002` | `Godot.SourceGenerators` | 多个类型映射到同一 AutoLoad 名称，生成的访问器退化为 `Godot.Node` |
| `GF_Godot_Project_003` | `GF_GodotProject_003` | `Godot.SourceGenerators` | 多个 AutoLoad 名称规范化为同一标识符，已自动附加稳定数字后缀 |
| `GF_Godot_Project_004` | `GF_GodotProject_004` | `Godot.SourceGenerators` | 多个 Input Action 名称规范化为同一标识符，已自动附加稳定数字后缀 |
| `GF_Godot_Project_005` | `GF_GodotProject_005` | `Godot.SourceGenerators` | `project.godot` 中存在重复的 AutoLoad 条目 |
| `GF_Godot_Project_006` | `GF_GodotProject_006` | `Godot.SourceGenerators` | `project.godot` 中存在重复的 Input Action 条目 |
| `GF_Godot_Project_007` | `GF_GodotProject_007` | `Godot.SourceGenerators` | 多个图层名称规范化为同一标识符，已自动附加稳定数字后缀 |
| `GF_Godot_Project_008` | `GF_GodotProject_008` | `Godot.SourceGenerators` | 多个音频总线名称规范化为同一标识符，已自动附加稳定数字后缀 |
| `GF_Godot_SceneTree_001` | `GF_GodotSceneTree_001` | `Godot.SourceGenerators` | `[SceneTree]` 不支持嵌套类 |
| `GF_Godot_SceneTree_002` | `GF_GodotSceneTree_002` | `Godot.SourceGenerators` | `[SceneTree]` 目标类必须继承 `Godot.Node` |
| `GF_Godot_SceneTree_003` | `GF_GodotSceneTree_003` | `Godot.SourceGenerators` | 在 `AdditionalFiles` 中未找到匹配的 `.tscn` 场景文件 |
| `GF_Godot_SceneTree_004` | `GF_GodotSceneTree_004` | `Godot.SourceGenerators` | 匹配到多个候选 `.tscn` 场景文件，需在 `[SceneTree("...")]` 中显式指定 `ScenePath` |
| `GF_Godot_SceneTree_005` | `GF_GodotSceneTree_005` | `Godot.SourceGenerators` | 多个场景节点规范化为同一 C# 属性标识符，已自动附加稳定数字后缀 |
| `GF_Godot_L10n_001` | `GF_GodotL10n_001` | `Godot.SourceGenerators` | 同一语言的 `.po` 目录中存在重复的 `msgid` 键 |
| `GF_Godot_L10n_002` | `GF_GodotL10n_002` | `Godot.SourceGenerators` | 本地化键在一个或多个语言目录中缺失 |
| `GF_Godot_L10n_003` | `GF_GodotL10n_003` | `Godot.SourceGenerators` | 同一本地化键在不同语言中的格式化占位符数量不一致 |
| `GF_Godot_L10n_004` | `GF_GodotL10n_004` | `Godot.SourceGenerators` | 多个本地化键规范化为同一 C# 标识符，已自动附加稳定数字后缀 |
| `GF_Godot_L10n_005` | `GF_GodotL10n_005` | `Godot.SourceGenerators` | 本地化条目中存在未闭合或非法的复合格式占位符花括号 |

#### 保持不变的 46 条诊断 ID 汇总 {#diagnostic-id-unchanged}

以下 46 条诊断 ID 本身已符合 `GF_<Module>_<NNN>` 规范，在 v5.0.0 中保持不变（与上述 51 条共同组成全库 **97 条**规范化诊断规则）：

- `GeWuYou.GFramework.Analyzers`（16 条）：`GF_Size_001..004`、`GF_Arch_001..002`、`GF_Life_001..003`、`GF_Config_001`、`GF_Godot_001..004`、`GF_Reflect_001`、`GF_Det_001`
- `GeWuYou.GFramework.Core.SourceGenerators`（5 条）：`GF_Priority_001..005`
- `GeWuYou.GFramework.Cqrs.SourceGenerators`（2 条）：`GF_Cqrs_001..002`
- `GeWuYou.GFramework.Game.SourceGenerators`（23 条）：`GF_ConfigSchema_001..017`、`GF_SettingsData_001..006`

### 3.4 新增 `GodotGameStrict` 预设与 `GF_Life_001` / `GF_Det_001` CodeFix {#preset-and-codefixes}

- **`GodotGameStrict` 预设**：新增面向正式 Godot 4.8 + NativeAOT 游戏仓库的一键严格预设，将反射门禁（`forbid_reflection = true`、`allow_embedded_resources = true`、`forbid_reflection_json = true`、`forbid_dynamic = true`）、确定性检查与 Godot 规范一次性收口：

```xml
<PropertyGroup>
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

- **新增 2 项 Roslyn CodeFix（内置总数提升至 7 项）**：
  - `GF_Life_001`（`ResourceLeaseCodeFixProvider`）：一键将裸调 `Acquire`/`AcquireAsync`/`Retain` 捕获到 `using var lease = ...;`，或将内联 `.Resource` 提取为作用域 `using var` 租约。
  - `GF_Det_001`（`DeterminismCodeFixProvider`）：将非确定性时钟调用重写为作用域内 `TimeProvider`（或自动注入 `TimeProvider` 参数），将 `Random.Shared` 改写为作用域内 `DeterministicRandom`，或为非模拟边界生成可审计的 `#pragma warning disable/restore GF_Det_001`。

## 延伸阅读 {#related}

- [静态分析器与内置 CodeFix](../analyzers/index.md)
- [源码生成器概览](../source-generators/index.md)
- [故障排查](../troubleshooting.md)
- [API 参考与包地图](../api-reference/index.md)
- [v4.0.0 迁移指南](./migration-v4.md)
