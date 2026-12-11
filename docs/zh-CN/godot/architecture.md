---
title: "Godot 宿主装配"
description: "在场景树中启动应用服务，并按顺序停止原生组件。"
---

# Godot 宿主装配 {#overview}

在场景树就绪的主线程上建立宿主调度器。需要将架构绑定到树时继承 `AbstractArchitecture`，在 `InstallModules` 注册服务或通过 `AddModule` 登记模块。配置阶段只登记服务；在宿主启动后挂载场景中需要的节点。

将具体依赖传给视图。准备退出时，等待场景、UI、暂停及其他已注册组件完成停止，再释放它们需要的根节点和调度器。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

## 使用 `GodotGameHost` 与 `GodotThemeSync` 复用根宿主生命周期

如果应用需要统一的启动观测、互斥异步动作边界、关闭确认与优雅退出流程，可继承 `GodotGameHost`（内部委托纯托管协调器 `GodotHostLifecycle`）：

- 在 `_Ready` 中自动设置 `ProcessModeEnum.Always`、禁用 `AutoAcceptQuit`、拦截窗口 `CloseRequested`、创建主线程调度器与借出的 `GodotUiRoot`，并在存在主题时通过 `GodotThemeSync.ApplyWindowTheme` 同步窗口主题及 `ThemeDB` 默认回退字体（防止 `CanvasLayer` 或弹窗控件回退到引擎内置字体）。
- 子类只需重写 `OnHostStartupAsync` 初始化服务与架构，并在 `OnHostShutdownAsync` 中按顺序销毁架构与宿主服务；`GodotGameHost` 会在清理完成后安全回收 `UiRoot` 并按最终 `Lifecycle.ExitCode` 退出场景树。

```csharp
public partial class MyGameHost : GodotGameHost
{
    private MyArchitecture? _architecture;

    protected override async Task OnHostStartupAsync(IGameDispatcher dispatcher)
    {
        _architecture = new MyArchitecture(this, UiRoot, dispatcher);
        await _architecture.InitializeAsync().ConfigureAwait(true);
    }

    protected override async Task OnHostShutdownAsync()
    {
        if (_architecture is not null)
        {
            await _architecture.DestroyAsync().ConfigureAwait(true);
        }
    }
}
```

继续[接入教程](../tutorials/godot-integration.md)。
