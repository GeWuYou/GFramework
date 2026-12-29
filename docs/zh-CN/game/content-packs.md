---
title: "DLC 与资料型模组"
description: "发现、依赖排序、补丁合并并校验游戏内容包，配合存档快照实现安全降级与恢复。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Yaml", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 10"
key_apis: ["ContentPackDiscovery", "ContentPackResolver", "ContentCatalogLoader", "ContentCatalog", "ContentPackProfile", "ContentHostCompatibility", "ContentLoadPlan", "ContentPackManifest", "PeerContentPackLedger", "PeerContentPackEntry", "PeerContentCompatibilityReport"]
difficulty: "intermediate"
---

# DLC 与资料型模组 {#overview}

内容包机制允许官方 DLC 与社区资料型模组在不重新编译宿主、也不加载任意 DLL 的前提下新增、替换、补丁修改或移除数据记录。发现阶段绝不会静默启用可选包：必须由玩家配置显式启用并指定偏好顺序，再由解析器在发布目录前校验版本区间、依赖顺序与互斥关系。

```mermaid
flowchart LR
    Discover["ContentPackDiscovery (扫描目录与计算指纹)"] --> Resolve["ContentPackResolver.Resolve (配置 + 兼容性 + 拓扑排序)"]
    Resolve --> Plan["ContentLoadPlan (确定性加载计划)"]
    Plan --> Loader["ContentCatalogLoader.LoadAsync (应用 add/replace/patch/remove)"]
    Loader --> Validate["Schema、引用与二次指纹校验"]
    Validate --> Catalog["ContentCatalog (类型化表 + 来源追踪 + 快照)"]
    Catalog --> Save["JsonSaveDocumentCodec / SaveDocument (写入 ContentSnapshot)"]
```

## 资料包与代码模组的选型

| 需求 | 推荐方案 | 信任与隔离边界 |
| --- | --- | --- |
| 新增敌人、道具、波次、数值、文本或平衡覆盖 | 资料型内容包（`content-pack.json` + YAML/JSON 补丁文件） | 仅声明式数据，经宿主 DTO 与 Schema 严格校验，不执行代码 |
| 新增玩法机制、自定义系统或方法钩子 | [代码模组与 Harmony](./code-mods.md)（`code` 配置段 + `IGameMod`） | 在玩家显式批准后以宿主进程权限加载可信 .NET DLL |

## 准备包目录 {#packages}

每个内容包独占一个目录，并在根目录下放置 `content-pack.json` 清单，声明以下契约：

- 规范包 ID（同时作为稳定记录 ID 的命名空间前缀）与 `major.minor.patch` 版本号。
- 目标 `GameId`、支持的游戏版本区间（`GameVersions`）与内容 API 版本区间（`ContentApiVersions`）。
- 必选或可选依赖（`Dependencies` 及版本区间）与显式互斥包（`IncompatiblePackages`）。
- 有序的内容操作文件列表（`ContentFiles`）。

版本区间统一采用左闭右开语义：**包含下界、排除上界**（例如 `>=1.0.0 <2.0.0`）。强制基础包（`Host.BasePackId`）始终最先加载，且不能依赖任何可选包。

## 修改内容 {#patches}

内容记录应使用带包前缀的稳定字符串 ID（例如 `base:walker`），避免使用位置下标。每个操作文件由 `add`、`replace`、`patch`、`remove` 操作序列组成：

```yaml
- op: patch
  table: enemies
  id: base:walker
  value:
    speed: 180
```

| 操作 | 语义 |
| --- | --- |
| `add` | 以尚未占用的稳定 ID 新增一条记录 |
| `replace` | 完整替换已有记录 |
| `patch` | 保留原 ID，递归合并嵌套对象，整体替换数组与标量字段 |
| `remove` | 删除已有记录 |

::: warning `patch` 中的 `null` 语义
在 `patch` 操作中将字段设为 `null` 表示删除该属性。如果业务确实需要写入显式 `null` 值，请使用 `replace` 提供完整记录。
:::

按计划顺序应用全部内容包后，`ContentCatalogLoader` 会按游戏持有的 DTO 类型、可选 JSON Schema 与跨表引用规则校验最终目录。内容文件无法指定任意 CLR 类型名称。

## 加入游戏会话 {#session}

1. 使用 `ContentPackDiscovery` 扫描游戏允许目录下的已安装包并计算包指纹。
2. 将已安装包、玩家配置 `ContentPackProfile`（`EnabledPackages` 与 `LoadOrder`）以及宿主契约 `ContentHostCompatibility` 传入 `ContentPackResolver.Resolve`，生成确定性的 `ContentLoadPlan`。
3. 向 `ContentCatalogLoader` 注册每张可扩展表的 CLR DTO 类型、可选 Schema 路径与稳定字符串 ID 提取委托，随后调用 `LoadAsync(plan)`。
4. 仅当 `ContentCatalogLoader.LoadAsync` 完整成功（含加载后二次指纹复核，确保发现与加载之间文件未被篡改）后，再准备原生资源并进入游戏。

```csharp
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;

var discovered = await ContentPackDiscovery.DiscoverAsync([baseRoot, dlcRoot, modsRoot])
    .ConfigureAwait(false);

var compatibility = new ContentHostCompatibility
{
    GameId = "my-game",
    GameVersion = "1.2.0",
    ContentApiVersion = "1.0.0",
    BasePackId = "base"
};

var plan = ContentPackResolver.Resolve(discovered, playerProfile, compatibility);

var loader = new ContentCatalogLoader()
    .RegisterTable<EnemyConfig>("enemies", "schemas/enemies.schema.json", static e => e.Id);

var catalog = await loader.LoadAsync(plan).ConfigureAwait(false);
```

### 解析保障

- **拒绝静默跳过**：已启用包缺失、重复安装同 ID 包、缺少必选依赖、依赖版本不匹配或互斥包同时启用，均会抛出携带结构化 `ContentLoadDiagnostic` 的 `ContentLoadException`（错误码包括 `MissingPackage`、`DuplicatePackage`、`HostIncompatible`、`CodeApiIncompatible`、`MissingDependency`、`DependencyVersionMismatch`、`IncompatiblePackages`、`PackageChanged`）。
- **确定性排序**：被依赖包必定先于依赖方加载，其余并行顺序由 `ContentPackProfile.LoadOrder` 确定性裁决。
- **来源可追溯**：生成的 `ContentCatalog` 保留记录级与字段级来源归属（`ContentSource`），便于定位冲突。

## 存档依赖与恢复 {#save-recovery}

<span id="存档依赖与降级恢复"></span>

通过 `JsonSaveDocumentCodec` 与 `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` 持久化 `SaveDocument` 时，每次存档都会随稳定内容 ID 一并记录当前启用包的 `ContentSnapshot`。

当玩家之后禁用某个 DLC 或卸载模组再读档时：

1. 读取并解码原始 `StorageSnapshot`，在不修改原存档文件与活动世界的前提下比对存档 `ContentSnapshot` 与当前 `ContentCatalog` 的差异。
2. 向玩家展示缺失或不兼容的内容包与引用诊断项。
3. 由游戏自定义的纯函数恢复策略决定替换或移除哪些缺失引用。
4. 在玩家明确批准后，先无损备份原始 `StorageSnapshot`，再原子提交修复后的存档。

完整准备与提交流程见[数据与版本化存档](./data.md#load)；Godot 端到端集成见[游戏内容扩展示例](../tutorials/godot-complete-project.md#content-extension)。

## 权益过滤与联机对等端内容包校验 {#entitlements-and-peer-ledger}

面向包含付费 DLC 或扩展内容的多人会话，可在发现与解析阶段接入权益谓词，并在房主侧使用 `PeerContentPackLedger` 校验各远端对等端的包集合、加载顺序、版本与精确 SHA-256 指纹：

```csharp
using GFramework.Game.Content;

// 1. 按平台权益谓词过滤未授权扩展包（未授权包在发现阶段跳过文件哈希，解析阶段抛出 MissingEntitlement）
Func<string, bool> isEntitled = packId => packId == "base" || platform.IsSubscribedApp(MapPackToAppId(packId));
var discovery = ContentPackDiscovery.WithEntitlementFilter(isEntitled);
var discovered = await discovery.DiscoverAsync([baseRoot, dlcRoot]).ConfigureAwait(false);
var plan = ContentPackResolver.Resolve(discovered, playerProfile, compatibility, isEntitled);

// 2. 房主维护联机内容包账本，对比对等端握手上报的有序条目
var ledger = new PeerContentPackLedger();
ledger.RecordPeer("peer-2", peerAdvertisedEntries);
var report = ledger.EvaluatePeerCompatibility("peer-2", plan, requireExactFingerprint: true);
if (!report.IsCompatible)
{
    // 按 MissingPackIds / UnexpectedPackIds / VersionMismatches / FingerprintMismatches / OrderMismatches 拒绝入房
}
```

- **加载顺序与延迟指纹保护**：`PeerContentPackLedger.RecordPeer` 保留对等端声明的原始加载顺序，相同包但次序不同会记入 `OrderMismatches` 并返回 `IsCompatible == false`；当 `requireExactFingerprint: true` 且房主内容包尚未计算指纹（`ContentPack.DeferredFingerprint`）时，同样判定为未通过校验而非静默放行。
- **重载清晰性**：`ContentPackDiscovery(ContentPackDiscoveryOptions?)` 保留单参重载（`new ContentPackDiscovery(null)` 无二义性，推荐使用 `ContentPackDiscoveryOptions.EntitlementPredicate` 或 `ContentPackDiscovery.WithEntitlementFilter`），无需权益过滤时可继续直接调用 3 参数 `ContentPackResolver.Resolve`。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `ContentPackDiscovery` | `GFramework.Game.Content` | 扫描受控根目录、校验清单并计算内容包指纹 | 无状态异步工具类 |
| `ContentPackResolver` | `GFramework.Game.Content` | 校验兼容性与依赖关系并拓扑排序启用包 | 纯静态解析器；失败抛 `ContentLoadException` |
| `ContentCatalogLoader` | `GFramework.Game.Content` | 应用补丁文件、构建类型化 `IConfigTable` 并复核指纹 | 单一启动所有者；`LoadAsync` 启动后关闭表注册 |
| `ContentCatalog` | `GFramework.Game.Content` | 不可变会话目录，公开类型化表、`ContentSnapshot` 与来源归属 | 构建完成后可并发只读 |
| `ContentLoadPlan` | `GFramework.Game.Content` | 会话级有序 `ContentPack` 计划 | 需原样传入 `GameModHost.PrepareAsync` 与 `ContentCatalogLoader.LoadAsync` |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "代码模组与 Harmony", "description": "接入受信任的 DLL 入口（IGameMod）与可选 Harmony 方法补丁。", "href": "/game/code-mods", "badge": "扩展"},
  {"title": "数据与版本化存档", "description": "将 ContentCatalog 接入 SaveDocument 与 GuardedSaveWorkflow 以支持降级与恢复。", "href": "/game/data#load", "badge": "持久化"}
]' />
