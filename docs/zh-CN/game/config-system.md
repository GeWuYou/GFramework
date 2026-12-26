---
title: "类型化游戏配置"
description: "通过 YAML 与 JSON Schema 定义、源码生成、校验、加载并热重载静态游戏配置表。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Game.Yaml", "GeWuYou.GFramework.Game.SourceGenerators", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Yaml"]
host: ".NET 8/9/10; Godot 4.8 (.NET 10)"
key_apis: ["ConfigRegistry", "IConfigRegistry", "YamlConfigLoader", "GameConfigBootstrap", "GameConfigBootstrapOptions", "ConfigLoadException", "GodotYamlConfigLoader"]
difficulty: "beginner"
---

# 类型化游戏配置 {#overview}

类型化配置管线将策划可编辑的 YAML 记录与 C# 运行时代码解耦，同时借助同一份 JSON Schema 保持双方契约一致：编译期源码生成器消除手写 DTO 与注册样板，运行期校验在数据进入玩法前拦截越界数值、缺失字段与损坏的跨表引用。

```mermaid
flowchart LR
    Schema["schemas/*.schema.json"] --> Gen["Game.SourceGenerators (编译期)"]
    Gen --> Generated["GFramework.Game.Config.Generated (DTO / 配置表 / 注册扩展)"]
    Schema --> Loader["YamlConfigLoader / GodotYamlConfigLoader"]
    Yaml["config/**/*.yaml"] --> Loader
    Generated --> Loader
    Loader --> Validate["Schema 与跨表引用校验"]
    Validate --> Registry["ConfigRegistry (IConfigRegistry)"]
    Reload["热重载监听 (仅开发期)"] -. "校验通过后原子替换表" .-> Registry
```

## 目录与项目接线 {#project}

1. 安装 `GeWuYou.GFramework.Game`、`GeWuYou.GFramework.Game.Yaml`（提供 `YamlConfigLoader`、`GameConfigBootstrap` 与 `GameConfigModule`）以及 `GeWuYou.GFramework.Game.SourceGenerators`。若在 Godot 4.8 项目中从 `res://` 加载 YAML 配置，还需安装 `GeWuYou.GFramework.Godot.Yaml`。
2. 将 JSON Schema 放在 `schemas/` 目录下（以 `*.schema.json` 命名）；按 schema 中 `x-gframework-config-path` 指定的目录存放 YAML 数据文件，每个 YAML 文件定义一条记录。
3. 通过 NuGet 引用生成器时，`schemas/**/*.schema.json` 会自动加入编译输入；若使用本地 `<ProjectReference>`，需在消费项目的 `.csproj` 中显式配置 `AdditionalFiles`：

```xml
<ItemGroup>
  <AdditionalFiles Include="schemas\**\*.schema.json" />
</ItemGroup>
```

4. 构建项目后，生成器会在 `GFramework.Game.Config.Generated` 命名空间下产出强类型配置记录、配置表包装类以及 `RegisterAllGeneratedConfigTables()` 扩展方法。

## Schema 与数据 {#schema}

`GodotIntegration` 示例为每条玩法配置定义了整数 ID 与受约束的速度区间：

<<< ../../../Samples/GodotIntegration/schemas/gameplay.schema.json{json}

<<< ../../../Samples/GodotIntegration/config/gameplay/default.yaml{yaml}

编写 Schema 时遵循以下约定，确保源码生成器与运行时校验器语义一致：

- 对每个对象显式设置 `"additionalProperties": false`，尽早拦截 YAML 拼写错误。
- 为数组声明单一的 `items` schema。
- 使用明确的对象字段与受支持的对象级条件规则表达变体，避免无类型动态映射。
- 完整的 JSON Schema 关键字支持清单与生成器诊断代码，请参考[配置生成参考](../source-generators/schema-config-generator.md)。

## 首载与访问 {#load}

在控制台工具、单元测试或轻量宿主中，可直接构造 `ConfigRegistry` 与 `YamlConfigLoader` 完成加载：

```csharp
using GFramework.Game.Abstractions.Config;
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

var registry = new ConfigRegistry();
var loader = new YamlConfigLoader("config-root")
    .RegisterAllGeneratedConfigTables();

try
{
    await loader.LoadAsync(registry).ConfigureAwait(false);
}
catch (ConfigLoadException error)
{
    Console.Error.WriteLine(error.Message);
    throw;
}

var table = registry.GetTable<int, GameplayConfig>("gameplay");
var defaults = table.Get(1);
```

`config-root` 应指向同时包含 `config/` 与 `schemas/` 的根目录。向业务消费者注入 `IConfigRegistry` 实例依赖，避免引入静态全局注册表。

### 托管启动与热重载

若希望通过单个长生命周期对象统一管理首载、表注册与开发期热重载句柄，请使用 `GameConfigBootstrap`：

```csharp
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

using var bootstrap = new GameConfigBootstrap(new GameConfigBootstrapOptions
{
    RootPath = "config-root",
    ConfigureLoader = static loader => loader.RegisterAllGeneratedConfigTables(),
    EnableHotReload = isDevelopment
});

await bootstrap.InitializeAsync().ConfigureAwait(false);
var registry = bootstrap.Registry;
```

`GameConfigBootstrap` 内部会串行化所有生命周期转换：如果初始化或热重载启动在中途失败，实例会保留失败前的稳定状态，不会对外暴露半初始化的表。

## Godot 导出与重载 {#godot}

在 Godot 4.8 项目中，导出后的游戏资源会打包进 `res://` PCK 归档，而非松散的操作系统目录：

- 安装 `GeWuYou.GFramework.Godot.Yaml`，并使用其中的 `GodotYamlConfigLoader`（`GFramework.Godot.Config`）从 `res://` 读取 schema 与 YAML 文件（`GeWuYou.GFramework.Godot` 核心包默认不依赖 `YamlDotNet`）。
- 在 Godot 导出预设的非资源文件过滤列表中添加 `*.yaml` 和 `*.schema.json`，确保原始文本打入导出包。
- 本地开发时，对可访问的操作系统文件路径启用热重载；当编辑后的 YAML 校验失败时，记录诊断信息并保留上一份有效配置表。
- 游戏会话结束时释放热重载句柄（或释放 `GameConfigBootstrap`）。

::: warning 导出构建不可直接按松散文件系统路径读取
`YamlConfigLoader` 使用标准 .NET `System.IO` 文件系统 API。导出后的 Godot 构建中读取 `res://` 路径必须使用 `GodotYamlConfigLoader`。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `ConfigRegistry` | `GFramework.Game.Config` | 按表名保存已加载的 `IConfigTable` 实例 | 加载完成后可并发只读；以单例 `IConfigRegistry` 注入 |
| `YamlConfigLoader` | `GFramework.Game.Config` | 从磁盘读取 YAML 与 schema、校验记录并填充注册表（`GeWuYou.GFramework.Game.Yaml`） | 在 `LoadAsync` 前完成注册；由调用方持有 |
| `GameConfigBootstrap` | `GFramework.Game.Config` | 统一管理首载、`Registry` 与开发期热重载监听句柄（`GeWuYou.GFramework.Game.Yaml`） | 生命周期转换串行化；退出时由调用方释放 |
| `ConfigLoadException` | `GFramework.Game.Abstractions.Config` | 携带结构化 `ConfigLoadDiagnostic` 与 `ConfigLoadFailureKind` 报告错误 | 解析、Schema 或跨表引用失败时抛出 |
| `GodotYamlConfigLoader` | `GFramework.Godot.Config` | 通过 Godot 虚拟文件系统（`res://`）读取 schema 与 YAML（`GeWuYou.GFramework.Godot.Yaml`） | 兼容 Godot `FileAccess` 与导出归档 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "VS Code 配置工具", "description": "在编辑器中浏览配置域、用表单编辑字段并批量修改标量。", "href": "/game/config-tool", "badge": "工具"},
  {"title": "DLC 与资料型模组", "description": "通过补丁内容包叠加扩展基础配置表，并与存档快照联动。", "href": "/game/content-packs", "badge": "扩展"},
  {"title": "配置生成参考", "description": "查阅支持的 JSON Schema 关键字、类型映射与 Roslyn 诊断。", "href": "/source-generators/schema-config-generator", "badge": "参考"},
  {"title": "游戏属性求值", "description": "参考 TurnBasedStats 样例了解生成的配置表与 StatEvaluator 的组合。", "href": "/game/gameplay-stats", "badge": "样例"}
]' />
