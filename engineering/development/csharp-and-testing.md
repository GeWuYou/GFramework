# C# 规范、测试与源码生成器

本页承接根目录 [AGENTS.md](../../AGENTS.md) 的按需细则，覆盖 C# 编码与注释约定、分析器治理、NUnit 分层测试、Roslyn 源码生成器与 Godot 模块规则。自动化门禁与 CI 路由见[开发与验证](workflow.md)。

## 1. C# 代码风格与项目约定

- **项目默认属性**：库项目显式启用 `Nullable`、禁用 `ImplicitUsings`（显式声明每条 `using`），可打包库启用 `GenerateDocumentationFile`；不在没有充分理由时抑制可空性或编译器警告。
- **命名与结构**：命名空间统一采用 `GFramework.{Module}.{Feature}`（PascalCase，仅 2 字母缩写可全大写），由 `bash scripts/validate-csharp-naming.sh` 强制校验。类型/方法/属性/事件/常量用 `PascalCase`，接口加 `I` 前缀，参数/局部变量用 `camelCase`，私有字段用 `_camelCase`。抽象层（`*.Abstractions`）只承载契约，不引入实现细节或引擎依赖。
- **格式与体积**：4 空格缩进、Allman 大括号、排序后的顶部 `using` 由 `.editorconfig` 与 MegaLinter `dotnet format --severity info --verify-no-changes` 强制保障。优先一文件一主类型，行宽尽量控制在 120 字符内；单源文件接近 800–1000 行时先评估职责拆分。
- **语义约定**：异步方法统一 `Async` 后缀；属性 getter、构造函数与注册辅助方法不藏副作用；保持注册表、生命周期编排与生成输出的确定性。
- **分析器与复杂度**：仓库统一启用 `Meziantou.Analyzer` 并遵循 SonarQube 认知复杂度与参数数量规范。接近复杂度上限时按语义阶段提取命名辅助方法（解析、归一化、校验、诊断）；参数过多时引入领域值对象/参数对象或命名工厂方法，不为复杂性随意添加抑制注解（确属外部约束时须写明原因）。

## 2. 注释与 XML 文档标准

- **XML 文档（必需）**：所有 `public`、`protected`、`internal` 类型及成员必须提供有意义的 `///` 文档注释（按需包含 `<summary>`、`<param>`、`<returns>`、`<exception>`、`<remarks>`），说明意图、契约、生命周期/线程/注册/释放语义，而非复述语法。
- **架构级与复杂逻辑注释**：`Architecture`、`Module`、`System`、`Context`、`Registry`、服务模块与生命周期组件须说明职责、生命周期、协作关系及选用场景；非平凡逻辑、并发/线程假设、性能热路径、兼容变通与边界处理须补充行内注释，解释 `why` 与 `when` 而非显而易见的操作。
- **源码生成器注释**：生成器管线与生成逻辑须说明生成内容、动机、依赖的语义假设以及诊断/回退策略。
- **Godot 模块 `CS1591` 补强**：`GFramework.Godot*` 项目因 `Godot.SourceGenerators` 合成无注释桥接类型而保留 `CS1591` 豁免，实际手写公开/受保护 API 的 XML 完整性由 `python3 scripts/validate-authored-xml-docs.py`（基于 Release PE 元数据与 XML 文件）强制守卫。

## 3. 测试要求与 NUnit 六层分类

- **覆盖原则**：非平凡功能、缺陷修复与行为变更均须附带测试（或明确说明不可行原因）。公开 API 变更须在所属测试项目覆盖调用方可见的结果、状态变化与拒绝路径，包括 `null`、空集合、默认值与过滤分支。
- **缺陷回归顺序**：诊断时先建立最小复现；提交准备时确认旧版本复现失败、修复版本通过。优先在能暴露问题的最低测试层覆盖变体，仅针对模块接线或消费端编译风险追加高层测试；新增端到端测试须先获维护者对核心流程的认可。
- **测试组织与基类**：测试目录尽量镜像源码结构，按需复用 `ArchitectureTestsBase<T>`、`SyncTestArchitecture`、`AsyncTestArchitecture`，聚焦可观察行为。
- **规范分层类别（CI 强制）**：每个 NUnit 测试类（或程序集 `[assembly: Category("...")]`）必须声明至少一个规范分类，由 `python3 scripts/validate-test-categories.py` 校验：

| Category | 语义与适用范围 |
| --- | --- |
| `Unit` | 快速纯内存单元测试，无文件系统 I/O 与完整宿主接线 |
| `Integration` | 多组件 DI 接线、真实临时文件系统 I/O、Harmony 补丁或运行时宿主组合 |
| `Contract` | 公开 API、打包结构或跨边界不变式校验 |
| `Generator` | Roslyn 增量源生成器、诊断、快照与消费端编译测试 |
| `PerformanceContract` | 基于 `GC.GetAllocatedBytesForCurrentThread()` 的确定性零分配回归守卫 |
| `NativeHost` | 标记 `[Explicit]`、依赖真实原生宿主（如 Godot `.NET`）的测试 |

## 4. Roslyn 源码生成器测试契约

所有源码生成器项目统一面向 `netstandard2.0`，通过 `RegisterPostInitializationOutput` 注入 `internal` 特性（零运行时 DLL），且禁止被运行时/抽象层项目引用（`scripts/validate-runtime-generator-boundaries.py`）。修改生成器时按可观察契约选择对应夹具：

- **诊断契约**：构造触发输入，断言精确诊断 ID、严重级别以及未生成半成品代码的约束（参考 `GFramework.SourceGenerators.Tests/Cqrs/CqrsHandlerRegistryGeneratorTests.RuntimeContract.cs`）。
- **生成文本快照**：复用既有快照夹具（如 `GFramework.SourceGenerators.Tests/Enums/EnumExtensionsGeneratorSnapshotTests.cs`），逐行核对 diff 与目标契约。**首次创建或从实际输出刷新快照基线前，必须获得人工显式批准**；需求变更时写明旧值、新值与授权依据。
- **消费端编译与运行**：将最小调用点与生成源码及必要引用一并编译，断言调用点与生成代码均无意外诊断（参考 `GFramework.SourceGenerators.Tests/Cqrs/CqrsHandlerRegistryGeneratorTests.cs`），契约涉及运行结果时补充运行时断言。

## 5. Godot 模块专项规则

- 宿主线程与资源所有权遵守[当前架构](../architecture/current-architecture.md#宿主与线程)：原生场景树与 `Control` 变更必须经宿主 dispatcher 在拥有线程执行，避免 `ConfigureAwait(false)` 破坏同步上下文。
- 面向 Godot 4.8 `.NET`（`net10.0`）的改动须同步核对 `GFramework.Godot.Tests`、`GFramework.Godot.Vfx.Tests`、`GFramework.Godot.Networking.Tests`、`GFramework.Godot.Testing.Tests` 与 `scripts/validate-authored-xml-docs.py`；普通托管测试通过不替代 Godot 原生宿主/导出验收。

## 6. 常用定向命令

```bash
# 按模块或过滤表达式运行定向测试
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~CommandExecutorTests.Execute"
dotnet test GFramework.SourceGenerators.Tests -c Release --filter "FullyQualifiedName~UnsupportedRuntimeIsRejectedWithoutPartialRegistry"
dotnet test GFramework.Game.Tests -c Release
dotnet test GFramework.Ecs.Arch.Tests -c Release

# 按分层类别运行测试
dotnet test GFramework.sln -c Release --filter "TestCategory=Unit"
dotnet test GFramework.sln -c Release --filter "TestCategory=PerformanceContract"

# 校验 Godot 手写 XML 文档与生成器边界
python3 scripts/validate-authored-xml-docs.py
python3 scripts/validate-runtime-generator-boundaries.py
```
