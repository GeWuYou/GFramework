# GeWuYou.GFramework.Core.SourceGenerators

[简体中文](#简体中文) · [English](#english)

## 简体中文

在编译期为游戏项目消除高频枚举反射与手写优先级样板，提供零分配枚举辅助与 `partial` 类型优先级生成。

- **枚举扩展生成**：生成 `IsXxx`、`IsIn` 以及按需开启的零分配 `ToStringFast` / `TryParseFast` / `IsDefinedFast` / `GetValues`。
- **优先级属性生成**：通过 `[Priority]` 为 `partial` 类型实现 `IPrioritized`。

本包为纯编译期增量生成器（零运行时 DLL），通过 `RegisterPostInitializationOutput` 自动注入 `internal` 编译期特性定义；使用 `[Priority]` 时需在项目中通过 `GeWuYou.GFramework.Core` 或 `GeWuYou.GFramework.Core.Abstractions` 引入 `IPrioritized`。

[源码生成器参考](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [枚举生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/enum-generator.html) · [优先级生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/priority-generator.html)

## English

Eliminate reflection-heavy enum helpers and repetitive priority boilerplate at compile time with Roslyn incremental source generation.

- **Enum extensions**: generates `IsXxx`, `IsIn`, plus opt-in zero-allocation `ToStringFast`, `TryParseFast`, `IsDefinedFast`, and `GetValues`.
- **Priority properties**: generates `IPrioritized` implementations for `partial` types annotated with `[Priority]`.

Pure build-time incremental generator package with zero runtime DLLs; its `internal` compile-time attributes are emitted automatically via `RegisterPostInitializationOutput`. Projects using `[Priority]` need `IPrioritized` from `GeWuYou.GFramework.Core` or `GeWuYou.GFramework.Core.Abstractions`.

[Source Generators Reference](https://gewuyou.github.io/GFramework/source-generators/) · [Enum Generator](https://gewuyou.github.io/GFramework/source-generators/enum-generator.html) · [Priority Generator](https://gewuyou.github.io/GFramework/source-generators/priority-generator.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Core.SourceGenerators
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Core.SourceGenerators.Abstractions.Bases;
using GFramework.Core.SourceGenerators.Abstractions.Enums;

[GenerateEnumExtensions(GenerateFastHelpers = true)]
public enum GamePhase { Boot, Playing, Paused }

[Priority(10)]
public partial class CombatSystem { }
// Generates GamePhaseExtensions (IsPlaying, ToStringFast, TryParseFast, ...)
// and CombatSystem : IPrioritized { public int Priority => 10; }.
```
