---
title: "开发工具集"
description: "使用 gframework-game-tools 2.5.1（零强制外部依赖的 Python 3.11+ 标准安装 wheel、声明式 gft CLI、音频起音与变体一致性门禁、UIL007 裸折叠宿主守卫、net-smoke --steam-mock、run --coop、Windows PE 图标注入、cgroup 并行 DAG 检查与离线 NuGet AI 发现）与 MSBuild 构建版本注入。"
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
  - "gframework_game_tools.audio_analysis"
  - "gframework_game_tools.windows_pe_icon"
  - "gframework_game_tools.docs_gate"
  - "gframework_game_tools.export_hygiene_gate"
  - "gframework_game_tools.edition_strip"
  - "GameVersionFormatter"
difficulty: "intermediate"
---

# 开发工具集 {#overview}

GFramework 提供与 C# 运行时完全解耦的配套开发工具：

- **`tools/gframework-game-tools`（`2.5.1`）** — 零强制外部依赖的 Python 3.11+ 标准安装包，提供声明式 `game_tools.toml` 配置与统一 `gft` 命令行入口（同时保留全部可导入 Python 模块），覆盖 cgroup 感知三阶段并行 DAG `gft check --parallel`（`--fast`、`--only`、`--skip`）、声明式 `[suites.<name>]` 测试/模拟套件运行器（`gft run-suite`）、声明式 TOML `extra_rules` 钩子、纯标准库文档卫生门禁（`gft check-docs`，`DOC001`–`DOC006`）、导出与 GDPC `.pck` / Windows `.ico` 品牌图标门禁（`gft check-export-hygiene`，`EXP001`–`EXP004`）、项目无关的 Windows PE `.exe` 图标注入钩子（`[export].windows_pe_icon` 与 `gft stamp-pe-icon`）、离线 NuGet API 发现（`gft api search/show`）与锁文件离线 AI 同步（`gft ai sync --check --offline`）、工具链锁定、隔离 Xvfb UI 审计（`gft audit`）、开发探测（`gft dev-probe`）、双进程联机冒烟（`gft net-smoke --steam-mock`）、本地双窗合作启动（`gft run --coop`）、NUnit 分类测试（`gft test --category`）、快照打包（`gft snapshot`）、AI 编辑器桥接（`gft editor --ai`）、字体字形检查（`gft check-font-glyphs`）、多域 `.po` 与 UI/音频统一门禁（`AUD001`–`AUD011`、`UIT001`–`UIT012`、`UIB001`–`UIB011`、`UIL001`–`UIL007`、`UIM001`–`UIM003`、`L10N201`–`L10N204`）及 Conventional Commits 自动打标。

## GFramework 游戏开发工具箱（`2.5.1`） {#game-tools}

`tools/gframework-game-tools` 在运行期**仅依赖 Python 3.11+ 标准库**（零强制第三方包）。从 `2.0.0` 起（并在 `2.5.1` 进一步扩展 `UIL007` 裸折叠宿主守卫、WAV 起音延迟与多变体频谱一致性门禁、`gft net-smoke --steam-mock`、`gft run --coop`、项目无关 Windows PE `.exe` 图标注入、cgroup 感知并行 DAG 检查、声明式 `[suites.<name>]` / `gft run-suite`、统一音频/UI/本地化/品牌图标门禁、声明式 `extra_rules`、`check-docs`、`check-export-hygiene` 及全量 CLI 命令暴露），工具箱以标准 wheel（`gframework_game_tools-2.5.1-py3-none-any.whl`）随 GFramework GitHub Release 一并发布，并通过项目根目录的 `game_tools.toml` 与 `gft` 命令驱动所有常规工作流；游戏仓库只需维护项目配置与少量领域自定义脚本，不再需要在每个项目中复制一整份 `dev.py` 与 `auto_tag.py`。

### 安装与快速开始 {#installation}

```mermaid
flowchart LR
    REL["GitHub Release (gframework_game_tools-2.5.1-py3-none-any.whl)"] -->|"pip install --no-deps"| CLI["gft CLI + gframework_game_tools 包"]
    TOML["游戏仓库 game_tools.toml"] --> CLI
    CLI --> WORKFLOW["api / ai sync / check --parallel / run --coop / net-smoke --steam-mock / export / stamp-pe-icon"]
```

从对应版本的 GFramework GitHub Release 下载 wheel 与校验文件后安装，或在本地源码目录直接安装：

```bash
# 校验下载的 wheel 摘要并离线安装
sha256sum -c gframework_game_tools.sha256
python3 -m pip install --no-deps gframework_game_tools-2.5.1-py3-none-any.whl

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

> **说明：** 标记为 `after_restore = true` 的扩展门禁会在 `gft check` 完成 `gft restore` 后立即执行（确保冷缓存 CI 已还原 NuGet 资产），
> 并会在 `gft check --gates-only` 模式下有意跳过。在并行模式下，磁盘配置驱动的内置静态门禁以独立子进程执行（透传 `--config` 与 `--root`），
> 非原生 `dotnet` 调用自动保留共享 Roslyn 编译服务器（`VBCSCompiler`），Python 调用方还可通过
> `dev_cli.run_check(..., test_filter=..., smoke_variants=..., smoke_engine_args=..., post_import_tasks=...)` 扩展阶段三
> （钩子在 `godot-import` 后共享会话锁并发执行、抛出异常即中断检查并遵循 `--only`/`--skip` 选择）。
> 若需在非完整 `gft check` 流程中单独校验 AI 上下文同步，请直接执行 `gft ai sync --check`。

```toml

[export]
default_output_dir = "artifacts/exports"
presets = { win-x64 = "Windows Desktop", linux-x64 = "Linux" }
# 可选项目无关 Windows PE .exe 图标注入钩子（仅对 win-* 导出触发）
windows_pe_icon = "res://assets/brand/app.ico"
windows_pe_icon_rcedit = "rcedit"
windows_pe_icon_on_missing = "warn" # "warn" | "skip" | "error"
windows_pe_icon_required_sizes = [16, 32, 48, 256]

[suites.balance_soak]
description = "无头 NUnit 数值平衡模拟套件（测试需向 BALANCE_REPORT_DIR 输出 summary.md）"
project = "tests/MyGame.Balance.Tests/MyGame.Balance.Tests.csproj"
category = "BalanceSim"
out_dir = "artifacts/balance"
report_dir_env = "BALANCE_REPORT_DIR"
expected_files = ["summary.md"]

[release]
pre_1_0 = true
tag_prefix = "v"
provider = "github"
```

#### v2.5.x 新增能力 {#v250-features}

`2.5.x` 的全部能力均基于 Python 3.11+ 标准库实现、默认按需开启，并与 `2.4.x` 配置和 CLI 完全向后兼容：

| 能力 | 配置项 / CLI | 核心说明 |
| --- | --- | --- |
| 裸折叠宿主静态守卫（`UIL007`，`2.5.1`） | `[gates.ui_layout]` `forbid_raw_collapsible_clip_host`、`collapsible_host_allowlist` | 拦截直接调用 `GodotUiMotion.AnimateCollapsible(...)`（精准区分框架调用与方法声明/其他接收者），引导改用 `GodotCollapsibleContainer` / `CollapsibleSectionDrawer` 消除静止高度裁切。 |
| 音频起音延迟（`AUD010`） | `[gates.audio]` `max_onset_ms`、`onset_threshold_ratio`、`onset_threshold_dbfs`、`onset_skip_patterns` | 以毫秒精度检测 WAV 首部静音/起音延迟（支持峰值比例或绝对 dBFS 阈值），并可通过 glob 跳过环境音与 BGM，避免 UI 点击或受击音效发黏迟钝。 |
| 变体频谱一致性（`AUD011`） | `[gates.audio]` `check_variant_consistency`、`max_variant_centroid_ratio`、`max_variant_band_l1`、`max_variant_rms_spread_db` | 自动按清单 `variants`/`paths` 或数字后缀文件名（`*_01`/`*_02`/`*_v1`）分组，比较同组变体的频谱质心比、三频段能量分布 L1 距离与 RMS 响度差，精准定位音色/音量跳变的离群变体。 |
| Steam 回环模拟联机冒烟 | `gft net-smoke --steam-mock`（`--steam-mock-dir`、`--host-user`、`--client-user`、`--host-steam-id`、`--client-steam-id`） | 为双进程无头联机冒烟注入标准 `SteamLaunchArguments` 参数（`--steam-mock`、共享 `--steam-mock-dir`、互异 64 位 SteamID 与昵称）及 `GFRAMEWORK_STEAM_MOCK*` 环境变量，无需真实 Steam 客户端即可在 CI 跑通联机冒烟。 |
| 本地双窗合作启动 | `gft run --coop`（`--port`、`--steam-mock`、`--host-position`、`--client-position`、`--client-delay`、`--host-arg`、`--client-arg`） | 自动并排定位 Host/Client 双窗口、隔离 `.local/user-data-coop/{host,client}` 用户目录、支持联动 `--steam-mock`，并在任一窗口关闭或异常退出时联动回收整个双进程树。 |
| Windows PE `.exe` 图标注入 | `[export].windows_pe_icon*` 与 `gft stamp-pe-icon [--dry-run]` | 校验 Windows PE（`MZ` + `PE\0\0`）可执行文件与多帧 `.ico` 资产，调用 `rcedit` 注入图标（在 POSIX 下对 `.exe` 版 `rcedit` 自动包装 `wine`），支持 `--dry-run` 与 `warn`/`skip`/`error` 缺工具降级策略。 |

#### v2.4.x 统一质量门禁规则与声明式套件 {#v240-gates}

`2.4.x` 新增的全部规则均保持默认按需开启、与已有规则编号零冲突且维持零强制第三方 Python 依赖：

| 覆盖面 | 新增规则编号 / 子命令 | 核心能力 |
| --- | --- | --- |
| 音频门禁（`[gates.audio]`） | `AUD007`–`AUD009` | 纯 Python Radix-2 FFT 频谱质心、窄带尖峰、末尾 1ms 尾音爆破与循环接缝 RMS 检查（`AUD007`）；SHA-256 资产账本校验（`AUD008`）；严格可选的 `ffmpeg` EBU R128 LUFS / True Peak（`AUD009`，支持 `ffmpeg_missing_behavior = "skip" \| "error"`）。 |
| UI 主题（`[gates.ui_theme]`） | `UIT007`–`UIT012` | 升级多文件 `tokens_files`、多行 `AddThemeConstantOverride`、目标类型 `Color` 与前缀白名单/黑名单；必填 `EmptyPanel` / `StyleBoxEmpty` 与变体声明（`UIT007`）、禁用 `SystemFont`（`UIT008`）、禁用嵌套 `FontVariation`（`UIT009`）、`.ttf.import`/`.otf.import` 确定性参数（`UIT010`）、BBCode `[font_size=N]` 下限（`UIT011`）与 `DrawString` / `DrawMultilineString` 字号下限（`UIT012`）。 |
| UI 边框（`[gates.ui_chrome]`） | `UIB009`–`UIB011` | 基于 `png_io` 的九宫格四边可见度对比、水平/垂直对称度差值与内部装饰留白检查（`UIB009`）；`StyleBoxFlat` 最小边框宽度下限（`UIB010`）；`.png.import` `mipmaps/generate=false` 守卫（`UIB011`）。 |
| UI 布局（`[gates.ui_layout]`） | `UIL005`–`UIL006` | C# `ScrollContainer` 内层 `MarginContainer` `margin_right` 留白下限（`UIL005`）与 `tween_facade_files` 之外禁用裸 `CreateTween()`（`UIL006`）。 |
| 本地化卫生（`[gates.l10n_hygiene]`） | `L10N204` | 声明式 `.po` `banned_patterns` 禁用词正则（支持表或数组表，按 `locales`/`domains`/`ignore_case` 过滤并尊重 `# l10n-hygiene:ignore`）。 |
| 导出卫生（`[gates.export_hygiene]`） | `EXP004` | 纯标准库 Windows `.ico` 多帧分辨率解析（`parse_ico_resolutions`，兼容 BMP 与 PNG-in-ICO，默认 `[16, 32, 48, 256]`）与 `project.godot` 品牌图标核验（通过 `check_brand_icons = true` 或 `require_project_godot_icons = true` 启用，默认通过 `forbid_default_icon_svg = true` 拦截占位图标）。 |
| 声明式套件（`[suites.<name>]`） | `gft run-suite` | 统一驱动 NUnit `category` / 自定义 `filter` 套件（含 TRX 执行数核验）或自定义 `command` 套件（支持 `{python}`、`{dotnet}`、`{root}`、`{out_dir}`），提供 `--list --json`、`--env KEY=VALUE` 与 `expected_files` 产物校验。 |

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
gft run-suite --list --json
gft run-suite balance_soak --env SIM_SEED=42
gft import
gft smoke
gft audit --resolution 1280x720
gft dev-probe --script "wait 2; dump-state"
gft net-smoke
gft net-smoke --steam-mock
gft run --coop --resolution 960x540 --steam-mock
gft check --parallel
gft check --parallel --test-filter "TestCategory!=Slow"
gft check --fast --skip smoke
gft check --release

# 桌面导出、Windows PE 图标注入、导出卫生、导出冒烟、版本裁剪、快照与 Conventional Commits 自动打标
gft export --preset linux-x64
gft export --preset win-x64 --pe-icon res://assets/brand/app.ico
gft stamp-pe-icon --exe artifacts/exports/win-x64/MyGame.exe --ico res://assets/brand/app.ico --dry-run --json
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

从 `1.7.0` 及更早版本的源码 vendor 布局迁移到 `2.5.1`：

1. 在本地或 CI 环境安装 `gframework_game_tools-2.5.1-py3-none-any.whl`。
2. 在游戏仓库根目录新增 `game_tools.toml`，将原有 `dev.py` 中的项目路径、并行检查配置、门禁配置、自定义套件、导出预设与自定义检查迁移至 `[project]`、`[check]`、`[gates]`、`[[gates.extra]]`、`[suites.<name>]` 和 `[export]`。
3. 删除仓库内复用的 `scripts/gframework_game_tools/` 目录与重复样板脚本，将 CI 与本地入口切换为 `gft check --parallel` / `gft run-suite` / `gft export` / `gft auto-tag`。

对于尚未切换到 wheel 的离线仓库，遗留的 `vendor.py` 仍保持兼容（需显式匹配版本号 `2.5.1`）：

```bash
# 遗留兼容：同步或校验本地 vendor 快照
python3 vendor.py /path/to/game/scripts --version 2.5.1
python3 vendor.py /path/to/game/scripts --version 2.5.1 --check
```

若修改了 `tools/gframework-game-tools` 中的共享模块，请先运行其完整单元测试：

```bash
cd tools/gframework-game-tools
python3 -m unittest discover -p "test_*.py" -v
```

::: warning 共享修改应在上游完成
不要直接在游戏仓库中魔改工具箱源码；若仍在使用 `vendor.py`，`--check` 会校验全部模块的 SHA-256 摘要，任何本地漂移都会直接报错。
:::

### 包含的模块（`2.5.1`） {#modules}

| 模块 | 职责 | 使用要点 |
| --- | --- | --- |
| `docs_gate` | 纯标准库文档卫生门禁（`DOC001`–`DOC006`），覆盖 Markdown 相对链接/锚点与行内反引号仓库路径（`[gates.docs].skip_dir_segments` 仅对行内反引号仓库路径跳过 `/.godot/`、`/bin/`、`/obj/` 等生成目录以对齐本地与干净 CI 检出，不适用于 Markdown 相对链接——指向跳过目录中缺失文件的 Markdown 相对链接仍会触发 `DOC001`）、根/嵌套 `AGENTS.md` 与 `companion_files` 字节和行数预算（`max_lines`、`max_nested_agents_bytes`、`max_nested_agents_lines`、`companion_files`）、声明式 `[[gates.docs.ssot]]` 常量对齐、双 CI wheel 与 `.editorconfig` 一致性、孤儿/归档/长段落拓扑与离线 AI 索引校验 | 通过 `gft check-docs` 亚秒级执行；搭配 `gft ai sync --check --offline` 在免 NuGet 还原的 docs-only CI 中直接运行。 |
| `export_hygiene_gate` | 静态 `export_presets.cfg` 校验（`EXP001`）、禁止产物泄漏检查（`EXP002`）、纯 Python GDPC v2/v3/v4 `.pck` 取证条目解析器（`EXP003`，`parse_gdpc_entries`）及 Windows `.ico` 多帧分辨率与 `project.godot` 品牌图标核验（`EXP004`，`parse_ico_resolutions`） | 通过 `gft check-export-hygiene` 与 `[gates.export_hygiene]` 在发布前拦截调试符号、内部文档、被裁剪内容泄漏、默认占位图标或不完整 `.ico` 资产。 |
| `ai_discovery`、`ai_query`、`ai_sync` | 离线 NuGet 包图发现（含 Godot `.godot/mono/temp/obj/project.assets.json`）、`ai/capability-map.json` 与 XML 文档检索/展示（`gft api`）、可选 `dnx dotnet-inspect --signatures` 以及有界 `<= 4 KB` `AGENTS.md` + `.agents/skills/gframework-*` 同步（`gft ai sync [--check]`） | 严格拒绝混装版本冲突与符号链接逃逸；可将 `gft ai sync --check` 接入 `[[gates.extra]]` 防止 AI 上下文漂移。 |
| `config`、`config_models` | 声明式 `game_tools.toml` 自动发现、类型化数据模型与严格 Schema 校验 | 向上查找至 Git 根目录，拒绝未知配置键、非法类型或未固定下载元数据的 Godot 版本。 |
| `cli`、`dev_cli`、`gate_cli` | 统一 `gft` 命令行入口、构建/测试/导入/冒烟/导出编排与内置门禁执行器 | 统一管理工作树会话锁与子进程生命周期，并通过 `[[gates.extra]]` 挂载项目自有领域门禁。 |
| `auto_tag_cli` | 可复用的 Conventional Commits SemVer 自动打标引擎与 GitHub REST 客户端 | 支持 `--dry-run`、自定义 `tag_prefix`、`pre_1_0` 开关以及 `github` / `local` 两种不可变标签提供者。 |
| `toolchain` | 固定版本的 .NET / Godot 二进制与导出模板解析，并执行 SHA-512 校验 | 自动应用 `game_tools.toml` 中的 `cache_namespace`，按项目隔离本地缓存。 |
| `development` | `run_godot_import`, `isolated_xvfb_env`, `verify_invalid_launch`, `run_parallel_tasks`, `execute_check_steps` · 锁文件 NuGet 还原配置、构建/测试命令、并发静态检查与 Linux 隔离 Xvfb 采集 | 使用 `run_isolated_capture` 执行无头截图，使用 `execute_check_steps(..., parallel=True)` 并行运行独立校验步骤。 |
| `runtime` | 绑定到工作树的本地进程回执、显式任务绑定（`bind`）、subreaper 托管、状态检查与安全停止/销毁 | 防止多工作树并行运行残留孤儿进程，并在任务工作树漏传或错传 `PREVIEW_TASK_ID` 时立即报错拦截。 |
| `export` | 为 `export_presets.cfg` 临时注入 PE 版本号、支持自定义预设名与独立 `runtime_id` 映射、布局校验（`verify_export_layout`）与导出启动冒烟 | 在不污染受版本控制的 `export_presets.cfg` 的前提下注入发布/快照版本号并核验 `.pck` 与同级运行库。 |
| `windows_pe_icon` | 项目无关的 Windows PE `.exe` 文件头校验、多帧 `.ico` 校验、`rcedit` 图标注入（POSIX 下自动适配 `wine`）、`--dry-run` 与 `[export].windows_pe_icon*` 导出后钩子 | 提供独立 `gft stamp-pe-icon` 命令并在 `gft export` 导出 Windows `.exe` 时按需触发，支持 `warn`/`skip`/`error` 缺工具策略。 |
| `quality` | 文件规模治理扫描（支持 `--no-baseline` 零债模式、排除前缀与白名单）、基线单调性检查与豁免清单解析 | 与 `GeWuYou.GFramework.Analyzers` 互补，新项目或模板可直接启用 `no_baseline = true` 严格按上限检查。 |
| `release` | 1.0 前 / SemVer 稳定发布标签与确定性开发快照版本号计算 | 支持自定义 `tag_prefix` 与 `pre_1_0` 策略，为 CI 标签与导出版本号注入生成一致字符串。 |
| `snapshot`、`snapshot_gitea`、`snapshot_release` | Windows x64 构建包校验、zip 打包、Gitea V4 Actions Artifact 上传/保留策略清理与不可变标签/Release 发布 | 在游戏发布脚本中直接接入共享的 `snapshot_cli_main` 入口。 |
| `ai_editor` | 可选的固定版本 Godot AI 插件安装、工作树局部编辑器配置与 MCP 桥接校验 | 将 AI 编辑器配置隔离在当前工作树，不污染全局用户设置。 |
| `audit` | 隔离 Xvfb 的 UI 可读性审计运行器、`UiAuditManifest` v1 校验与 Markdown 报告生成 | 在无头环境下自动验证界面可读性、裁切与布局截图。 |
| `test_runners` | NUnit `Category=` / 自定义 `--filter` 套件执行器（`gft run-suite`）、双进程无头联机冒烟（`gft net-smoke [--steam-mock]`）与本地双窗合作运行器（`gft run --coop`） | 编排带 TRX 核验的平衡/模糊套件、Steam 回环模拟联机冒烟以及并排双窗本地合作调试（联动清理进程树）。 |
| `po_codec` | 纯 Python GNU gettext `.po` 解析器、规范 UTF-8 序列化器、`.NET` 复合格式校验器与汉字检测器 | 无需外部 gettext 二进制即可校验 `{0}` / `{1:N0}` 等占位符一致性。 |
| `localization` | 多域 `.po` 清单加载、跨文件去重、语言/域/占位符一致性校验、规范 `Ordinal` 排序、平铺到分域迁移及 `project.godot` `locale/translations` 同步 | 保持 Godot `.po` 本地化词库确定性排序，避免合并冲突与漏翻。 |
| `font_glyph_check` | 纯 Python TrueType/OpenType `cmap`（Format 4 & 12）读取器、Emoji 禁用守卫与内嵌字体栈字形覆盖校验 | 无需外部字体库即可在 CI 中拦截 `.po` 及规则文案缺字或非法 Emoji。 |
| `dev_probe` | Linux 隔离 Xvfb 开发探测脚本运行器（`--dev-script` / `--dev-script-file`）与 `GodotDevScriptReport` v1 校验 | 以非交互方式确定性执行调试命令、视口截图、UI 审计与状态导出。 |
| `localization_ref_check` | 配置驱动的 C#/JSON 本地化键静态引用（含生成的 `LocalizationKeys.*` / `TypedLocalizationAccessor` 强类型访问）、格式参数数量、插值模板、枚举族、可选未引用键检查（`L10N106`）、UI 探针前缀同步门禁与 `cli_main` | 在编译与 CI 阶段提前拦截未定义键名、占位符数量不匹配与过期的原始键检测正则，同时将强类型生成键识别为有效引用。 |
| `localization_hygiene` | C# UI 硬编码文案（`L10N201`）、`.po` 首尾空白对等性（`L10N202`）、硬编码 CJK（`L10N203`）与声明式 `.po` 禁用词正则（`L10N204`）静态门禁 | 支持 `l10n-hygiene:ignore` 豁免、`register_rule` / `extra_rules` 自定义规则插件与 `cli_main`。 |
| `png_io` | 仅依赖标准库的 8 位 PNG 编解码器（`read_png`/`write_png`/`PngImage`） | 支持 RGB/RGBA/灰度/索引色（含 `PLTE`/`tRNS`）零外部依赖像素读取，服务于边框与视觉门禁。 |
| `ui_theme_gate` | 静态 `.tscn`/`.tres`/`.import`/C# 主题纪律门禁（`THEME001`–`THEME003`、`UIT001`–`UIT012`） | 覆盖内联覆写、令牌对齐、门面与内联色、`EmptyPanel`、`SystemFont`、嵌套 `FontVariation`、字体导入确定性、BBCode 与 `DrawString` 字号下限及 `extra_rules`。 |
| `ui_chrome_gate` | 静态与基于 `png_io` 的 UI 边框/九宫格工艺门禁（`UIB001`–`UIB011`） | 校验九宫格边距、透明外缘、按钮状态对等、四边可见度/对称度/装饰留白、`StyleBoxFlat` 边框下限、`.png.import` mipmap 与 `ScrollContainer` 裁切。 |
| `bake_ui_chrome` | 确定性 4× 超采样程序化九宫格 UI 边框 PNG 烘焙器 | 仅用标准库生成抗锯齿圆角九宫格边框与边距清单 JSON，产物直接通过 `ui_chrome_gate` 校验。 |
| `ui_layout_guards` | 静态 `.tscn`/C# UI 布局与模态输入回归门禁（`UIL001`–`UIL007`、`UIM001`–`UIM003`） | 拦截超大固定最小尺寸、未换行长标签、嵌套 `ScrollContainer`、C# 布局抖动、滚动内边距不足、裸 `CreateTween()`、裸 `GodotUiMotion.AnimateCollapsible(...)` 宿主与模态/ESC 输入问题，支持 `ui-layout:ignore`。 |
| `audio_gate`、`audio_analysis` | 纯标准库 WAV/OGG/MP3 声学、FFT 频谱、起音延迟（`AUD010`）、多变体频谱与响度一致性（`AUD011`）、SHA-256 账本、可选 `ffmpeg` EBU R128 LUFS 与 `AudioCueCatalog` 清单门禁（`AUD001`–`AUD011`） | 校验采样率、声道、时长、削波、静音底噪、直流偏移、Radix-2 FFT 频谱质心/窄带/尾音爆破/循环接缝、首部静音起音延迟、清单/命名变体一致性、SHA-256 账本、可选 LUFS/True Peak 与跨分区清单孤儿检测。 |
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
