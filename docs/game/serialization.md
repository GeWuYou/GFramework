---
title: "JSON serialization"
description: "Configure GFramework's default System.Text.Json serializer and understand when to use ISerializer, IRuntimeTypeSerializer, or explicit source-generated delegates."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ISerializer", "IRuntimeTypeSerializer", "JsonSerializer"]
difficulty: "beginner"
---

# JSON serialization {#overview}

GFramework's storage and repository services accept pluggable serialization contracts defined in `GFramework.Core.Abstractions.Serializer`, with a ready-to-use `System.Text.Json` implementation shipped in `GeWuYou.GFramework.Game` (zero third-party JSON dependencies).

## Choosing a serialization approach

| Need | API | Package / Namespace |
| --- | --- | --- |
| Typed storage (`FileStorage`, `DataRepository`, `SettingsModel`) | `ISerializer` / `JsonSerializer` | `GFramework.Core.Abstractions.Serializer` · `GFramework.Game.Serializer` |
| Polymorphic or runtime-discovered types (e.g., `UnifiedSettingsDataRepository`) | `IRuntimeTypeSerializer` / `JsonSerializer` | `GFramework.Core.Abstractions.Serializer` · `GFramework.Game.Serializer` |
| Zero-reflection, AOT-friendly single-file documents | Explicit `Func<T, string>` + `Func<string, DocumentParseResult<T>>` with `System.Text.Json` source generation | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` ([Data and versioned saves](./data.md#versioned-document-store)) |
| Zero-reflection network envelopes | `JsonPacketCodec<TEnvelope>` with `JsonTypeInfo<TEnvelope>` | `GeWuYou.GFramework.Networking` ([Networking](../networking/index.md#codec-and-loopback)) |

## Configuring `JsonSerializer`

`GFramework.Game.Serializer.JsonSerializer` implements `IRuntimeTypeSerializer` (which extends `ISerializer`) on top of `System.Text.Json`:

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
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};
options.Converters.Add(new JsonStringEnumConverter());

IRuntimeTypeSerializer serializer = new GameJsonSerializer(options);
using var storage = new FileStorage("GameData", serializer, ".json");
```

Share one consistently configured serializer instance across collaborating `IStorage` and repository services in your composition root so serialized field names, enum formats, and null handling stay uniform.

### Deserialization error contract

`JsonSerializer.Deserialize` throws `ArgumentException` when the input JSON string is null or whitespace, and wraps invalid JSON syntax or `null` deserialization results into `InvalidOperationException` with the target type name so callers get a consistent exception boundary.

::: warning Treat `Options` and `Converters` as read-only after startup
`JsonSerializer` retains and reuses the exact `JsonSerializerOptions` instance passed to its constructor without copying. Finish adding converters and policies during startup before sharing the serializer across concurrent tasks.
:::

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ISerializer` | `GFramework.Core.Abstractions.Serializer` | Generic `Serialize<T>(T)` and `Deserialize<T>(string)` contract | Implementations should be thread-safe for concurrent reads/writes once configured |
| `IRuntimeTypeSerializer` | `GFramework.Core.Abstractions.Serializer` | Extends `ISerializer` with `Serialize(object, Type)` and `Deserialize(string, Type)` | Required by repositories handling runtime-typed sections (such as `UnifiedSettingsDataRepository`) |
| `JsonSerializer` | `GFramework.Game.Serializer` | Default `System.Text.Json` implementation exposing `Options` and `Converters` | Safe for concurrent calls once `Options` is no longer mutated |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "File storage", "description": "Wire JsonSerializer into FileStorage, ScopedStorage, or InMemoryStorage.", "href": "/game/storage", "badge": "Storage"},
  {"title": "Data and versioned saves", "description": "Use SaveRepository or zero-reflection System.Text.Json with VersionedDocumentStore.", "href": "/game/data", "badge": "Persistence"}
]' />
