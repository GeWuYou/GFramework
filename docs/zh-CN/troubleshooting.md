---
title: "故障排查"
description: "覆盖 DI 作用域、异步初始化、EventBus、Godot 主线程与导出、存档迁移、源码生成器诊断与 Steam/ENet 联机的症状排查参考。"
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Analyzers"
  - "GeWuYou.GFramework.Networking.Steam"
host: "any-dotnet-or-godot"
key_apis:
  - "IServiceScopeFactory"
  - "IAsyncInitializable"
  - "IEventBus"
  - "IGameDispatcher"
  - "VersionedDocumentStore<T>"
  - "SteamworksNativeResolver"
difficulty: "intermediate"
---

# 故障排查 {#overview}

按运行时、编译期与宿主集成的常见症状定位根因、执行检查并快速修复。

## 依赖注入与作用域 {#di-scopes}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| `InvalidOperationException`：无法解析服务 `T` | 服务未注册、只注册了具体类而非接口，或漏调 CQRS 处理器注册 | 检查 `Architecture` / `IArchitectureModule` 注册项，确认已调用 `services.AddCqrsHandlers(...)` | 在构建提供程序前补齐精确的接口与实现映射；独立处理器库需调用其公开注册门面方法。 |
| 无法从根容器或单例解析 Scoped 服务 | 单例构造函数直接注入了 Scoped 生命周期依赖 | 在开发与测试环境中开启 `ValidateScopes = true` | 在长生命周期服务中注入 `IServiceScopeFactory`，或通过 `ICqrsRuntime` 作用域分发业务请求。 |
| 业务类中出现 `GF_Arch_002` 警告/错误 | 在组合根之外访问 `IArchitecture.Services` 或注入 `IServiceProvider` | 查看 `GeWuYou.GFramework.Analyzers` 报告的具体位置 | 改为构造函数显式注入；若该文件确属组合根或测试夹具，在 `.editorconfig` 中设置 `gframework_arch.composition_root = true`。 |

参考：[依赖注入](./core/ioc.md) 与 [静态分析器](./analyzers/index.md)。

## 异步初始化与停机 {#async-init}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| 启动卡死，始终未进入就绪阶段 | 某个 `IAsyncInitializable` 等待了永不完成的任务，或在主线程同步调用 `.Result`/`.Wait()` 导致死锁 | 在每个组件 `InitializeAsync` 入口与出口打印日志，排查 `.GetAwaiter().GetResult()` 阻塞调用 | 全链路使用 `async`/`await`，传入带超时的 `CancellationToken`，禁止在 Godot 主线程同步等待异步任务。 |
| 组件 A 初始化失败，提示依赖的组件 B 尚未就绪 | 组件注册顺序不正确或未显式设置 `order:` | 检查 `Architecture` 中的 `AddComponent(..., order: ...)` 调用顺序 | 显式指定确定性的 `order:` 值（数值越小越早初始化）或整理依赖关系。 |
| 停机阶段抛出 `ObjectDisposedException` | 后台协程或异步回调在 `DisposeAsync()` 完成后继续运行 | 检查后台任务和协程是否正确接收了宿主关机 `CancellationToken` | 将所有场景/服务取消令牌链接到宿主关机令牌，在释放共享服务前先取消并等待在途任务退出。 |

参考：[异步初始化](./core/async-initialization.md)。

## 事件总线、订阅与资源租约 {#events-resources}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| 事件订阅回调从未触发 | 发布方与订阅方拿到的不是同一个 `IEventBus` 实例、泛型事件类型 `T` 不一致，或订阅句柄被提前释放 | 核对双方是否解析自同一单例 `IEventBus`、事件类型完全相同，且句柄未被提前 `Dispose` | 将 `IEventBus` 注册为单例，保持事件类型一致，并在观察者生命周期内持续持有返回的 `IDisposable` 句柄。 |
| 事件重复触发，或 UI 页面关闭后仍被回调 | 未释放 `IEventBus.Subscribe(...)` 句柄，或 `_ExitTree()` 遗漏 `__UnbindNodeSignals_Generated()` | 检查 `GF_Life_002` 与 `GF_GodotBindNodeSignal_009` 警告 | 将订阅句柄统一收入复合释放器在页面关闭/`_ExitTree()` 时释放，并成对调用信号绑定与解绑方法。 |
| 触发 `GF_Life_001` 编译错误，或切换场景后内存不下降 | 丢弃了 `Acquire`/`AcquireAsync`/`Retain` 返回的 `IResourceHandle<T>`，或未及时释放租约 | 检查 `GF_Life_001` 报错位置与 `IResourceManager` 当前引用计数 | 使用 `using` 变量或明确归属于场景/页面的字段持有租约，退出时统一释放。 |

参考：[同步事件总线](./core/events.md) 与 [资源租约管理](./core/resource.md)。

## Godot 4.8 主线程、UI 与导出 {#godot-issues}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| 更新节点时报 Godot 线程亲和错误或偶发崩溃 | 异步恢复后在线程池线程调用了场景树 API（例如误用 `ConfigureAwait(false)` 或直接在网络线程回调改 UI） | 检查 `GF_Life_003` 警告与异常堆栈线程来源 | 在 Godot 节点和 UI 视图中移除 `ConfigureAwait(false)`，并通过在主线程创建的 `IGameDispatcher` 切回主线程。 |
| 编辑器里正常，导出包中找不到 YAML 配置或 Schema | 导出预设未包含 `*.yaml`、`*.yml`、`*.schema.json` 非资源文件 | 检查 **Project → Export → Resources → Filters to export non-resource files** | 在导出过滤器中添加 `*.yaml, *.yml, *.schema.json`，并检查路径大小写一致性。详见[Godot 导出与重载](./game/config-system.md#godot)。 |
| `[GetNode]` 字段为 `null` 或运行时抛 `NodeNotFoundException` | 场景节点未开启 **Access as Unique Name**（`%`），或自定义 `_Ready()` 忘记调用 `__InjectGetNodes_Generated()` | 检查 `GF_GodotGetNode_006` 警告并核对 `.tscn` 中的 `%NodeName` | 勾选 **Access as Unique Name** 或改用显式 `Path` / `Lookup = NodeLookupMode.RelativePath`，并在自定义 `_Ready()` 顶部调用 `__InjectGetNodes_Generated()`。 |

参考：[Godot 宿主装配](./godot/architecture.md) 与 [挂载 Godot UI](./godot/ui.md)。

## 存档与版本迁移 {#saves-migration}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| 游戏版本升级后旧存档加载失败 | 缺少从旧版本到当前版本的迁移器，或迁移候选等待玩家确认而未提交 | 在提交前检查准备阶段的 `DocumentLoadResult<T>` 与迁移诊断 | 注册完整的增量迁移链，并在 UI 中正确处理确认迁移分支。详见[加载与确认](./game/data.md#load)。 |
| 崩溃或断电后存档文件损坏 | 直接覆盖写入目标存档文件，未启用原子快照与备份 | 检查是否使用 `IStorage.WriteSnapshotAsync` / `VersionedDocumentStore<T>` 或 `GuardedSaveWorkflow` 的指纹守卫与备份策略 | 统一经由 `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` 执行原子 `StorageSnapshot` 写入与备份，并核对 `user://` 写入权限。 |

## 源码生成器 {#generator-issues}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| 找不到生成的 `AutoLoads`、`InputActions`、`CqrsRegistration` 或 `GeneratedConfigCatalog` | 未在消费项目安装生成器包，或 `project.godot` / `*.schema.json` 未进入 `AdditionalFiles` | 检查 `<PackageReference Include="GeWuYou.GFramework.*.SourceGenerators" />`、编译诊断与 `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` | 在消费项目直接安装对应生成器包；使用项目引用时需手动声明 `<AdditionalFiles>`。 |
| 出现 `GF_Cqrs_001` 编译错误 | 具体 CQRS 处理器或其消息类型对生成代码不可访问（例如 `private`/`protected` 嵌套处理器类），无法在无反射回退下完成静态注册 | 检查报错位置对应的处理器类型、外层宿主类型与消息类型的可见性 | 将处理器及消息类型调整为 `internal` 或 `public`，或改用强类型显式注册 API（`RegisterRequestHandler<TRequest, TResponse, THandler>()` / `RegisterNotificationHandler<TNotification, THandler>()`）。 |
| 出现 `GF_Cqrs_002` 编译错误 | `GeWuYou.GFramework.Cqrs` 与 `GeWuYou.GFramework.Cqrs.SourceGenerators` 版本不一致或契约不兼容 | 对比 `.csproj` 或 `Directory.Packages.props` 中两个包的版本 | 将运行时与生成器升级至完全相同的版本，并执行 `dotnet build --no-incremental`。 |
| 出现 `GF_ConfigSchema_014` / `015` / `016` / `017` | Schema 含归一化重名键、`oneOf`/`anyOf`、开放对象（`additionalProperties != false`）或元组数组 | 查看 MSBuild 错误中定位的 Schema 逻辑路径 | 将 Schema 调整为 GFramework 支持的闭合对象子集。详见[Schema 配置生成器](./source-generators/schema-config-generator.md)。 |

## 联机网络与 Steam 原生库加载 {#networking-steam}

| 症状 | 常见根因 | 排查检查点 | 修复方案 |
| --- | --- | --- | --- |
| `SteamworksPlatform` 初始化失败（`DllNotFoundException` 或 `SteamInitFailureKind`） | 输出目录缺少平台对应的 `steam_api64.dll` / `libsteam_api.so` / `libsteam_api.dylib`、Steam 客户端未启动，或本地开发缺少 `steam_appid.txt` | 检查 `SteamInitFailureKind` 与 `SteamworksNativeResolver` 在运行目录的查找路径 | 将匹配的 Steamworks 原生库放入运行输出目录、启动 Steam 客户端（离线或 CI 可切换 `NullSteamPlatform` / `LoopbackSteamPlatform`），并在本地开发目录放置 `steam_appid.txt`。 |
| 远端消息被主机拒绝或忽略 | 协议版本不匹配、触发单对端限流，或消息序号超出滑动窗口 | 订阅 `PeerMessageDecodeFailedEventArgs` 并查看 `SequenceCheckOutcome` / `SeatReconnectRejectReason` 日志 | 确认客户端与主机使用相同版本的 `IPacketCodec<TEnvelope>`，并检查 `HostSeatAuthorityOptions` 中的限流与宽限窗口参数。 |

参考：[联机网络与传输适配](./networking/index.md)。
