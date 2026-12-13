---
title: "Integrate Godot"
description: "Build and run a minimal Godot 4.8 .NET scene that initializes GFramework services, opens a typed PackedScene page, completes a dialog, and passes headless smoke verification."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["Architecture", "IAsyncArchitectureHost", "GameRuntimeModule", "GodotUiRoot", "UiRegistry", "RegisterGodotScene", "RegisterGodotDialog", "UiDialogContext<TResult>"]
difficulty: "beginner"
---

# Integrate Godot {#overview}

In this tutorial you will run and walk through `Samples/GodotIntegration/GettingStarted/QuickStart.tscn` — the smallest complete Godot 4.8 .NET scene using GFramework. By the end, you will understand how a Godot host composes startup components, mounts `GodotUiRoot`, opens a typed `PackedScene` page, awaits a typed `bool` confirmation dialog, and shuts down services cleanly.

## Prerequisites & Goal

- **Prerequisites**: Godot 4.8 .NET (`net10.0`) and the repository .NET SDK (see [Installation requirements](../getting-started/installation.md#requirements)).
- **Goal**: Launch a working Godot scene, inspect the architecture wiring in `QuickStartArchitecture.cs` and `QuickStartConfirm.cs`, and verify the flow headlessly with `--quickstart-smoke`.

```mermaid
flowchart LR
    Root["QuickStartRoot (_Ready)"] --> Arch["QuickStartArchitecture.InitializeAsync"]
    Arch --> Res["QuickStartResources (order: -100)"]
    Res --> Start["StartHostAsync -> AttachUiAsync"]
    Start --> Page["Open PageRoute (QuickStartPage)"]
    Page --> Dialog["Open ConfirmRoute (UiDialogRoute<string, bool>)"]
    Dialog --> Result["CompleteAsync(true) / CloseAsync()"]
    Result --> Stop["OnStoppingAsync -> UiService.StopAsync -> OnStoppedAsync"]
```

## Build and run {#run}

Use Godot 4.8 .NET (`net10.0`) and the repository SDK. Run from the repository root:

```bash
dotnet build Samples/GodotIntegration/GodotIntegration.csproj -c Debug
godot --headless --editor --path Samples/GodotIntegration --import
godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn
```

When the window opens:
1. The main page displays a title loaded by application key (`"welcome"`) from `QuickStartResources`.
2. Click the action button to open the modal confirmation dialog.
3. Choose **Accept** or **Cancel**; the page status updates to `Confirmed` or `Cancelled`.

## Compose services and views {#composition}

`QuickStartRoot` holds the exported `PackedScene` references and `GodotUiRoot`, while `QuickStartArchitecture` keeps all DI container access confined to the composition root:

- `services.AddComponent<QuickStartResources>(order: -100)` guarantees resources load **before** UI opens.
- `GameRuntimeModule` registers `IUiService` so UI stops deterministically before `OnStoppedAsync` detaches native nodes.
- `routes.RegisterGodotScene<QuickStartPage, int>` binds the detached page root before `GodotUiRoot` mounts it; if the root type mismatches or binding throws, the factory frees the new node automatically.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

## Return a result and close {#dialog}

`RegisterGodotDialog` connects a `UiDialogRoute<string, bool>` to `QuickStartConfirm`. Instead of passing raw callbacks back to the host, the dialog uses `UiDialogContext<bool>` to either resolve a typed result (`CompleteAsync(result: true)`) or dismiss (`CloseAsync()`). Every button signal routes through `root.RunResponse` so async exceptions stay observed by the host.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

::: tip Keep Native Teardown Ordered
Notice `QuickStartArchitecture` splits shutdown into `OnStoppingAsync` (stop host actions while UI is still alive), `GameRuntimeModule` stop (`UiService.StopAsync()`), and `OnStoppedAsync` (detach `GodotUiRoot`). Never free `GodotUiRoot` while `UiService` is still running.
:::

## Smoke test {#smoke}

Run the automated headless verification from the repository root:

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke
```

The smoke test verifies page binding, automatic instance cleanup after scene registration failures, confirmation and dismissal dialog results, `ScorePage` open-lifetime subscriptions, audio bus routing, and clean shutdown.

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Build a Godot Game (Dodge the Creeps)", "description": "Combine gameplay loops, pause stacks, settings, saves, and mods in a full playable sample.", "href": "/tutorials/godot-complete-project", "badge": "Next Tutorial" },
  { "title": "Compose a Godot Host", "description": "Simplify host startup, quit confirmation, and acceptance runs with GodotGameHost.", "href": "/godot/architecture", "badge": "Reference" },
  { "title": "Mount Godot UI", "description": "Dive deeper into IGodotUiLifecycle, RegisterGodotDialogScene, and GodotUiMotion.", "href": "/godot/ui", "badge": "UI Guide" }
]' />
