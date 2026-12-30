---
title: "AI 辅助开发与爬取接入"
description: "通过双语隔离的 llms.txt、6 个分模块低 Token 索引包、展开源码的单页 Markdown 镜像、llms-manifest.json 与 Context7 高效接入 GFramework 文档。"
packages: ["GeWuYou.GFramework"]
host: "AI 编码助手、IDE 助手与 MCP 客户端"
key_apis: ["llms.txt", "llms-full.txt", "llms-manifest.json", "context7.json", "gft api", "gft ai sync"]
difficulty: "beginner"
---

# AI 辅助开发与爬取接入 {#overview}

GFramework 文档站在每次构建时，直接从 Markdown 源码与可编译示例生成双语隔离、无 HTML 噪声、已展开全部代码引用的纯净 AI 文本产物，大幅降低上下文 Token 消耗并避免误读过时片段。

## 离线 NuGet AI 发现与技能同步（`gft api` 与 `gft ai sync`） {#offline-ai-discovery}

从 `v5.1.0` 起（并在 `v5.2.0` 补充零运行时 DLL 源生成符号索引），`GeWuYou.GFramework.Analyzers`、`GeWuYou.GFramework.Godot.All` 与 `GeWuYou.GFramework` 在 `.nupkg` 内被动随包附带两类与依赖版本严格绑定的 AI 资产（不会通过 `buildTransitive` 静默改写消费仓库）：

- `ai/capability-map.json`：机器可读能力地图与 `generatedSymbols` 源生成符号索引（CI 自动对照编译期 Release 元数据校验 `capabilities` 的 `entryTypes`，并校验 `generatedSymbols` 的包名与技能引用），记录精确的 `packageId`、`entryTypes`、源生成符号/特性（`AudioBuses`、`InputActions`、`LocalizationKeys.RawKeyPattern`、`[SceneTree]`、`[GetNode]`、`[BindNodeSignal]`）、无头单测逃生舱、`neverHandRoll` 禁止手搓清单与可选包 `whenNotToUse` 边界。
- `skills/gframework-*/SKILL.md`：符合 `agentskills.io` 规范的消费端技能包，覆盖 Godot 运行时与 UI、存档与持久化、无引擎玩法确定性以及源码生成器与静态分析器。

搭配 `gframework-game-tools 2.3.1`（`gft` CLI），AI 助手可完全离线查询当前项目锁定的精确 API 签名，而不再凭记忆手搓框架已有能力：

```bash
# 1. 离线检索已安装包能力、源生成符号与 XML 文档（自动处理 git pull 后过期的 project.assets.json）
gft api search "storage"
gft api search "SceneTree"
gft api show GodotFileStorage --signatures   # 快捷写法：gft api GodotFileStorage --signatures
gft api show LocalizationKeys.RawKeyPattern

# 2. 向 AGENTS.md 同步 <= 4 KB 有界索引块，并将技能同步至 .agents/skills/gframework-*
gft ai sync

# 3. 在 CI、免还原的 docs-only CI（--offline）或 game_tools.toml [[gates.extra]] 中执行零漂移与文档门禁
gft ai sync --check
gft ai sync --check --offline
gft check-docs --json
```

## 机器可读入口一览 {#endpoints}

建议优先拉取能覆盖当前任务的最小文本包，让模型聚焦于项目实际安装的模块。

| 端点 URL | 格式 | 语言隔离 | 适用场景 |
| --- | --- | --- | --- |
| `https://gewuyou.github.io/GFramework/zh-CN/llms.txt` | `llmstxt.org` 索引 | 主目录仅含简体中文 | 中文优先的 AI 助手按目录发现页面 URL、包名提示与分模块包 |
| `https://gewuyou.github.io/GFramework/llms.txt` | `llmstxt.org` 索引 | 主目录仅含英文 | 英文会话按目录发现英文页面与分模块包 |
| `https://gewuyou.github.io/GFramework/zh-CN/llms-full.txt` | 合并 Markdown | 仅简体中文 | 大上下文模型一次性索引全部中文文档 |
| `https://gewuyou.github.io/GFramework/llms-full.txt` | 合并 Markdown | 仅英文 | 大上下文模型一次性索引全部英文文档 |
| `https://gewuyou.github.io/GFramework/llms-manifest.json` | JSON（`schema_version: 1`） | 每条记录显式标注 `locale` | 程序化检索，按 `packages`、`host`、`key_apis`、`headings` 或 `approx_tokens` 过滤 |
| `https://gewuyou.github.io/GFramework/zh-CN/<page>.md` | 单页纯净 Markdown | 与路径一致（`zh-CN/<page>.md` 或 `<page>.md`） | 拉取单个页面，自动内联展开全部 VitePress `<<<` 样例源码 |

::: tip 避免在同一会话中混用中英文文档
单个 AI 会话应统一只使用简体中文入口（`/GFramework/zh-CN/llms*.txt` 与 `/GFramework/zh-CN/<page>.md`）或统一只使用英文入口（`/GFramework/llms*.txt` 与 `/GFramework/<page>.md`）。混用两套语言会使 Token 消耗翻倍且不会增加新的 API 信息。
:::

## 6 个分模块低 Token 索引包 {#bundles}

无需一次性载入全站文档，直接按项目已安装的 NuGet 模块拉取对应主题包：

| 模块包 ID | 简体中文 URL | 英文 URL | 覆盖范围 |
| --- | --- | --- | --- |
| `getting-started` | `/GFramework/zh-CN/llms-getting-started.txt` | `/GFramework/llms-getting-started.txt` | 入门总览、架构与选型矩阵、安装选包、5 分钟快速开始、任务索引、AI 文档指南及 7 步 `MinimalApp` 教程 |
| `core` | `/GFramework/zh-CN/llms-core.txt` | `/GFramework/llms-core.txt` | `Architecture`、DI、生命周期、`ICqrsRuntime`、`IEventBus`、状态机、协程、资源租约、暂停栈及 `Core.Abstractions` |
| `game` | `/GFramework/zh-CN/llms-game.txt` | `/GFramework/llms-game.txt` | 类型化 YAML/Schema 配置、内容包、代码模组、版本化存档、`StorageSnapshot`、UI/场景/输入路由、`Gameplay.*` 及 `Game.Abstractions` |
| `godot` | `/GFramework/zh-CN/llms-godot.txt` | `/GFramework/llms-godot.txt` | `GodotGameHost`、主线程 `IGameDispatcher`、原生 UI/场景/开屏、InputMap、信号、设置及全部三个 Godot 实战教程 |
| `tooling` | `/GFramework/zh-CN/llms-tooling.txt` | `/GFramework/llms-tooling.txt` | 全部 Roslyn 源码生成器、`GeWuYou.GFramework.Analyzers`（`GF_*` 规则）、`gframework-game-tools`、API 入口、FAQ 与故障排查 |
| `networking-ecs` | `/GFramework/zh-CN/llms-networking-ecs.txt` | `/GFramework/llms-networking-ecs.txt` | 主机席位权威、零反射编解码、Godot ENet、Steamworks 传输与大厅、Arch ECS 系统及联机同步实践 |

## 单页 Markdown 镜像与 HTML 自动发现 {#mirrors}

文档站每个 HTML 页面都在同路由下提供一份纯净的 `.md` 镜像（例如 `zh-CN/getting-started/quick-start.html` 对应 `zh-CN/getting-started/quick-start.md`）。构建脚本会自动完成以下四项处理：

1. **结构化元数据头**：在页首写入页面标题、摘要、适用 `packages`、运行 `host`、`key_apis`、HTML 规范地址、Markdown 地址与对应语言 `llms.txt` 根地址。
2. **内联展开 `<<<` 源码**：将全部 VitePress `<<<` 代码包含指令（含 `#region` 区域提取）替换为真实的 C# 或配置源码，并附带 `// Source: Samples/...` 来源注释。
3. **可移植 Markdown 容器**：将 VitePress `::: tip` / `::: warning` 容器转换为标准引用块，同时剥离前端 Vue 组件标签。
4. **绝对链接重写**：将站内相对 `.md` 链接重写为已发布的 `.md` 镜像 URL，将相对 `Samples/` 链接重写为固定到当前构建提交的 GitHub `tree`/`blob` URL。

### 从 HTML 页面自动发现 Markdown 镜像

当 AI 爬虫或代理访问任意 HTML 文档页时，无需猜测路径，可直接读取 `<head>` 中的标准链接关系：

```html
<link rel="alternate" type="text/markdown" href="https://gewuyou.github.io/GFramework/zh-CN/getting-started/quick-start.md">
<link rel="describedby" type="text/markdown" href="https://gewuyou.github.io/GFramework/zh-CN/llms.txt">
```

## 使用 `llms-manifest.json` 进行程序化检索 {#manifest}

`https://gewuyou.github.io/GFramework/llms-manifest.json` 提供结构化 JSON 图谱（`schema_version: 1`），包含：

- `source_sha`：本次构建对应的精确 Git 提交哈希。
- `entrypoints`：中英文 `llms.txt` 与 `llms-full.txt` 的直达链接。
- `bundles`：全部 6 个模块包的页面数与 `zh_approx_tokens` / `en_approx_tokens` 估算值。
- `pages`：每个页面的 `locale`、`route`、`section`、`bundle`、`title`、`description`、`packages`、`host`、`key_apis`、`difficulty`、`html_url`、`markdown_url`、`headings` 与 `approx_tokens`。

```bash
# 示例：筛选全部与 GeWuYou.GFramework.Godot 相关的简体中文页面及其估算 Token
curl -s https://gewuyou.github.io/GFramework/llms-manifest.json \
  | jq -r '.pages[] | select(.locale == "zh-CN" and (.packages | index("GeWuYou.GFramework.Godot"))) | "\(.approx_tokens)\t\(.markdown_url)"'
```

## Context7 接入配置（`context7.json`） {#context7}

仓库根目录内置已校验的 [Context7 配置文件](https://github.com/GeWuYou/GFramework/blob/main/context7.json)，让 Context7 MCP 客户端仅索引 `docs/` 与 `Samples/`，自动排除测试工程、基准测试、构建输出与内部工程记录，并将关键架构约束内置为 Context7 规则：

- DI 容器访问必须限制在组合根（`Architecture`、`IArchitectureModule`、`IAsyncArchitectureHost` 或 `IServiceCollection` 扩展方法）内，禁止向领域服务注入 `IServiceProvider`。
- 普通业务服务使用标准 `Microsoft.Extensions.DependencyInjection` 注册；仅对需要有序 `Initialize`/`Destroy` 生命周期的组件使用 `AddComponent<T>()`。
- 遵循统一目标框架边界：全部运行时与 `*.Abstractions` 包统一面向 `net10.0`（Godot 集成包匹配 Godot 4.8 `.NET`），源码生成器与静态分析器面向 `netstandard2.0`。
- `*.SourceGenerators` 仅安装在消费项目中，不从运行时库或契约库传递引用。
- Godot 宿主上的场景树与 `Control` 操作必须通过 `IGameDispatcher` 在拥有主线程执行，且确定性释放 `IResourceHandle<T>`、`IEventBus` 订阅与暂停作用域。
- 使用 `VersionedDocumentStore<T>`、`SaveCatalogStore<TEntry, TPayload>` 或 `GuardedSaveWorkflow` 搭配 `IStorage` 一等快照方法实现原子写入、指纹校验与迁移确认。

## 在项目协作说明中固定发布标签 {#pinning}

在线文档站始终跟随最新发布的文档版本，可能领先于你项目当前锁定的 NuGet 包版本。为保证 AI 生成代码与已安装包一致，可将以下片段复制到项目的 `AGENTS.md`、`CLAUDE.md` 或 Copilot 指令中，并将 `<tag>` 替换为实际依赖对应的发布标签：

```text
本项目使用的 GFramework 包已固定在 <tag>。
1. 先核对 .csproj / Directory.Packages.props 中实际解析的 NuGet 包版本与目标框架。
2. 查找任务入口与版本匹配的公开 API 时，优先从 https://github.com/GeWuYou/GFramework/blob/<tag>/docs/zh-CN/guides/index.md 开始。
3. 需要低 Token 主题上下文时，仅从 https://gewuyou.github.io/GFramework/zh-CN/llms.txt 按需拉取对应模块包（如 zh-CN/llms-core.txt、zh-CN/llms-game.txt、zh-CN/llms-godot.txt）。
4. 仅在组合根访问 DI 容器，领域类使用构造函数注入，并确定性释放事件、暂停与资源租约句柄。
```

完整版本固定规范与历史版本入口见[将指南固定到依赖版本](./guides/index.md#pinning)。
