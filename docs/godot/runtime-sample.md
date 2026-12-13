---
title: "Run the Godot Runtime Sample"
description: "Build, launch, and run headless smoke verification for Samples/GodotIntegration covering UI, scenes, pause, settings, saves, and coroutines."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiRoot", "GodotSceneFactory", "GodotPauseHandler", "GodotFileStorage", "GodotInputBindingStore", "GodotLog", "Timing"]
difficulty: "beginner"
---

# Run the Godot Runtime Sample {#overview}

`Samples/GodotIntegration` is the repository's reference Godot 4.8 .NET (`net10.0`) integration sample. It demonstrates two levels of integration in one project:
- **Full runtime scene (`Main.tscn`)**: Host composition (`DemoArchitecture`), typed UI routes (`DemoUiRoutes`), scene factory (`DemoSceneFactory`), pause stack (`GodotPauseHandler`), settings and input rebinding (`DemoPreferences`), saves (`DemoSave`), ECS stepping (`DemoEcsSystem`), logging (`GodotLoggingIntegration`), and coroutines.
- **Minimal quick-start scene (`GettingStarted/QuickStart.tscn`)**: Focused single-page + dialog + resource catalog + diagnostics bundle sample used across the getting-started guides.

## Build and Launch in the Editor

Use Godot 4.8 .NET (`net10.0`) and the repository .NET SDK. From the repository root:

```bash
dotnet build Samples/GodotIntegration/GodotIntegration.csproj -c Debug
godot --headless --editor --path Samples/GodotIntegration --import
godot --editor --path Samples/GodotIntegration
```

Run `Main.tscn` from the editor (or directly via `godot --path Samples/GodotIntegration`) and walk through the interactive flow:
1. Start a new game and move with **WASD**.
2. Press **Escape** to open the pause menu and confirm gameplay freezes.
3. Open **Settings**, rebind a key, save, and return to the main menu.
4. Close and restart the sample, then choose **Continue** to verify both saved gameplay state and persisted keybindings reload cleanly.

## Command-line Smoke Test {#smoke}

Run the automated headless smoke flow from the repository root to verify startup, gameplay, pause, settings, saving, and clean shutdown without launching a window:

```bash
godot --headless --path Samples/GodotIntegration -- --smoke
```

To verify cross-process save loading after restart, copy the N-format GUID printed by the first run and pass it to `--smoke-continue`:

```bash
godot --headless --path Samples/GodotIntegration -- --smoke-continue=<run-guid>
```

### Additional Verification Flows in `Samples/GodotIntegration`

| Command | What It Verifies |
| --- | --- |
| `godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke` | `QuickStartArchitecture` startup, typed `PackedScene` binding, failure cleanup, confirmation dialog, `ScorePage` subscriptions, and audio bus routing |
| `godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --diagnostics-example` | Allowlist-based local diagnostics ZIP export (`summary-only.zip`, `with-save.zip`, `oversized-save.zip`) |

::: tip Looking for a Complete Playable Game?
If you want to study a full arcade game with content packs, code mods, migrations, and layered Clean Architecture, move on to [Build a Godot game (Dodge the Creeps)](../tutorials/godot-complete-project.md) or [Structure an advanced Godot project](../tutorials/godot-advanced-project.md).
:::

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Minimal Godot Tutorial", "description": "Walk through QuickStart.tscn line by line with a single page and dialog.", "href": "/tutorials/godot-integration", "badge": "Tutorial" },
  { "title": "Compose a Godot Host", "description": "Learn GodotGameHost, AddGodotGameRuntime, and GodotAcceptance.", "href": "/godot/architecture", "badge": "Host" },
  { "title": "Build a Godot Game", "description": "Run and explore Dodge the Creeps with gameplay, UI, saves, and mods.", "href": "/tutorials/godot-complete-project", "badge": "Complete Game" }
]' />
