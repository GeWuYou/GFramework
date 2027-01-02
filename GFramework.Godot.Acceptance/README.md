# GeWuYou.GFramework.Godot.Acceptance

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 Godot 4.8 `.NET`（`net10.0`）的运行时验收隔离、开发脚本回放、UI 可读性审计与开发调试控制台包。

- **验收隔离上下文**：`GodotAcceptance`、`IAcceptanceContext` 与 `AddGodotAcceptance(...)` 解析命令行验收参数并提供隔离存储与静默设置。
- **开发脚本与控制台**：`GodotDevScriptRunner` / `GodotDevScriptParser` 驱动可复现验收脚本，`GodotDebugConsoleOverlay` 提供内嵌命令面板、自动补全、受保护的视觉树/主题定制钩子与 `_ExitTree` 信号对称清理。
- **UI 可读性审计**：`GodotUiReadabilityProbe`、`UiReadabilityAnalyzer`、`UiBorderAuditProbe`、`ModalTightnessAudit` 与 `FormWidthAudit` 检测越界、重叠、九宫格/空心聚焦环、模态紧致度、表单宽占比与对比度问题并输出结构化清单。

已包含在聚合元包 `GeWuYou.GFramework.Godot.All` 中；如仅需无头场景驱动单测，请使用 `GeWuYou.GFramework.Godot.Testing`。

[Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html)

## English

Runtime acceptance isolation, scripted dev-command replay, UI readability auditing, and an in-game debug console overlay for Godot 4.8 `.NET` (`net10.0`).

- **Acceptance isolation**: `GodotAcceptance`, `IAcceptanceContext`, and `AddGodotAcceptance(...)` parse CLI acceptance flags and isolate storage/audio side effects.
- **Dev scripts & console**: `GodotDevScriptRunner` / `GodotDevScriptParser` execute repeatable verification scripts, and `GodotDebugConsoleOverlay` provides an interactive slash-command panel with protected visual-tree/theme hooks and symmetric `_ExitTree` signal cleanup.
- **UI readability audit**: `GodotUiReadabilityProbe`, `UiReadabilityAnalyzer`, `UiBorderAuditProbe`, `ModalTightnessAudit`, and `FormWidthAudit` detect overflow, overlap, 9-slice/hollow focus rings, modal tightness, form width runaway, and contrast defects with structured audit manifests.

Included in `GeWuYou.GFramework.Godot.All`; for unit-test headless scene stepping, see `GeWuYou.GFramework.Godot.Testing`.

[Godot Guide](https://gewuyou.github.io/GFramework/godot/index.html) · [Installation & Packages](https://gewuyou.github.io/GFramework/getting-started/installation.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Acceptance
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Godot.Acceptance;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddGodotAcceptance(Godot.OS.GetCmdlineUserArgs());
```
