# GFramework.Analyzers

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 C# 与 Godot 游戏项目提供可配置的编译期 Roslyn 静态分析器，覆盖单文件/多文件 `partial` 类型规模、分层命名空间依赖边界、组合根依赖注入约束以及资源租约/订阅/同步上下文安全检查。

`GeWuYou.GFramework.Analyzers` 是纯编译期分析器包（`PrivateAssets="all"`），不包含运行时程序集，也不引入额外的运行时传递依赖。所有框架与引擎符号均在编译期动态探测，因此可独立接入不同版本的 GFramework 或纯 C# 项目。

### 规则速查

| 诊断 ID | 分类 | 默认级别 | 说明 |
| --- | --- | --- | --- |
| `GF_Size_001` | `GFramework.Size` | `Warning` | 单文件超过 `gframework_size.max_file_lines` 限制 |
| `GF_Size_002` | `GFramework.Size` | `Warning` | 多文件 `partial` 类型超过 `max_partial_type_lines` / `max_partial_files` 限制 |
| `GF_Size_004` | `GFramework.Size` | `Warning` | 按类型核对源文件清单 |
| `GF_Size_003` | `GFramework.Size` | `Warning` | 禁止无语义机械编号拆分文件名（如 `*.Part1.cs`、`*_part2.cs`） |
| `GF_Arch_001` | `GFramework.Architecture` | `Error` | 源码引用了当前层 `gframework_arch.forbidden_namespaces` 禁止的命名空间 |
| `GF_Arch_002` | `GFramework.Architecture` | `Warning` | 组合根之外访问 `IArchitecture.Services` 或注入/解析服务容器 |
| `GF_Life_001` | `GFramework.Lifecycle` | `Error` | 丢弃或未捕获即解引用 `IResourceManager.Acquire*` / `IResourceHandle<T>.Retain` |
| `GF_Life_002` | `GFramework.Lifecycle` | `Warning` | 丢弃 `IEventBus.Subscribe*`、`IEvent.Register`、`IReadonlyBindableProperty<T>.Register*` 或 `IPauseStackManager.PauseScope` / `Push` 返回句柄 |
| `GF_Life_003` | `GFramework.Lifecycle` | `Warning` | 在 `Godot.Node`、`SceneBehaviorBase<T>`、`IGodotUiLifecycle`、`GodotUiView`、`IAsyncArchitectureHost` 或启用同步上下文约束的文件中调用 `ConfigureAwait(false)` |
| `GF_Godot_001` | `GFramework.Godot` | `Warning` | 在 `Godot.Control` 上直接调用 `SetAnchorsPreset`（推荐改用 `SetAnchorsAndOffsetsPreset`） |
| `GF_Godot_002` | `GFramework.Godot` | `Warning` | 已生成 `InputActions` 时在 Godot 输入 API 或已配置辅助方法中硬编码输入动作字符串字面量 |
| `GF_Godot_003` | `GFramework.Godot` | `Disabled`（可选启用） | 拦截 `Godot.Control.AddTheme*Override` 内联主题覆写，引导改用共享 `Theme` / `theme_type_variation` |
| `GF_Godot_004` | `GFramework.Godot` | `Disabled`（可选启用） | 拦截 `Godot.Node._Process` / `_PhysicsProcess` / `_Input` / `_UnhandledInput` 与 `CanvasItem._Draw` 热路径中的集合、`Godot.Collections.*`、`StringBuilder`、数组与 LINQ 堆分配 |
| `GF_Reflect_001` | `GFramework.Reflection` | `Warning` | 在启用 `gframework_reflection.forbid_reflection = true` 的文件中禁止运行时反射、`dynamic`、表达式树编译与反射式 `System.Text.Json` |
| `GF_Det_001` | `GFramework.Determinism` | `Disabled`（可选启用） | 拦截启用范围内的 `System.Random`、`DateTime.Now`/`UtcNow`、`DateTimeOffset.Now`/`UtcNow`、`TimeProvider.System`、`Guid.NewGuid`/`CreateVersion7`、`RandomNumberGenerator`、`Environment.TickCount`/`TickCount64`、`Stopwatch` 及 Godot `GD.Rand*` / `Godot.RandomNumberGenerator` / `Godot.Time`（需通过 `.editorconfig` 路径段或预设限定范围） |
| `GF_Config_001` | `GFramework.Configuration` | `Warning` | `.editorconfig` 中的 `gframework_size.*`、`gframework_arch.*`、`gframework_godot.*` 或 `gframework_reflection.*` 取值非法 |

### 内置 Roslyn CodeFix 快速修复

包内直接随分析器提供 5 个零运行时依赖的 `CodeFixProvider`：

| 诊断 ID | 快速修复行为 |
| --- | --- |
| `GF_Godot_001` | 将 `SetAnchorsPreset(...)` 重写为 `SetAnchorsAndOffsetsPreset(...)`（自动移除不兼容的旧 `keepOffsets` 布尔实参） |
| `GF_Godot_002` | 将硬编码输入动作字符串字面量替换为生成的 `InputActions.<Constant>` |
| `GF_Life_002` | 提供显式丢弃（`_ = ...;`）或捕获到局部不冲突变量（`var handle = ...;`）两种修复动作 |
| `GF_Life_003` | 移除 `.ConfigureAwait(false)` / `.ConfigureAwait(ConfigureAwaitOptions.None)`，或对含其他标志位的调用补齐 `ConfigureAwaitOptions.ContinueOnCapturedContext` |
| `GF_Common_Class_001` | 为缺失 `partial` 的类、`record` 或 `record struct` 声明补充 `partial` 修饰符 |

### 按需启用的 `.globalconfig` 预设

包内通过 `buildTransitive/GeWuYou.GFramework.Analyzers.targets` 提供两套按需开启的全局预设（未配置 `GFrameworkAnalyzerPreset` 时不注入任何文件，与现有默认行为零冲突）：

- **`GodotStrict`**：面向 Godot .NET 宿主/表现层工程，将核心架构与生命周期规则提升为 `error`，并启用全部 `GF_Godot_001..004` 守卫。
- **`CoreAot`**：面向纯 C# / NativeAOT / 模拟核心库，开启 `gframework_reflection.forbid_reflection = true`（`GF_Reflect_001` 设为 `error`）、启用 `GF_Det_001`（`warning`）并强化架构与生命周期守卫。

```xml
<PropertyGroup>
  <!-- 可选值：GodotStrict、CoreAot，或分号组合 GodotStrict;CoreAot -->
  <GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

`GF_Size_001` 检查单个文件，`GF_Size_002` 检查同一类型的全部手写声明。要在构建中阻止超限，请分别将两项设为 `error`。只配置 `max_file_lines` 时，聚合行数沿用这个值。升级后原来通过的多文件类型可能收到新诊断。显式设置任一分部选项后按该组设置执行，例如仅设 `max_partial_files = 1` 可以限制每个类型只有一份手写源文件，仍允许生成器添加代码。显式的 `0` 或 `none` 关闭对应限制。

跨目录声明会分别应用各目录的限制与计数方式，宽松目录中的同名主文件不能覆盖其他目录的约束。生成代码不参与计数。文件和行数上限只是保护措施。代码有独立的状态、更新或重置周期时，应提取独立类型，让调用者通过明确的操作修改状态。

### 最小配置示例（`.editorconfig`）

```ini
[src/**.cs]
gframework_size.max_file_lines = 500
gframework_size.max_partial_type_lines = 1500
gframework_size.max_partial_files = 8
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*
gframework_reflection.forbid_reflection = true
dotnet_diagnostic.GF_Size_001.severity = error
dotnet_diagnostic.GF_Size_002.severity = error
dotnet_diagnostic.GF_Reflect_001.severity = error

[tests/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
gframework_reflection.forbid_reflection = false
```

[查看完整文档](https://gewuyou.github.io/GFramework/zh-CN/analyzers/)

## English

Configurable compile-time Roslyn analyzers for C# and Godot projects covering single-file and multi-file `partial` type size budgets, namespace layer boundaries, composition-root discipline, and GFramework lifecycle/synchronization-context safety.

`GeWuYou.GFramework.Analyzers` is a pure build-time analyzer and code-fix package (`PrivateAssets="all"`) with no runtime payload and no transitive runtime dependencies. Framework and engine symbols are discovered dynamically from the compilation, so it can be adopted independently across GFramework versions or standalone C# projects.

Built-in Roslyn `CodeFixProvider`s cover `GF_Godot_001`, `GF_Godot_002`, `GF_Life_002`, `GF_Life_003`, and `GF_Common_Class_001`. Opt-in `.globalconfig` presets (`GodotStrict` and `CoreAot`) can be enabled via `<GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>` or `<GFrameworkAnalyzerPreset>CoreAot</GFrameworkAnalyzerPreset>` without affecting zero-config defaults.

`GF_Size_001` checks each file. `GF_Size_002` checks the combined handwritten declarations of a type. Set both severities to `error` to block builds. When only `max_file_lines` is configured, the aggregate line limit inherits that value. Existing multi-file types may therefore receive new diagnostics on upgrade. Setting either partial option selects the explicit aggregate policy. For example, setting only `max_partial_files = 1` allows one handwritten file plus generated code. An explicit `0` or `none` disables the corresponding limit.

Each directory's limits and counting mode apply to the whole type. A permissive primary file cannot hide violations in another directory. Generated code is excluded. Treat these limits as safeguards. When a feature owns separate state or has its own update or reset cycle, extract a focused type with explicit operations.

[Read the guide](https://gewuyou.github.io/GFramework/analyzers/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Analyzers
```

## 按类型冻结文件清单

在项目目录创建 `GFramework.Partials.txt`，在项目文件中添加
`<ItemGroup><AdditionalFiles Include="GFramework.Partials.txt" /></ItemGroup>`。
每行用 CLR 元数据名和相对清单目录的源文件路径登记一个声明文件，例如

```text
Example.Session|Session.cs
Example.Session|Logic/Session.Input.cs
```

路径区分大小写，接受两种斜杠，禁止上级目录。空行和以 # 开头的注释行会跳过。
规则忽略生成代码，检查新增、删除、替换、重复及空清单。删除某个部分后同步删除对应行。
在项目文件中将 GF_Size_004 加入 WarningsAsErrors 可阻断构建。
CI 应对比主线清单，防止在新增文件时同步放宽限制。未提供清单时不检查。

生成文件沿用规模规则的识别方式，包括 `.g.cs`、自动生成文件头和 `generated_code = true`。
若第三方生成器输出普通文件名且没有生成标记，请为对应输出目录配置
`generated_code = true`，避免把生成声明计入清单。不要将手写源文件目录标为生成目录。
