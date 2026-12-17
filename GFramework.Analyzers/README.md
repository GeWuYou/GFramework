# GFramework.Analyzers

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 C# 与 Godot 游戏项目提供可配置的编译期 Roslyn 静态分析器，覆盖单文件/多文件 `partial` 类型规模、分层命名空间依赖边界、组合根依赖注入约束以及资源租约/订阅/同步上下文安全检查。

`GeWuYou.GFramework.Analyzers` 是纯编译期分析器包（`PrivateAssets="all"`），不包含运行时程序集，也不引入额外的运行时传递依赖。所有框架与引擎符号均在编译期动态探测，因此可独立接入不同版本的 GFramework（如 1.2.x / 1.3.x / 1.4.x）或纯 C# 项目。

### 规则速查

| 诊断 ID | 分类 | 默认级别 | 说明 |
| --- | --- | --- | --- |
| `GF_Size_001` | `GFramework.Size` | `Warning` | 单文件超过 `gframework_size.max_file_lines` 限制 |
| `GF_Size_002` | `GFramework.Size` | `Warning` | 多文件 `partial` 类型超过 `max_partial_type_lines` / `max_partial_files` 限制 |
| `GF_Size_003` | `GFramework.Size` | `Warning` | 禁止无语义机械编号拆分文件名（如 `*.Part1.cs`、`*_part2.cs`） |
| `GF_Arch_001` | `GFramework.Architecture` | `Error` | 源码引用了当前层 `gframework_arch.forbidden_namespaces` 禁止的命名空间 |
| `GF_Arch_002` | `GFramework.Architecture` | `Warning` | 组合根之外访问 `IArchitecture.Services` 或注入/解析服务容器 |
| `GF_Life_001` | `GFramework.Lifecycle` | `Error` | 丢弃或未捕获即解引用 `IResourceManager.Acquire*` / `IResourceHandle<T>.Retain` |
| `GF_Life_002` | `GFramework.Lifecycle` | `Warning` | 丢弃 `IEventBus.Subscribe*` 或 `IPauseStackManager.PauseScope` / `Push` 返回句柄 |
| `GF_Life_003` | `GFramework.Lifecycle` | `Warning` | 在 `Godot.Node`、`SceneBehaviorBase<T>`、`IGodotUiLifecycle`、`GodotUiView`、`IAsyncArchitectureHost` 或启用同步上下文约束的文件中调用 `ConfigureAwait(false)` |
| `GF_Godot_001` | `GFramework.Godot` | `Warning` | 在 `Godot.Control` 上直接调用 `SetAnchorsPreset`（推荐改用 `SetAnchorsAndOffsetsPreset`） |
| `GF_Godot_002` | `GFramework.Godot` | `Warning` | 已生成 `InputActions` 时在 Godot 输入 API 或已配置辅助方法中硬编码输入动作字符串字面量 |
| `GF_Reflect_001` | `GFramework.Reflection` | `Warning` | 在启用 `gframework_reflection.forbid_reflection = true` 的文件中禁止运行时反射、`dynamic`、表达式树编译与反射式 `System.Text.Json` |
| `GF_Config_001` | `GFramework.Configuration` | `Warning` | `.editorconfig` 中的 `gframework_size.*`、`gframework_arch.*`、`gframework_godot.*` 或 `gframework_reflection.*` 取值非法 |

### 最小配置示例（`.editorconfig`）

```ini
[src/**.cs]
gframework_size.max_file_lines = 500
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*
gframework_reflection.forbid_reflection = true
dotnet_diagnostic.GF_Size_001.severity = error
dotnet_diagnostic.GF_Reflect_001.severity = error

[tests/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
gframework_reflection.forbid_reflection = false
```

[查看完整文档](https://gewuyou.github.io/GFramework/zh-CN/analyzers/)

## English

Configurable compile-time Roslyn analyzers for C# and Godot projects covering single-file and multi-file `partial` type size budgets, namespace layer boundaries, composition-root discipline, and GFramework lifecycle/synchronization-context safety.

`GeWuYou.GFramework.Analyzers` is a pure build-time analyzer package (`PrivateAssets="all"`) with no runtime payload and no transitive runtime dependencies. Framework and engine symbols are discovered dynamically from the compilation, so it can be adopted independently across GFramework 1.2.x, 1.3.x, 1.4.x, or standalone C# projects.

[Read the guide](https://gewuyou.github.io/GFramework/analyzers/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Analyzers
```
