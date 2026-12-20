<div align="center">

<!--
  Absolute URLs are intentional: this file is packed as the NuGet package readme,
  and nuget.org does not resolve repository-relative paths.
-->
<a href="https://gewuyou.github.io/GFramework/">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/GeWuYou/GFramework/main/docs/public/logo-dark.png">
    <img src="https://raw.githubusercontent.com/GeWuYou/GFramework/main/docs/public/logo.png" alt="GFramework" width="420">
  </picture>
</a>

**A modular C# framework for games and Godot 4.8 .NET projects.**

Adopt standalone, engine-free rule packages, or compose lifecycle, CQRS, typed configuration, versioned saves, UI routing, ECS, networking, source generators and analyzers as your project grows.

[![NuGet](https://img.shields.io/nuget/v/GeWuYou.GFramework?style=flat-square&label=NuGet&logo=nuget)](https://www.nuget.org/packages/GeWuYou.GFramework)
[![Downloads](https://img.shields.io/nuget/dt/GeWuYou.GFramework.Core?style=flat-square&label=downloads)](https://www.nuget.org/packages/GeWuYou.GFramework.Core)
[![CI](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/GeWuYou/GFramework/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/GeWuYou/GFramework/actions/workflows/codeql.yml)
[![Docs](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/publish-docs.yml?style=flat-square&label=docs)](https://gewuyou.github.io/GFramework/)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue?style=flat-square)](https://github.com/GeWuYou/GFramework/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Godot](https://img.shields.io/badge/Godot-4.8%20.NET-478CBF?style=flat-square&logo=godotengine&logoColor=white)](https://godotengine.org/)

**English** · [简体中文](https://github.com/GeWuYou/GFramework/blob/main/README.zh-CN.md)

[Get started](https://gewuyou.github.io/GFramework/getting-started/) ·
[Guides](https://gewuyou.github.io/GFramework/guides/) ·
[Tutorials](https://gewuyou.github.io/GFramework/tutorials/) ·
[Reference](https://gewuyou.github.io/GFramework/api-reference/) ·
[AI docs](https://gewuyou.github.io/GFramework/ai-docs.html)

</div>

---

## Why GFramework

- **Pick only what you need.** Capabilities ship as separate NuGet packages, with `.Abstractions` contract packages where it matters, so a project depends only on the parts it uses.
- **Engine-free rules.** `Gameplay.Stats`, `Gameplay.Timing`, `Gameplay.Grid`, `Gameplay.Common` and the networking core have no engine dependency and run in plain C# tests and servers.
- **Data-driven content.** Typed YAML/Schema configuration, content packs, code mods and versioned saves are built into `GeWuYou.GFramework.Game`.
- **First-class Godot 4.8 integration.** Scene and UI routing, resource leases, VFX orchestration and ENet / Steam networking adapters sit on top of the same engine-free core.
- **Compile-time safety.** Roslyn source generators remove boilerplate, and configurable analyzers enforce layer boundaries, composition-root discipline and lifecycle safety.
- **AI-ready documentation.** The docs site publishes `llms.txt`, per-module bundles and page-level Markdown mirrors for coding assistants.

## Packages

| Layer | Packages |
| --- | --- |
| **Core foundation** | `GeWuYou.GFramework.Core` (lifecycle, events, state machines, coroutines, resource leases) · `GeWuYou.GFramework.Cqrs` (requests, notifications, streams) · `.Abstractions` contract packages |
| **Game systems & standalone rules** | `GeWuYou.GFramework.Game` (YAML/Schema configuration, content packs, code mods, versioned saves, scene & UI routing) · `Gameplay.Stats` · `Gameplay.Timing` · `Gameplay.Grid` · `Gameplay.Common` |
| **Host & networking adapters** | `GeWuYou.GFramework.Godot` (Godot 4.8 / `net10.0`) · `Godot.Vfx` · `Ecs.Arch` · `Networking` · `Godot.Networking` · `Networking.Steam` |
| **Compile-time & tooling** | Per-module `.SourceGenerators` · `GeWuYou.GFramework.Analyzers` · VS Code configuration extension · `gframework-game-tools` |

Runtime packages such as Core, Cqrs and Game target `net8.0`, `net9.0` and `net10.0`; the Godot adapters target `net10.0`. The meta-package `GeWuYou.GFramework` aggregates Core, Cqrs and Game for an all-in-one start. See [Installation & package selection](https://gewuyou.github.io/GFramework/getting-started/installation.html) for the full dependency map.

## Quick start

```bash
dotnet add package GeWuYou.GFramework.Core
```

Register ordinary services with standard dependency injection and let `Architecture` orchestrate startup and shutdown:

```csharp
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

var architecture = new OrderArchitecture();
await architecture.InitializeAsync();
architecture.PlaceDemoOrder("demo-0001");
await architecture.DestroyAsync();

internal sealed class OrderArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<OrderService>();
        services.AddSingleton<OrderProcessor>();
    }

    public void PlaceDemoOrder(string orderId) =>
        Services.GetRequiredService<OrderProcessor>().Process(orderId);
}
```

Read [Architecture & concepts](https://gewuyou.github.io/GFramework/getting-started/architecture-overview.html), then follow the [minimal C# quickstart](https://gewuyou.github.io/GFramework/getting-started/quick-start.html) or the [Godot 4.8 integration tutorial](https://gewuyou.github.io/GFramework/tutorials/godot-integration.html). The runnable version of this example, including `OrderService` and `OrderProcessor`, is [`Samples/MinimalApp`](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalApp).

## Samples

Runnable projects live in [`Samples/`](https://github.com/GeWuYou/GFramework/tree/main/Samples):

| Sample | What it shows |
| --- | --- |
| [MinimalApp](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalApp) | Standard DI plus an `Architecture`-orchestrated order service |
| [CqrsPipelineDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/CqrsPipelineDemo) | Generated CQRS registry, open-generic behaviors and scoped dependencies |
| [ArchRuntimeDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/ArchRuntimeDemo) | A native Arch system updating an entity |
| [GodotIntegration](https://github.com/GeWuYou/GFramework/tree/main/Samples/GodotIntegration) | Movement, collection, pause, settings and saves in Godot |
| [DodgeTheCreeps](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps) · [Advanced](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps.Advanced) | A complete Godot game, then the same game with domain rules and use cases in plain C# projects plus mods |

## Documentation

The sections below mirror the documentation site's top-level navigation:

- [Getting started](https://gewuyou.github.io/GFramework/getting-started/): architecture, installation, quickstart
- [Task index & guides](https://gewuyou.github.io/GFramework/guides/): choose a capability, pin versions, migrate
- [Tutorials & samples](https://gewuyou.github.io/GFramework/tutorials/): end-to-end walkthroughs
- [Reference & tools](https://gewuyou.github.io/GFramework/api-reference/): API entry points, source generators, analyzers, tooling

Module landing pages: [Core](https://gewuyou.github.io/GFramework/core/) · [Game](https://gewuyou.github.io/GFramework/game/) · [Godot](https://gewuyou.github.io/GFramework/godot/) · [ECS](https://gewuyou.github.io/GFramework/ecs/) · [Networking](https://gewuyou.github.io/GFramework/networking/) · [Source generators](https://gewuyou.github.io/GFramework/source-generators/) · [Analyzers](https://gewuyou.github.io/GFramework/analyzers/) · [Tools](https://gewuyou.github.io/GFramework/tools/)

## For AI coding assistants

- [`llms.txt`](https://gewuyou.github.io/GFramework/llms.txt) · [`llms-full.txt`](https://gewuyou.github.io/GFramework/llms-full.txt) · [`llms-manifest.json`](https://gewuyou.github.io/GFramework/llms-manifest.json)
- The [AI & LLM docs guide](https://gewuyou.github.io/GFramework/ai-docs.html) covers per-module low-token bundles, page-level `.md` mirrors, version pinning and Context7 setup.

## Contributing

Issues and pull requests are welcome. Start with the [contributing guide](https://gewuyou.github.io/GFramework/contributing.html).

## License

Released under the [Apache License 2.0](https://github.com/GeWuYou/GFramework/blob/main/LICENSE).
