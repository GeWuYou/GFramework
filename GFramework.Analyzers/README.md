# GeWuYou.GFramework.Analyzers

[简体中文](#简体中文) · [English](#english)

## 简体中文

在编译期拦截 C# 与 Godot 游戏项目中最容易演变成重构灾难的坏味道：单文件/多文件 `partial` 膨胀、分层命名空间越界、组合根外滥用服务容器、忘记释放事件订阅或资源租约、在引擎主线程误用 `ConfigureAwait(false)`，以及热路径堆分配。

`GeWuYou.GFramework.Analyzers` 是纯编译期分析器与快速修复包（`PrivateAssets="all"`），零运行时程序集、零传递依赖，可独立用于任意 C# 或 Godot 项目，也随元包 `GeWuYou.GFramework.Godot.All` 一并提供。

- **规模与清单守卫**：`GF_Size_001`–`GF_Size_004` 控制单文件行数、多文件 `partial` 汇总预算、禁止无语义机械编号拆分，并支持按类型冻结源文件清单。
- **架构与组合根边界**：`GF_Arch_001`–`GF_Arch_002` 拦截跨层命名空间引用与组合根外的 `IArchitecture.Services` 访问。
- **生命周期与同步上下文**：`GF_Life_001`–`GF_Life_003` 守卫资源租约（`IResourceManager.Acquire*`）、事件/属性/暂停句柄丢弃与 Godot 主线程 `ConfigureAwait(false)`。
- **Godot 4、AOT 与确定性**：`GF_Godot_001`–`GF_Godot_006`（锚点预设、硬编码 `InputActions`、内联主题、帧循环热路径分配与同步资源加载、硬编码 `LocalizationKeys`、原始 `System.IO.File` / `FileStream` / `Godot.FileAccess` 写入）、`GF_Reflect_001` 与 `GF_Det_001`。
- **精细化 `.editorconfig` 作用域与白名单**：支持 `gframework_determinism_{include_namespaces,exclude_namespaces,exclude_paths}`、`gframework_theme_facade_{types,paths}`、`gframework_raw_file_write_allowed_paths` 与 `gframework_hotpath_check_input_methods`，无需全局关闭规则或批量 `#pragma`。
- **8 个内置 Roslyn CodeFix**：一键修复 `GF_Godot_001`、`GF_Godot_002`、`GF_Godot_005`、`GF_Life_001`、`GF_Life_002`、`GF_Life_003`、`GF_Det_001` 与 `GF_Common_001`（补齐 `partial`）。
- **三套按需 `.globalconfig` 预设**：通过 `<GFrameworkAnalyzerPreset>` 按需开启 `GodotStrict`、`CoreAot` 或 `GodotGameStrict`，未配置时零侵入。

[静态分析器完整手册](https://gewuyou.github.io/GFramework/zh-CN/analyzers/)

## English

Catch architectural drift and subtle runtime bugs at compile time across C# and Godot game projects—oversized files or `partial` types, forbidden layer imports, service-locator leaks outside the composition root, discarded event/resource handles, main-thread `ConfigureAwait(false)`, and hot-path allocations.

`GeWuYou.GFramework.Analyzers` is a pure build-time analyzer and code-fix package (`PrivateAssets="all"`) with zero runtime payload and zero transitive dependencies. Install it standalone or via `GeWuYou.GFramework.Godot.All`.

- **Size & partial-list guards**: `GF_Size_001`–`GF_Size_004` enforce file/partial budgets, ban mechanical numbered splits, and support per-type partial file freezes.
- **Layer & composition-root boundaries**: `GF_Arch_001`–`GF_Arch_002` block forbidden namespaces and `IArchitecture.Services` access outside composition roots.
- **Lifecycle & sync-context safety**: `GF_Life_001`–`GF_Life_003` guard `IResourceManager.Acquire*` leases, dropped subscription/pause handles, and Godot main-thread `ConfigureAwait(false)`.
- **Godot 4, AOT & determinism**: `GF_Godot_001`–`GF_Godot_006` (anchors, hardcoded `InputActions`, inline theme overrides, frame-loop allocations & sync asset loads, hardcoded `LocalizationKeys`, raw `System.IO.File` / `FileStream` / `Godot.FileAccess` writes), `GF_Reflect_001`, and `GF_Det_001`.
- **Scoped `.editorconfig` allowlists**: configure `gframework_determinism_{include_namespaces,exclude_namespaces,exclude_paths}`, `gframework_theme_facade_{types,paths}`, `gframework_raw_file_write_allowed_paths`, and `gframework_hotpath_check_input_methods` without disabling rules globally or sprinkling `#pragma` suppressions.
- **8 built-in Roslyn CodeFixes**: one-click fixes for `GF_Godot_001`, `GF_Godot_002`, `GF_Godot_005`, `GF_Life_001`, `GF_Life_002`, `GF_Life_003`, `GF_Det_001`, and `GF_Common_001` (missing `partial`).
- **Opt-in `.globalconfig` presets**: enable `GodotStrict`, `CoreAot`, or `GodotGameStrict` via `<GFrameworkAnalyzerPreset>` with zero impact on default builds.

[Roslyn Analyzers Manual](https://gewuyou.github.io/GFramework/analyzers/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Analyzers
```

```xml
<PropertyGroup>
  <!-- Optional: GodotStrict, CoreAot, GodotGameStrict, or semicolon-separated combinations -->
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```
