# GeWuYou.GFramework.Ecs.Arch.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

为共享库与单元测试提供 Arch ECS 运行时、多阶段系统适配、多世界注册表与统计契约（`IArchRuntime`、`IEcsPhaseSystem`、`IArchWorldRegistry`），基于 `GeWuYou.GFramework.Core.Abstractions`。

在共享项目声明 ECS 宿主接口，在应用宿主安装 `GeWuYou.GFramework.Ecs.Arch` 提供实际运行时。

[ECS 抽象契约参考](https://gewuyou.github.io/GFramework/zh-CN/abstractions/ecs-arch-abstractions.html)

## English

Shared runtime, multi-phase system adapter, multi-world registry, and statistics contracts (`IArchRuntime`, `IEcsPhaseSystem`, `IArchWorldRegistry`) built on `GeWuYou.GFramework.Core.Abstractions`.

Declare ECS host dependencies in shared libraries or tests, then install `GeWuYou.GFramework.Ecs.Arch` in the host for the runtime implementation.

[ECS Abstractions Reference](https://gewuyou.github.io/GFramework/abstractions/ecs-arch-abstractions.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Ecs.Arch.Abstractions
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Ecs.Arch.Abstractions;

public sealed class SimulationLoop(IArchRuntime runtime)
{
    public void Start() => runtime.Initialize();
    public void Tick(float deltaTime) => runtime.Update(deltaTime);
    public void Shutdown() => runtime.Stop();
}
```
