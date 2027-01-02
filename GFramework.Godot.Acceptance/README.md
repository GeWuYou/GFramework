# GeWuYou.GFramework.Godot.Acceptance

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 Godot 4.8 `.NET`（`net10.0`）的运行时验收隔离、开发脚本回放、UI 可读性审计与开发调试控制台包。

- **验收隔离上下文**：`GodotAcceptance`、`IAcceptanceContext` 与 `AddGodotAcceptance(...)` 解析命令行验收参数并提供隔离存储与静默设置，支持互斥参数组（`AcceptanceFlagSpec.ExclusiveGroup`）、空白参数值拒绝与非抛异常 `GodotAcceptance.TryParse(...)`。
- **开发脚本与控制台**：`GodotDevScriptRunner` / `GodotDevScriptParser` 驱动可复现验收脚本，`GodotDebugConsoleOverlay` 提供内嵌命令面板、自动补全、受保护的视觉树/主题定制钩子与 `_ExitTree` 信号对称清理。
- **UI 可读性审计与 4 套预设选项集**：`GodotUiReadabilityProbe`（`UiReadabilityOptions` 预设）、`UiBorderAuditProbe`（`UiBorderAuditOptions`，含静止 `ClipContents` 越界审计 `CheckStationaryClipOverflow` / `InspectStationaryClipOverflow`）、`ModalTightnessAudit`（`ModalTightnessAuditOptions`）与 `FormWidthAudit`（`FormWidthAuditOptions` / `FormRowWidthMetrics`）检测越界、重叠、圆角裁剪、静止裁剪溢出、九宫格/空心聚焦环、模态紧致度、表单列宽对齐、行高比与对比度问题并输出结构化诊断报告。

已包含在聚合元包 `GeWuYou.GFramework.Godot.All` 中；如仅需无头场景驱动单测，请使用 `GeWuYou.GFramework.Godot.Testing`。

[Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html)

## English

Runtime acceptance isolation, scripted dev-command replay, UI readability auditing, and an in-game debug console overlay for Godot 4.8 `.NET` (`net10.0`).

- **Acceptance isolation**: `GodotAcceptance`, `IAcceptanceContext`, and `AddGodotAcceptance(...)` parse CLI acceptance flags with mutually-exclusive flag groups (`AcceptanceFlagSpec.ExclusiveGroup`), blank-value rejection, non-throwing `GodotAcceptance.TryParse(...)`, and isolated storage/audio helpers.
- **Dev scripts & console**: `GodotDevScriptRunner` / `GodotDevScriptParser` execute repeatable verification scripts, and `GodotDebugConsoleOverlay` provides an interactive slash-command panel with protected visual-tree/theme hooks and symmetric `_ExitTree` signal cleanup.
- **UI readability audit & 4 preset option suites**: `GodotUiReadabilityProbe` (`UiReadabilityOptions` presets), `UiBorderAuditProbe` (`UiBorderAuditOptions`, including stationary `ClipContents` overflow auditing via `CheckStationaryClipOverflow` / `InspectStationaryClipOverflow`), `ModalTightnessAudit` (`ModalTightnessAuditOptions`), and `FormWidthAudit` (`FormWidthAuditOptions` / `FormRowWidthMetrics`) detect overflow, overlap, corner-radius clipping, stationary clip overflow, 9-slice/hollow focus rings, modal tightness, form column drift, line-height ratio, and contrast defects with structured diagnostics.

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
