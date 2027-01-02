# 开发与验证

本仓库独立维护源代码、测试、CI 和发布行为。个人 harness 与本地 adapter 只负责选择仓库和路由命令，不是构建前提。编码和提交要求见[贡献规则](../../AGENTS.md)。

## 开始与继续工作

先检查分支、HEAD 和工作树改动，再从[开发索引](../README.md)定位本任务需要的规则。继续工作时核对实际 diff 和证据适用性，不继承旧 PR 状态或历史测试结果。多步骤任务无需先写计划或恢复文档；只有目标、依赖、验收条件或状态发生实质变化时，才更新[路线图](../roadmap/README.md)的已有条目。

使用隔离工作树，保留主检出和其他任务。个人使用时无需为不存在的第三方用户设计兼容层；涉及已有仓库使用方仍要同步迁移和验证。

## 仓库入口

从仓库根目录运行；先读取 .ai/environment/tools.ai.yaml，实际工具与库存不一致时报告差异。用户级 SDK 只通过当前进程环境选择，不把机器路径写入文档或项目。

源码构建由根目录 `global.json` 选择 .NET SDK 10.0.403，允许同一 10.0.4xx 功能带内的更新补丁，不使用预览 SDK。SDK 要求来自源码语言特性；v5.0 起全部运行时包、抽象契约包与 Godot 集成包（Godot .NET 4.8）统一面向 `net10.0`（源码生成器与静态分析器保持 `netstandard2.0`）。安装较早的 .NET 10 SDK 不一定能编译当前源码；独立包消费仍按实际包目标框架及 Godot 宿主版本选择运行时，使用生成器时还需满足对应编译器要求。

CI、CodeQL、Benchmark 和发布打包从 `global.json` 安装 SDK。MegaLinter 在容器内检查 SDK 解析，缺失时通过官方安装脚本补齐到既有 dotnet 目录；安装失败会阻断检查，不回退到镜像自带的旧编译器。

构建会启用仓库 Git hooks；提交环境需提供 `bash`、`git` 与 `python3`。换行规范化脚本兼容 macOS 自带 Bash 3.2，无需 GNU sed 或新版 Bash；它只读取暂存区的属性与 blob，保留工作区内容、文件模式、二进制文件和自定义 clean filter 的已有结果。

| 目的 | 命令 |
| --- | --- |
| Core Release 构建 | `dotnet build GFramework.Core/GFramework.Core.csproj -c Release` |
| 全解决方案构建 | `dotnet build GFramework.sln -c Release` |
| 定向 Core 行为验证 | `dotnet test GFramework.Core.Tests/GFramework.Core.Tests.csproj -c Release --filter "FullyQualifiedName~ArchitectureLifecycleBehaviorTests"` |
| 全量测试 | `dotnet test GFramework.sln -c Release` |
| 按分层运行测试 | `dotnet test GFramework.sln -c Release --filter "TestCategory=Unit"` |
| 零分配性能契约测试 | `dotnet test GFramework.sln -c Release --filter "TestCategory=PerformanceContract"` |
| 运行时/CQRS/生成器基准 | `dotnet run --project GFramework.Benchmarks -c Release -- --anyCategories Micro --job short` |
| 基准结果汇总与回归对比 | `python3 scripts/benchmark_compare.py BenchmarkDotNet.Artifacts` |
| 全量覆盖率采集与汇总 | `dotnet test GFramework.sln -c Release --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory TestResults && python3 scripts/coverage_report.py TestResults` |
| 命名检查 | `bash scripts/validate-csharp-naming.sh` |
| 测试分层检查 | `python3 scripts/validate-test-categories.py` |
| 许可证检查 | `python3 scripts/license-header.py --check` |
| 运行时/生成器边界 | `python3 scripts/validate-runtime-generator-boundaries.py` |
| 公开文档定向检查 | `bash .agents/skills/gframework-doc-refresh/scripts/validate-all.sh docs/zh-CN/core/index.md` |
| 文档站构建 | `cd docs && bun install --frozen-lockfile && bun run build` |
| 仓库文档与预算门禁 | `python3 scripts/validate-repo-docs.py` |
| 查看累计提交的 CI 影响范围 | `python3 scripts/ci_impact.py --base origin/main --head HEAD --json` |
| 验证 CI 与治理脚本回归 | `python3 -m unittest discover -s scripts -p 'test_*.py'` |
| 验证 `gft` 工具链测试 | `python3 -m unittest discover -s tools/gframework-game-tools -p 'test_*.py'` |

选择能证明本次改动的最小命令，不把全量门禁变成每次文案迭代的前提。提交前 review 完整 diff、受影响使用方及有意义的现有覆盖；改变运行时行为需补对应回归，纯文档不新增机械复述正文的测试。

## WSL Git 绑定与提交规范

- **WSL 工作树 Git 绑定**：在 WSL 访问 Windows 宿主的 Git worktree 时，优先使用 Linux `git` 显式传入 `--git-dir=<repo>/.git/worktrees/<name>` 与 `--work-tree=<worktree-root>`（避免 WSL 路径转换失误或会话无法执行 Windows `.exe`）。普通 Linux `git` 报 worktree 路径错误时先改用显式绑定；仅在显式绑定不可用/失败且 `git.exe` 可解析可执行时才回退 `git.exe`（若遇 `Exec format error` 则全程固定使用显式 Linux `git` 绑定）。
- **分支与自动提交**：从最新 `main` 切出 `<type>/<topic-or-scope>` 分支；若必需构建通过且存在任务相关改动，默认自动创建提交（显式禁止提交除外）。多行提交体使用多个 `-m` 或 ANSI-C `$'...'`，勿使用 Bash `$"..."` 以免写入字面 `\n`。
- **Conventional Commits 发布语义**：格式为 `<type>(<scope>): <简体中文摘要>`，正文使用无序列表并以动词开头（`新增`、`修复`、`优化`、`更新`、`补充`、`重构`），保留既定英文技术术语（`API`、`Model`、`System`、`CQRS`）：
  - `feat`（提升 `minor`）：仅用于消费端/用户可见新能力；纯文档、指南、示例或导航改动严禁使用 `feat`（避免歧义作用域 `feat(docs)`，纯文档用 `docs(<area>)`，文档工具链新能力用实际子系统作用域）。
  - `fix` / `perf` / `refactor` / `deps` / `security`（提升 `patch`）：缺陷修复、可观测性能优化、无行为重构、依赖更新与安全修复。
  - `docs` / `test` / `chore` / `build` / `ci` / `style`（不触发发版）：按字面分类使用。
  - `BREAKING CHANGE` 页脚或 `<type>!:`（提升 `major`）：破坏性兼容变更。
- **按波次批攒发版（Train Release）**：PR 合入 `main` 仅代表代码并入主干，不等同于立即打标发版。常规迭代按波次（Wave）收集多个已验收 PR，待主干 CI 全绿后再统一手动触发 `.github/workflows/auto-tag.yml` 发布聚合版本，避免每个小 PR 触发碎片化发版与下游频繁升级噪音。
- **Major 约半年蓄水池评估制度**：在 `v5.x` 生命周期内，未经明确批准严禁提交 `BREAKING CHANGE` 页脚或 `<type>!:` 触发主版本跃升。所有破坏性清理与不兼容演进统一登记至[保留的后续事项](../roadmap/retained-followups.md)蓄水池，按约半年节奏集中评估（下次评估窗口：`2027-07-01`），窗口开启前保持非破坏性演进。

## 按需 CI

PR 先分析从共同祖先到源分支 head 的累计差异，再验证 GitHub 提供的合并修订。分析入口只读取 Git 提交，不包含未提交改动；手动运行 CI 或使用 `--full` 始终执行完整验证。选择结果记录比较修订、实际验证修订、项目清单和原因，执行入口拒绝用于其他修订的结果。

| 输入 | PR 验证范围 |
| --- | --- |
| 个人技能、许可证与普通配置文件 | 轻量仓库约束（含 `validate-repo-docs.py`）、脚本回归与差异秘密扫描 |
| `AGENTS.md`、`**/AGENTS.md`、`CLAUDE.md`、`README*.md`（含模块 `README.md`）、`engineering/**/*.md`、文档站内容与配置 | 轻量治理 + 文档站构建与新鲜度门禁；支持的源码/配置同时执行 MegaLinter（可打包 `README.md` 同步触发对应包校验） |
| .NET 源码、测试、生成器与模块构建配置 | 受影响项目及实际使用方的 Release 构建、测试和包校验 |
| 根级构建配置、解决方案、共享 CI 路由（`scripts/ci_impact.py` `GLOBAL_INPUTS`） | 完整验证 |

维护 `scripts/**` 时保持纯 Python 3.11+ 标准库或 macOS Bash 3.2 兼容，改动 `GLOBAL_INPUTS` 中的共享脚本会触发全量 CI 回退，须补充并运行 `python3 -m unittest discover -s scripts -p 'test_*.py'`。

模块关系来自项目引用，包括 private/analyzer 引用、共享源码和导入的 targets；比较前、源分支和实际合并修订的关系共同决定范围，删除或移除引用不会隐藏原使用方。包内 README 属于打包输入，AnalyzerReleases 属于编译输入；普通模块说明不触发 .NET。未知输入、不能可靠解析的引用或缺失基线回退完整验证。

.NET 使用一个构建任务和临时 solution filter 复用 MSBuild 依赖图；只执行选中的测试项目并保留各自退出码，同时通过根目录 `coverlet.runsettings` 采集 XPlat 覆盖率（OpenCover + Cobertura），并由 `scripts/coverage_report.py` 按分支路径精确合并生成 `TestResults/coverage-summary.md`（CI 中同步追加到 `$GITHUB_STEP_SUMMARY`）；选中测试项目未产出覆盖率报告时测试阶段失败。没有测试的选择不生成测试或覆盖率报告。`governance` 任务同时执行 `scripts/validate-test-categories.py`，约束所有测试夹具或测试程序集声明规范分层类别（`Unit`、`Integration`、`Contract`、`Generator`、`PerformanceContract`、`NativeHost`）。包清单校验的 `--expected-packages` 参数仅用于显式子集，正式发布继续使用默认完整清单。

CodeQL 在任一比较快照中未声明 `IsTestProject=true` 且非 `*.Benchmarks.csproj` 的受编译项目（含运行时、抽象层、生成器、示例及 `GFramework.Tests.Common` 等测试支持项目）、`.github/workflows/codeql.yml`/`publish.yml`/`license-compliance.yml` 变化或 `scripts/ci_impact.py` 触发全量回退时响应 PR，触发后仍分析全部 C#，保留跨模块安全数据流；仅涉及始终声明 `IsTestProject=true` 的测试项目或 `*.Benchmarks.csproj`（及 `.github/workflows/benchmark.yml`）的正常增量改动跳过 PR CodeQL，每日及手动扫描继续全量运行。秘密扫描覆盖文档：PR 轻量治理执行 TruffleHog，MegaLinter 在正常增量选择中仅于已启用检查器覆盖的后缀（`.cs`、`.json`、`.yaml`、`.yml`、`.csproj`、`.props`、`.targets`）变化时按需启动；当 `scripts/ci_impact.py` 触发全量回退（例如修改 `GLOBAL_INPUTS` 中的 `.py` 共享脚本）时同样会启动 MegaLinter，并保留 Betterleaks 而不重复运行 TruffleHog。`CI Result` 要求分析、轻量治理和全部选中任务成功，失败、取消、缺失或意外跳过均不能通过汇总。

MegaLinter 的共享工作流由 PR 按需调用，并在 `main` 更新时独立全量扫描，不重复启动 .NET 构建、测试或发布。C# 格式检查以 `dotnet format GFramework.sln --severity info --verify-no-changes` 遍历完整 solution；配置移除上游额外拼接的单层 shell include，深层目录与测试源码也参与验证。MegaLinter 默认将 formatter 错误降为非阻断警告；配置显式设置 `CSHARP_DOTNET_FORMAT_DISABLE_ERRORS: false`，与 `FAIL_ON_ERROR: true` 一起保证格式错误会失败。MegaLinter v10 使用 Betterleaks 代替已移除的 Gitleaks；聚合 SARIF 报告上传到代码扫描，缺失报告或上传失败会明确报错。手动运行 MegaLinter 也执行全量扫描。

框架包与合规工作流仅接受合法的 `v1.2.3`、`V1.2.3`、`1.2.3` 及 SemVer 预发布/构建后缀；文档仅随正式小写 `v` 标签或手动操作发布。触发过滤后还会校验版本，格式错误的标签不会启动发布任务。版本审批、Benchmark 和许可证修复仍使用各自手动入口。

GitHub 自动管理的 NuGet 依赖提交独立于主 CI。默认分支规则集要求来自 GitHub Actions 的 `CI Result` 与 `submit-nuget`，以及来自 Greptile App 的 `Greptile Review` 全部通过，并要求分支基于最新主分支验证；管理员及自动合并均没有绕过名单。按影响范围明确不适用的任务允许跳过，已选中的任务必须成功。Greptile 的置信度检查由其既有评分阈值决定；失败或尚未完成时均须等待。CodeRabbit 可能因外部服务策略跳过，不能将其跳过状态视作已完成人工或 AI 审查。新增独立 PR 检查时，应将其接入汇总或显式加入必需状态检查，避免出现失败但不阻断合并的检查。标签发布、每日扫描等合并后任务保留各自触发和审批边界。

文档构建任务固定使用官方 npm 发布的 Bun 1.4.4，避开重复失败的 GitHub Release 下载链路。下载服务的 HTTP 5xx 或工具下载损坏应保留失败证据，核对源码和工具版本后只重试失败任务；重试不免除必需检查。

## 基准测试与性能契约

基准测试与主单元测试解耦，由 3 个独立的 `BenchmarkDotNet` 可执行项目承载，并在每次运行中统一开启 `MemoryDiagnoser` 与 Full JSON 导出：

- `GFramework.Benchmarks`：覆盖 `Core`（`EventBus`、`EasyEvent`、`BindableProperty`、`CoroutineScheduler`、`StringBuilderPool`、`NumericDisplayFormatter`、`StateMachine`、`Architecture`）、`Gameplay.Stats`（`StatEvaluator`）、`Ecs.Arch`（`ArchRuntime`）与 `Game`（`YamlConfigLoader`、`VersionedDocumentStore`）。
- `GFramework.Cqrs.Benchmarks`：保留与 `MediatR` 及 NuGet `Mediator` 的同条件对照与隔离宿主运行模式。
- `GFramework.SourceGenerators.Benchmarks`：基于 Roslyn `CSharpGeneratorDriver` 测量全部 4 个增量源生成器的冷运行、热缓存命中与无关文件增量编辑开销。

基准统一标注 `Micro`、`Allocation`、`Macro`、`Startup`、`Generator` 类别，可通过 `--anyCategories` 按需筛选。面向 PR 门禁的确定性零分配回归守卫以 `[Category("PerformanceContract")]` 与 `[NonParallelizable]` 放在各模块测试项目中，基于 `GC.GetAllocatedBytesForCurrentThread()` 校验稳态 0 字节分配，避免共享 CI 机器上的 wall-clock 抖动误报。`scripts/benchmark_compare.py` 解析 `*-report-full.json` 生成汇总表或与 `--baseline` 对比回归（支持 `--mean-threshold`、`--alloc-threshold` 与 `--fail-on-regression`）。`.github/workflows/benchmark.yml` 支持手动选择套件/过滤/模式（默认 `build-only`）以及每周定时执行 `Micro`、`Generator` 并在奇偶周分别加入 `Macro`、`Startup`，上传制品与步骤摘要。

### 同机基准与长稳

常规 .NET PR 在 GitHub Actions 执行短检。独立工作流 `stability.yml` 支持手动指定完整 SHA、工作流调用和每周六定时执行，验收结论与 PR 快速检查分开记录。两小时是定时抽样的默认时长，不能据此推断资源泄漏的最短暴露时间。

每周六 01:17 UTC 在同一作业先后执行三轮基准对比和两小时长稳，保留 30 天的报告。手动运行可选择 15、30、60 或 120 分钟，少于 45 分钟时仅记录指标与功能断言，跳过趋势对比。工作流固定 Ubuntu 24.04，使用独立 SDK 目录将 Godot 的最高可用运行时限定为 .NET 10。校验 Godot 下载并通过原生 Mod 启动检查后再测量基准。托管 Runner 的物理机器可能随作业变化。共享机器的耗时波动以告警和制品供复核，缺失测量、运行错误和长稳失败会使这次独立验证失败。验收时核对制品中的提交、环境、指标、失败现场和对比报告。复测命令如下。

- 在干净的候选提交运行 `python3 scripts/benchmark_matrix.py --baseline v2.2.0`。仅使用可信本地标签。脚本在临时目录展开基线，复用候选基准源码，按 AB、BA、AB 顺序执行三轮。单次测量使用 Release 编译和进程隔离，Mod 用例按单次调用限制进程内程序集累积。
- `python3 scripts/benchmark_pairs.py artifacts/benchmarks` 复算六组 Full JSON。必需环境字段为空、作业参数或场景集合不一致、分配数据缺失会中止比较。比较工具无法识别六份报告共同遗漏的场景，矩阵入口另行核对各组预期数量。Mod 基准使用独立工作进程，父进程在退出后回收临时安装目录，不使用进程内模式。配对耗时上升超过 15%、吞吐下降超过 15%、从零开始分配或非零分配增长超过 10% 且至少 32 B/op 时标记异常。三轮至少两次越界且中位数越界为回退。仅有单轮波动时保留原始测量。可用 `--extended --suite gen --output artifacts/recheck` 增加预热并复测生成器组。
- `python3 scripts/stability.py --profile smoke` 默认运行 180 秒托管检查及独立 Mod 进程。指定 `--godot` 或 `GODOT_BIN` 后，在隔离目录重新导入自带样例，验证四阶段 Mod 与普通原生流程。单场景可使用 `--scenario cqrs --seed 20261212`，独立子进程场景运行一轮。
- 独立验证可分时执行 `python3 scripts/stability.py --profile soak --duration 120m --godot /path/to/godot`。使用 Godot .NET 4.8，原生检查必须通过。每 10 秒采样，托管堆在测量区间外强制回收后读取，GC 次数包含采样回收。每 5 分钟输出摘要。超时或异常保留最近进度。使用 `--output` 指定新的空目录，默认输出到 `artifacts/stability`。
- 预热 15 分钟后比较首尾各 15 分钟的中位数。保留堆同时增加超过 10% 和 16 MiB、任一场景 P95 增长超过 20%、线程或句柄连续三个完整窗口增长且未回落时，检查原始指标并复测。独立 Mod 进程按作用域回收验收，程序集保留到进程退出。
- 使用 `python3 scripts/check_packaged_generators.py <包目录>` 验证已打包的生成器。临时消费工程独立还原指定版本，检查生成结果、运行时依赖及调度结果。额外依赖可通过 `--dependencies` 指定离线源。

## PR AI review

创建或继续处理 PR、修复流水线及准备交付时，读取当前可用的 AI review 内容，覆盖 review 正文、全部分页的行内评论与线程、讨论区汇总和 PR 描述中的审查摘要。记录被审查提交与当前源分支 head，按当前源码、契约和实际使用方逐项判断意见。

有效且属于授权范围的问题在本任务内修复，并按贡献规则补充或复用回归验证。对于已修复、重复或不适用的意见，说明具体依据。涉及扩大范围的意见遵守当前任务边界。每项意见的处理结果、修复提交和验证证据写入现有 PR 描述或交付回复。

交付或交接前核对最新可用意见。复审进行中、服务跳过或暂不可读取时，报告其状态和最近已审查提交，并遵循适用的等待与交接约定。后续获准继续任务时，重新读取新出现的意见并处理。仓库通用不变量见[贡献规则](../../AGENTS.md)。

## 证据与边界

必要的临时探针、原始输出与本地交接可放入忽略的 `.local/`，不要求每个任务生成。它们不进入构建依赖或 Git 提交，也不改名搬入工程文档。实际验证结果与未验证项在 PR 或对话中报告；长期文档只保留仍有用的设计结论和限制。

编译成功不是行为验收，普通 dotnet test 不是 Godot/VS Code 原生宿主验收；历史 CI、合并、发布和部署分别需要当前证据。警告检查任务按 AGENTS 要求先 clean 再 build，不能用增量零警告证明警告基线。

本地构建/测试一次只运行一个。发布仅在任务授权范围内进行，文档改动使用 docs 类型，不触发功能版本发布。架构边界见[当前架构](../architecture/current-architecture.md)。
