---
title: "5-Minute Quickstart"
description: "Run Samples/MinimalGameLoop in 5 minutes and walk step by step through reactive HP and wave state, IDisposable combat event subscriptions, InputBuffer dodge windows, StateMachine transitions, and deterministic teardown."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 10 Console"
key_apis: ["Architecture", "AddComponent", "BindableProperty<T>", "IEventBus", "IStateMachine", "StateMachine", "InputBuffer", "InitializeAsync", "DestroyAsync"]
difficulty: "beginner"
---

# 5-Minute Quickstart {#overview}

The fastest way to understand a game framework is not reading abstract diagrams—it is running a real, albeit tiny, game loop and seeing every piece click together.

In the next 5 minutes you will run **`Samples/MinimalGameLoop`**, an engine-free 3-wave dungeon survival loop. No Godot install or database required—just the .NET SDK—and you will see GFramework's four core building blocks working side by side.

::: info Looking for a pure non-game DI host reference?
If you want a minimal comparison between plain `.NET` DI and an `Architecture` composition root without game mechanics, `Samples/MinimalApp` remains available—see [First C# Application (7 Steps)](../tutorials/basic/index.md).
:::

## What You Are Building {#what-you-build}

In this 3-wave survival loop, your hero starts with **100 HP** and must survive three escalating encounters:

- **Reactive state (`PlayerState`)**: `BindableProperty<int>` holds `Hp` and `Wave`, pushing changes to the HUD automatically without polling.
- **Decoupled events (`IEventBus`)**: combat resolution publishes `PlayerDamagedEvent` and `WaveClearedEvent`, while `CombatHud` tracks and disposes every `IDisposable` subscription cleanly in reverse order.
- **Action input buffering (`InputBuffer`)**: gives the player a **0.20s** dodge forgiveness window—pressing dodge 0.12s early avoids a heavy strike cleanly, while pressing 0.35s early expires and lands a hit.
- **Managed state machine (`StateMachine`)**: enforces legal phase transitions (`ExploringState` → `CombatState` → `ExploringState` / `VictoryState` / `GameOverState`) and stops deterministically on shutdown.

```mermaid
stateDiagram-v2
    [*] --> ExploringState: "BeginRunAsync()"
    ExploringState --> CombatState: "ResolveWaveAsync()"
    CombatState --> ExploringState: "Alive & waves remaining"
    CombatState --> VictoryState: "Cleared wave 3"
    CombatState --> GameOverState: "HP reaches 0"
    VictoryState --> [*]
    GameOverState --> [*]
```

## Step 1: Run `MinimalGameLoop` {#run}

From the repository root, run the sample (see [Environment & SDK Requirements](./installation.md#requirements) and `global.json` for the SDK version):

```bash
dotnet run --project Samples/MinimalGameLoop -c Release
```

### Expected Console Output

Watch how HP updates, dodge buffering, combat events, and state transitions line up across the three waves:

```text
[HUD] HP = 100/100
info: MinimalGameLoop.ExploringState[0]
      Entered ExploringState (from None)
--- Wave 1: Goblin Ambush (30 dmg, no dodge) ---
info: MinimalGameLoop.CombatState[0]
      Entered CombatState (from ExploringState)
[HUD] HP = 70/100
[Event] Took 30 damage. Remaining HP: 70
[Event] Wave 1/3 cleared (HP 70).
info: MinimalGameLoop.CombatState[0]
      Exited CombatState (to ExploringState)
info: MinimalGameLoop.ExploringState[0]
      Entered ExploringState (from CombatState)
--- Wave 2: Orc Heavy Strike (45 dmg, dodge buffered 0.12s early) ---
info: MinimalGameLoop.CombatService[0]
      Buffered 'dodge' input for 0.20s
info: MinimalGameLoop.CombatState[0]
      Entered CombatState (from ExploringState)
[Event] Dodged incoming hit! Remaining HP: 70
[Event] Wave 2/3 cleared (HP 70).
info: MinimalGameLoop.CombatState[0]
      Exited CombatState (to ExploringState)
info: MinimalGameLoop.ExploringState[0]
      Entered ExploringState (from CombatState)
--- Wave 3: Dungeon Boss (25 dmg, dodge buffered 0.35s early -> expired) ---
info: MinimalGameLoop.CombatService[0]
      Buffered 'dodge' input for 0.20s
info: MinimalGameLoop.CombatState[0]
      Entered CombatState (from ExploringState)
[HUD] HP = 45/100
[Event] Took 25 damage. Remaining HP: 45
[Event] Wave 3/3 cleared (HP 45).
info: MinimalGameLoop.CombatState[0]
      Exited CombatState (to VictoryState)
info: MinimalGameLoop.VictoryState[0]
      Entered VictoryState! All dungeon waves cleared.
Run finished in VictoryState with 45/100 HP.
```

Notice Wave 2: because HP did not change, `[HUD] HP = ...` is **not needlessly re-emitted**, while `[Event] Dodged incoming hit!` still fires so VFX/audio can react. In Wave 3, buffering dodge 0.35s early expires past the 0.20s window, so the hero takes 25 damage and clears the run at 45/100 HP in `VictoryState`.

## Step 2: Compose the Game Architecture {#services}

Open `Samples/MinimalGameLoop/GameArchitecture.cs`. `GameArchitecture` is your game's **single composition root**: `ConfigureServices` only declares DI registrations and lifecycle components—never resolving instances or triggering side effects during configuration.

<<< ../../Samples/MinimalGameLoop/GameArchitecture.cs#game-architecture{csharp}

Three details here capture most of GFramework's philosophy:

1. **Zero forced base classes for ordinary game logic**: `PlayerState`, `InputBuffer`, and `CombatService` are plain C# types wired with standard constructor injection and registered with `AddSingleton`.
2. **Explicit console logging**: `GeWuYou.GFramework.Core` does not bundle console logging transitively, so standalone console hosts explicitly call `services.AddLogging(builder => builder.AddSimpleConsole())`. When you move this logic into Godot, you swap in `GodotLoggerProvider` without touching a line of gameplay code.
3. **When to use `AddComponent<T>`**: use `AddComponent<T>` only for lifecycle participants like `IStateMachine` that need ordered startup and reverse-order teardown; keep passive services on plain `AddSingleton`. See [Core-only lifecycle example](../core/architecture.md#core-only).

## Step 3: React to State & Combat Events Safely {#events}

Next, inspect `Samples/MinimalGameLoop/CombatHud.cs`. In a full game, this layer corresponds to your Godot HUD panel, health bar animations, or hit-SFX triggers.

<<< ../../Samples/MinimalGameLoop/CombatHud.cs#combat-events{csharp}

Why model `Hp` as a `BindableProperty<int>` while publishing damage and wave clears through `IEventBus`?

- **Current state values** (HP, gold, active wave) belong in `BindableProperty<T>`: `RegisterWithInitValue` pushes the initial value immediately on subscribe and notifies only when the value actually changes.
- **Discrete gameplay facts** (dodged a strike, took 30 damage, cleared Wave 2) belong on `IEventBus`: even when HP stays at 70 on a successful dodge, downstream feedback systems still know a dodge happened.
- **Always capture and dispose `IDisposable` handles**: every subscription handle is stored and disposed in reverse order inside `Dispose()`, mirroring how you clean up subscriptions in a Godot node's `_ExitTree()`.

## Step 4: Drive the State Machine & Input Buffer {#program}

Finally, look at `Samples/MinimalGameLoop/Program.cs`: it creates `GameArchitecture`, awaits `InitializeAsync()`, resolves the entry services, attaches `CombatHud`, plays through the three waves, and guarantees deterministic cleanup via `DestroyAsync()` inside `finally`.

<<< ../../Samples/MinimalGameLoop/Program.cs#game-loop-entry{csharp}

Inside `CombatService.ResolveWaveAsync`, each wave follows one clear rhythm: transition to `CombatState`, advance `InputBuffer` by `elapsedSeconds`, call `TryConsume("dodge")`, apply damage if not dodged, publish `PlayerDamagedEvent` and `WaveClearedEvent`, and transition to `GameOverState`, `VictoryState`, or back to `ExploringState`.

## Step 5: Trace the Lifecycle & State Transitions {#lifecycle}

Here is the full startup-to-shutdown sequence so you always know what runs when:

```mermaid
sequenceDiagram
    participant Main as "Program.cs"
    participant Arch as "GameArchitecture"
    participant SM as "StateMachine (AddComponent)"
    participant Hud as "CombatHud (IDisposable)"
    participant Combat as "CombatService"

    Main->>Arch: "await InitializeAsync()"
    Arch->>Arch: "ConfigureServices() -> BuildServiceProvider()"
    Arch->>SM: "Start lifecycle components in order"
    Main->>Hud: "new CombatHud(playerState, eventBus)"
    Hud-->>Main: "Immediately emits initial [HUD] HP = 100/100"
    Main->>Combat: "BeginRunAsync() -> ExploringState"
    Main->>Combat: "ResolveWaveAsync() x 3"
    Combat->>SM: "Exploring -> Combat -> ... -> VictoryState"
    Main->>Hud: "using exits -> disposes 3 handles in reverse order"
    Main->>Arch: "finally: await DestroyAsync()"
    Arch->>SM: "Stop StateMachine in reverse startup order"
    Arch->>Arch: "Dispose DI container & logger factory"
```

| Phase | Method | Responsibility & Rules |
| --- | --- | --- |
| Configuration | `ConfigureServices(IServiceCollection)` | Declare service descriptors and `AddComponent<T>` only—**never** resolve instances here |
| Startup | `InitializeAsync(CancellationToken)` | Validates descriptors, builds the container once, starts components in ascending `order`, then calls `OnStarted()` |
| Runtime | `Services.GetRequiredService<T>()` | Used strictly inside the composition root or host entrypoint; domain services receive collaborators via constructors |
| Shutdown | `DestroyAsync()` / `DisposeAsync()` | Stops started components in reverse order, then disposes DI-owned services and logger factories; idempotent on repeat calls |

## Step 6: Replicate in Your Own Project {#new-project}

Ready to build this same skeleton in a fresh `.NET 10` project outside this repository?

```bash
dotnet new console -n MyDungeonLoop
cd MyDungeonLoop
dotnet add package GeWuYou.GFramework.Core
dotnet add package GeWuYou.GFramework.Gameplay.Timing
dotnet add package Microsoft.Extensions.Logging.Console
```

Create your own `GameArchitecture`, `PlayerState`, `CombatService`, and state classes following `Samples/MinimalGameLoop`, and wrap `DestroyAsync()` in `try / finally` (or `await using`). When you are ready to write unit tests, add `GeWuYou.GFramework.Testing` to assert every wave outcome with `TestArchitectureHarness` and `EventRecorder<TEvent>`.

## Common Pitfalls {#pitfalls}

- **Forgetting `Microsoft.Extensions.Logging.Console` in a standalone console app**: `GFramework.Core` does not bring in the console logging package transitively. Install it explicitly and call `builder.AddSimpleConsole()` inside `ConfigureServices`.
- **Discarding the `IDisposable` returned by `eventBus.Subscribe(...)` or `Hp.RegisterWithInitValue(...)`**: leaked subscriptions keep destroyed UI alive and throw on future events. Installing `GeWuYou.GFramework.Analyzers` catches bare discards via `GF_Life_002` with a one-click CodeFix.
- **Bypassing state guards with ad-hoc booleans instead of `CanTransitionTo`**: let each `StateBase` enforce its own legal exits (notice how `VictoryState` and `GameOverState` return `false` from `CanTransitionTo`), keeping illegal phase jumps impossible.
- **Copy-pasting `.ConfigureAwait(false)` from `Program.cs` into a Godot node**: console apps have no main-thread synchronization context, so `.ConfigureAwait(false)` is fine here; inside Godot nodes or UI views, omit it or use `.ConfigureAwait(true)` so you never touch scene nodes from a thread-pool thread.

## Where to Go Next {#next}

<NextStepCards :columns="2" :items='[{"badge":"Godot 4.8","title":"Build a Godot Game","description":"Bring this exact mental model into Godot 4.8: scene routing, async loading, gamepad input, saves, and engine-free unit tests.","href":"/tutorials/godot-complete-project.html"},{"badge":"Minimal Godot","title":"Integrate Godot","description":"Mount your first typed Godot 4.8 scene, UI route, and resource index in minutes.","href":"/tutorials/godot-integration.html"},{"badge":"Deep Dive","title":"Async State Machine (HFSM)","description":"Learn hierarchical parent/child states, zero-reflection typed payloads, and reentrant transition queues.","href":"/core/state-machine.html"},{"badge":"Pure DI Reference","title":"First C# Application (7 Steps)","description":"Walk through Samples/MinimalApp file by file if you want a pure non-game DI host reference.","href":"/tutorials/basic/index.html"}]' />
