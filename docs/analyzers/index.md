---
title: "Analyzers"
description: "Configure compile-time Roslyn rules for file and partial-type size budgets, architectural layer boundaries, composition-root discipline, and lifecycle safety via .editorconfig."
---

# Analyzers {#overview}

`GeWuYou.GFramework.Analyzers` is a pure build-time Roslyn analyzer package (`PrivateAssets="all"`). It ships no runtime assemblies and introduces no transitive runtime dependencies. Framework and engine symbols are discovered dynamically from the compilation, so the package works independently across GFramework versions or standalone C# projects.

## Install {#install}

Add the package to a consumer project or a solution-level `Directory.Build.props`:

```bash
dotnet add package GeWuYou.GFramework.Analyzers
```

```xml
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Analyzers" Version="1.4.0">
    <PrivateAssets>all</PrivateAssets>
    <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
  </PackageReference>
</ItemGroup>
```

## Diagnostic rules {#rules}

| Rule ID | Category | Default severity | Activation | Summary |
| --- | --- | --- | --- | --- |
| `GF_Size_001` | `GFramework.Size` | `Warning` | Active when `gframework_size.max_file_lines > 0` | Enforces per-file line count ceilings for non-generated C# files (physical lines matching `wc -l` by default) |
| `GF_Size_002` | `GFramework.Size` | `Warning` | Active when `max_partial_type_lines > 0` or `max_partial_files > 0` | Aggregates symbol-level lines and file count across multi-file `partial` types |
| `GF_Size_003` | `GFramework.Size` | `Warning` | Enabled by default | Rejects mechanical numbered split filenames such as `Foo.Part1.cs` or `Foo_part2.cs` |
| `GF_Arch_001` | `GFramework.Architecture` | `Error` | Active when `gframework_arch.forbidden_namespaces` is non-empty | Checks `using` directives, signatures, generic type arguments, and operations against forbidden namespace patterns |
| `GF_Arch_002` | `GFramework.Architecture` | `Warning` | Enabled automatically when `GFramework.Core.Abstractions` is referenced | Forbids accessing `IArchitecture.Services` or injecting/resolving container interfaces outside composition roots |
| `GF_Life_001` | `GFramework.Lifecycle` | `Error` | Active when `IResourceManager` / `IResourceHandle<T>` exist in compilation | Rejects discarded `Acquire`/`AcquireAsync`/`Retain` leases and inline `.Resource` dereferences |
| `GF_Life_002` | `GFramework.Lifecycle` | `Warning` | Active when `IEventBus` / `IPauseStackManager` exist in compilation | Flags discarded `Subscribe`/`SubscribeWithContext`/`PauseScope`/`Push` handles (explicit `_ =` discards are allowed) |
| `GF_Life_003` | `GFramework.Lifecycle` | `Warning` | Inside `Godot.Node`, `SceneBehaviorBase<T>`, `IGodotUiLifecycle`, `GodotUiView`, `IAsyncArchitectureHost`, or configured files | Flags `ConfigureAwait(false)` where continuations must preserve the host `SynchronizationContext` |
| `GF_Config_001` | `GFramework.Configuration` | `Warning` | Triggered on unparseable option values | Reports invalid `gframework_size.*` or `gframework_arch.*` `.editorconfig` values |

## `.editorconfig` options {#options}

| Option key | Accepted values | Default | Purpose |
| --- | --- | --- | --- |
| `gframework_size.max_file_lines` | Non-negative integer or `none` | Disabled | Single-file line ceiling (`0` or `none` disables) |
| `gframework_size.count_mode` | `physical` \| `non_blank` | `physical` | Line counting mode for size rules |
| `gframework_size.max_partial_type_lines` | Non-negative integer or `none` | Disabled | Aggregate line ceiling across multi-file `partial` types |
| `gframework_size.max_partial_files` | Non-negative integer or `none` | Disabled | Maximum non-generated files spanned by one `partial` type |
| `gframework_size.forbid_numbered_split_names` | `true` \| `false` | `true` | Enables or disables `GF_Size_003` |
| `gframework_arch.forbidden_namespaces` | Comma- or semicolon-separated patterns | Empty | Forbidden namespace patterns (`Godot`, `Godot.*`, `*.Net.*`) |
| `gframework_arch.allowed_namespaces` | Comma- or semicolon-separated patterns | Empty | Exception patterns that override `forbidden_namespaces` |
| `gframework_arch.composition_root` | `true` \| `false` | `false` | Marks composition-root or test files exempt from `GF_Arch_002` |
| `gframework_arch.enforce_composition_root` | `true` \| `false` | Auto | Explicitly enables or disables `GF_Arch_002` |
| `gframework_arch.require_synchronization_context` | `true` \| `false` | Auto | Explicitly enables or disables `GF_Life_003` |

### Layered configuration example {#example}

```ini
root = true

[*.cs]
dotnet_diagnostic.GF_Size_001.severity = error
dotnet_diagnostic.GF_Size_003.severity = error
dotnet_diagnostic.GF_Arch_001.severity = error
dotnet_diagnostic.GF_Arch_002.severity = error
dotnet_diagnostic.GF_Life_001.severity = error
dotnet_diagnostic.GF_Life_002.severity = error
dotnet_diagnostic.GF_Life_003.severity = error
dotnet_diagnostic.GF_Config_001.severity = error

[src/**.cs]
gframework_size.max_file_lines = 500
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*

[game/**.cs]
gframework_size.max_file_lines = 500

[game/presentation/**.cs]
gframework_arch.forbidden_namespaces = System.IO.*, *.Net.*
gframework_arch.allowed_namespaces = *.Net.Contracts

[tests/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true

[game/acceptance/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
```

## Namespace pattern semantics {#patterns}

- **Exact match** (`Godot`): matches only namespace `Godot`.
- **Subtree wildcard** (`Godot.*`): matches `Godot` and any descendant namespace such as `Godot.Collections`.
- **Segment wildcards** (`*.Net.*`, `*.Storage`): a standalone `*` segment matches zero or more namespace segments; intra-segment `*` (`*Storage`) matches any characters within that segment.
- **Namespace-level matching**: both `gframework_arch.forbidden_namespaces` and `gframework_arch.allowed_namespaces` match namespace names rather than individual type names, so an allowlist pattern exempts the entire matching namespace.
- **Allowlist precedence**: any namespace matching `gframework_arch.allowed_namespaces` overrides `forbidden_namespaces`.

## Composition roots and generated code {#exemptions}

- `GF_Arch_002` automatically exempts subclasses of `GFramework.Core.Architectures.Architecture`, implementations of `IArchitectureModule` and `IAsyncArchitectureHost`, static `this IServiceCollection` registration extension methods, and host root types that hold `IArchitecture` solely to invoke lifecycle methods such as `InitializeAsync` and `DisposeAsync`.
- Generated files (`*.g.cs`, `*.designer.cs`, `*.generated.cs`, `<auto-generated>` headers, and directories marked `generated_code = true` in `.editorconfig`) are skipped automatically.
- Narrow exceptions can use standard `#pragma warning disable <ID>` or path-scoped `dotnet_diagnostic.<ID>.severity = none`.
