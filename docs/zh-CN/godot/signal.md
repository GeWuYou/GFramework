---
title: "连接 Godot 信号"
description: "使用 SignalFluentExtensions 与 SignalBuilder 以链式方式配置原生 Godot 信号连接，或按场景选择静态 BindNodeSignal 绑定。"
packages: ["GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SignalFluentExtensions.Signal", "SignalBuilder", "SignalBuilder.WithFlags", "SignalBuilder.To", "SignalBuilder.ToAndCall", "SignalBuilder.End"]
difficulty: "beginner"
---

# 连接 Godot 信号 {#overview}

`GFramework.Godot.Extensions.Signal` 为 Godot 原生 `GodotObject.Connect` 提供轻量的链式包装（`SignalFluentExtensions.Signal` + `SignalBuilder`）。当需要组合连接标志（如 `Deferred`、`OneShot`）或在建立连接后立即触发一次初始回调（`ToAndCall`）时，可以显著减少样板代码。

## 选择合适的信号绑定方式

| 方式 | 适用场景 | 生命周期清理 |
| --- | --- | --- |
| `SignalFluentExtensions.Signal(...)` + `SignalBuilder` | 运行期动态连接、需要 `OneShot` / `Deferred` 标志或 `ToAndCall` 立即同步初值 | 跟随所属 `GodotObject` 或显式 `Disconnect` |
| C# Godot 原生信号事件（`button.Pressed += ...`） | 单个 `Control` / `Node` 脚本内部的局部回调 | 当信号源寿命长于订阅节点时，在 `_ExitTree` 或 `CloseAsync` 退订 |
| `[BindNodeSignal]` 源码生成器 | 编辑器中固定的场景子节点信号绑定 | 由生成器提供绑定/解绑钩子（见[BindNodeSignal 生成器](../source-generators/bind-node-signal-generator.md)） |
| GFramework `Event<T>` + `DisposeWhenNodeExits(node)` | 应用层服务与 Godot 节点之间的解耦事件 | 节点 `TreeExiting` 时自动释放（见[Godot 扩展方法](./extensions.md)） |

## 链式连接示例

从任意 `GodotObject` 与 `StringName` 调用 `.Signal(signalName)` 开始，按需用 `WithFlags(...)` 设置连接标志，用 `To(...)` 或 `ToAndCall(...)` 连接 `Callable`，最后可选用 `End()` 返回原目标对象：

```csharp
using GFramework.Godot.Extensions.Signal;
using Godot;

public partial class ConfirmPanel : Control
{
    public override void _Ready()
    {
        var acceptButton = GetNode<Button>("AcceptButton");
        acceptButton
            .Signal(BaseButton.SignalName.Pressed)
            .WithFlags(GodotObject.ConnectFlags.Deferred)
            .To(Callable.From(OnAcceptPressed))
            .End();

        var slider = GetNode<HSlider>("VolumeSlider");
        slider
            .Signal(Godot.Range.SignalName.ValueChanged)
            .ToAndCall(Callable.From<double>(OnVolumeChanged), args: [slider.Value]);
    }

    private void OnAcceptPressed() => GD.Print("Accepted");

    private void OnVolumeChanged(double value) => GD.Print($"Volume: {value:F2}");
}
```

::: warning 生命周期与主线程要求
- `Signal(...)`、`To(...)` 与 `ToAndCall(...)` 均须在 **Godot 主线程**调用。
- `ToAndCall` 会在连接后立即同步调用一次 `Callable`，非常适合在 `_Ready` 中把滑条或开关的初始值同步到显示标签。
- 如果信号发射者寿命长于订阅节点（例如常驻宿主向临时 UI 页面发信号），请在 `_ExitTree` 或 `IGodotUiLifecycle.CloseAsync` 中断开连接，或使用 `ConnectFlags.OneShot`。
:::

## 核心 API 与契约

| 成员 | 签名 | 行为 |
| --- | --- | --- |
| `SignalFluentExtensions.Signal` | `Signal(this GodotObject @object, StringName signal)` | 为目标对象和信号名创建 `SignalBuilder`。 |
| `SignalBuilder.WithFlags` | `WithFlags(GodotObject.ConnectFlags flags)` | 为后续 `To` / `ToAndCall` 设置默认连接标志。 |
| `SignalBuilder.To` | `To(Callable callable, GodotObject.ConnectFlags? flags = null)` | 连接 `callable`；优先使用显式 `flags`，否则沿用 `WithFlags` 设置。 |
| `SignalBuilder.ToAndCall` | `ToAndCall(Callable callable, GodotObject.ConnectFlags? flags = null, params Variant[] args)` | 连接 `callable` 并立即调用 `callable.Call(args)`。 |
| `SignalBuilder.End` | `End()` | 显式结束链式配置并返回原始 `GodotObject`。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "BindNodeSignal 生成器", "description": "为固定的场景子节点生成零样板静态信号绑定。", "href": "/source-generators/bind-node-signal-generator", "badge": "生成器" },
  { "title": "Godot 扩展方法", "description": "使用 DisposeWhenNodeExits 让 Event 订阅跟随节点寿命。", "href": "/godot/extensions", "badge": "扩展" },
  { "title": "挂载 Godot UI", "description": "通过 IGodotUiLifecycle 规范管理页面打开期间的事件订阅。", "href": "/godot/ui#page-subscriptions", "badge": "UI" }
]' />
