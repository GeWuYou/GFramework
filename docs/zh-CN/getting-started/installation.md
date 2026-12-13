---
title: "安装与选包"
description: "为项目选择 NuGet 包，配置源码构建和 Godot 环境。"
---

# 安装与选包 {#overview}

## 选择运行时 {#packages}

| 需要 | 安装的 NuGet 包 |
| --- | --- |
| 生命周期、事件、状态、资源、协程 | `GeWuYou.GFramework.Core` |
| 请求、通知和流式处理 | `GeWuYou.GFramework.Cqrs` |
| 配置、内容包、模组、存档、场景和 UI | `GeWuYou.GFramework.Game` |
| 在 Godot 中使用 Game 能力 | `GeWuYou.GFramework.Godot` |
| 用 Arch 运行 ECS 系统 | `GeWuYou.GFramework.Ecs.Arch` |
| 为代码模组接入 Harmony 方法补丁 | `GeWuYou.GFramework.Game.Harmony` |
| 主机席位权威、零反射 JSON 编解码与内存环回传输 | `GeWuYou.GFramework.Networking` |
| 独立的 Godot ENet 对等传输适配器 | `GeWuYou.GFramework.Godot.Networking` |
| 引擎无关的 Steam 对等传输、大厅平台与本机回环测试运行时 | `GeWuYou.GFramework.Networking.Steam` |

```bash
dotnet add package GeWuYou.GFramework.Core
```

`Game` 会带入 `Core`，`Godot` 会带入 `Game`。独立的契约项目可直接引用相应 `.Abstractions`。聚合包 `GeWuYou.GFramework` 提供 Core、Game 和 CQRS 的常用运行时组合。

## 环境 {#requirements}

非 Godot 运行时包提供 `net8.0`、`net9.0` 和 `net10.0` 目标；`GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Godot.Networking` 随 Godot 4.8 .NET 基线仅提供 `net10.0` 目标。安装时按选定 NuGet 版本核对目标框架和依赖。现有 Godot 4.7 或 `net8.0` / `net9.0` 项目请参考[从 Godot 4.7 / 1.x 升级](#migration-godot-4-8)。运行仓库样例或构建源码时，按 `global.json` 使用 .NET SDK 10.0.403 或同一功能带内较新的补丁。Godot 示例使用 Godot .NET 4.8。

## 从 Godot 4.7 / 1.x 升级 {#migration-godot-4-8}

- **原用法**：`GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Godot.Networking` 的 `1.5.x` 及更早版本面向 Godot .NET 4.7.x，提供 `net8.0`、`net9.0` 与 `net10.0` 多目标框架。
- **适用条件**：
  - 仍停留在 Godot .NET 4.7.x 或 `net8.0` / `net9.0` 的项目，请继续固定在 `1.5.x`（如 `1.5.2`）；非 Godot 运行时包仍保持 `net8.0`、`net9.0` 与 `net10.0` 支持。
  - 升级到 `2.0.0` 及以上版本的 Godot 集成包时，需同步将 Godot 宿主升级至 Godot .NET 4.8，并将 Godot 项目及直接引用 Godot 集成包的项目切换为 `net10.0`。
- **迁移示例**：

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot" Version="2.0.0" />
    <!-- 如需独立 ENet 传输适配器 -->
    <PackageReference Include="GeWuYou.GFramework.Godot.Networking" Version="2.0.0" />
  </ItemGroup>
</Project>
```

```ini
; project.godot
config/features=PackedStringArray("4.8", "C#")
```

完成升级后，可按[接入 Godot](../tutorials/godot-integration.md)核对场景装配与自检流程。

## 编译期生成 {#generators}

按功能在消费项目加入对应 `.SourceGenerators` 包。[生成器指南](../source-generators/index.md)列出了枚举、配置、CQRS 和 Godot 的生成入口。

如需在编译期检查单文件与 `partial` 类型规模、分层命名空间依赖、组合根边界以及资源租约/订阅安全，可单独安装零运行时依赖的分析器包 `GeWuYou.GFramework.Analyzers`，按目录通过 `.editorconfig` 配置规则，详见[静态分析器指南](../analyzers/index.md)。

使用 NuGet 时可在项目属性中设置 `<EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>`，开启包提供的全局导入。用 `GFrameworkExcludedUsing` 项排除单个命名空间。

下一步：[运行最小示例](../getting-started/quick-start.md)。
