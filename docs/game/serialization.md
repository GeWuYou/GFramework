---
title: "JSON serialization"
description: "Configure GFramework's default Newtonsoft.Json serializer and understand when to use ISerializer, IRuntimeTypeSerializer, or explicit System.Text.Json delegates."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ISerializer", "IRuntimeTypeSerializer", "JsonSerializer"]
difficulty: "beginner"
---

# JSON serialization {#overview}

GFramework's storage and repository services accept pluggable serialization contracts defined in `GFramework.Core.Abstractions.Serializer`, with a ready-to-use `Newtonsoft.Json` implementation shipped in `GeWuYou.GFramework.Game`.

## Choosing a serialization approach

| Need | API | Package / Namespace |
| --- | --- | --- |
| Typed storage (`FileStorage`, `DataRepository`, `SettingsModel`) | `ISerializer` / `JsonSerializer` | `GFramework.Core.Abstractions.Serializer` · `GFramework.Game.Serializer` |
| Polymorphic or runtime-discovered types (e.g., `UnifiedSettingsDataRepository`) | `IRuntimeTypeSerializer` / `JsonSerializer` | `GFramework.Core.Abstractions.Serializer` · `GFramework.Game.Serializer` |
| Zero-reflection, AOT-friendly single-file documents | Explicit `Func<T, string>` + `Func<string, DocumentParseResult<T>>` with `System.Text.Json` source generation | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` ([Data and versioned saves](./data.md#versioned-document-store)) |
| Zero-reflection network envelopes | `JsonPacketCodec<TEnvelope>` with `JsonTypeInfo<TEnvelope>` | `GeWuYou.GFramework.Networking` ([Networking](../networking/index.md#codec-and-loopback)) |

## Configuring `JsonSerializer`

`GFramework.Game.Serializer.JsonSerializer` implements `IRuntimeTypeSerializer` (which extends `ISerializer`) on top of `Newtonsoft.Json`:

```csharp
using GFramework.Core.Abstractions.Serializer;
using GFramework.Game.Storage;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using GameJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

var settings = new JsonSerializerSettings
{
    Formatting = Formatting.Indented,
    NullValueHandling = NullValueHandling.Ignore
};
settings.Converters.Add(new StringEnumConverter());

IRuntimeTypeSerializer serializer = new GameJsonSerializer(settings);
using var storage = new FileStorage("GameData", serializer, ".json");
```

Share one consistently configured serializer instance across collaborating `IStorage` and repository services in your composition root so serialized field names, enum formats, and null handling stay uniform.

### Deserialization error contract

`JsonSerializer.Deserialize` throws `ArgumentException` when the input JSON string is null or whitespace, and wraps invalid JSON syntax or `null` deserialization results into `InvalidOperationException` with the target type name so callers get a consistent exception boundary.

::: warning Treat `Settings` and `Converters` as read-only after startup
`JsonSerializer` retains and reuses the exact `JsonSerializerSettings` instance (and its `Converters` list) passed to its constructor without copying. Finish adding converters and contract resolvers during startup before sharing the serializer across concurrent tasks.
:::

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ISerializer` | `GFramework.Core.Abstractions.Serializer` | Generic `Serialize<T>(T)` and `Deserialize<T>(string)` contract | Implementations should be thread-safe for concurrent reads/writes once configured |
| `IRuntimeTypeSerializer` | `GFramework.Core.Abstractions.Serializer` | Extends `ISerializer` with `Serialize(object, Type)` and `Deserialize(string, Type)` | Required by repositories handling runtime-typed sections (such as `UnifiedSettingsDataRepository`) |
| `JsonSerializer` | `GFramework.Game.Serializer` | Default `Newtonsoft.Json` implementation exposing `Settings` and `Converters` | Safe for concurrent calls once `Settings` and `Converters` are no longer mutated |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "File storage", "description": "Wire JsonSerializer into FileStorage, ScopedStorage, or InMemoryStorage.", "href": "/game/storage", "badge": "Storage"},
  {"title": "Data and versioned saves", "description": "Use SaveRepository or zero-reflection System.Text.Json with VersionedDocumentStore.", "href": "/game/data", "badge": "Persistence"}
]' />
