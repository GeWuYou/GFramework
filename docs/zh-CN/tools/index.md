---
title: "开发工具集"
description: "使用 gframework-game-tools 1.7.0（Python 3.11+ 标准库工具箱）、MSBuild 构建版本注入与 VS Code 游戏配置扩展。"
packages:
  - "gframework-game-tools"
  - "gframework-config-tool"
  - "GeWuYou.GFramework.Godot"
host: "VS Code 与 Python 3.11+"
key_apis:
  - "vendor.py"
  - "gframework_game_tools.toolchain"
  - "gframework_game_tools.audit"
  - "gframework_game_tools.localization"
  - "gframework_game_tools.snapshot"
  - "gframework_game_tools.bake_ui_chrome"
  - "gframework_game_tools.audio_gate"
  - "gframework_game_tools.edition_strip"
  - "GameVersionFormatter"
difficulty: "intermediate"
---

# 开发工具集 {#overview}

GFramework 提供两套与 C# 运行时完全解耦的配套开发工具：

1. **`tools/gframework-game-tools`（`1.7.0`）** — 仅依赖 Python 3.11+ 标准库的开发与发布工具箱，通过版本化 vendor 方式（附带 Apache-2.0 `LICENSE` 与 `SHA256SUMS`）引入游戏仓库，覆盖工具链锁定、并行检查编排、Linux Xvfb 隔离 UI 审计与开发探测、导出版本注入与布局校验、多域 gettext `.po` / 字体字形 / 静态引用与文案卫生、纯标准库 PNG 读写、4× 超采样九宫格烘焙、UI 主题/边框/布局门禁、音频质量门禁与发行版裁剪工具。
2. **`tools/gframework-config-tool`** — 面向 YAML + JSON Schema 游戏配置的 VS Code 扩展，提供树形浏览、表单编辑、实时校验与批量修改。

## GFramework 游戏开发工具箱（`1.7.0`） {#game-tools}

`tools/gframework-game-tools` 仅依赖 **Python 3.11+ 标准库**——无需 `pip`、虚拟环境或运行时网络访问。游戏仓库保留对自身 `dev.py` 入口、导出预设、冒烟场景、成功标记与锁文件的完全控制权，同时通过可校验的 vendor 快照复用公共工程基础设施。

### Vendor 引入与完整性校验 {#vendoring}

```mermaid
flowchart LR
    UP["tools/gframework-game-tools (v1.7.0)"] -->|"vendor.py /path/to/game/scripts --version 1.7.0"| GAME["游戏仓库 scripts/gframework_game_tools"]
    GAME -->|"SHA-256 清单 + LICENSE"| CHK["vendor.py ... --check (漂移校验)"]
    GAME --> DEV["游戏自有 dev.py 入口"]
```

在干净的游戏任务分支中，从 `tools/gframework-game-tools` 目录执行：

```bash
# 安装或升级到指定版本的 vendor 快照
python3 vendor.py /path/to/game/scripts --version 1.7.0

# 对比已引入文件、LICENSE 与上游源码及 SHA-256 清单
python3 vendor.py /path/to/game/scripts --version 1.7.0 --check
```

在提交到游戏仓库前请先审阅变更 diff。若修改了 `tools/gframework-game-tools` 中的共享模块，请在升级版本号前运行其单元测试：

```bash
cd tools/gframework-game-tools
python3 -m unittest discover
```

::: warning 共享修改应在上游完成
不要直接在游戏仓库中魔改已 vendor 的文件；`--check` 会校验全部模块的 SHA-256 摘要，任何本地漂移都会直接报错。
:::

### 包含的 23 组模块（`1.7.0`） {#modules}

| 模块 | 职责 | 使用要点 |
| --- | --- | --- |
| `toolchain` | 固定版本的 .NET / Godot 二进制与导出模板解析，并执行 SHA-512 校验 | 在游戏入口脚本解析工具前先设置 `toolchain.CACHE_NAMESPACE`，按项目隔离本地缓存。 |
| `development` | `run_godot_import`, `isolated_xvfb_env`, `verify_invalid_launch`, `run_parallel_tasks`, `execute_check_steps` · 锁文件 NuGet 还原配置、构建/测试命令、并发静态检查与 Linux 隔离 Xvfb 采集 | 使用 `run_isolated_capture` 执行无头截图，使用 `execute_check_steps(..., parallel=True)` 并行运行独立校验步骤。 |
| `runtime` | 绑定到工作树的本地进程回执、显式任务绑定（`bind`）、subreaper 托管、状态检查与安全停止/销毁 | 防止多工作树并行运行残留孤儿进程，并在任务工作树漏传或错传 `PREVIEW_TASK_ID` 时立即报错拦截。 |
| `export` | 为 `export_presets.cfg` 临时注入 PE 版本号、扩展参数导出（`extra_env`/`extra_export_args`/`skip_import`）、布局校验（`verify_export_layout`）与导出启动冒烟 | 在不污染受版本控制的 `export_presets.cfg` 的前提下注入发布/快照版本号并核验 `.pck` 与同级运行库。 |
| `quality` | 文件规模治理扫描（支持 `--no-baseline` 零债模式）、基线单调性检查与豁免清单解析 | 与 `GeWuYou.GFramework.Analyzers` 互补，新项目或模板可直接传 `--no-baseline` 严格按默认上限检查。 |
| `release` | 1.0 前 / SemVer 稳定发布标签与确定性开发快照版本号计算 | 为 CI 标签与导出版本号注入生成一致的版本字符串。 |
| `snapshot`、`snapshot_gitea`、`snapshot_release` | Windows x64 构建包校验、zip 打包、Gitea V4 Actions Artifact 上传/保留策略清理与不可变标签/Release 发布 | 在游戏发布脚本中直接接入共享的 `snapshot_cli_main` 入口。 |
| `ai_editor` | 可选的固定版本 Godot AI 插件安装、工作树局部编辑器配置与 MCP 桥接校验 | 将 AI 编辑器配置隔离在当前工作树，不污染全局用户设置。 |
| `audit` | 隔离 Xvfb 的 UI 可读性审计运行器、`UiAuditManifest` v1 校验与 Markdown 报告生成 | 在无头环境下自动验证界面可读性、裁切与布局截图。 |
| `test_runners` | NUnit `Category=` 套件执行器（平衡性模拟/模糊测试）与双进程无头联机冒烟助手 | 编排无头服务端与客户端进程，自动完成联机链路冒烟验证。 |
| `po_codec` | 纯 Python GNU gettext `.po` 解析器、规范 UTF-8 序列化器、`.NET` 复合格式校验器与汉字检测器 | 无需外部 gettext 二进制即可校验 `{0}` / `{1:N0}` 等占位符一致性。 |
| `localization` | 多域 `.po` 清单加载、跨文件去重、语言/域/占位符一致性校验、规范 `Ordinal` 排序、平铺到分域迁移及 `project.godot` `locale/translations` 同步 | 保持 Godot `.po` 本地化词库确定性排序，避免合并冲突与漏翻。 |
| `font_glyph_check` | 纯 Python TrueType/OpenType `cmap`（Format 4 & 12）读取器、Emoji 禁用守卫与内嵌字体栈字形覆盖校验 | 无需外部字体库即可在 CI 中拦截 `.po` 及规则文案缺字或非法 Emoji。 |
| `dev_probe` | Linux 隔离 Xvfb 开发探测脚本运行器（`--dev-script` / `--dev-script-file`）与 `GodotDevScriptReport` v1 校验 | 以非交互方式确定性执行调试命令、视口截图、UI 审计与状态导出。 |
| `localization_ref_check` | 配置驱动的 C#/JSON 本地化键静态引用、格式参数数量、插值模板、枚举族、可选未引用键检查（`L10N106`）、UI 探针前缀同步门禁与 `cli_main` | 在编译与 CI 阶段提前拦截未定义键名、占位符数量不匹配与过期的原始键检测正则。 |
| `localization_hygiene` | C# UI 硬编码文案（`L10N201`）与 `.po` 首尾空白对等性（`L10N202`）静态门禁 | 支持 `l10n-hygiene:ignore` 豁免、`register_rule` / `extra_rules` 自定义规则插件与 `cli_main`。 |
| `png_io` | 仅依赖标准库的 8 位 PNG 编解码器（`read_png`/`write_png`/`PngImage`） | 支持 RGB/RGBA/灰度/索引色（含 `PLTE`/`tRNS`）零外部依赖像素读取，服务于边框与视觉门禁。 |
| `ui_theme_gate` | 静态 `.tscn`/`.tres` 主题纪律门禁（`THEME001` 内联覆写、`THEME002` 未声明 `theme_type_variation`、`THEME003` 最小字号） | 支持 `register_rule` / `extra_rules` 扩展自定义主题规则，`check_ui_theme_gate` 与 `cli_main`。 |
| `ui_chrome_gate` | 静态与基于 `png_io` 的 UI 边框/九宫格安全门禁（`UIB001`–`UIB005`） | 支持 `register_rule` / `extra_rules` 自定义规则扩展，检查九宫格边距、透明外缘与 `ScrollContainer` 裁切。 |
| `bake_ui_chrome` | 确定性 4× 超采样程序化九宫格 UI 边框 PNG 烘焙器 | 仅用标准库生成抗锯齿圆角九宫格边框与边距清单 JSON，产物直接通过 `ui_chrome_gate` 校验。 |
| `ui_layout_guards` | 静态 `.tscn`/C# UI 布局回归门禁（`UIL001`–`UIL004`） | 拦截超大固定最小尺寸、未换行长标签、嵌套 `ScrollContainer` 与 C# 布局抖动写入，支持 `ui-layout:ignore`。 |
| `audio_gate` | 纯标准库 WAV/OGG/MP3 声学与音效清单质量门禁（`AUD001`–`AUD006`） | 校验采样率、声道、时长、削波、静音底噪、直流偏移、预算体积（超限文件直接跳过全量解码）及清单引用一致性，支持 `register_rule`。 |
| `edition_strip` | 策略无关的构建期白名单裁剪器（JSON、纯 `msgid`/`msgstr` `.po` 与 Godot 4 GDPC v2/v3/v4 `.pck`） | 严格校验相对路径防越界与防覆盖源文件，对含 `msgctxt`/`msgid_plural` 或被保留的 `fuzzy` 条目显式报错拒绝静默丢翻。 |

## MSBuild 构建版本信息注入（`BuildVersionInfo`） {#build-version-info}

`GeWuYou.GFramework.Godot` 内置了传递式 MSBuild 目标 `GeWuYou.GFramework.Godot.targets`。为保持与已有自定义 `BuildVersionInfo` 类型的项目完全兼容，该功能默认关闭（`false`），在游戏 `.csproj` 中显式开启即可自动生成 `BuildVersionInfo`（含 `Version`、`GitCommitShort` 与 `InformationalVersion`）并配合 `GameVersionFormatter` 格式化显示：

```xml
<PropertyGroup>
  <GFrameworkGenerateBuildVersionInfo>true</GFrameworkGenerateBuildVersionInfo>
</PropertyGroup>
```

```csharp
using GFramework.Godot.Versioning;

var label = GameVersionFormatter.FormatDisplay(BuildVersionInfo.Version, BuildVersionInfo.GitCommitShort);
```

## VS Code 配置工具（`gframework-config-tool`） {#config-tool}

`tools/gframework-config-tool` 是专为 GFramework YAML + JSON Schema 配置体系打造的 VS Code 扩展。

### 安装与使用流程 {#config-tool-setup}

1. 从 Visual Studio Marketplace 安装：[GFramework Config Tool](https://marketplace.visualstudio.com/items?itemName=GeWuYou.gframework-config-tool)。
2. 在 VS Code 中打开同时包含 `config/`（YAML 数据目录）和 `schemas/`（`*.schema.json` 定义目录）的项目根目录。
3. 通过侧边栏的 **GFramework Config** 配置树浏览配置域、记录与 Schema 定义：
   - 使用自动生成的表单界面编辑受支持字段，或直接打开原始 YAML 文件。
   - 使用**批量标量编辑**一次性修改同一配置域下的顶层标量或标量数组字段。
   - 在运行 `dotnet build` 之前即时发现数值约束、字符串格式、枚举值与 `x-gframework-ref-table` 跨表外键错误。

完整的 Schema 契约、目录布局与热重载流程请参考[VS Code 配置工具](../game/config-tool.md)与[Schema 配置生成器](../source-generators/schema-config-generator.md)。

## 延伸阅读 {#related}

<NextStepCards :columns="2" :items='[
  {"title":"VS Code 配置工具","description":"深入了解表单编辑、Schema 校验与同域批量编辑工作流。","href":"/zh-CN/game/config-tool","badge":"Game"},
  {"title":"Schema 配置生成器","description":"在编译期将 JSON Schema 生成为强类型 C# 配置表与目录。","href":"/zh-CN/source-generators/schema-config-generator","badge":"生成器"},
  {"title":"静态分析器","description":"在编译期强制约束文件规模、分层依赖与生命周期安全。","href":"/zh-CN/analyzers/","badge":"分析器"},
  {"title":"开发环境配置","description":"准备本地 .NET 10、Godot 4.8、Python 3.11+ 与 Bun 开发环境。","href":"/zh-CN/contributor/development-environment","badge":"贡献"}
]' />
