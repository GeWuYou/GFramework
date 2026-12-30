---
title: "AI & LLM Docs Guide"
description: "Consume GFramework documentation with locale-isolated llms.txt, six modular low-token bundles, source-expanded Markdown mirrors, llms-manifest.json, and Context7."
packages: ["GeWuYou.GFramework"]
host: "AI Agents, IDE Assistants & MCP Clients"
key_apis: ["llms.txt", "llms-full.txt", "llms-manifest.json", "context7.json", "gft api", "gft ai sync"]
difficulty: "beginner"
---

# AI & LLM Docs Guide {#overview}

Every build of the GFramework documentation site compiles clean, locale-isolated, source-expanded Markdown artifacts directly from source files—eliminating HTML navigation noise, unexpanded code directives, and cross-locale token waste.

## Offline NuGet AI Discovery (`gft api` & `gft ai sync`) {#offline-ai-discovery}

Starting in `v5.1.0` (and expanded in `v5.2.0` with zero-DLL source-generated symbol metadata), `GeWuYou.GFramework.Analyzers`, `GeWuYou.GFramework.Godot.All`, and `GeWuYou.GFramework` passively pack two version-pinned AI assets inside the `.nupkg` (zero `buildTransitive` writes to your repository):

- `ai/capability-map.json`: machine-readable capability map (whose `capabilities` `entryTypes` are validated by CI against compiled Release API metadata, and whose `generatedSymbols` package/skill references are validated alongside it), listing exact `packageId`, `entryTypes`, source-generated types/attributes (`AudioBuses`, `InputActions`, `LocalizationKeys.RawKeyPattern`, `[SceneTree]`, `[GetNode]`, `[BindNodeSignal]`), headless escape hatches, `neverHandRoll` guardrails, and opt-in `whenNotToUse` guidance.
- `skills/gframework-*/SKILL.md`: focused `agentskills.io`-compliant consumer skills for Godot runtime/UI, persistence/saves, engine-free gameplay determinism, and source generators/analyzers.

Pair these NuGet-bundled assets with `gframework-game-tools 2.3.0` (`gft` CLI) so coding agents inspect the exact installed package version offline instead of guessing APIs or hand-rolling existing subsystems:

```bash
# 1. Discover installed capabilities, source-generated symbols, and XML docs offline
gft api search "storage"
gft api search "SceneTree"
gft api show GodotFileStorage --signatures   # Shorthand: gft api GodotFileStorage --signatures
gft api show LocalizationKeys.RawKeyPattern

# 2. Sync a bounded <= 4 KB index into AGENTS.md and copy skills into .agents/skills/gframework-*
gft ai sync

# 3. Enforce zero drift in CI, docs-only CI (--offline), or game_tools.toml [[gates.extra]]
gft ai sync --check
gft ai sync --check --offline
gft check-docs --json
```

## Choose the Right Ingestion Endpoint {#endpoints}

Pick the smallest artifact that covers your current task to minimize context usage and keep the model focused on the installed modules.

| Endpoint | Format | Locale Isolation | Best Used For |
| --- | --- | --- | --- |
| `https://gewuyou.github.io/GFramework/llms.txt` | `llmstxt.org` index | English only (in main sections) | Letting an agent discover page URLs, package hints, and modular bundles |
| `https://gewuyou.github.io/GFramework/zh-CN/llms.txt` | `llmstxt.org` index | Simplified Chinese only (in main sections) | Chinese-first assistants discovering ZH pages and modular bundles |
| `https://gewuyou.github.io/GFramework/llms-full.txt` | Concatenated Markdown | English only | Large-context models indexing the entire English site in one fetch |
| `https://gewuyou.github.io/GFramework/zh-CN/llms-full.txt` | Concatenated Markdown | Simplified Chinese only | Large-context models indexing the entire Simplified Chinese site |
| `https://gewuyou.github.io/GFramework/llms-manifest.json` | JSON (`schema_version: 1`) | Both locales tagged per entry | Programmatic retrieval, filtering by `packages`, `host`, `key_apis`, `headings`, or `approx_tokens` |
| `https://gewuyou.github.io/GFramework/<page>.md` | Single-page Markdown | Matches path (`<page>.md` vs `zh-CN/<page>.md`) | Fetching one exact guide with all VitePress `<<<` sample code expanded inline |

::: tip Avoid mixing locales
Keep a single agent session on either English (`/GFramework/llms*.txt` and `/GFramework/<page>.md`) or Simplified Chinese (`/GFramework/zh-CN/llms*.txt` and `/GFramework/zh-CN/<page>.md`). Mixing both doubles token consumption without adding new API facts.
:::

## Six Modular Low-Token Bundles {#bundles}

Instead of loading the entire documentation site, fetch only the topic bundle matching the packages installed in your project.

| Bundle ID | English URL | Simplified Chinese URL | Covered Scope |
| --- | --- | --- | --- |
| `getting-started` | `/GFramework/llms-getting-started.txt` | `/GFramework/zh-CN/llms-getting-started.txt` | Overview, architecture & selection matrices, installation, quickstart, task index, AI docs guide, and the 7-step `MinimalApp` tutorial |
| `core` | `/GFramework/llms-core.txt` | `/GFramework/zh-CN/llms-core.txt` | `Architecture`, DI, lifecycle, `ICqrsRuntime`, `IEventBus`, state machines, coroutines, resource leases, pause stack, and `Core.Abstractions` |
| `game` | `/GFramework/llms-game.txt` | `/GFramework/zh-CN/llms-game.txt` | Typed YAML/Schema configs, content packs, code mods, versioned saves, `StorageSnapshot`, UI/scene/input routing, `Gameplay.*`, and `Game.Abstractions` |
| `godot` | `/GFramework/llms-godot.txt` | `/GFramework/zh-CN/llms-godot.txt` | `GodotGameHost`, main-thread `IGameDispatcher`, native UI/scenes/splash, InputMap, signals, settings, and all three Godot project tutorials |
| `tooling` | `/GFramework/llms-tooling.txt` | `/GFramework/zh-CN/llms-tooling.txt` | All Roslyn source generators, `GeWuYou.GFramework.Analyzers` (`GF_*` rules), `gframework-game-tools`, API map, FAQ, and troubleshooting |
| `networking-ecs` | `/GFramework/llms-networking-ecs.txt` | `/GFramework/zh-CN/llms-networking-ecs.txt` | Host seat authority, zero-reflection codecs, Godot ENet, Steamworks transport & lobbies, Arch ECS systems, and multiplayer practices |

## Per-Page Markdown Mirrors & HTML Discovery {#mirrors}

Every HTML page on the site publishes a clean `.md` sibling at the matching route (for example, `getting-started/quick-start.html` maps to `getting-started/quick-start.md`). During the documentation build, each `.md` mirror automatically applies four transformations:

1. **Structured metadata header**: Prepends page title, summary, applicable `packages`, `host`, `key_apis`, canonical HTML URL, Markdown URL, and locale `llms.txt` root.
2. **Inline `<<<` code expansion**: Replaces every VitePress `<<<` snippet include (including `#region` extracts) with the actual compiled C# or config source and a `// Source: Samples/...` provenance header.
3. **Portable Markdown containers**: Converts VitePress `::: tip` / `::: warning` blocks into standard blockquotes and strips frontend Vue components.
4. **Absolute URL rewriting**: Rewrites relative `.md` links to published `.md` mirror URLs and relative `Samples/` links to commit-pinned GitHub `tree`/`blob` URLs.

### Automatic Discovery from HTML Pages

Agents or crawlers that land on an HTML documentation page can discover the clean Markdown mirror and the locale index directly from `<head>` without guessing URLs:

```html
<link rel="alternate" type="text/markdown" href="https://gewuyou.github.io/GFramework/getting-started/quick-start.md">
<link rel="describedby" type="text/markdown" href="https://gewuyou.github.io/GFramework/llms.txt">
```

## Programmatic Retrieval with `llms-manifest.json` {#manifest}

`https://gewuyou.github.io/GFramework/llms-manifest.json` exports a deterministic JSON index (`schema_version: 1`) containing:

- `source_sha`: Exact Git commit used to generate the build.
- `entrypoints`: Direct URLs for EN and ZH `llms.txt` and `llms-full.txt`.
- `bundles`: Summary of all 6 modular bundles with page counts and `en_approx_tokens` / `zh_approx_tokens`.
- `pages`: Every page's `locale`, `route`, `section`, `bundle`, `title`, `description`, `packages`, `host`, `key_apis`, `difficulty`, `html_url`, `markdown_url`, `headings`, and `approx_tokens`.

```bash
# Example: list all English pages related to GeWuYou.GFramework.Godot
curl -s https://gewuyou.github.io/GFramework/llms-manifest.json \
  | jq -r '.pages[] | select(.locale == "en" and (.packages | index("GeWuYou.GFramework.Godot"))) | "\(.approx_tokens)\t\(.markdown_url)"'
```

## Context7 Integration (`context7.json`) {#context7}

The repository root ships a verified [Context7 configuration](https://github.com/GeWuYou/GFramework/blob/main/context7.json) so Context7 MCP clients index `docs/` and `Samples/` cleanly while excluding test projects, benchmarks, build outputs, and internal engineering logs. It also encodes key GFramework invariants directly as Context7 rules:

- Keep DI container access strictly inside composition roots (`Architecture`, `IArchitectureModule`, `IAsyncArchitectureHost`, or `IServiceCollection` extensions); never inject `IServiceProvider` into domain services.
- Register ordinary services with standard `Microsoft.Extensions.DependencyInjection`; reserve `AddComponent<T>()` for ordered `Initialize`/`Destroy` lifecycle participants.
- Respect TFM boundaries (`net10.0` for all runtime and `*.Abstractions` packages including Godot 4.8 `.NET`; `netstandard2.0` for build-time source generators and analyzers).
- Install `*.SourceGenerators` only in consumer projects.
- Dispatch Godot scene-tree and `Control` mutations to the owning main thread via `IGameDispatcher` and dispose `IResourceHandle<T>`, `IEventBus` subscriptions, and pause scopes deterministically.
- Use `VersionedDocumentStore<T>`, `SaveCatalogStore<TEntry, TPayload>`, or `GuardedSaveWorkflow` with `IStorage` snapshot methods for atomic, fingerprint-guarded persistence.

## Pinning Docs to a Release Tag in Agent Instructions {#pinning}

The hosted documentation site tracks the latest published site revision, which may be ahead of the NuGet packages pinned in your game repository. For reproducible code generation, paste this snippet into your repository's `AGENTS.md`, `CLAUDE.md`, or Copilot instructions and replace `<tag>` with the release tag matching your installed packages:

```text
This project uses GFramework packages pinned to <tag>.
1. Verify resolved NuGet versions in our .csproj / Directory.Packages.props first.
2. For task entry points and version-matched APIs, start from https://github.com/GeWuYou/GFramework/blob/<tag>/docs/guides/index.md.
3. For low-token topic context on the latest docs, fetch only the relevant modular bundle from https://gewuyou.github.io/GFramework/llms.txt (e.g., llms-core.txt, llms-game.txt, llms-godot.txt).
4. Keep DI container access inside composition roots, use constructor injection in domain types, and dispose all event, pause, and resource lease handles deterministically.
```

See [Pin the guide to your dependencies](./guides/index.md#pinning) for full tagging instructions and historical version paths.
