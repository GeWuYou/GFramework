---
title: "GFramework.Testing API 参考"
description: "GeWuYou.GFramework.Testing 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Testing API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Testing` |
| 程序集 | `GFramework.Testing` |
| 目标框架 | `net10.0` |
| 命名空间数 | 8 |
| 已记录类型数 | 31 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-testing)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Testing.Architectures`](#ns-gframework-testing-architectures) | 1 |
| [`GFramework.Testing.Contracts`](#ns-gframework-testing-contracts) | 5 |
| [`GFramework.Testing.Events`](#ns-gframework-testing-events) | 1 |
| [`GFramework.Testing.Fuzzing`](#ns-gframework-testing-fuzzing) | 9 |
| [`GFramework.Testing.Settings`](#ns-gframework-testing-settings) | 1 |
| [`GFramework.Testing.Simulation`](#ns-gframework-testing-simulation) | 9 |
| [`GFramework.Testing.Storage`](#ns-gframework-testing-storage) | 4 |
| [`GFramework.Testing.Time`](#ns-gframework-testing-time) | 1 |

## `GFramework.Testing.Architectures` {#ns-gframework-testing-architectures}

### `TestArchitectureHarness` {#type-gframework-testing-architectures-testarchitectureharness}

`public sealed class TestArchitectureHarness`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TestArchitectureHarness(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | — |
| 构造函数 | `TestArchitectureHarness(IArchitecture architecture)` | — |
| 属性 | `bool IsDisposed { get; }` | — |
| 属性 | `bool IsInitialized { get; }` | — |
| 属性 | `IArchitecture Architecture { get; }` | — |
| 属性 | `IEventBus EventBus { get; }` | — |
| 属性 | `IServiceProvider Services { get; }` | — |
| 方法 | `EventRecorder<TEvent> RecordEvents<TEvent>(int priority)` | — |
| 方法 | `IReadOnlyList<TService> GetServices<TService>()` | — |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<TestArchitectureHarness> CreateStartedAsync(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration, CancellationToken cancellationToken)` | — |
| 方法 | `TestArchitectureHarness AddComponent<TComponent>(int order)` | — |
| 方法 | `TestArchitectureHarness AddComponent<TService, TImplementation>(int order)` | — |
| 方法 | `TestArchitectureHarness AddComponent<TService>(TService instance, int order)` | — |
| 方法 | `TestArchitectureHarness AddModule(IArchitectureModule module)` | — |
| 方法 | `TestArchitectureHarness AddSingleton<TService, TImplementation>()` | — |
| 方法 | `TestArchitectureHarness AddSingleton<TService>(TService instance)` | — |
| 方法 | `TestArchitectureHarness ConfigureServices(Action<IServiceCollection> configure)` | — |
| 方法 | `TestArchitectureHarness CreateStarted(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | — |
| 方法 | `TService GetRequiredService<TService>()` | — |
| 方法 | `TService? GetService<TService>()` | — |
| 方法 | `ValueTask DestroyAsync()` | — |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | — |
| 方法 | `void Initialize()` | — |

## `GFramework.Testing.Contracts` {#ns-gframework-testing-contracts}

### `ReflectionGateContractAssert` {#type-gframework-testing-contracts-reflectiongatecontractassert}

`public static class ReflectionGateContractAssert`

测试框架无关的纯 C# 反射、NativeAOT 与程序集边界静态源码扫描契约断言工具。 用于在单元测试或集成测试中以一行代码守卫 `dynamic`、运行时 `System.Reflection` 危险调用、 缺少 `JsonTypeInfo`/`JsonSerializerContext` 的 `JsonSerializer.*` 调用及受限命名空间引用（如纯领域层禁止 `using Godot`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ReflectionGateReport Evaluate(string rootDirectory, ReflectionGateOptions? options)` | 递归扫描 `rootDirectory` 下的全部 `.cs` 文件并返回结构化契约扫描报告。 返回：包含扫描计数与有序违规列表的 `ReflectionGateReport`。 |
| 方法 | `ReflectionGateReport EvaluateSource(string relativePath, string sourceText, ReflectionGateOptions? options)` | 对单份内存 C# 源码执行静态契约检查并返回结构化报告。 返回：包含全部违规记录的扫描报告。 |
| 方法 | `ReflectionGateReport EvaluateSources(IEnumerable<KeyValuePair<string, string>> sources, ReflectionGateOptions? options)` | 对多份内存 C# 源码执行静态契约检查并返回确定性排序的结构化报告。 返回：包含扫描计数与有序违规列表的 `ReflectionGateReport`。 |
| 方法 | `void AssertAssemblyDoesNotReference(Assembly assembly, IEnumerable<string> forbiddenAssemblyPrefixes)` | 断言目标程序集的编译期引用列表中不包含任何以 `forbiddenAssemblyPrefixes` 开头的程序集。 |
| 方法 | `void AssertNoViolations(IEnumerable<KeyValuePair<string, string>> sources, ReflectionGateOptions? options)` | 对内存中的源文件集合执行契约扫描并断言零违规（适合纯内存单元测试场景）。 |
| 方法 | `void AssertNoViolations(string rootDirectory, ReflectionGateOptions? options)` | 扫描指定根目录下的全部 C# 源文件并断言不存在任何未豁免的契约违规；若存在违规则抛出携带完整明细的 `ReflectionGateViolationException`。 |

### `ReflectionGateOptions` {#type-gframework-testing-contracts-reflectiongateoptions}

`public sealed class ReflectionGateOptions`

配置 `ReflectionGateContractAssert` 的源码扫描规则、目录排除项、白名单与自定义元数据标记。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ReflectionGateOptions()` | — |
| 属性 | `bool ForbidDynamic { get; set; }` | 获取或设置是否禁止使用 `dynamic` 关键字（默认 `true`）。 |
| 属性 | `bool ForbidReflectionJsonSerializer { get; set; }` | 获取或设置是否禁止未显式传入 `JsonTypeInfo` / `JsonSerializerContext` 的 `JsonSerializer.*` 调用（默认 `true`）。 |
| 属性 | `bool ForbidRuntimeReflection { get; set; }` | 获取或设置是否禁止运行时 `System.Reflection` 导入与危险反射调用（默认 `true`）。 |
| 属性 | `bool SkipGeneratedFiles { get; set; }` | 获取或设置是否自动跳过源码生成的 C# 文件（`*.g.cs`、`*.generated.cs`、`*.Designer.cs`，默认 `true`）。 |
| 属性 | `Func<string, string, bool>? IsExempt { get; set; }` | 获取或设置可选的按文件与规则细粒度豁免谓词（接收归一化相对路径与规则 ID，返回 `true` 表示豁免该条违规）。 |
| 属性 | `IReadOnlyList<string> AllowedJsonMetadataMarkers { get; set; }` | 获取或设置允许被识别为 AOT 安全 JSON 元数据实参的标识符片段（不区分大小写）。 |
| 属性 | `IReadOnlyList<string> AllowedPathPrefixes { get; set; }` | 获取或设置完全豁免检查的相对路径前缀白名单（例如 `"Diagnostics/"`，不区分大小写）。 |
| 属性 | `IReadOnlyList<string> AllowedRelativeFiles { get; set; }` | 获取或设置完全豁免检查的相对文件路径白名单（自动归一化为 `/` 分隔，不区分大小写）。 |
| 属性 | `IReadOnlyList<string> ExcludedDirectoryNames { get; set; }` | 获取或设置扫描目录时跳过的子目录名称列表（不区分大小写）。 |
| 属性 | `IReadOnlyList<string> ForbiddenNamespacePrefixes { get; set; }` | 获取或设置禁止引入或显式引用的命名空间前缀列表（默认包含 `"Godot"`，保护纯领域层零引擎依赖）。 |
| 方法 | `ReflectionGateOptions ForHostLayer()` | 创建面向引擎宿主层（Host / Presentation）的默认配置：启用全部 AOT 反射检查并允许引用 `Godot` 命名空间。 返回：配置完成的 `ReflectionGateOptions` 实例。 |
| 方法 | `ReflectionGateOptions ForPureDomainLayer(params string[] extraForbiddenNamespaces)` | 创建面向纯领域层（Pure Core）的默认配置：启用全部 AOT 反射检查并禁止引用 `Godot` 及额外指定的命名空间前缀。 返回：配置完成的 `ReflectionGateOptions` 实例。 |
| 字段 | `const string DynamicRuleId` | 禁止未豁免 `dynamic` 关键字的规则标识。 |
| 字段 | `const string ForbiddenNamespaceRuleId` | 禁止引用受限命名空间前缀（例如纯领域层中的 `Godot`）的规则标识。 |
| 字段 | `const string ReflectionJsonRuleId` | 禁止缺少 `JsonTypeInfo` 或 `JsonSerializerContext` 的 `JsonSerializer.*` 调用的规则标识。 |
| 字段 | `const string RuntimeReflectionRuleId` | 禁止未豁免运行时 `System.Reflection` 危险调用的规则标识。 |

### `ReflectionGateReport` {#type-gframework-testing-contracts-reflectiongatereport}

`public sealed class ReflectionGateReport`

汇总一次反射、AOT 与程序集边界静态源码扫描的完整结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ReflectionGateReport(string RootDirectory, int ScannedFileCount, int SkippedFileCount, IReadOnlyList<ReflectionGateViolation> Violations)` | 汇总一次反射、AOT 与程序集边界静态源码扫描的完整结果。 |
| 属性 | `bool Passed { get; }` | 获取本次扫描是否零违规通过。 |
| 属性 | `int ScannedFileCount { get; init; }` | 实际扫描的源文件数量。 |
| 属性 | `int SkippedFileCount { get; init; }` | 因白名单或生成文件规则跳过的源文件数量。 |
| 属性 | `IReadOnlyList<ReflectionGateViolation> Violations { get; init; }` | 按路径、行号与规则标识确定性排序的全部违规记录。 |
| 属性 | `string RootDirectory { get; init; }` | 被扫描的根目录路径或逻辑作用域标识。 |
| 方法 | `string FormatSummary()` | 生成多行人类可读的扫描摘要与全部违规详情。 返回：格式化摘要文本。 |

### `ReflectionGateViolation` {#type-gframework-testing-contracts-reflectiongateviolation}

`public sealed class ReflectionGateViolation`

表示 `ReflectionGateContractAssert` 在静态源码扫描中发现的单条契约违规记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ReflectionGateViolation(string RuleId, string RelativePath, int LineNumber, string MatchedText, string Message)` | 表示 `ReflectionGateContractAssert` 在静态源码扫描中发现的单条契约违规记录。 |
| 属性 | `int LineNumber { get; init; }` | 从 `1` 开始的精确源码行号。 |
| 属性 | `string MatchedText { get; init; }` | 触发违规的源码片段。 |
| 属性 | `string Message { get; init; }` | 人类可读的违规说明与修复建议。 |
| 属性 | `string RelativePath { get; init; }` | 使用正斜杠归一化的相对源文件路径。 |
| 属性 | `string RuleId { get; init; }` | 违规规则标识（如 `AOT001`、`AOT002`、`AOT003`、`BOUNDARY001`）。 |
| 方法 | `string FormatLine()` | 将单条违规记录格式化为标准 `path:line [RuleId] message (matched)` 诊断行。 返回：格式化后的单行诊断文本。 |

### `ReflectionGateViolationException` {#type-gframework-testing-contracts-reflectiongateviolationexception}

`public sealed class ReflectionGateViolationException`

当 `ReflectionGateContractAssert` 断言检测到一条或多条反射、AOT 或程序集边界违规时抛出的异常。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ReflectionGateViolationException(ReflectionGateReport report)` | 使用结构化扫描报告初始化异常实例。 |
| 构造函数 | `ReflectionGateViolationException(string message)` | 使用自定义消息初始化异常实例（供程序集引用边界断言复用）。 |
| 属性 | `ReflectionGateReport? Report { get; }` | 获取触发本次异常的结构化扫描报告；由程序集引用边界断言抛出时为 `null`。 |

## `GFramework.Testing.Events` {#ns-gframework-testing-events}

### `EventRecorder<TEvent>` {#type-gframework-testing-events-eventrecorder-1}

`public sealed class EventRecorder<TEvent>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EventRecorder(Event<TEvent> source)` | — |
| 构造函数 | `EventRecorder(FilterableEvent<TEvent> source)` | — |
| 构造函数 | `EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)` | — |
| 构造函数 | `EventRecorder(IEventBus eventBus, int priority)` | — |
| 构造函数 | `EventRecorder(PriorityEvent<TEvent> source, int priority)` | — |
| 属性 | `bool HasEvents { get; }` | — |
| 属性 | `bool IsDisposed { get; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `IReadOnlyList<TEvent> Events { get; }` | — |
| 属性 | `TEvent Last { get; }` | — |
| 方法 | `bool TryGetLast(out TEvent value)` | — |
| 方法 | `TEvent Single()` | — |
| 方法 | `void Clear()` | — |
| 方法 | `void Dispose()` | — |

## `GFramework.Testing.Fuzzing` {#ns-gframework-testing-fuzzing}

### `DelegateInvariantOracle<TState>` {#type-gframework-testing-fuzzing-delegateinvariantoracle-1}

`public sealed class DelegateInvariantOracle<TState>`

基于委托快速构建 `IInvariantOracle<T>` 的轻量适配器，便于在测试中内联声明不变量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DelegateInvariantOracle(string name, Func<TState, bool> predicate, string failureMessage)` | 使用布尔断言委托创建不变量预言机；当 `predicate` 返回 `false` 时上报违例。 |
| 构造函数 | `DelegateInvariantOracle(string name, Func<TState, int, string?> evaluator)` | 使用预言机名称与返回错误消息（通过时返回 `null`）的委托创建不变量预言机。 |
| 属性 | `string Name { get; }` | 继承自基类或接口文档。 |
| 方法 | `InvariantViolation? Evaluate(TState state, int stepIndex)` | 继承自基类或接口文档。 |

### `FuzzRandom` {#type-gframework-testing-fuzzing-fuzzrandom}

`public sealed class FuzzRandom`

基于 SplitMix64 播种的确定性 Xoshiro256** 伪随机数生成器， 确保同一 64 位种子在任意操作系统与 .NET 版本下产出完全一致的模糊测试动作序列。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FuzzRandom(ulong seed)` | 使用 64 位无符号种子初始化确定性随机数流。 |
| 属性 | `ulong Seed { get; }` | 获取初始化此随机数流时使用的原始种子。 |
| 方法 | `bool NextBool(double probability)` | 以指定概率返回 `true`。 返回：伯努利采样结果。 |
| 方法 | `double NextDouble()` | 生成 `[0.0, 1.0)` 范围内的双精度浮点数。 返回：均匀分布的双精度浮点数。 |
| 方法 | `int NextInt(int maxExclusive)` | 生成 `[0, maxExclusive)` 范围内的非负整数。 返回：均匀分布的整数。 |
| 方法 | `int NextInt(int minInclusive, int maxExclusive)` | 生成 `[minInclusive, maxExclusive)` 范围内的整数。 返回：均匀分布的整数。 |
| 方法 | `T Pick<T>(IReadOnlyList<T> items)` | 从非空候选集合中等概率随机挑选一项。 返回：选中的元素。 |
| 方法 | `ulong NextUInt64()` | 生成下一个 64 位无符号随机整数。 返回：均匀分布的 64 位无符号整数。 |

### `FuzzReproLog<TAction>` {#type-gframework-testing-fuzzing-fuzzreprolog-1}

`public sealed class FuzzReproLog<TAction>`

记录单次模糊测试执行的完整种子、动作轨迹、不变量违例与未处理异常， 支持生成确定性的纯文本与零反射 JSON 复现日志以便在 CI 中精确回放缺陷。

> 初始化一条模糊测试复现日志。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FuzzReproLog(ulong seed, IReadOnlyList<FuzzStepRecord<TAction>> steps, IReadOnlyList<InvariantViolation> violations, Exception? unhandledException, DateTimeOffset startedAtUtc, TimeSpan elapsed)` | 记录单次模糊测试执行的完整种子、动作轨迹、不变量违例与未处理异常， 支持生成确定性的纯文本与零反射 JSON 复现日志以便在 CI 中精确回放缺陷。 |
| 属性 | `bool Passed { get; }` | 获取本次模糊测试是否通过（无不变量违例且无未处理异常）。 |
| 属性 | `DateTimeOffset StartedAtUtc { get; }` | 获取运行起始 UTC 时间戳。 |
| 属性 | `Exception? UnhandledException { get; }` | 获取执行过程中捕获的未处理异常；无异常时为 `null`。 |
| 属性 | `IReadOnlyList<FuzzStepRecord<TAction>> Steps { get; }` | 获取按执行顺序排列的动作轨迹列表。 |
| 属性 | `IReadOnlyList<InvariantViolation> Violations { get; }` | 获取捕获到的全部不变量违例。 |
| 属性 | `TimeSpan Elapsed { get; }` | 获取运行总耗时。 |
| 属性 | `ulong Seed { get; }` | 获取本次运行的 64 位种子。 |
| 方法 | `string ToJson(bool indented)` | 将复现日志序列化为确定性、零反射（NativeAOT 兼容）的 JSON 字符串。 返回：JSON 字符串。 |
| 方法 | `string ToSummaryString(int tailSteps)` | 生成简洁的人类可读复现摘要（包含种子、失败点与尾部动作回放窗口）。 返回：多行纯文本摘要。 |

### `FuzzStepRecord<TAction>` {#type-gframework-testing-fuzzing-fuzzsteprecord-1}

`public sealed class FuzzStepRecord<TAction>`

记录模糊测试中单步执行的动作及其可读描述，用于构造可回放的失败复现日志。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FuzzStepRecord(int StepIndex, TAction Action, string Description)` | 记录模糊测试中单步执行的动作及其可读描述，用于构造可回放的失败复现日志。 |
| 属性 | `int StepIndex { get; init; }` | 从 1 开始的步骤编号。 |
| 属性 | `string Description { get; init; }` | 经格式化后的动作文本描述。 |
| 属性 | `TAction Action { get; init; }` | 本次执行的动作实例。 |

### `IInvariantOracle<TState>` {#type-gframework-testing-fuzzing-iinvariantoracle-1}

`public interface IInvariantOracle<TState>`

定义模糊测试状态不变量预言机契约：在每个状态转换前后校验核心游戏规则是否保持成立。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `string Name { get; }` | 获取用于报告与复现日志的预言机唯一名称。 |
| 方法 | `InvariantViolation? Evaluate(TState state, int stepIndex)` | 检查当前状态是否满足不变量；满足返回 `null`，违例返回结构化违例描述。 返回：违例信息，或 `null`。 |

### `InvariantViolation` {#type-gframework-testing-fuzzing-invariantviolation}

`public sealed class InvariantViolation`

描述模糊测试期间某个不变量预言机（`IInvariantOracle<T>`）捕获到的一条违例记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InvariantViolation(string OracleName, int StepIndex, string Message, string? Detail)` | 描述模糊测试期间某个不变量预言机（`IInvariantOracle<T>`）捕获到的一条违例记录。 |
| 属性 | `int StepIndex { get; init; }` | 检测到违例时的步骤编号（0 表示初始状态检查，1..N 表示对应动作执行之后）。 |
| 属性 | `string Message { get; init; }` | 人类可读的违例原因说明。 |
| 属性 | `string OracleName { get; init; }` | 触发违例的预言机名称。 |
| 属性 | `string? Detail { get; init; }` | 可选的补充状态摘要或诊断上下文。 |

### `MonkeyFuzzOptions` {#type-gframework-testing-fuzzing-monkeyfuzzoptions}

`public sealed class MonkeyFuzzOptions`

配置 `MonkeyFuzzRunner<T1, T2>` 的单次模糊测试执行参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MonkeyFuzzOptions()` | — |
| 属性 | `bool CatchActionExceptions { get; init; }` | 获取或设置是否捕获应用动作时抛出的异常并写入复现日志（默认 `true`）。 |
| 属性 | `bool CheckInvariantsBeforeFirstStep { get; init; }` | 获取或设置在执行第一步动作前是否先验证初始状态不变量（默认 `true`）。 |
| 属性 | `bool StopOnFirstViolation { get; init; }` | 获取或设置首次检测到不变量违例时是否立即终止本轮执行（默认 `true`）。 |
| 属性 | `int MaxSteps { get; init; }` | 获取或设置最大执行步数（默认 500，必须大于等于 0）。 |
| 属性 | `ulong Seed { get; init; }` | 获取或设置 64 位确定性随机种子（默认 1）。 |

### `MonkeyFuzzResult<TState, TAction>` {#type-gframework-testing-fuzzing-monkeyfuzzresult-2}

`public sealed class MonkeyFuzzResult<TState, TAction>`

表示一次模糊测试执行（`MonkeyFuzzRunner<T1, T2>.Run(MonkeyFuzzOptions, CancellationToken)`）的完整结果快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MonkeyFuzzResult(ulong Seed, int ExecutedSteps, TState FinalState, FuzzReproLog<TAction> ReproLog)` | 表示一次模糊测试执行（`MonkeyFuzzRunner<T1, T2>.Run(MonkeyFuzzOptions, CancellationToken)`）的完整结果快照。 |
| 属性 | `bool Passed { get; }` | 获取本次运行是否完全通过所有不变量检查且未发生未处理异常。 |
| 属性 | `Exception? UnhandledException { get; }` | 获取捕获到的未处理异常（如有）。 |
| 属性 | `FuzzReproLog<TAction> ReproLog { get; init; }` | 包含完整轨迹、违例与异常的复现日志。 |
| 属性 | `int ExecutedSteps { get; init; }` | 实际执行的动作步数。 |
| 属性 | `IReadOnlyList<InvariantViolation> Violations { get; }` | 获取捕获到的全部不变量违例集合。 |
| 属性 | `TState FinalState { get; init; }` | 停止时的最终状态实例。 |
| 属性 | `ulong Seed { get; init; }` | 本次运行使用的 64 位种子。 |

### `MonkeyFuzzRunner<TState, TAction>` {#type-gframework-testing-fuzzing-monkeyfuzzrunner-2}

`public sealed class MonkeyFuzzRunner<TState, TAction>`

通用的确定性播种猴子模糊测试驱动器： 按确定性随机流反复挑选并施加动作，每步校验全部 `IInvariantOracle<T>` 不变量， 并在发现违例或异常时生成可回放的 `FuzzReproLog<T>`。

> 使用状态工厂、动作选择器、状态步进器与不变量预言机集合初始化模糊测试运行器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MonkeyFuzzRunner(Func<ulong, TState> stateFactory, Func<TState, FuzzRandom, TAction> actionSelector, Action<TState, TAction> applyAction, IEnumerable<IInvariantOracle<TState>>? oracles, Func<TAction, string>? actionFormatter)` | 使用总能产出有效动作的简化动作选择器初始化模糊测试运行器。 |
| 构造函数 | `MonkeyFuzzRunner(Func<ulong, TState> stateFactory, Func<TState, FuzzRandom, ValueTuple<bool, TAction>> actionSelector, Action<TState, TAction> applyAction, IEnumerable<IInvariantOracle<TState>>? oracles, Func<TAction, string>? actionFormatter)` | 通用的确定性播种猴子模糊测试驱动器： 按确定性随机流反复挑选并施加动作，每步校验全部 `IInvariantOracle<T>` 不变量， 并在发现违例或异常时生成可回放的 `FuzzReproLog<T>`。 |
| 方法 | `IReadOnlyList<MonkeyFuzzResult<TState, TAction>> RunSeeds(IEnumerable<ulong> seeds, MonkeyFuzzOptions? baseOptions, CancellationToken cancellationToken)` | 对一组种子依次执行模糊测试并按相同顺序返回结果列表。 返回：与种子序列一一对应的结果列表。 |
| 方法 | `MonkeyFuzzResult<TState, TAction> Run(MonkeyFuzzOptions? options, CancellationToken cancellationToken)` | 以给定配置执行单次确定性模糊测试并返回完整结果与复现日志。 返回：包含最终状态、违例与复现日志的执行结果。 |

## `GFramework.Testing.Settings` {#ns-gframework-testing-settings}

### `InMemorySettingsRepository` {#type-gframework-testing-settings-inmemorysettingsrepository}

`public sealed class InMemorySettingsRepository`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemorySettingsRepository()` | — |
| 属性 | `bool RequireRegisteredTypesOnLoadAll { get; set; }` | — |
| 属性 | `Func<string, Exception?>? FaultOnDelete { get; set; }` | — |
| 属性 | `Func<string, Exception?>? FaultOnLoad { get; set; }` | — |
| 属性 | `Func<string, Exception?>? FaultOnSave { get; set; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `int DeleteCount { get; }` | — |
| 属性 | `int LoadCount { get; }` | — |
| 属性 | `int SaveCount { get; }` | — |
| 属性 | `IReadOnlyDictionary<string, Type> RegisteredTypes { get; }` | — |
| 方法 | `bool TryGet<T>(IDataLocation location, out T data)` | — |
| 方法 | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | — |
| 方法 | `void RegisterDataType(IDataLocation location, Type type)` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | — |
| 方法 | `void Seed(IDataLocation location, IData data)` | — |

## `GFramework.Testing.Simulation` {#ns-gframework-testing-simulation}

### `PercentileSummary` {#type-gframework-testing-simulation-percentilesummary}

`public sealed class PercentileSummary`

一组连续指标样本的百分位与分布统计摘要（线性插值分位数）， 用于蒙特卡洛仿真队列中对得分、回合数、存活时长等核心指标进行定量回归评估。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PercentileSummary(int Count, double Min, double P10, double P25, double P50, double P75, double P90, double P95, double P99, double Max, double Mean, double StandardDeviation)` | 一组连续指标样本的百分位与分布统计摘要（线性插值分位数）， 用于蒙特卡洛仿真队列中对得分、回合数、存活时长等核心指标进行定量回归评估。 |
| 属性 | `double Max { get; init; }` | 最大值。 |
| 属性 | `double Mean { get; init; }` | 算术平均值。 |
| 属性 | `double Min { get; init; }` | 最小值。 |
| 属性 | `double P10 { get; init; }` | 第 10 百分位数。 |
| 属性 | `double P25 { get; init; }` | 第 25 百分位数。 |
| 属性 | `double P50 { get; init; }` | 中位数（第 50 百分位数）。 |
| 属性 | `double P75 { get; init; }` | 第 75 百分位数。 |
| 属性 | `double P90 { get; init; }` | 第 90 百分位数。 |
| 属性 | `double P95 { get; init; }` | 第 95 百分位数。 |
| 属性 | `double P99 { get; init; }` | 第 99 百分位数。 |
| 属性 | `double StandardDeviation { get; init; }` | 总体标准差。 |
| 属性 | `int Count { get; init; }` | 参与统计的有限样本数。 |
| 属性 | `PercentileSummary Empty { get; }` | 表示空样本集的零值统计摘要。 |
| 方法 | `double InterpolatePercentile(double[] sortedValues, double percentile)` | 在已升序排列的非空数组上按线性插值法计算指定分位点（`p ∈ [0, 1]`）。 返回：插值后的分位数值。 |
| 方法 | `PercentileSummary Compute(IEnumerable<double> samples)` | 从样本集合计算确定性百分位与均值/标准差摘要（自动忽略非有限值）。 返回：计算完成的 `PercentileSummary`；无有效样本时返回 `PercentileSummary.Empty`。 |

### `SimulationCohortReport<TScenario, TResult>` {#type-gframework-testing-simulation-simulationcohortreport-2}

`public sealed class SimulationCohortReport<TScenario, TResult>`

单个仿真场景队列的汇总报告，包含胜率、健康区间达标判定、得分与耗时百分位及确定性顺序的结果列表。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationCohortReport(TScenario Scenario, string ScenarioName, int TotalRuns, int WinCount, double WinRate, SimulationWinBand? WinBand, bool IsWithinWinBand, PercentileSummary ScorePercentiles, PercentileSummary DurationPercentiles, IReadOnlyList<TResult> Results)` | 单个仿真场景队列的汇总报告，包含胜率、健康区间达标判定、得分与耗时百分位及确定性顺序的结果列表。 |
| 属性 | `bool IsWithinWinBand { get; init; }` | 胜率是否满足健康区间要求（无区间限制时始终为 `true`）。 |
| 属性 | `double WinRate { get; init; }` | 胜率（`[0, 1]`）。 |
| 属性 | `int TotalRuns { get; init; }` | 总运行次数。 |
| 属性 | `int WinCount { get; init; }` | 胜利/达标次数。 |
| 属性 | `IReadOnlyList<TResult> Results { get; init; }` | 按确定性轮次索引排列的全部原始结果。 |
| 属性 | `PercentileSummary DurationPercentiles { get; init; }` | 时长/回合指标百分位摘要。 |
| 属性 | `PercentileSummary ScorePercentiles { get; init; }` | 得分指标百分位摘要。 |
| 属性 | `SimulationWinBand? WinBand { get; init; }` | 应用于本队列的胜率健康区间（如有）。 |
| 属性 | `string ScenarioName { get; init; }` | 场景可读名称。 |
| 属性 | `TScenario Scenario { get; init; }` | 场景定义实例。 |

### `SimulationDimensionSummary` {#type-gframework-testing-simulation-simulationdimensionsummary}

`public sealed class SimulationDimensionSummary`

按指定业务维度（例如阵营、难度、地图或构筑流派）聚合后的蒙特卡洛仿真统计摘要， 包含总对局数、胜率、得分与耗时分位数（P10/P50/P90）、异常局计数及自定义数值指标均值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationDimensionSummary(string DimensionKey, int TotalRuns, int WinCount, double WinRate, PercentileSummary ScorePercentiles, PercentileSummary DurationPercentiles, int AnomalyCount, IReadOnlyDictionary<string, double> CustomMetricMeans)` | 按指定业务维度（例如阵营、难度、地图或构筑流派）聚合后的蒙特卡洛仿真统计摘要， 包含总对局数、胜率、得分与耗时分位数（P10/P50/P90）、异常局计数及自定义数值指标均值。 |
| 属性 | `double P10 { get; }` | 获取本维度主评分的第 10 百分位数（P10）。 |
| 属性 | `double P50 { get; }` | 获取本维度主评分的中位数（P50）。 |
| 属性 | `double P90 { get; }` | 获取本维度主评分的第 90 百分位数（P90）。 |
| 属性 | `double WinRate { get; init; }` | 本维度胜率（`[0, 1]`；总对局数为 `0` 时为 `0`）。 |
| 属性 | `int AnomalyCount { get; init; }` | 命中异常判定谓词的仿真局数。 |
| 属性 | `int TotalRuns { get; init; }` | 落入本维度的总仿真局数。 |
| 属性 | `int WinCount { get; init; }` | 本维度内的胜利/达标局数。 |
| 属性 | `IReadOnlyDictionary<string, double> CustomMetricMeans { get; init; }` | 按指标名映射的有限值算术平均结果。 |
| 属性 | `PercentileSummary DurationPercentiles { get; init; }` | 本维度全部样本聚合后的时长/回合数百分位统计摘要。 |
| 属性 | `PercentileSummary ScorePercentiles { get; init; }` | 本维度全部样本聚合后的主评分百分位统计摘要。 |
| 属性 | `string DimensionKey { get; init; }` | 维度分组键值。 |

### `SimulationMatrixOptions` {#type-gframework-testing-simulation-simulationmatrixoptions}

`public sealed class SimulationMatrixOptions`

配置 `SimulationMatrixRunner<T1, T2>` 的并发度、队列规模与默认胜率健康区间。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationMatrixOptions()` | — |
| 属性 | `int MaxDegreeOfParallelism { get; init; }` | 获取或设置并行执行上限（默认等于逻辑 CPU 核心数，至少为 1）。 |
| 属性 | `int RunsPerScenario { get; init; }` | 获取或设置每个场景的蒙特卡洛仿真运行次数（默认 100，必须大于 0）。 |
| 属性 | `SimulationWinBand? DefaultWinBand { get; init; }` | 获取或设置默认胜率健康区间（可选；可在场景级别覆盖）。 |
| 属性 | `ulong BaseSeed { get; init; }` | 获取或设置用于为各场景与轮次派生确定性种子的 64 位基种子（默认 1）。 |
| 方法 | `ulong DeriveSeed(ulong baseSeed, int scenarioIndex, int runIndex)` | 根据基种子、场景索引与轮次索引派生无碰撞的确定性 64 位种子（SplitMix64 混合）。 返回：派生后的 64 位种子。 |

### `SimulationMatrixReport<TScenario, TResult>` {#type-gframework-testing-simulation-simulationmatrixreport-2}

`public sealed class SimulationMatrixReport<TScenario, TResult>`

多场景并行蒙特卡洛仿真矩阵的整体报告，支持输出 Markdown 表格与零反射 JSON 产物。

> 初始化仿真矩阵报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationMatrixReport(IReadOnlyList<SimulationCohortReport<TScenario, TResult>> cohorts, ulong baseSeed, TimeSpan elapsed)` | 多场景并行蒙特卡洛仿真矩阵的整体报告，支持输出 Markdown 表格与零反射 JSON 产物。 |
| 属性 | `bool AllWithinWinBand { get; }` | 获取所有场景队列是否均满足各自的胜率健康区间约束。 |
| 属性 | `IReadOnlyList<SimulationCohortReport<TScenario, TResult>> Cohorts { get; }` | 获取各场景队列的统计报告列表。 |
| 属性 | `TimeSpan Elapsed { get; }` | 获取整个仿真矩阵的总耗时。 |
| 属性 | `ulong BaseSeed { get; }` | 获取本次矩阵执行使用的 64 位基种子。 |
| 方法 | `string ToJson(bool indented)` | 将矩阵统计摘要序列化为确定性、零反射（NativeAOT 兼容）的 JSON 字符串。 返回：JSON 字符串。 |
| 方法 | `string ToMarkdownSummary()` | 将各队列胜率、区间状态及核心分位数格式化为 Markdown 表格摘要。 返回：Markdown 文本。 |

### `SimulationMatrixReportFormatter` {#type-gframework-testing-simulation-simulationmatrixreportformatter}

`public static class SimulationMatrixReportFormatter`

面向 `SimulationMatrixReport<T1, T2>` 的维度聚合与平衡报告渲染工具： 支持按场景或单局结果维度分组统计胜率、P10/P50/P90 分位数、异常计数与自定义指标均值， 并输出确定性的 Markdown 表格与零反射 `Utf8JsonWriter` JSON 报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<SimulationDimensionSummary> GroupBy<TScenario, TResult>(SimulationMatrixReport<TScenario, TResult> report, Func<TScenario, string> dimensionKeySelector, Func<TResult, SimulationRunMetrics> metricsExtractor, Func<TResult, bool>? anomalyPredicate, IReadOnlyDictionary<string, Func<TResult, double>>? customMetricExtractors)` | 按场景级维度键聚合仿真矩阵报告中的所有单局结果，生成按维度键字典序排列的 `SimulationDimensionSummary` 列表。 返回：按维度键 `StringComparer.Ordinal` 排序的聚合摘要只读列表。 |
| 方法 | `IReadOnlyList<SimulationDimensionSummary> GroupBy<TScenario, TResult>(SimulationMatrixReport<TScenario, TResult> report, Func<TScenario, TResult, string> dimensionKeySelector, Func<TResult, SimulationRunMetrics> metricsExtractor, Func<TResult, bool>? anomalyPredicate, IReadOnlyDictionary<string, Func<TResult, double>>? customMetricExtractors)` | 按场景与单局结果联合维度键聚合仿真矩阵报告中的所有单局结果，生成按维度键字典序排列的 `SimulationDimensionSummary` 列表。 返回：按维度键 `StringComparer.Ordinal` 排序的聚合摘要只读列表。 |
| 方法 | `string RenderJson(IReadOnlyList<SimulationDimensionSummary> summaries, string dimensionName, bool indented)` | 使用零反射 `Utf8JsonWriter` 将维度聚合摘要序列化为确定性、NativeAOT 兼容的 JSON 报告。 返回：UTF-8 编码解码后的 JSON 字符串。 |
| 方法 | `string RenderMarkdown(IReadOnlyList<SimulationDimensionSummary> summaries, string dimensionHeader, string? title)` | 将维度聚合摘要列表渲染为确定性的 GitHub Flavored Markdown 表格（自动包含全部自定义指标列）。 返回：格式化后的 Markdown 报告文本。 |

### `SimulationMatrixRunner<TScenario, TResult>` {#type-gframework-testing-simulation-simulationmatrixrunner-2}

`public sealed class SimulationMatrixRunner<TScenario, TResult>`

通用的并行蒙特卡洛仿真队列运行器： 对一组场景按确定性派生种子并发执行多轮模拟，并汇总胜率健康区间与百分位统计报告。

> 使用单轮执行委托、指标提取器与可选场景命名/胜率区间选择器初始化仿真矩阵运行器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationMatrixRunner(Func<TScenario, ulong, CancellationToken, TResult> executor, Func<TResult, SimulationRunMetrics> metricsExtractor, Func<TScenario, string>? scenarioNameSelector, Func<TScenario, SimulationWinBand?>? winBandSelector)` | 通用的并行蒙特卡洛仿真队列运行器： 对一组场景按确定性派生种子并发执行多轮模拟，并汇总胜率健康区间与百分位统计报告。 |
| 方法 | `SimulationMatrixReport<TScenario, TResult> Run(IEnumerable<TScenario> scenarios, SimulationMatrixOptions? options, CancellationToken cancellationToken)` | 对给定场景集合并行执行蒙特卡洛队列仿真并生成确定性顺序的矩阵报告。 返回：包含全部场景队列统计与胜率区间判定的矩阵报告。 |

### `SimulationRunMetrics` {#type-gframework-testing-simulation-simulationrunmetrics}

`public readonly struct SimulationRunMetrics`

从单次仿真结果中提取的标准化核心指标，供队列汇总计算胜率与百分位统计。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationRunMetrics(bool IsWin, double Score, double Duration)` | 从单次仿真结果中提取的标准化核心指标，供队列汇总计算胜率与百分位统计。 |
| 属性 | `bool IsWin { get; init; }` | 本轮仿真是否判定胜利/达标。 |
| 属性 | `double Duration { get; init; }` | 对局耗时、回合数或步数指标。 |
| 属性 | `double Score { get; init; }` | 主评分或资源结算指标。 |

### `SimulationWinBand` {#type-gframework-testing-simulation-simulationwinband}

`public sealed class SimulationWinBand`

描述单个仿真场景的可选胜率健康区间（Win-Band）与展示名称配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationWinBand(double? MinWinRate, double? MaxWinRate)` | 描述单个仿真场景的可选胜率健康区间（Win-Band）与展示名称配置。 |
| 属性 | `double? MaxWinRate { get; init; }` | 允许的最高胜率（`[0, 1]`）；为空表示不限制上界。 |
| 属性 | `double? MinWinRate { get; init; }` | 允许的最低胜率（`[0, 1]`）；为空表示不限制下界。 |
| 方法 | `bool Contains(double winRate)` | 判断给定胜率是否落在本区间内。 返回：落入区间返回 `true`。 |
| 方法 | `void Validate()` | 校验区间上下界的合法性。 |

## `GFramework.Testing.Storage` {#ns-gframework-testing-storage}

### `InMemoryStorage` {#type-gframework-testing-storage-inmemorystorage}

`public sealed class InMemoryStorage`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryStorage(ISerializer? serializer)` | — |
| 属性 | `Func<StorageFaultContext, Exception?>? FaultInjector { get; set; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `IReadOnlyList<StorageOperationRecord> Operations { get; }` | — |
| 方法 | `byte[]? TryGetRawBytes(string key)` | — |
| 方法 | `int GetOperationCount(StorageOperation operation)` | — |
| 方法 | `string? TryGetText(string key)` | — |
| 方法 | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | — |
| 方法 | `void ClearFaults()` | — |
| 方法 | `void ClearOperations()` | — |
| 方法 | `void FailAll(StorageOperation operation, Exception exception, string? keyFilter)` | — |
| 方法 | `void FailAll(StorageOperation operation, Func<StorageFaultContext, Exception> exceptionFactory, string? keyFilter)` | — |
| 方法 | `void FailNext(StorageOperation operation, Exception exception, string? keyFilter)` | — |
| 方法 | `void Reset()` | — |
| 方法 | `void SeedRawBytes(string key, byte[] bytes)` | — |
| 方法 | `void SeedText(string key, string text)` | — |

### `StorageFaultContext` {#type-gframework-testing-storage-storagefaultcontext}

`public readonly struct StorageFaultContext`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync)` | — |
| 属性 | `bool IsAsync { get; init; }` | — |
| 属性 | `StorageOperation Operation { get; init; }` | — |
| 属性 | `string Key { get; init; }` | — |

### `StorageOperation` {#type-gframework-testing-storage-storageoperation}

`public enum StorageOperation`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `CreateDirectory` | — |
| 字段 | `Delete` | — |
| 字段 | `DirectoryExists` | — |
| 字段 | `Exists` | — |
| 字段 | `ListDirectories` | — |
| 字段 | `ListFiles` | — |
| 字段 | `Read` | — |
| 字段 | `ReadSnapshot` | — |
| 字段 | `TryCreateSnapshot` | — |
| 字段 | `Write` | — |
| 字段 | `WriteSnapshot` | — |

### `StorageOperationRecord` {#type-gframework-testing-storage-storageoperationrecord}

`public readonly struct StorageOperationRecord`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted)` | — |
| 属性 | `bool Faulted { get; init; }` | — |
| 属性 | `bool IsAsync { get; init; }` | — |
| 属性 | `StorageOperation Operation { get; init; }` | — |
| 属性 | `string Key { get; init; }` | — |

## `GFramework.Testing.Time` {#ns-gframework-testing-time}

### `ManualTimeSource` {#type-gframework-testing-time-manualtimesource}

`public sealed class ManualTimeSource`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ManualTimeSource(DateTimeOffset? startUtc, TimeZoneInfo? localTimeZone, double? autoStepDelta)` | — |
| 属性 | `DateTime UtcNow { get; }` | 继承自基类或接口文档。 |
| 属性 | `double CurrentTime { get; }` | 继承自基类或接口文档。 |
| 属性 | `double DeltaTime { get; }` | 继承自基类或接口文档。 |
| 属性 | `double? AutoStepDelta { get; set; }` | — |
| 属性 | `int FrameCount { get; }` | — |
| 属性 | `long TimestampFrequency { get; }` | 继承自基类或接口文档。 |
| 属性 | `TimeZoneInfo LocalTimeZone { get; }` | 继承自基类或接口文档。 |
| 方法 | `DateTimeOffset GetUtcNow()` | 继承自基类或接口文档。 |
| 方法 | `ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)` | 继承自基类或接口文档。 |
| 方法 | `long GetTimestamp()` | 继承自基类或接口文档。 |
| 方法 | `void Advance(double seconds)` | — |
| 方法 | `void Advance(TimeSpan duration)` | — |
| 方法 | `void Reset(DateTimeOffset? startUtc)` | — |
| 方法 | `void StepFrames(int count, double dt)` | — |
| 方法 | `void StepFrames(int count, double dt, Action<int> onFrame)` | — |
| 方法 | `void Update()` | 继承自基类或接口文档。 |
| 字段 | `static readonly DateTimeOffset DefaultStartUtc` | — |
