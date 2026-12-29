---
title: "JSON 序列化"
description: "配置默认的 System.Text.Json 序列化器，并了解何时使用 ISerializer、IRuntimeTypeSerializer 或源生成委托。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ISerializer", "IRuntimeTypeSerializer", "JsonSerializer"]
difficulty: "beginner"
---

# JSON 序列化 {#overview}

GFramework 的存储与数据仓库依赖 `GFramework.Core.Abstractions.Serializer` 中定义的可替换序列化契约，并在 `GeWuYou.GFramework.Game` 中提供零第三方依赖的 `System.Text.Json` 默认实现。

## 序列化方案选型

| 需求 | 推荐 API | 所属包 / 命名空间 |
| --- | --- | --- |
| 常规类型化存储（`FileStorage`、`SettingsModel`） | `ISerializer` / `JsonSerializer(IJsonTypeInfoResolver)` | `GFramework.Core.Abstractions.Serializer` · `GFramework.Game.Serializer` |
| 运行时才确定类型的多分区读写（如 `UnifiedSettingsDataRepository`） | `IRuntimeTypeSerializer` / `JsonSerializer` | `GFramework.Core.Abstractions.Serializer` · `GFramework.Game.Serializer` |
| 零反射、AOT 友好的单文件版本化文档 | 显式 `Func<T, ReadOnlyMemory<byte>>` + `Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>` 配合 `System.Text.Json` 源生成 | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>`（见[数据与版本化存档](./data.md#versioned-document-store)） |
| 零反射联机报文编解码 | `JsonPacketCodec<TEnvelope>` 配合 `JsonTypeInfo<TEnvelope>` | `GeWuYou.GFramework.Networking`（见[网络](../networking/index.md#codec-and-loopback)） |

## 配置 `JsonSerializer`

自 v5.0 起，`GFramework.Game.Serializer.JsonSerializer` 全面移除反射回退并面向 NativeAOT 设计。构造时必须传入源生成 `IJsonTypeInfoResolver`（`JsonSerializerContext`）或已配置 `TypeInfoResolver` / `TypeInfoResolverChain` 的 `JsonSerializerOptions`：

```csharp
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Game.Storage;
using GameJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

var options = new JsonSerializerOptions
{
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    TypeInfoResolver = MyAppJsonContext.Default,
};
options.Converters.Add(new JsonStringEnumConverter());

IRuntimeTypeSerializer serializer = new GameJsonSerializer(options);
using var storage = new FileStorage("GameData", serializer, ".json");
```

在组合根中为需要协作的 `IStorage` 与数据仓库注入同一套序列化策略，确保字段命名、枚举表示与空值处理保持一致。

### 反序列化异常契约

输入字符串为空或空白时，`JsonSerializer.Deserialize` 抛出 `ArgumentException`；遇到语法损坏或反序列化结果为 `null` 时，会统一包装为包含目标类型名的 `InvalidOperationException`，方便上层捕获处理。

::: warning 启动后请将 `Options` 与 `Converters` 视为只读
`JsonSerializer` 构造时会直接持有并复用外部传入的 `JsonSerializerOptions` 实例，不会做深拷贝。请在启动阶段完成所有转换器与策略配置，在共享给并发调用方后再修改配置会导致不可预期行为。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `ISerializer` | `GFramework.Core.Abstractions.Serializer` | 静态泛型 `Serialize<T>(T)` 与 `Deserialize<T>(string)` 契约 | 配置完成后实现应支持并发读写 |
| `IRuntimeTypeSerializer` | `GFramework.Core.Abstractions.Serializer` | 在 `ISerializer` 基础上扩展 `Serialize(object, Type)` 与 `Deserialize(string, Type)` | 供 `UnifiedSettingsDataRepository` 等运行时多类型仓库使用 |
| `JsonSerializer` | `GFramework.Game.Serializer` | 默认 `System.Text.Json` 实现，公开 `Options` 与 `Converters` 属性 | 停止修改 `Options` 后可安全并发调用 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "文件存储", "description": "将 JsonSerializer 接入 FileStorage、ScopedStorage 或 InMemoryStorage。", "href": "/game/storage", "badge": "存储"},
  {"title": "数据与版本化存档", "description": "了解搭配 System.Text.Json 源生成的 VersionedDocumentStore、SaveCatalogStore 与 JsonSaveDocumentCodec。", "href": "/game/data", "badge": "持久化"}
]' />
