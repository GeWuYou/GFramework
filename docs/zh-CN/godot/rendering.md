---
title: "Godot 渲染与视口"
description: "通过 GodotShaderPrewarmer 消除首帧着色器卡顿，用 GodotMsaaProbe 做跨渲染后端安全回退，精细掌控 SubViewport 分辨率与烘焙节流，并借助 GodotMultiMesh2DBuffer 实现单 Draw Call 2D 批处理。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Vfx"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotShaderPrewarmer", "ShaderPrewarmProgressEventArgs", "GodotMsaaProbe", "GodotSubViewportResolution", "SubViewportBakeGate", "ThrottledSubViewportController", "GodotMultiMesh2DBuffer"]
difficulty: "intermediate"
---

# Godot 渲染与视口 {#overview}

哪怕你的 C# 玩法逻辑每帧只花 0.2 毫秒，以下四个渲染侧问题依然足以让玩家觉得游戏“掉帧卡顿”或“画面发糊”：

- **首次出特效时突然卡半秒**：GPU 直到某个 `ShaderMaterial` 第一次进入视口才编译管线，结果首场战斗第一个大招直接掉帧。
- **开了 MSAA 在兼容性渲染器或无头 CI 崩了**：`forward_plus` 支持 8x MSAA，但切到 `gl_compatibility` 或无头验收环境时盲设高档抗锯齿可能触发驱动报错或黑屏。
- **嵌入式 `SubViewport` 又糊又费电**：角色预览、小地图或动态立绘装在 `SubViewport` 里，窗口一缩放像素密度就不对；而保持 `UpdateMode.Always` 会让静态画面白白每帧重绘。
- **满屏弹幕或单位标记节点爆炸**：每帧生成几百个 `Sprite2D` 节点既拉高 Draw Call，又制造大量场景树开销。

`GFramework.Godot.Rendering`（基础渲染管线工具）与 `GFramework.Godot.Vfx.Rendering`（2D 多实例批处理）专门用来精准补齐这四块短板。

## 何时使用与何时不要使用 {#when-to-use}

- **适合使用**：包含自定义 `ShaderMaterial` 的动作/策略游戏、需要在不同渲染后端与无头 CI 稳定运行的图形设置管线、包含小地图/角色模型预览/离屏烘焙的 UI 界面，以及同屏有上百个同构 2D 视觉元素（弹幕、血条底框、范围指示器）的战斗场景。
- **不要过度使用**：
  - 如果你的 `SubViewport` 放在启用了 `Stretch = true` 的 `SubViewportContainer` 里，容器已经自动管理像素尺寸，不必再手动调用 `GodotSubViewportResolution.Sync`。
  - 如果屏幕里只有十几个互不相同的精灵，直接用普通 `Sprite2D` 更简单清晰，不必强行上 `GodotMultiMesh2DBuffer`。

## 分帧着色器管线预热（`GodotShaderPrewarmer`） {#shader-prewarmer}

`GodotShaderPrewarmer` 继承自 `CanvasLayer`。在加载画面或切场遮罩期间，它会把待预热的 `Material` 队列逐一应用到一个 4×4 像素、几乎不可见（`Alpha = 0.01`）的 `ColorRect` 上绘制指定帧数（默认每材质 2 帧），主动触发 GPU 着色器管线编译，再通过 `ProgressChanged` 与 `PrewarmCompleted` 汇报进度。

```mermaid
sequenceDiagram
    participant Loader as 加载画面控制器
    participant Prewarmer as GodotShaderPrewarmer (CanvasLayer)
    participant RS as RenderingServer
    Loader->>Prewarmer: StartPrewarm(materials, framesPerMaterial: 2)
    Prewarmer->>Prewarmer: CallDeferred 挂载 4x4 预热 ColorRect
    loop 每个待预热材质
        RS-->>Prewarmer: FramePostDraw (累计达到 framesPerMaterial)
        Prewarmer->>Prewarmer: CallDeferred 切换下一材质并触发 ProgressChanged
    end
    Prewarmer->>Prewarmer: 隐藏预热四边形并解绑 FramePostDraw
    Prewarmer-->>Loader: PrewarmCompleted
```

```csharp
using System.Collections.Generic;
using System.Threading.Tasks;
using GFramework.Godot.Rendering;
using Godot;

public partial class LoadingScreenController : Node
{
    public Task PrewarmMaterialsAsync(
        GodotShaderPrewarmer prewarmer,
        IReadOnlyList<Material> materials,
        ProgressBar progressBar)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnProgress(object? sender, ShaderPrewarmProgressEventArgs e)
        {
            if (e.Total > 0)
            {
                progressBar.Value = (double)e.Completed / e.Total * 100.0;
            }
        }

        void OnCompleted(object? sender, EventArgs e)
        {
            prewarmer.ProgressChanged -= OnProgress;
            prewarmer.PrewarmCompleted -= OnCompleted;
            tcs.TrySetResult();
        }

        prewarmer.ProgressChanged += OnProgress;
        prewarmer.PrewarmCompleted += OnCompleted;
        prewarmer.StartPrewarm(materials, framesPerMaterial: 2);
        return tcs.Task;
    }
}
```

::: tip 把预热放进真实的可见加载帧
`GodotShaderPrewarmer` 监听的是 `RenderingServer.FramePostDraw`，并在回调里通过 `CallDeferred` 安全切换材质（绝不在渲染回调内直接改树）。因此请确保 `GodotShaderPrewarmer` 节点已加入场景树，并且游戏处于正常出帧状态。
:::

## MSAA 兼容性探测与安全回退（`GodotMsaaProbe`） {#msaa-probe}

玩家在设置里选了 `Msaa8X`，但他的机器可能跑在 `gl_compatibility` 后端（最高安全等级为 `Msaa4X`），或者你的自动化验收跑在 `headless` 驱动下（必须关闭 MSAA）。`GodotMsaaProbe` 提供开箱即用的环境探测与纯 C# 回退策略：

```csharp
using GFramework.Godot.Rendering;
using Godot;

public static class ViewportAntialiasing
{
    public static void ApplyGraphicsMsaa(Viewport viewport, Viewport.Msaa requested2D)
    {
        // 自动检测 DisplayServer.GetName() == "headless" 与 rendering_method，
        // 在 gl_compatibility 下将超过 4X 的请求钳制到 Msaa4X，在无头模式回退为 Disabled
        var (applied2D, applied3D) = GodotMsaaProbe.ApplySafeMsaa(
            viewport,
            requested2D: requested2D,
            requested3D: Viewport.Msaa.Disabled);

        GD.Print($"Applied MSAA: 2D={applied2D}, 3D={applied3D}");
    }
}
```

在纯 C# 单元测试中，可以直接调用静态方法 `GodotMsaaProbe.ResolveSafeMsaa(requested, renderingMethod, isHeadless)` 验证各后端的回退矩阵。

## 子视口分辨率同步与按需刷新控制 {#subviewport-control}

### 高分屏分辨率同步（`GodotSubViewportResolution`） {#subviewport-resolution}

当你把一个 `SubViewport` 的 `ViewportTexture` 显示在 `TextureRect` 上时，窗口放大后很容易发糊，或者子视口内部的逻辑坐标和缩放错位。在布局完成以及宿主/窗口缩放变化后，在 Godot 主线程调用 `GodotSubViewportResolution.Sync`：

```csharp
using GFramework.Godot.Rendering;
using Godot;

public partial class PortraitPreviewHost : TextureRect
{
    [Export]
    public SubViewport PreviewViewport { get; set; } = null!;

    public override void _Ready()
    {
        Resized += SyncResolution;
        GetViewport().SizeChanged += SyncResolution;
        Callable.From(SyncResolution).CallDeferred();
    }

    public override void _ExitTree()
    {
        Resized -= SyncResolution;
        if (GetViewport() is { } viewport && IsInstanceValid(viewport))
        {
            viewport.SizeChanged -= SyncResolution;
        }
    }

    private void SyncResolution()
    {
        // 同步 Size2DOverride (逻辑尺寸) 与 Size (按窗口拉伸倍率计算并钳制的物理像素尺寸)
        GodotSubViewportResolution.Sync(this, PreviewViewport, minPixels: 64, maxPixels: 4096);
    }
}
```

### 静态离屏烘焙门控（`SubViewportBakeGate`） {#subviewport-bake-gate}

如果子视口展示的是“换装后才变一次”的角色头像、卡牌渲染图或程序化地形底图，完全不需要每帧重绘。用 `SubViewportBakeGate` 发起一次烘焙请求，连续渲染 `requiredFrames`（默认 2 帧，兼容 Godot 首帧布局与绘制）后自动把 `RenderTargetUpdateMode` 切回 `SubViewport.UpdateMode.Disabled`：

```csharp
using GFramework.Godot.Rendering;
using Godot;

public partial class CharacterThumbnailBaker : Node
{
    private readonly SubViewportBakeGate _bakeGate = new(requiredFrames: 2);

    [Export]
    public SubViewport ThumbnailViewport { get; set; } = null!;

    public override void _EnterTree()
    {
        RenderingServer.FramePostDraw += OnFramePostDraw;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePostDraw -= OnFramePostDraw;
    }

    public void RequestRebake()
    {
        _bakeGate.RequestBake();
        _bakeGate.ApplyTo(ThumbnailViewport);
    }

    public override void _Process(double delta)
    {
        if (_bakeGate.ShouldRenderThisFrame)
        {
            // 在本帧绘制前安排 SubViewport 执行一次渲染
            _bakeGate.ApplyTo(ThumbnailViewport);
        }
    }

    private void OnFramePostDraw()
    {
        if (_bakeGate.OnFrameRendered())
        {
            // 所需帧已真实绘制完成，将 SubViewport 切回 Disabled 休眠
            _bakeGate.ApplyTo(ThumbnailViewport);
        }
    }
}
```

### 节流刷新控制（`ThrottledSubViewportController`） {#throttled-subviewport}

对于“需要动、但没必要跑满 60/120 FPS”的小地图、雷达或状态预览面板，`ThrottledSubViewportController` 让你把子视口刷新率固定在例如 15 Hz 或 20 Hz，同时支持面板隐藏时 `IsPaused = true` 彻底停刷、数据突变时用 `MarkDirty()` 立即强制刷新一帧、启用 `ToggleChildrenProcessModeWhenIdle = true` 在非渲染帧/暂停态自动将子节点 `ProcessMode` 切为 `Disabled`（关闭开关时自动恢复 `ActiveChildProcessMode`），并通过线程安全的 `ThrottledSubViewportController.ActiveViewportCount` 监控当前活跃子视口总数（离开生命周期时调用 `Dispose()` 释放计数）：

```csharp
using GFramework.Godot.Rendering;
using Godot;

public partial class MinimapRefreshDriver : Node
{
    private readonly ThrottledSubViewportController _throttle = new(targetFps: 15.0);

    [Export]
    public SubViewport MinimapViewport { get; set; } = null!;

    public void OnMinimapVisibilityChanged(bool visible)
    {
        _throttle.IsPaused = !visible;
        if (visible)
        {
            _throttle.MarkDirty();
        }
    }

    public override void _Process(double delta)
    {
        _throttle.UpdateViewport(MinimapViewport, delta);
    }
}
```

## 单 Draw Call 2D 批量绘制（`GodotMultiMesh2DBuffer`） {#multimesh-buffer}

当屏幕里同时活跃着成百上千个弹幕、地面范围标记或简易血条时，改用 `GeWuYou.GFramework.Godot.Vfx` 包里的 `GFramework.Godot.Vfx.Rendering.GodotMultiMesh2DBuffer`。它内部将全部实例打包为连续 `float[]`，在 `Flush()` 时通过单次 `MultiMesh.Buffer` 赋值批量上传至 GPU（零逐实例原生互调循环），并支持 `CustomAabb` 自定义裁剪包围盒（置回 `null` 自动恢复默认包围盒）与带下限的自动/手动缩容（`ShrinkFloorCapacity`、`ShrinkHysteresisFrames`、`TrimExcess()`）：

```csharp
using System.Collections.Generic;
using GFramework.Godot.Vfx.Rendering;
using Godot;

public partial class ProjectileBatchRenderer : MultiMeshInstance2D
{
    private GodotMultiMesh2DBuffer _buffer = null!;

    public override void _Ready()
    {
        Multimesh ??= new MultiMesh { Mesh = new QuadMesh { Size = new Vector2(12f, 12f) } };
        _buffer = new GodotMultiMesh2DBuffer(
            Multimesh,
            initialCapacity: 128,
            useColors: true,
            useCustomData: false);
    }

    public void RenderProjectiles(IReadOnlyList<(Vector2 Pos, float Rotation, Color Tint)> items)
    {
        _buffer.BeginFrame();
        for (var i = 0; i < items.Count; i++)
        {
            var (pos, rot, tint) = items[i];
            _buffer.Push(new Transform2D(rot, pos), tint);
        }

        _buffer.Flush();
    }
}
```

::: info 需要完整的特效池、打击感编排与内置 `gl_compatibility` 着色器？
`GodotMultiMesh2DBuffer` 只是 `GeWuYou.GFramework.Godot.Vfx` 的批处理底座。如果你还需要图集清单解析、动作节拍编排、局部顿帧、预算化特效池、零 SDK 分层网格立绘和内置 `GodotVisualShaders`，请直接查阅 [Godot 视觉特效、打击感编排与着色器](./vfx.md)。
:::

## 常见踩坑 {#pitfalls}

1. **在 `SubViewportContainer` 已开启 `Stretch = true` 时继续调用 `GodotSubViewportResolution.Sync`**：`Sync` 会主动跳过由拉伸容器管理的子视口，所以这不会报错，但也没效果。决定由谁管理像素尺寸后只保留一套机制即可。
2. **用 `SubViewportBakeGate` 时把 `requiredFrames` 设为 1 导致首次烘焙出黑图**：Godot 子视口常需要 1 帧完成控件布局、第 2 帧完成实际光栅化。除非你确定场景内部无延迟布局，否则保持默认的 `requiredFrames: 2`。
3. **在 `GodotShaderPrewarmer` 还没进入场景树或已被隐藏暂停时傻等 `PrewarmCompleted`**：若节点不在树内或渲染管线没推进帧，`FramePostDraw` 不会触发。如果在 `_EnterTree` 前调用了 `StartPrewarm`，只要随后把节点加入场景树它会自动接续执行。
4. **`GodotMultiMesh2DBuffer` 每帧忘了调 `BeginFrame()` 或 `Flush()`**：漏掉 `BeginFrame()` 会导致缓冲指数级增长直到显存暴涨；漏掉 `Flush()` 则 `VisibleInstanceCount` 不会更新，屏幕上什么都看不见。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Godot 视觉特效与打击感编排", "description": "探索内置 gl_compatibility 着色器、VfxBudgetPool、图集清单与零 SDK 分层立绘。", "href": "/godot/vfx", "badge": "VFX 扩展" },
  { "title": "加载 Godot 资源", "description": "用 GodotThreadedResourceLoader 在后台加载场景，再衔接 GodotShaderPrewarmer 预热材质。", "href": "/godot/resource", "badge": "加载链路" },
  { "title": "Godot 相机与镜头震动", "description": "配合 2D 俯视相机边界与平方创伤震屏打造顺滑镜头体验。", "href": "/godot/camera", "badge": "相机" },
  { "title": "挂载 Godot UI", "description": "在 UI 页面中安全承载子视口预览并管理视图生命周期。", "href": "/godot/ui", "badge": "UI 架构" }
]' />
