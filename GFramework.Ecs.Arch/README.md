# Ecs.Arch

[简体中文](#简体中文) · [English](#english)

## 简体中文

装配 Arch `World`、多阶段原生系统调度、延迟结构变更命令缓冲（`ArchCommandBuffer`）、暂停门控、多世界注册表（`IArchWorldRegistry`）、可取消宿主上下文生命周期（`ContextRuntimeLifetime`）与可选运行时统计。直接构造 `ArchRuntime` 或调用 `AddArch` / `AddArchWorldRegistry`，并从应用宿主驱动 `Initialize`、`Update` 与 `Stop`。

`GFramework.Ecs.Arch` 会安装 `GFramework.Core`、`GFramework.Ecs.Arch.Abstractions` 和 Arch 依赖。只需向宿主声明 `IArchRuntime` 等接口的项目可直接引用 `GFramework.Ecs.Arch.Abstractions`。`GFramework.Ecs.Arch` 已启用 `IsAotCompatible`（并向 `GFramework.Ecs.Arch.Abstractions` 声明裁剪与 AOT 元数据），全程零反射。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/ecs/arch.html)

## English

Compose an Arch `World`, multi-phase native system scheduling (`EcsUpdatePhase`), deferred structural mutations (`ArchCommandBuffer`), pause gating, named multi-world management (`IArchWorldRegistry`), cancellable host-context lifecycle (`ContextRuntimeLifetime`), and optional runtime statistics. Construct `ArchRuntime` directly or call `AddArch` / `AddArchWorldRegistry`, then drive `Initialize`, `Update`, and `Stop` from the host.

`GFramework.Ecs.Arch` brings in `GFramework.Core`, `GFramework.Ecs.Arch.Abstractions`, and the Arch dependencies. Reference `GFramework.Ecs.Arch.Abstractions` directly in projects that only need host interfaces such as `IArchRuntime`. `GFramework.Ecs.Arch` ships with `IsAotCompatible` enabled (with trim/AOT assembly metadata on `GFramework.Ecs.Arch.Abstractions`) and uses no runtime reflection.

[Read the guide](https://gewuyou.github.io/GFramework/ecs/arch.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Ecs.Arch
```
