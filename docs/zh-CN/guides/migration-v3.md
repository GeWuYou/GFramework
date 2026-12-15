---
title: "v3.0.0 迁移指南"
description: "GFramework v3.0.0 的破坏性变更清单、统一本地化契约、System.Text.Json 迁移、YAML 可选拆包以及新增能力总览。"
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Game.Yaml"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.Yaml"
  - "GeWuYou.GFramework.Gameplay.Grid"
  - "GeWuYou.GFramework.Gameplay.Common"
  - "GeWuYou.GFramework.Networking"
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis:
  - "ILocalizationService"
  - "ITableLocalizationService"
  - "LocaleChangedEventArgs"
  - "GuardedSaveWorkflow"
  - "IPeerTransport.TrySend"
  - "GodotConfirmDialog"
difficulty: "intermediate"
---

# GFramework v3.0.0 迁移指南 {#overview}

GFramework `v3.0.0` 统一了核心抽象契约，移除了默认运行时包中的历史第三方序列化依赖，修复了已确认的 Godot 运行时缺陷，并扩展了引擎无关模拟、联机同步、Godot UI/相机/排版控件与 Python 开发工具链能力。

## 破坏性变更 {#breaking-changes}

### 1. 统一本地化抽象（`ILocalizationService`） {#localization}

- **已移除**：`GFramework.Core.Abstractions.Localization.ILocalizationManager` 与 `GFramework.Godot.Localization.GodotLocaleChangedEventArgs`。
- **已新增**：`GFramework.Core.Abstractions.Localization` 中的单一根接口 `ILocalizationService` 与 `LocaleChangedEventArgs`，以及面向表驱动实现的扩展接口 `ITableLocalizationService : ILocalizationService`（由 `LocalizationManager` 实现）。
- **Godot 运行时**：`GodotLocalizationService` 直接实现 `ILocalizationService`，预注册 `if` / `plural` / `compact` 格式化器，提供 `AvailableLocales`、`TryGet` 与 `GetPlural`（底层 `IGodotTranslationBackend.TranslatePlural`），`GodotLocalizationSettings` 与 `GodotSettings` 同步收敛到 `ILocalizationService`。
- **源码生成器**：`PoLocalizationGenerator` 将 `TypedLocalizationAccessor` / `Typed()` 绑定到 `ILocalizationService`，并生成 `LocalizationKeys.AllPrefixes`、`LocalizationKeys.AllKeys` 与 `LocalizationKeys.RawKeyPattern`。

```csharp
// 迁移前（v2.x）
ILocalizationManager manager = ...;
manager.SubscribeToLanguageChange(lang => ...);
var service = new GodotLocalizationService(options);

// 迁移后（v3.0.0）
ILocalizationService localization = ...; // LocalizationManager 或 GodotLocalizationService
localization.LocaleChanged += (_, e) => UpdateLocale(e.CurrentLocale);
var title = localization.Get("ui.title");
var count = localization.GetPlural("item.one", "item.many", quantity);
```

### 2. 移除 `Newtonsoft.Json`（统一至 `System.Text.Json`） {#system-text-json}

- `GeWuYou.GFramework.Game` 及整仓依赖图中已完全移除 `Newtonsoft.Json`。
- `GFramework.Game.Serializer.JsonSerializer` 全面改用 `System.Text.Json`（接收 `JsonSerializerOptions`，默认启用 `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` 并按 `value.GetType()` 序列化运行时多态类型）。
- `SaveDataBlock`、`ISaveDocumentCodec`、`JsonSaveDocumentCodec`、`VersionedDocumentStore` 与 `UnifiedSettingsFile` 统一迁移至 `System.Text.Json.Nodes.JsonObject`。

### 3. YAML 能力拆分为按需安装的可选包 {#yaml-split}

- `GeWuYou.GFramework.Game` 与 `GeWuYou.GFramework.Godot` 不再传递依赖 `YamlDotNet`。
- YAML 配置加载器（`YamlConfigLoader`、`GameConfigBootstrap`、`GameConfigModule`）与内容包加载器（`ContentCatalogLoader`、`ContentDocumentParser`）拆入 **`GeWuYou.GFramework.Game.Yaml`**（保持原 `GFramework.Game.Config` / `GFramework.Game.Content` 命名空间不变）。
- Godot `res://` / `user://` YAML 配置适配器（`GodotYamlConfig*`）拆入 **`GeWuYou.GFramework.Godot.Yaml`**（保持原 `GFramework.Godot.Config` 命名空间不变）。
- 仅使用 JSON 存档与设置的项目不再引入 `YamlDotNet`；使用 YAML 配置或内容包的项目按需添加 `GeWuYou.GFramework.Game.Yaml`（Godot 宿主额外添加 `GeWuYou.GFramework.Godot.Yaml`）即可无缝编译。

### 4. 解除 `ISaveRepository<TSaveData>` 的 `IData` 约束 {#persistence}

- 移除 `ISaveRepository<TSaveData>`、`SaveRepository<TSaveData>`、`SaveRepositoryOptions<TSaveData>`、`PreparedSave<TSaveData>`、`SaveCommitResult<TSaveData>` 与 `SavePreparationRequiredException<TSaveData>` 上的 `where TSaveData : IData` 约束，支持直接持久化普通 POCO/record DTO。
- 新增 `GuardedSaveWorkflow<TSaveData>` 与 `GuardedSaveLoadSnapshot<TSaveData>`，用于带备份与用户确认的存档加载/迁移工作流。

### 5. 联机传输 `TrySend` 契约 {#networking}

- `IPeerTransport<TEnvelope>` 新增 `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId = NetworkingConstants.BroadcastPeerId, bool reliable = true)`（已在 `InMemoryPeerTransport`、`GodotEnetPeerTransport` 与 `SteamPeerTransport` 实现），直接返回编码字节数与逐节点投递/失败计数。
- `CompressedPacketCodec` 改用 `ArrayPool<byte>.Shared` 与 `BrotliEncoder.TryCompress` 降低高频封包堆分配。

## v3.0.0 新增能力总览 {#new-capabilities}

- **`GFramework.Gameplay.Grid`**：新增 `GridRect`、`GridFootprint`、`SparseGridIndex`、`CopyOnWriteColumnGrid<T>` 与 `FlowFieldWorkspace`。
- **`GFramework.Gameplay.Common` 与 `GFramework.Core`**：新增 `ISimulationTimingSink` / `SimulationTimingScope` / `RuntimePerformanceMonitorTimingSink`、`FrameBudgetGovernor`、`RunLengthCodec` 与 `SlashCommandRegistry`。
- **`GFramework.Networking` 与 `GFramework.Networking.Steam`**：新增 `IHostSeatAuthority.CompactLobbySeats()` 与席位元数据、`AuthoritativePeerReplicationTracker`、`SteamLaunchArguments` 以及两阶段 `CreateAndPublishPublicLobbyAsync`。
- **`GFramework.Godot` 运行时修复与通用控件**：
  - `GodotPerformanceMonitorNode`：监控关闭时自动停用 `_Process`、窗口重获焦点时重置时间戳基准、使用有界 `Channel` 后台异步落盘，并新增 `AlertFormatter`、`SetMonitoringEnabled`、`ClearBufferedWarningLines` 与 `Reset`。
  - `GodotFpsOverlay`：改用 `SetAnchorsAndOffsetsPreset` 与自动扩展生长方向，支持自定义角标位置、边距、样式、字体与格式化器。
  - `GodotGraphicsSettings`：新增 `InvalidateGeometryCache()`、`GeometryApplyCount`、`ApplyNonGeometry()`、`ApplyScaleWhenSkippingGeometry` 与 `ForAdapter(...)`。
  - UI 与输入：新增 `UiRouteOptions.AllowFlexiblePresentation`、`UiOpenOptions`、`GodotUiRootOptions`（遮罩颜色与点击关闭）、DI 感知 `RegisterGodot*` 重载、纯 Control 主题确认框 `GodotConfirmDialog`、`InputRebindOptions.ReservedBindings` 与事务草稿 `InputBindingDraft`。
  - 音频与验收：新增 `BgmTransitionMode.FadeOutGapFadeIn` 三拍过渡、可选 2D 空间声像池、`AudioStemBlendState` / `GodotSynchronizedMusicController`、`IAcceptanceContext`、`AcceptanceFlagSpec` 校验与 `AddGodotAcceptance` DI 注册。
  - 新增通用控件：`GodotUiLayoutMeasure`、`GodotUiMotion.AnimateCollapsible`、`GodotTopDownCamera2D`、`GodotLocaleFontStack`、`GodotTextScaleCoordinator<TRole, TPreset>` 与 `GodotDebugConsoleOverlay`。
- **`gframework-game-tools 1.3.0`**：新增 `font_glyph_check`、`dev_probe` 与配置驱动的 `localization_ref_check`。
