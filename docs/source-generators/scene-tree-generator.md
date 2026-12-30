---
title: "Scene tree generator"
description: "Parse .tscn scenes at compile time with [SceneTree] to emit strongly typed, lazily cached Nodes accessors."
packages:
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "SceneTreeAttribute"
  - "SceneTreeGenerator"
difficulty: "beginner"
---

# Scene tree generator {#overview}

The scene tree generator parses Godot 4 `.tscn` files at compile time and generates a strongly typed, lazily cached `Nodes` container (guarded by `GodotObject.IsInstanceValid`) on any top-level `partial` `Godot.Node` class annotated with `[SceneTree]`. By default, only nodes with `unique_name_in_owner = true` (`%UniqueName`) are exposed; set `UniqueNamesOnly = false` to also include direct children.

## Installation and configuration {#install}

Install `GeWuYou.GFramework.Godot.SourceGenerators` and include the target `.tscn` scenes in `AdditionalFiles`:

```xml
<ItemGroup>
  <AdditionalFiles Include="ui\main_menu.tscn" />
</ItemGroup>
```

## Usage {#usage}

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.UI;

[SceneTree]
public sealed partial class MainMenu : Control
{
    public override void _Ready()
    {
        Nodes.TitleLabel.Text = "Ready";
        Nodes.PlayButton.Pressed += OnPlayPressed;
    }

    private void OnPlayPressed() { /* ... */ }
}
```

### Scene resolution order {#scene-matching}

1. Explicit path passed to `[SceneTree("res://ui/main_menu.tscn")]` or `[SceneTree("main_menu.tscn")]`.
2. Scene whose root node `script` points to the current C# source file.
3. Sibling `.tscn` file matching the class name or its `snake_case` equivalent (`MainMenu` → `main_menu.tscn`).

### Type resolution and accessibility {#type-resolution}

- Nodes with an attached C# script resolve to that script type automatically (including parent-scene script overrides on instanced nodes).
- Instanced sub-scenes (`instance=ExtResource(...)`) follow the referenced `.tscn` scene in `AdditionalFiles` (including chained inherited scenes, with cycle protection) and infer its root C# script or built-in Godot node type automatically, falling back to `global::Godot.Node` only when the sub-scene is absent or ambiguous.
- Built-in Godot nodes resolve to `global::Godot.<Type>`.
- On `sealed` classes, generated `Nodes` and `SceneTreeNodes` use `private` accessibility (avoiding `CS0628`); on non-sealed classes they use `protected`.

## Attribute options {#options}

Namespace: `GFramework.Godot.SourceGenerators.Abstractions`

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SceneTreeAttribute()` | Constructor | — | Automatically matches the associated `.tscn` file. |
| `SceneTreeAttribute(string scenePath)` | `string` | — | Explicitly specifies the `.tscn` relative path or file name. |
| `UniqueNamesOnly` | `bool` | `true` | `true` emits only `%UniqueName` nodes; `false` also includes direct children. |

## Diagnostics {#diagnostics}

| Diagnostic ID | Severity | Cause | Fix |
| --- | --- | --- | --- |
| `GF_Common_001` | Error | Containing class is not `partial` | Add the `partial` modifier |
| `GF_Common_002` | Error | Class already declares `Nodes` or `SceneTreeNodes` | Rename the conflicting member |
| `GF_GodotSceneTree_001` | Error | `[SceneTree]` applied to a nested class | Move the class to top-level namespace scope |
| `GF_GodotSceneTree_002` | Error | Target class does not derive from `Godot.Node` | Inherit from `Godot.Node` or a subtype |
| `GF_GodotSceneTree_003` | Error | No matching `.tscn` found in `AdditionalFiles` | Register the `.tscn` as `AdditionalFiles` or pass an explicit path |
| `GF_GodotSceneTree_004` | Error | Multiple `.tscn` candidates matched | Specify a disambiguated path in `[SceneTree("...")]` |
| `GF_GodotSceneTree_005` | Warning | Multiple node names normalized to the same identifier; numeric suffix appended | Rename one of the nodes to avoid ambiguity |

## Related pages {#related}

- [Node lookup generator](./get-node-generator.md)
- [Node signal binding generator](./bind-node-signal-generator.md)
- [Source generators overview](./index.md)
