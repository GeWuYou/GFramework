---
title: "开发工具集"
description: "使用 gframework-game-tools 2.3.2（零强制外部依赖的 Python 3.11+ 标准安装 wheel、声明式 gft CLI、cgroup 并行 DAG 检查、文档与导出卫生门禁、离线 NuGet AI 发现与技能同步）与 MSBuild 构建版本注入。"
packages:
  - "gframework-game-tools"
  - "GeWuYou.GFramework.Godot"
host: "Python 3.11+ 与 .NET 10"
key_apis:
  - "gft"
  - "game_tools.toml"
  - "gframework_game_tools.config"
  - "gframework_game_tools.cli"
  - "gframework_game_tools.ai_discovery"
  - "gframework_game_tools.ai_query"
  - "gframework_game_tools.ai_sync"
  - "gframework_game_tools.auto_tag_cli"
  - "gframework_game_tools.toolchain"
  - "gframework_game_tools.audit"
  - "gframework_game_tools.localization"
  - "gframework_game_tools.snapshot"
  - "gframework_game_tools.bake_ui_chrome"
  - "gframework_game_tools.audio_gate"
  - "gframework_game_tools.docs_gate"
  - "gframework_game_tools.export_hygiene_gate"
  - "gframework_game_tools.edition_strip"
  - "GameVersionFormatter"
difficulty: "intermediate"
---

# 开发工具集 {#overview}

GFramework 提供与 C# 运行时完全解耦的配套开发工具：

- **`tools/gframework-game-tools`（`2.3.2`）** — 零强制外部依赖的 Python 3.11+ 标准安装包，提供声明式 `game_tools.toml` 配置与统一 `gft` 命令行入口（同时保留全部可导入 Python 模块），覆盖 cgroup 感知三阶段并行 DAG `gft check --parallel`（`--fast`、`--only`、`--skip`）、声明式 TOML `extra_rules` 钩子、纯标准库文档卫生门禁（`gft check-docs`，`DOC001`–`DOC006`）、导出与 GDPC `.pck` 取证门禁（`gft check-export-hygiene`，`EXP001`–`EXP003`）、离线 NuGet API 发现（`gft api search/show`）与锁文件离线 AI 同步（`gft ai sync --check --offline`）、工具链锁定、隔离 Xvfb UI 审计（`gft audit`）、开发探测（`gft dev-probe`）、双进程联机冒烟（`gft net-smoke`）、NUnit 分类测试（`gft test --category`）、快照打包（`gft snapshot`）、AI 编辑器桥接（`gft editor --ai`）、字体字形检查（`gft check-font-glyphs`）、多域 `.po` 与 UI/音频门禁及 Conventional Commits 自动打标。

## GFramework 游戏开发工具箱（`2.3.2`） {#game-tools}

`tools/gframework-game-tools` 在运行期**仅依赖 Python 3.11+ 标准库**（零强制第三方包）。从 `2.0.0` 起（并在 `2.3.0` / `2.3.2` 扩展 cgroup 感知并行 DAG 检查、声明式 `extra_rules`、`check-docs`、`check-export-hygiene` 及全量 CLI 命令暴露），工具箱以标准 wheel（`gframework_game_tools-2.3.2-py3-none-any.whl`）随 GFramework GitHub Release 一并发布，并通过项目根目录的 `game_tools.toml` 与 `gft` 命令驱动所有常规工作流；游戏仓库只需维护项目配置与少量领域自定义脚本，不再需要在每个项目中复制一整份 `dev.py` 与 `auto_tag.py`。

### 安装与快速开始 {#installation}

```mermaid
flowchart LR
    REL["GitHub Release (gframework_game_tools-2.3.2-py3-none-any.whl)"] -->|"pip install --no-deps"| CLI["gft CLI + gframework_game_tools 包"]
    TOML["游戏仓库 game_tools.toml"] --> CLI
    CLI --> WORKFLOW["api / ai sync / check --parallel / check-docs / audit / export / auto-tag"]
```

从对应版本的 GFramework GitHub Release 下载 wheel 与校验文件后安装，或在本地源码目录直接安装：

```bash
# 校验下载的 wheel 摘要并离线安装
sha256sum -c gframework_game_tools.sha256
python3 -m pip install --no-deps gframework_game_tools-2.3.2-py3-none-any.whl

# 或在 GFramework 源码仓库中以可编辑模式安装
python3 -m pip install -e tools/gframework-game-tools

# 验证命令行入口
gft --version
gft version --json
```

如需可选图像处理扩展（Pillow），可在有网络或本地镜像环境下安装 `gframework-game-tools[imaging]`。

### 声明式配置（`game_tools.toml`） {#configuration}

在游戏仓库根目录创建 `game_tools.toml`。`gft` 会从当前工作目录向上自动查找至 Git 仓库根目录，也可以通过 `--config <path>` 显式指定路径：

```toml
[project]
name = "MyGame"
solution = "MyGame.sln"
game_csproj = "game/MyGame.csproj"
core_csproj = "src/MyGame.Core/MyGame.Core.csproj"
tests_csproj = ["tests/*/*.csproj"]
godot_project_dir = "game"
smoke_marker = "MY_GAME_SMOKE_PASS"
godot_version = "4.8"

[paths]
artifacts_dir = "artifacts"
logs_dir = "artifacts/logs"
locale_dir = "game/localization"
localization_manifest = "scripts/localization/domains.json"
ui_theme_path = "game/presentation/theme.tres"
ui_scenes = ["game"]
audio_dir = "game/assets/audio"
python_tests_dir = "scripts/tests"

[check]
parallel = true

[gates]
python_tests = true

[gates.file_size]
enabled = true
no_baseline = true
excluded_prefixes = ["game/addons/"]

[gates.localization]
enabled = true
check_unused_keys = true

[gates.ui_theme]
enabled = true
min_font_size = 12
max_inline_overrides = 0
extra_rules = ["scripts/custom_theme_rules.py:check_brand"]

[gates.docs]
enabled = true
max_total_bytes = 12288
max_handwritten_bytes = 8192
max_lines = 120
max_nested_agents_bytes = 3500
max_nested_agents_lines = 50
companion_files = { "CLAUDE.md" = 500 }
# 可选：显式配置 skip_dir_segments 会替换默认列表（/.git/、/node_modules/、/.vitepress/、/obj/、/bin/、
# /.godot/、/artifacts/、/.local/）；添加自定义目录时请同时保留需要的默认目录。
skip_dir_segments = ["/.git/", "/node_modules/", "/.vitepress/", "/obj/", "/bin/", "/.godot/", "/artifacts/", "/.local/", "/.generated/"]

[[gates.extra]]
name = "custom-audit"
command = ["{python}", "scripts/custom_audit.py", "--check"]
release_only = false
timeout = 120

[[gates.extra]]
name = "ai-sync-check"
command = ["gft", "ai", "sync", "--check"]
after_restore = true
timeout = 60
```

> **说明：** 标记为 `after_restore = true` 的扩展门禁会在 `gft check` 完成 `gft restore` 后立即执行（确保冷缓存 CI 已还原 NuGet 资产），并会在 `gft check --gates-only` 模式下有意跳过。若需在非完整 `gft check` 流程中单独校验 AI 上下文同步，请直接执行 `gft ai sync --check`。

```toml

[export]
default_output_dir = "artifacts/exports"
presets = { win-x64 = "Windows Desktop", linux-x64 = "Linux" }

[release]
pre_1_0 = true
tag_prefix = "v"
provider = "github"
```

#### 文档与指令预算配置（`[gates.docs]`） {#docs-gate-budgets}

除 `max_total_bytes`、`max_handwritten_bytes` 与 `max_line_chars` 外，`[gates.docs]` 还提供 4 项面向分级 `AGENTS.md` 仓库的可选 `DOC002` 预算控制：

| 配置项 | 默认值 | 语义说明 |
| --- | --- | --- |
| `max_lines` | `0`（禁用） | 根 `agents_file`（`AGENTS.md`）的最大物理行数；设为 `0` 表示关闭该可选上限。 |
| `max_nested_agents_bytes` | `0`（禁用） | 自动发现并校验所有非跳过目录下嵌套 `**/AGENTS.md` 的最大 UTF-8 字节预算；设为 `0` 表示关闭。 |
| `max_nested_agents_lines` | `0`（禁用） | 自动发现并校验嵌套 `**/AGENTS.md` 的最大物理行数；设为 `0` 表示关闭。启用任一嵌套上限时，发现的嵌套 `AGENTS.md` 也会纳入 `DOC001`/`DOC003`/`DOC004` 检查且不会被误报为 `DOC005` 孤儿文档。 |
| `companion_files` | `{}` | 将仓库相对路径的伴随指令文件映射到最大 UTF-8 字节上限的 TOML 表（例如 `{ "CLAUDE.md" = 500 }`）；已存在的伴随文件同样会接受 `DOC001`/`DOC003`/`DOC004` 校验。 |

### 统一 `gft` CLI 用法 {#cli-usage}

```bash
# 环境诊断与固定版本工具安装
gft doctor
gft bootstrap-tools
gft bootstrap-templates --platform windows

# 构建、测试、资源导入、无头冒烟、审计、探测与并行 DAG 门禁
gft restore --configuration Release
gft build
gft test
gft test --category BalanceSim
gft import
gft smoke
gft audit --resolution 1280x720
gft dev-probe --script "wait 2; dump-state"
gft net-smoke
gft check --parallel
gft check --fast --skip smoke
gft check --release

# 桌面导出、导出卫生、导出冒烟、版本裁剪、快照与 Conventional Commits 自动打标
gft export --preset linux-x64
gft check-export-hygiene --json
gft export-smoke --artifact artifacts/exports/linux-x64/MyGame.x86_64
gft edition-strip --out-dir artifacts/demo-stripped
gft snapshot version --json
gft auto-tag --dry-run

# 离线 NuGet API 检索、AI 索引与技能同步、隔离 AI 编辑器桥接
gft api search "storage"
gft api show GodotFileStorage --signatures   # 快捷写法：gft api GodotFileStorage --signatures
gft api search "SceneTree"
gft ai sync
gft ai sync --check --offline
gft editor --ai
gft ai-editor status

# 单项质量/文档门禁与资产烘焙
gft check-file-size --report
gft check-localization --json
gft format-localization --check
gft check-l10n-hygiene --json
gft check-font-glyphs --json
gft check-ui-theme --json
gft check-ui-chrome --json
gft check-ui-layout --json
gft check-audio --json
gft check-docs --json
gft bake-ui-chrome --spec scripts/ui_chrome_spec.json --out-dir game/assets/ui/chrome
```

### 从 `vendor.py` 迁移与遗留兼容 {#vendoring}

从 `1.7.0` 及更早版本的源码 vendor 布局迁移到 `2.3.2`：

1. 在本地或 CI 环境安装 `gframework_game_tools-2.3.2-py3-none-any.whl`。
2. 在游戏仓库根目录新增 `game_tools.toml`，将原有 `dev.py` 中的项目路径、并行检查配置、门禁配置、导出预设与自定义检查迁移至 `[project]`、`[check]`、`[gates]`、`[[gates.extra]]` 和 `[export]`。
3. 删除仓库内复用的 `scripts/gframework_game_tools/` 目录与重复样板脚本，将 CI 与本地入口切换为 `gft check --parallel` / `gft export` / `gft auto-tag`。

对于尚未切换到 wheel 的离线仓库，遗留的 `vendor.py` 仍保持兼容（需显式匹配版本号 `2.3.2`）：

```bash
# 遗留兼容：同步或校验本地 vendor 快照
python3 vendor.py /path/to/game/scripts --version 2.3.2
python3 vendor.py /path/to/game/scripts --version 2.3.2 --check
```

若修改了 `tools/gframework-game-tools` 中的共享模块，请先运行其完整单元测试：

```bash
cd tools/gframework-game-tools
python3 -m unittest discover -p "test_*.py" -v
```

::: warning 共享修改应在上游完成
不要直接在游戏仓库中魔改工具箱源码；若仍在使用 `vendor.py`，`--check` 会校验全部模块的 SHA-256 摘要，任何本地漂移都会直接报错。
:::

### 包含的模块（`2.3.2`） {#modules}

| 模块 | 职责 | 使用要点 |
| --- | --- | --- |
| `docs_gate` | 纯标准库文档卫生门禁（`DOC001`–`DOC006`），覆盖 Markdown 相对链接/锚点与行内反引号仓库路径（`[gates.docs].skip_dir_segments` 仅对行内反引号仓库路径跳过 `/.godot/`、`/bin/`、`/obj/` 等生成目录以对齐本地与干净 CI 检出，不适用于 Markdown 相对链接——指向跳过目录中缺失文件的 Markdown 相对链接仍会触发 `DOC001`）、根/嵌套 `AGENTS.md` 与 `companion_files` 字节和行数预算（`max_lines`、`max_nested_agents_bytes`、`max_nested_agents_lines`、`companion_files`）、声明式 `[[gates.docs.ssot]]` 常量对齐、双 CI wheel 与 `.editorconfig` 一致性、孤儿/归档/长段落拓扑与离线 AI 索引校验 | 通过 `gft check-docs` 亚秒级执行；搭配 `gft ai sync --check --offline` 在免 NuGet 还原的 docs-only CI 中直接运行。 |
| `export_hygiene_gate` | 静态 `export_presets.cfg` 校验（`EXP001`）、禁止产物泄漏检查（`EXP002`）与纯 Python GDPC v2/v3/v4 `.pck` 取证条目解析器（`EXP003`，`parse_gdpc_entries`） | 通过 `gft check-export-hygiene` 与 `[gates.export_hygiene]` 在发布前拦截调试符号、内部文档或被裁剪内容泄漏。 |
| `ai_discovery`、`ai_query`、`ai_sync` | 离线 NuGet 包图发现（含 Godot `.godot/mono/temp/obj/project.assets.json`）、`ai/capability-map.json` 与 XML 文档检索/展示（`gft api`）、可选 `dnx dotnet-inspect --signatures` 以及有界 `<= 4 KB` `AGENTS.md` + `.agents/skills/gframework-*` 同步（`gft ai sync [--check]`） | 严格拒绝混装版本冲突与符号链接逃逸；可将 `gft ai sync --check` 接入 `[[gates.extra]]` 防止 AI 上下文漂移。 |
| `config`、`config_models` | 声明式 `game_tools.toml` 自动发现、类型化数据模型与严格 Schema 校验 | 向上查找至 Git 根目录，拒绝未知配置键、非法类型或未固定下载元数据的 Godot 版本。 |
| `cli`、`dev_cli`、`gate_cli` | 统一 `gft` 命令行入口、构建/测试/导入/冒烟/导出编排与内置门禁执行器 | 统一管理工作树会话锁与子进程生命周期，并通过 `[[gates.extra]]` 挂载项目自有领域门禁。 |
| `auto_tag_cli` | 可复用的 Conventional Commits SemVer 自动打标引擎与 GitHub REST 客户端 | 支持 `--dry-run`、自定义 `tag_prefix`、`pre_1_0` 开关以及 `github` / `local` 两种不可变标签提供者。 |
| `toolchain` | 固定版本的 .NET / Godot 二进制与导出模板解析，并执行 SHA-512 校验 | 自动应用 `game_tools.toml` 中的 `cache_namespace`，按项目隔离本地缓存。 |
| `development` | `run_godot_import`, `isolated_xvfb_env`, `verify_invalid_launch`, `run_parallel_tasks`, `execute_check_steps` · 锁文件 NuGet 还原配置、构建/测试命令、并发静态检查与 Linux 隔离 Xvfb 采集 | 使用 `run_isolated_capture` 执行无头截图，使用 `execute_check_steps(..., parallel=True)` 并行运行独立校验步骤。 |
| `runtime` | 绑定到工作树的本地进程回执、显式任务绑定（`bind`）、subreaper 托管、状态检查与安全停止/销毁 | 防止多工作树并行运行残留孤儿进程，并在任务工作树漏传或错传 `PREVIEW_TASK_ID` 时立即报错拦截。 |
| `export` | 为 `export_presets.cfg` 临时注入 PE 版本号、支持自定义预设名与独立 `runtime_id` 映射、布局校验（`verify_export_layout`）与导出启动冒烟 | 在不污染受版本控制的 `export_presets.cfg` 的前提下注入发布/快照版本号并核验 `.pck` 与同级运行库。 |
| `quality` | 文件规模治理扫描（支持 `--no-baseline` 零债模式、排除前缀与白名单）、基线单调性检查与豁免清单解析 | 与 `GeWuYou.GFramework.Analyzers` 互补，新项目或模板可直接启用 `no_baseline = true` 严格按上限检查。 |
| `release` | 1.0 前 / SemVer 稳定发布标签与确定性开发快照版本号计算 | 支持自定义 `tag_prefix` 与 `pre_1_0` 策略，为 CI 标签与导出版本号注入生成一致字符串。 |
| `snapshot`、`snapshot_gitea`、`snapshot_release` | Windows x64 构建包校验、zip 打包、Gitea V4 Actions Artifact 上传/保留策略清理与不可变标签/Release 发布 | 在游戏发布脚本中直接接入共享的 `snapshot_cli_main` 入口。 |
| `ai_editor` | 可选的固定版本 Godot AI 插件安装、工作树局部编辑器配置与 MCP 桥接校验 | 将 AI 编辑器配置隔离在当前工作树，不污染全局用户设置。 |
| `audit` | 隔离 Xvfb 的 UI 可读性审计运行器、`UiAuditManifest` v1 校验与 Markdown 报告生成 | 在无头环境下自动验证界面可读性、裁切与布局截图。 |
| `test_runners` | NUnit `Category=` 套件执行器（平衡性模拟/模糊测试）与双进程无头联机冒烟助手 | 编排无头服务端与客户端进程，自动完成联机链路冒烟验证。 |
| `po_codec` | 纯 Python GNU gettext `.po` 解析器、规范 UTF-8 序列化器、`.NET` 复合格式校验器与汉字检测器 | 无需外部 gettext 二进制即可校验 `{0}` / `{1:N0}` 等占位符一致性。 |
| `localization` | 多域 `.po` 清单加载、跨文件去重、语言/域/占位符一致性校验、规范 `Ordinal` 排序、平铺到分域迁移及 `project.godot` `locale/translations` 同步 | 保持 Godot `.po` 本地化词库确定性排序，避免合并冲突与漏翻。 |
| `font_glyph_check` | 纯 Python TrueType/OpenType `cmap`（Format 4 & 12）读取器、Emoji 禁用守卫与内嵌字体栈字形覆盖校验 | 无需外部字体库即可在 CI 中拦截 `.po` 及规则文案缺字或非法 Emoji。 |
| `dev_probe` | Linux 隔离 Xvfb 开发探测脚本运行器（`--dev-script` / `--dev-script-file`）与 `GodotDevScriptReport` v1 校验 | 以非交互方式确定性执行调试命令、视口截图、UI 审计与状态导出。 |
| `localization_ref_check` | 配置驱动的 C#/JSON 本地化键静态引用（含生成的 `LocalizationKeys.*` / `TypedLocalizationAccessor` 强类型访问）、格式参数数量、插值模板、枚举族、可选未引用键检查（`L10N106`）、UI 探针前缀同步门禁与 `cli_main` | 在编译与 CI 阶段提前拦截未定义键名、占位符数量不匹配与过期的原始键检测正则，同时将强类型生成键识别为有效引用。 |
| `localization_hygiene` | C# UI 硬编码文案（`L10N201`）与 `.po` 首尾空白对等性（`L10N202`）静态门禁 | 支持 `l10n-hygiene:ignore` 豁免、`register_rule` / `extra_rules` 自定义规则插件与 `cli_main`。 |
| `png_io` | 仅依赖标准库的 8 位 PNG 编解码器（`read_png`/`write_png`/`PngImage`） | 支持 RGB/RGBA/灰度/索引色（含 `PLTE`/`tRNS`）零外部依赖像素读取，服务于边框与视觉门禁。 |
| `ui_theme_gate` | 静态 `.tscn`/`.tres` 主题纪律门禁（`THEME001` 内联覆写、`THEME002` 未声明 `theme_type_variation`、`THEME003` 最小字号） | 支持 `register_rule` / `extra_rules` 扩展自定义主题规则，`check_ui_theme_gate` 与 `cli_main`。 |
| `ui_chrome_gate` | 静态与基于 `png_io` 的 UI 边框/九宫格安全门禁（`UIB001`–`UIB005`） | 支持 `register_rule` / `extra_rules` 自定义规则扩展，检查九宫格边距、透明外缘与 `ScrollContainer` 裁切。 |
| `bake_ui_chrome` | 确定性 4× 超采样程序化九宫格 UI 边框 PNG 烘焙器 | 仅用标准库生成抗锯齿圆角九宫格边框与边距清单 JSON，产物直接通过 `ui_chrome_gate` 校验。 |
| `ui_layout_guards` | 静态 `.tscn`/C# UI 布局回归门禁（`UIL001`–`UIL004`） | 拦截超大固定最小尺寸、未换行长标签、嵌套 `ScrollContainer` 与 C# 布局抖动写入，支持 `ui-layout:ignore`。 |
| `audio_gate` | 纯标准库 WAV/OGG/MP3 声学与音效清单质量门禁（`AUD001`–`AUD006`），与 `AudioCueCatalog` 清单协议对齐（支持 `cues` 的 `cueId`/`id`，以及 `bgm`/`ambient` 分区的 `trackId` 与 `path`/`paths`/`variants`） | 校验采样率、声道、时长、削波、静音底噪、直流偏移、预算体积（超限文件直接跳过全量解码）、清单引用完整性与跨分区孤儿检测（合并覆盖 `cues` + `bgm` + `ambient`），支持 `register_rule`。 |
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

## 延伸阅读 {#related}

<NextStepCards :columns="2" :items='[
  {"title":"类型化游戏配置","description":"通过 JSON Schema 与编译期源码生成管理强类型 YAML 配置表。","href":"/zh-CN/game/config-system","badge":"Game"},
  {"title":"Schema 配置生成器","description":"在编译期将 JSON Schema 生成为强类型 C# 配置表与目录。","href":"/zh-CN/source-generators/schema-config-generator","badge":"生成器"},
  {"title":"静态分析器","description":"在编译期强制约束文件规模、分层依赖与生命周期安全。","href":"/zh-CN/analyzers/","badge":"分析器"},
  {"title":"开发环境配置","description":"准备本地 .NET 10、Godot 4.8、Python 3.11+ 与 Bun 开发环境。","href":"/zh-CN/contributor/development-environment","badge":"贡献"}
]' />
