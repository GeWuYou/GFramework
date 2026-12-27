# GeWuYou.GFramework.Ecs.Arch

[简体中文](#简体中文) · [English](#english)

## 简体中文

将高性能 Arch ECS 无反射接入 GFramework（`IsAotCompatible`），专为需要成百上千实体同屏更新的弹幕、群战或模拟循环设计（少量 UI 或常规对象无需引入 ECS）。

- **多阶段调度**：通过 `EcsUpdatePhase`、`IEcsPhaseSystem` 与 `PhasedArchSystemAdapter<T>` 按输入、物理、逻辑、清理等确定性阶段驱动系统。
- **延迟结构变更**：`ArchCommandBuffer`（含 `DeferredEntity`）在迭代查询期间安全记录实体创建、组件增改与销毁，在安全点统一 `Playback(world)`。
- **暂停门控与多世界**：内置 `Pause` / `Resume` / `SetPhaseRunWhilePaused`、命名多世界管理 `IArchWorldRegistry`，以及可取消的 `ContextRuntimeLifetime`。

本包自动引入 `GeWuYou.GFramework.Core`、`GeWuYou.GFramework.Ecs.Arch.Abstractions` 与 Arch；只需声明宿主接口的共享库可直接引用抽象包。

[Arch ECS 使用手册](https://gewuyou.github.io/GFramework/zh-CN/ecs/arch.html)

## English

Reflection-free (`IsAotCompatible`) Arch ECS integration for GFramework, tailored for high-entity-count combat, bullet-hell, or simulation loops (skip ECS for ordinary UI or small object graphs).

- **Multi-phase scheduling**: run systems deterministically across `EcsUpdatePhase` stages via `IEcsPhaseSystem` and `PhasedArchSystemAdapter<T>`.
- **Deferred structural mutations**: record entity creation, component edits, and destruction safely during iteration with `ArchCommandBuffer` (`DeferredEntity`), then commit via `Playback(world)`.
- **Pause gating & multi-world**: built-in `Pause`, `Resume`, `SetPhaseRunWhilePaused`, named multi-world management via `IArchWorldRegistry`, and cancellable `ContextRuntimeLifetime`.

Transitively brings in `GeWuYou.GFramework.Core`, `GeWuYou.GFramework.Ecs.Arch.Abstractions`, and Arch. Shared libraries can reference the abstractions package directly.

[Arch ECS Manual](https://gewuyou.github.io/GFramework/ecs/arch.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Ecs.Arch
```

## 最小示例 · Minimal Example

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

var buffer = new ArchCommandBuffer();
var enemy = buffer.CreateEntity();
buffer.Add(enemy, new Health(100));
buffer.Playback(world);
```
