---
title: "Verify mobile behavior"
description: "Checklists for frame budgets, background/resume lifecycle, storage safety, resource memory, and Godot exports on mobile devices."
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "IPauseStackManager"
  - "IResourceManager"
  - "VersionedDocumentStore<T>"
  - "IInputDeviceTracker"
difficulty: "intermediate"
---

# Verify mobile behavior {#overview}

Mobile devices combine tighter thermal and memory budgets with aggressive OS lifecycle interruptions (backgrounding, incoming calls, low-memory kills, and orientation/safe-area changes). Verify mobile readiness on real low-to-mid-tier hardware early instead of extrapolating from desktop performance.

## Lifecycle & interruption checklist {#lifecycle-checklist}

| Scenario | Expected game behavior | GFramework integration |
| --- | --- | --- |
| App moves to background (`NotificationApplicationPaused` / focus loss) | Pause simulation & audio cleanly; flush critical player settings and pending autosaves | Push a dedicated `PauseGroup` scope on `IPauseStackManager`; flush atomic saves via `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` and `SettingsModel`. |
| App returns to foreground (`NotificationApplicationResumed`) | Pop background pause scope; restore audio focus; verify network heartbeat/reconnect state | Keep pause tokens balanced using `IDisposable` scopes so double-resumes never underflow the pause stack. |
| OS terminates backgrounded process | Next launch loads last committed save without corruption | Rely on transactional snapshot/backup writes in [File storage and snapshots](../game/storage.md). |
| Screen rotation / cutout / DPI scaling | HUD stays inside safe area without clipped buttons or illegible text | Keep Godot `Control` anchors/containers responsive; validate UI readability across target aspect ratios. |

## Memory, assets & thermal budget {#resource-budget}

- **Track live asset leases**: Audit `IResourceManager` leases across scene transitions so textures, audio streams, and `PackedScene` assets from the previous level are actually released before loading the next level.
- **Avoid per-frame GC spikes**: Sustained Gen0 allocations heat up mobile SoCs and trigger frame drops via GC pauses. Apply the zero-allocation hot-path rules in [Measure game performance](./performance.md).
- **Pre-warm pools during loading screens**: Populate [Godot node pools](../godot/pool.md) while the loading overlay is active so the first combat wave does not hitch on shader compilation or node instantiation.
- **Cap background frame rate / tick work**: Avoid polling network discovery or running heavy background coroutines while paused or on static menus.

## Export & AOT readiness {#export-readiness}

- **Minimize runtime reflection**: Enable [CQRS handler registry generation](../source-generators/cqrs-handler-registry-generator.md), [Schema config generation](../source-generators/schema-config-generator.md), and Godot source generators so startup does not scan assemblies or rely on dynamic reflection emit.
- **Keep platform SDKs in the host**: Put store billing, native share sheets, haptics, and permission prompts behind narrow `*.Abstractions` interfaces implemented in the host project so pure-C# gameplay tests still run on desktop CI.
- **Test actual exported binaries**: Editor preview differs from exported mobile packages in file case sensitivity (`res://` vs `user://`), asset compression, and trimming/linker behavior. Verify:
  1. Fresh install cold start (no existing `user://` saves or settings).
  2. Save → kill app → relaunch → load round-trip.
  3. Upgrade over an older save version (schema migration).
  4. Offline / airplane-mode startup without hanging on network or platform APIs.

::: warning Verify `user://` storage paths and case sensitivity
Desktop Windows/macOS filesystems are often case-insensitive, whereas Android/iOS/Linux exports treat asset paths case-sensitively. Always use consistent lowercase paths for config domains, schema files, and resource keys, and route all writable player data through `GodotFileStorage` (`user://`).
:::

## Related pages {#related}

- [Measure game performance](./performance.md)
- [Pause the Godot scene tree](../godot/pause.md)
- [Godot storage paths](../godot/storage.md)
- [Data and versioned saves](../game/data.md)
