---
title: "Build a Godot Game"
description: "Walk through a production-ready Godot 4.8 .NET project skeleton combining Samples/DodgeTheCreeps with GFramework v5.0: Godot.All, GodotGameStrict, threaded scene loading, gamepad input bridging, safe area, settings reset, snapshot saves, and engine-free unit tests."
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Testing"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SceneRouter", "UiService", "GodotThreadedResourceLoader", "GodotUiInputBridge", "GodotSafeAreaContainer", "PauseStackManager", "ISettingsSystem", "ScopedStorage", "VersionedDocumentStore<T>", "GuardedDocumentSlot<T>", "TestArchitectureHarness", "ManualTimeSource", "InMemoryStorage"]
difficulty: "intermediate"
---

# Build a Godot Game {#overview}

In the spirit of Godot's own *"Your first 2D game"* walkthrough, this tutorial guides you step by step through a **shippable** Godot 4.8 `.NET` project skeleton. We use the complete playable arcade sample `Samples/DodgeTheCreeps` as our concrete backbone, while weaving in **GFramework v5.0** production capabilities—one-line `GeWuYou.GFramework.Godot.All` setup with the `GodotGameStrict` / `GodotStrict` analyzer presets, threaded async scene loading, gamepad focus recovery and dynamic glyphs, notch-safe HUD layout, fine-grained settings reset, async snapshot saves, and millisecond engine-free unit tests.

## Rule #1: What Godot Owns vs. What GFramework Owns {#boundary}

Before writing a single line of code, keep this division of labor front and center:

> **Godot owns scenes, physics, and rendering; GFramework owns state, flow, saves, input feel, and testable logic.**

Whenever you wonder *"Should this live in a Godot `Node` script or inside a GFramework service?"*, check this boundary map:

```mermaid
flowchart TD
    subgraph GodotTree["Godot SceneTree (Presentation, Physics, Per-Frame Updates)"]
        World["DodgeWorld (Spawner nodes & collision signals)"]
        Player["DodgePlayer (_Process movement, clamping, animations)"]
        SafeArea["GodotSafeAreaContainer (Notch & rounded-corner HUD insets)"]
    end

    subgraph Host["Composition Root Host (DodgeApp / GodotGameHost)"]
        Services["SceneRouter + UiService + PauseStackManager"]
        Input["GodotUiInputBridge (Cancel / Focus recovery / Gamepad glyphs / Stick deadzone)"]
        Loader["GodotThreadedResourceLoader (Background async & additive scene loading)"]
    end

    subgraph DataAndTest["Data, Persistence & Pure C# Tests (Engine-Free)"]
        Storage["GodotFileStorage -> ScopedStorage -> VersionedDocumentStore / GuardedSaveWorkflow"]
        Settings["ISettingsSystem.ResetAsync<T> (Separated data & applicators)"]
        Tests["GeWuYou.GFramework.Testing (TestArchitectureHarness / ManualTimeSource / InMemoryStorage)"]
    end

    Player -->|"Input & collision facts"| World
    World -->|"Emits signals/events, never owns menus"| Services
    Services --> SafeArea
    Input --> Services
    Loader --> Services
    Services --> Storage
    Services --> Settings
    Tests -.->|"Verifies logic in ms without Godot"| DataAndTest
```

## Step 1: Project Setup & Compile-Time Guardrails {#prepare}

When starting your own Godot 4.8 `.NET` game project, installation is a single command (see [Installation & Packages](../getting-started/installation.md#requirements) for SDK and Godot prerequisites):

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

Then turn on the **`GodotGameStrict`** (or `GodotStrict`) analyzer preset in your `.csproj`:

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.0.0" />
  </ItemGroup>
</Project>
```

**Why turn on `GodotGameStrict` / `GodotStrict` on day one?** Because the compiler immediately flags the bugs that bite Godot C# games hardest in production: discarding `IDisposable` event/pause handles (`GF_Life_002`), uncaptured resource leases (`GF_Life_001`), calling `.ConfigureAwait(false)` inside a Godot node (`GF_Life_003`), leaking `IServiceProvider` as a service locator (`GF_Arch_002`), runtime reflection (`GF_Reflect_001`), non-deterministic clocks/RNG (`GF_Det_001`), and allocating LINQ/collections inside `_Process` hot paths (`GF_Godot_004`). Seven common rules even ship with one-click IDE CodeFixes.

## Step 2: Run the Complete Playable Sample First {#project}

See the full architecture running live before inspecting the wiring. From the repository root, build and launch `Samples/DodgeTheCreeps`:

```bash
dotnet build Samples/DodgeTheCreeps/DodgeTheCreeps.csproj -c Debug
godot --headless --editor --path Samples/DodgeTheCreeps --import
godot --path Samples/DodgeTheCreeps
```

![Dodge the Creeps main menu showing New Game, Continue, Settings, Content, and Quit actions](/images/tutorials/dodge-the-creeps/menu.png)

Click **New Game**, play for a few seconds, press **Escape** to pause, open **Settings** on top of Pause, save your run, and return to the main menu to see **Continue** light up automatically. Now let's walk through how each layer fits together.

## Step 3: Keep Per-Frame Movement & Collisions in Godot Nodes {#player}

A common trap when adopting a framework is over-engineering—wrapping every frame of player movement in commands or bus events. **Don't do that.**

### Player movement {#player-movement}

Look at `DodgePlayer`: it is an ordinary Godot node that reads directional input, clamps to the viewport, and drives sprite animations without knowing anything about menus, saves, or UI routing:

<<< ../../Samples/DodgeTheCreeps/Gameplay/DodgePlayer.cs#tutorial-movement{csharp}

### Enemies, collisions, and scoring {#world}

`DodgeWorld` stays equally focused on the active run: stepping spawn timers, reading the active content catalog, updating score, and firing `RunEnded` on collision so the host—not the world node—decides how to retire the save and show Game Over:

<<< ../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-loop{csharp}

<<< ../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-collision{csharp}

## Step 4: Composition Root, Scene Router & Typed UI {#services}

Once gameplay nodes stay focused on gameplay, who coordinates menus, dialogs, scene transitions, and pause? Your **single composition root** (`DodgeApp` in `DodgeTheCreeps`, or a subclass of `GodotGameHost` in new projects).

### Declare every page and modal route in one place {#routes}

`DodgeRoutes` declares the main menu, HUD, Pause, Settings, and confirmation dialogs as **strongly typed routes**. Layers, input blocking (`BlocksWorldActionInput`), and pause policies (`PauseWhileVisible`) live together in one table—so a modal never accidentally lets enemies keep hitting the player underneath:

<<< ../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

### Wire services in `_Ready` {#compose}

Inside `_Ready`, the host wires everything once: it captures Godot's main-thread `SynchronizationContext` for `SynchronizationContextGameDispatcher`, mounts `GodotUiRoot`, registers `GodotPauseHandler` on the shared `PauseStackManager`, and connects `SceneRouter`, `UiService`, and `GodotUiInputBridge`:

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-services{csharp}

### Drive a run through application use cases {#start-game}

Menu buttons never call `ChangeSceneToFile` directly. They call application use cases like `StartGameAsync(bool restore)` on the host, which validates content readiness, restores a saved snapshot when requested, clears menu UI, mounts `"play"` through `SceneRouter`, and opens the HUD:

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-start-game{csharp}

## Step 5: Background Async Scene Loading (`GodotThreadedResourceLoader`) {#threaded-loading}

Once your levels grow beyond a single arcade screen into large tilemaps, textures, and audio banks, synchronous `ResourceLoader.Load` freezes the frame for noticeable seconds.

In GFramework, **`GodotThreadedResourceLoader`** wraps Godot's `ResourceLoader.LoadThreaded*` APIs with **monotonically increasing** `GodotThreadedLoadProgress` reporting, `CancellationToken` cancellation, and **preserved main-thread synchronization context** so `AddChild` never accidentally runs on a worker thread:

```csharp
using GFramework.Godot.Data;
using Godot;

var loader = new GodotThreadedResourceLoader();
var progress = new Progress<GodotThreadedLoadProgress>(
    p => loadingBar.Value = p.Progress * 100.0);

// 1. Load a heavy level PackedScene in the background while updating a progress bar
var levelScene = await loader.LoadAsync<PackedScene>(
    "res://scenes/world/chapter_01.tscn",
    progress,
    useSubThreads: true,
    cancellationToken: ct).ConfigureAwait(true);

// 2. Or load and mount an additive overlay scene without replacing the active main scene
Node hudOverlay = await loader.LoadSceneAdditiveAsync(
    "res://scenes/ui/hud_overlay.tscn",
    hudHost,
    progress,
    cancellationToken: ct).ConfigureAwait(true);
```

::: tip `SceneRouter` vs. `GodotThreadedResourceLoader`
`SceneRouter` owns primary scene transitions and teardown ordering. When a target scene or additive overlay is heavy enough to need a loading screen, call `GodotThreadedResourceLoader` inside your scene factory or transition step—they complement each other cleanly.
:::

## Step 6: Gamepad Focus Recovery, Dynamic Glyphs & Safe Area {#input-safe-area}

Two details immediately separate a prototype from a polished multi-platform release: **seamless keyboard/gamepad switching** and **safe-area HUD margins**.

### `GodotUiInputBridge`: Cancel, Focus Recovery, Glyphs & Stick Deadzones {#input-bridge}

`GodotUiInputBridge` goes well beyond dispatching `ui_cancel`. Adding one bridge node (or letting `AddGodotGameRuntime(..., GodotRuntimeOptions)` wire it automatically) gives you:

- **Automatic focus recovery**: If the player clicks empty space with the mouse and then picks up a gamepad, the next navigation press restores focus to the last valid control or `FocusRecoveryFallback`—no more "stuck controller in menus".
- **Live controller-family detection & glyph keys**: Automatically identifies `KeyboardMouse`, `Xbox`, `PlayStation`, `Nintendo`, `SteamDeck`, and `GenericGamepad` so button prompts update on the fly.
- **Radial stick deadzone & response curve**: Filter drift cleanly with `ShapeStick` / `ShapeAxis`.

```csharp
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.UI;
using Godot;

var inputBridge = new GodotUiInputBridge
{
    Service = _ui,
    RunAction = RunAction,
    UnhandledCancelAsync = () => _world is { IsRunning: true }
        ? _ui.ShowAsync(DodgeRoutes.Pause, _world.Score, _lifetime.Token)
        : Task.CompletedTask,
    EnableFocusRecovery = true,
    FocusRecoveryFallback = () => primaryMenuButton,
    StickInnerDeadzone = 0.2f,
    StickOuterThreshold = 0.95f,
    StickResponseExponent = 1.5f,
};

// Register custom glyph keys per controller family (falls back to "{family}.{action}", e.g. "ps.ui_accept")
inputBridge.GlyphResolver
    .RegisterDefaultGlyph("ui_accept", "kbm.enter")
    .RegisterGlyph("ui_accept", ControllerGlyphFamily.Xbox, "xbox.a")
    .RegisterGlyph("ui_accept", ControllerGlyphFamily.PlayStation, "ps.cross");

inputBridge.DeviceChanged += (_, _) =>
{
    confirmPromptIconKey = inputBridge.ResolveGlyphKey("ui_accept");
};
inputBridge.ActiveControllerFamilyChanged += (_, _) =>
{
    confirmPromptIconKey = inputBridge.ResolveGlyphKey("ui_accept");
};

AddChild(inputBridge);

// Read and shape left-stick movement with deadzone and response curve
var rawStick = Input.GetVector("move_left", "move_right", "move_up", "move_down");
var shapedMove = inputBridge.ShapeStick(rawStick);
```

### `GodotSafeAreaContainer`: Notch & Safe-Area Adaptation {#safe-area}

Targeting phones, tablets, or handhelds with notches and rounded corners? Wrap your HUD root inside **`GodotSafeAreaContainer`**. Built on `MarginContainer`, it reads `DisplayServer.GetDisplaySafeArea()`, reacts automatically to viewport resizes, and lets you layer your own extra margin on top:

```csharp
using GFramework.Godot.UI;

var safeArea = new GodotSafeAreaContainer
{
    Name = "HudSafeArea",
    ExtraPadding = SafeAreaInsets.Uniform(16),
    ApplyTop = true,
    ApplyBottom = true,
};
safeArea.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
hudRoot.AddChild(safeArea);
```

## Step 7: Nested Pause, Settings & Fine-Grained Reset {#pause-settings}

Back in `DodgeTheCreeps`, press **Escape** during a run to open Pause, then open **Settings** on top of it. Because each modal holds its own pause lease from the shared `PauseStackManager`, closing Settings leaves Pause active until you return to gameplay.

![Dodge the Creeps Settings modal displaying audio, language, and keybinding controls with save and cancel options](/images/tutorials/dodge-the-creeps/settings.png)

In `DodgeApp.Settings.cs`, edits happen on a draft copy with live preview; saving persists atomically and rolls back native audio/window state if writing fails:

<<< ../../Samples/DodgeTheCreeps/DodgeApp.Settings.cs#tutorial-save-settings{csharp}

When using the standard `ISettingsSystem` (separating pure `ISettingsData` models from Godot applicators such as `GodotAudioSettings`), `ResetAsync<T>` requires only `where T : class, ISettingsData, new()`. That means a *"Reset Audio to Defaults"* button can reset **only audio** and automatically re-apply every matching applicator without touching graphics or keybindings:

```csharp
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

// Reset a single pure settings data type; registered applicators (e.g. GodotAudioSettings) reapply automatically
await settingsSystem.ResetAsync<AudioSettings>(ct).ConfigureAwait(true);
await settingsSystem.SaveAllAsync(ct).ConfigureAwait(true);
```

## Step 8: Versioned Saves & Backup-Aware `ScopedStorage` {#save-confirm}

Two things terrify players: a crash mid-save corrupting their only file, or a game patch breaking old saves. `DodgeTheCreeps` writes self-contained snapshots atomically through `DodgeSaveStore` (built on `JsonSaveDocumentCodec` + `SaveMigrationGraph` + `IStorage`) and refreshes main-menu Continue availability:

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-save-game{csharp}

When scoping saves under a profile or slot prefix (such as `profile_1`), wrap your root `GodotFileStorage` in **`new ScopedStorage(rootStorage, prefix)`**—starting in v5.0, first-class snapshot and atomic exclusive-creation methods live directly on `IStorage`, so `ScopedStorage` forwards them automatically:

```csharp
using System.Text.Json;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using GFramework.Godot.Storage;
using GameJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

using var rootStorage = new GodotFileStorage(new GameJsonSerializer(MySaveJsonContext.Default));

// ScopedStorage forwards ReadSnapshotAsync / WriteSnapshotAsync / TryCreateSnapshotAsync natively on IStorage
var profileStorage = new ScopedStorage(rootStorage, "user://my_game/profile_1");

using var slot = new GuardedDocumentSlot<MySaveData>(
    profileStorage,
    "slots/slot_1.json",
    static data => JsonSerializer.SerializeToUtf8Bytes(data, MySaveJsonContext.Default.MySaveData),
    static bytes => JsonSerializer.Deserialize(bytes.Span, MySaveJsonContext.Default.MySaveData) is { } parsed
        ? DocumentParseResult.Valid(parsed)
        : DocumentParseResult.Corrupt<MySaveData>("Null payload."));
```

For full snapshot migration (`v1 -> v2`) and lossy-downgrade protection, see [Implement Saves](./save-system.md) and [Migrate Versioned Saves](./data-migration.md).

## Step 9: Deterministic Shutdown & Headless Smoke Checks {#shutdown}

### Graceful shutdown sequence {#shutdown-flow}

When the player clicks the window close button, abrupt termination risks corrupting an in-flight save or leaving native audio tearing down mid-mix. `DodgeApp.RequestQuit` cancels its lifetime token, awaits all observed tasks, stops UI, scenes, and mods in order, disposes pause and storage, and only then exits the scene tree:

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-shutdown{csharp}

### Headless smoke test & export {#export}

Run the headless smoke checks from the repository root to verify gameplay, pause, settings, and cross-process save loading in seconds:

```bash
godot --headless --path Samples/DodgeTheCreeps -- --smoke
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
```

Check stdout for `DODGE_SMOKE_RESULT PASS`, then pass the printed run ID to `--smoke-continue=<id>` or `--persistence-smoke-continue=<id>` to verify loading in a fresh process. For desktop exports, install matching Godot 4.8 `.NET` export templates and select **Windows Desktop** or **Linux Desktop** in the Export dialog.

## Step 10: Test Game Logic in Milliseconds Without Godot {#unit-testing}

We promised you could test your gameplay rules and persistence edge cases without launching Godot. Install **`GeWuYou.GFramework.Testing`** in a standard test project (NUnit, xUnit, MSTest, or TUnit):

```bash
dotnet add package GeWuYou.GFramework.Testing
```

Notice how **`TestArchitectureHarness`**, **`ManualTimeSource`**, fault-injectable **`InMemoryStorage`**, and **`EventRecorder<TEvent>`** let you verify cooldowns, events, and disk-full save failures deterministically in milliseconds:

```csharp
using System;
using System.IO;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Storage;
using GFramework.Gameplay.Timing;
using GFramework.Testing.Architectures;
using GFramework.Testing.Storage;
using GFramework.Testing.Time;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

[TestFixture]
[Category("Integration")]
public sealed class GameplayRuleTests
{
    private readonly record struct WaveClearedEvent(int WaveNumber);

    [Test]
    public async Task WaveCooldownEventAndDiskFullFailure_BehaveDeterministically()
    {
        // 1. Create a deterministic clock and a fault-injectable in-memory storage double
        var clock = new ManualTimeSource();
        var storage = new InMemoryStorage();

        // 2. Start a silent, isolated Architecture in one line with automatic async cleanup
        await using var harness = await TestArchitectureHarness.CreateStartedAsync(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IStorage>(storage);
        });

        // 3. Record published bus events and verify payload delivery
        using var waveEvents = harness.RecordEvents<WaveClearedEvent>();
        harness.EventBus.Publish(new WaveClearedEvent(WaveNumber: 3));
        Assert.That(waveEvents.Single().WaveNumber, Is.EqualTo(3));

        // 4. Advance exactly 60 frames (1 second) and verify a 1.0s dash cooldown becomes ready
        var cooldowns = new CooldownSet<string>(StringComparer.Ordinal);
        cooldowns.Start("dash", durationSeconds: 1.0);
        Assert.That(cooldowns.IsReady("dash"), Is.False);

        var elapsedBefore = clock.CurrentTime;
        clock.StepFrames(count: 60, dt: 1.0 / 60.0);
        cooldowns.Tick(clock.CurrentTime - elapsedBefore);
        Assert.That(cooldowns.IsReady("dash"), Is.True);

        // 5. Inject a one-shot disk-full write failure and assert unsaved dirty state is preserved
        storage.FailNext(StorageOperation.Write, new IOException("Disk full"), keyFilter: "slot_1.json");
        var hasUnsavedProgress = true;

        await Assert.ThrowsAsync<IOException>(async () =>
        {
            await storage.WriteAsync("slot_1.json", "{\"wave\":3}");
            hasUnsavedProgress = false;
        });

        Assert.That(hasUnsavedProgress, Is.True);
        Assert.That(await storage.ExistsAsync("slot_1.json"), Is.False);
    }
}
```

To see how a multi-project `Core` + `Godot` + `Tests` layout pairs pure unit tests with headless smoke checks, continue with [Structure an Advanced Godot Project](./godot-advanced-project.md) and [Test Game Rules and Use Cases](./unit-testing.md).

## Going Further: Assets, DLC & Mods {#content-extension}

- **Sample asset credits**: See [asset credits and licenses](https://github.com/GeWuYou/GFramework/blob/main/Samples/DodgeTheCreeps/ASSETS.md) and keep attribution intact when reusing sample assets.
- **DLC and mods**: Open the **Content** screen from the main menu to inspect and toggle content packs or authorized code mods. Follow [Content Packs](../game/content-packs.md) to add arenas and enemies, or [Code Mods](../game/code-mods.md) to expose controlled extension points—always keep content IDs stable so existing saves resolve cleanly.

![Dodge the Creeps Content selection screen listing official and third-party content packs and mod status](/images/tutorials/dodge-the-creeps/content.png)

## Common Pitfalls {#pitfalls}

1. **Calling `.ConfigureAwait(false)` on Godot's main thread**: After the `await` resumes on a thread-pool thread, touching `Label.Text`, `AddChild`, or `QueueFree` crashes or corrupts scene state. Keep `.ConfigureAwait(true)` (or omit it) in Godot host code—`GodotStrict` flags violations via `GF_Life_003` and offers a one-click CodeFix.
2. **Forgetting to dispose `IDisposable` handles from `IEventBus`, `BindableProperty<T>`, or `PauseStackManager`**: Freed scenes stay rooted by leaked subscriptions and throw `ObjectDisposedException` on the next event. Collect handles and dispose them in `_ExitTree` / `Dispose` (`GF_Life_002` catches bare discarded calls).
3. **Putting per-frame movement, camera smoothing, or input polling into CQRS commands**: Keep 60 Hz frame work directly in Godot `_Process`/`_PhysicsProcess` (or Arch ECS systems); reserve CQRS and application use cases for meaningful domain intents like starting a run, opening a chest, or saving progress.
4. **Constructing multiple `GodotFileStorage` instances for the same `user://` folder**: Each instance owns a separate per-key lock manager and will not serialize writes against other instances. Create one shared `GodotFileStorage` in the composition root and hand out `new ScopedStorage(rootStorage, "saves")` / `new ScopedStorage(rootStorage, "settings")`.

## Where to Go Next {#next}

<NextStepCards :columns="2" :items='[
  { "title": "Structure an Advanced Godot Project", "description": "Split pure C# rules and use cases into a standalone Core library with engine-free CI.", "href": "/tutorials/godot-advanced-project", "badge": "Next Tutorial" },
  { "title": "Implement Saves", "description": "Explore DodgeProgress, JsonSaveDocumentCodec, and atomic snapshot recovery in depth.", "href": "/tutorials/save-system", "badge": "Saves" },
  { "title": "Implement Nested Pause Menus", "description": "See how Pause and Settings hold independent PauseStackManager leases cleanly.", "href": "/tutorials/pause-system", "badge": "Pause" },
  { "title": "Test Game Rules and Use Cases", "description": "Combine GeWuYou.GFramework.Testing unit tests with headless Godot smoke verification.", "href": "/tutorials/unit-testing", "badge": "Testing" }
]' />
