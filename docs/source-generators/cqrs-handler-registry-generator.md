---
title: "CQRS handler registry generator"
description: "Discover CQRS request, notification, and stream handlers at compile time with zero-reflection invocation descriptors."
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Cqrs.Abstractions"
host: "any-dotnet"
key_apis:
  - "CqrsRegistration.CreateRegistry"
  - "ICqrsHandlerRegistry"
  - "IRequestHandler<TRequest, TResponse>"
  - "INotificationHandler<TNotification>"
  - "IStreamRequestHandler<TRequest, TResponse>"
difficulty: "intermediate"
---

# CQRS handler registry generator {#overview}

The CQRS handler registry generator scans concrete, non-generic handler types in the current assembly at compile time and emits an `ICqrsHandlerRegistry` implementation alongside strongly typed request, notification, and stream invoker descriptors.

Instead of scanning assemblies with reflection at startup or constructing generic `MethodInfo` delegates on the hot path, `GFramework.Cqrs` registers handlers and dispatches calls directly through the generated registry—keeping startup fast and NativeAOT-ready.

```mermaid
flowchart LR
    H["Handler Classes (IRequestHandler / INotificationHandler / IStreamRequestHandler)"] --> GEN["CqrsHandlerRegistryGenerator"]
    GEN --> FILE["CqrsHandlerRegistry.g.cs (internal)"]
    FILE --> REG["CqrsRegistration.CreateRegistry()"]
    REG --> DI["services.AddCqrsHandlers(registry)"]
    FILE --> INV["Typed Request & Stream Invoker Descriptors"]
    INV --> DISP["Zero-Reflection Dispatch"]
```

## Install packages {#install}

Install both the runtime and the source generator in every project that declares CQRS handlers:

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

`GeWuYou.GFramework.Cqrs` supplies the runtime registry contracts (`ICqrsHandlerRegistry`, `CqrsHandlerRegistryAttribute`, invoker descriptors) required by the generator and brings in `GeWuYou.GFramework.Cqrs.Abstractions` (`IRequestHandler<TRequest, TResponse>`, `INotificationHandler<TNotification>`, `IStreamRequestHandler<TRequest, TResponse>`).

A shared contracts library that declares only message records (requests/notifications) needs only `GeWuYou.GFramework.Cqrs.Abstractions`.

## Before and after {#before-after}

**Before** (runtime assembly scanning relies on reflection, adds startup scanning overhead, and is incompatible with NativeAOT trimming due to `RequiresUnreferencedCode`):

```csharp
using System.Reflection;
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Composition;

public static class ManualCqrsSetup
{
    public static void Configure(IServiceCollection services, Assembly handlerAssembly)
    {
        services.AddCqrsRuntime();
        // Scans handler types via reflection at startup
        services.AddCqrsHandlersFromAssembly(handlerAssembly);
    }
}
```

**After** (zero-reflection generated registry and scoped pipeline from `Samples/CqrsPipelineDemo/Program.cs`):

<<< ../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline{csharp}

## Register handlers {#register}

When the host and handlers live in the same project, call the generated `CqrsRegistration.CreateRegistry()` factory in your composition root:

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddCqrsRuntime();
services.AddCqrsHandlers(
    GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
```

## Register from a separate library {#separate-library}

Because the generated registry type and `CqrsRegistration` factory are `internal` to the handler assembly, expose a public registration facade in each handler library:

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Handlers;

public static class HandlerRegistration
{
    public static IServiceCollection AddHandlers(IServiceCollection services)
        => services.AddCqrsHandlers(
            GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
}
```

Reference the handler library from your host and wire both the runtime and the library facade before building the service provider:

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Host;

public static class HostComposition
{
    public static IServiceCollection Configure(IServiceCollection services)
    {
        services.AddCqrsRuntime();
        return MyGame.Handlers.HandlerRegistration.AddHandlers(services);
    }
}
```

## What the generator emits {#generated-output}

When an assembly contains at least one concrete closed handler implementing `IRequestHandler<,>`, `INotificationHandler<>`, or `IStreamRequestHandler<,>`, the generator emits `CqrsHandlerRegistry.g.cs`:

- Assembly-level `[assembly: CqrsHandlerRegistryAttribute(typeof(GFramework.Generated.Cqrs.__GFrameworkGeneratedCqrsHandlerRegistry))]` so `AddCqrsHandlersFromAssembly(...)` can also discover the generated registry without full reflection scanning.
- `internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry` implementing `ICqrsHandlerRegistry`, `ICqrsRequestInvokerProvider`, `IEnumeratesCqrsRequestInvokerDescriptors`, `ICqrsStreamInvokerProvider`, and `IEnumeratesCqrsStreamInvokerDescriptors` (plus `ICqrsNotificationInvokerProvider` and `IEnumeratesCqrsNotificationInvokerDescriptors` when supported by the referenced runtime).
- Static bridge methods (`InvokeRequestHandler0`, `InvokeStreamHandler0`, `InvokeNotificationHandler0`, ...) that cast and invoke each handler directly without runtime delegate compilation.
- `[CqrsHandlerLifetime]` support at handler class or assembly scope (`Transient`, `Scoped`, or `Singleton`; class-level overrides assembly-level, defaulting to `AddTransient`).
- Optional monomorphized mediator: adding `[assembly: GenerateCqrsMediator]` (with optional `TypeName` and `Namespace`) emits `CqrsMediator.g.cs`, exposing a public `CqrsMediator` implementing `ICqrsTypedRuntime` with concrete message overloads (skipping non-`public` message types).
- `internal static class CqrsRegistration` with `CreateRegistry()`.
- Optional `[assembly: CqrsReflectionFallbackAttribute(...)]` metadata when an inaccessible or exotic handler shape requires targeted runtime recovery.

::: info Empty handler projects
If a project has no concrete CQRS handler classes (or does not reference `GeWuYou.GFramework.Cqrs`), the generator skips emitting `CqrsHandlerRegistry.g.cs` so no unused types are added.
:::

## Reflection fallback & dynamic assemblies {#fallback}

Use `services.AddCqrsHandlersFromAssembly(assembly)` when loading plugin/mod assemblies dynamically at runtime or when a handler shape triggers assembly-level fallback metadata. When the target assembly was compiled with `GeWuYou.GFramework.Cqrs.SourceGenerators`, `AddCqrsHandlersFromAssembly` automatically prefers its `[assembly: CqrsHandlerRegistryAttribute]` before falling back to reflection.

::: warning Open-generic and abstract handlers
The generator intentionally ignores `abstract` types and open-generic handler declarations (such as `class GenericHandler<T> : IRequestHandler<...>`). Register open-generic handlers explicitly in DI if your application uses them.
:::

## Diagnostics {#diagnostics}

| Diagnostic ID | Severity | Cause | Fix |
| --- | --- | --- | --- |
| `GF_Cqrs_001` | Error | One or more handlers require reflection fallback metadata, but `CqrsReflectionFallbackAttribute` is missing or incompatible in the referenced `GFramework.Cqrs` runtime | Upgrade `GeWuYou.GFramework.Cqrs` to match `GeWuYou.GFramework.Cqrs.SourceGenerators` |
| `GF_Cqrs_002` | Error | Referenced `GFramework.Cqrs` runtime does not expose the typed invoker descriptor factory signatures required by the generator | Upgrade `GeWuYou.GFramework.Cqrs` and `GeWuYou.GFramework.Cqrs.SourceGenerators` together to matching versions |

## Related pages {#related}

- [CQRS requests, notifications, and streams](../core/cqrs.md)
- [Dependency injection](../core/ioc.md)
- [Source generators overview](./index.md)
