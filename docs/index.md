---
title: GFramework
description: A modular C# framework for Godot 4.8 .NET and engine-independent game projects (v5.0.0) — .NET 10 NativeAOT core, zero-reflection CQRS & storage, Godot.All, Godot.Acceptance, Game.Modding, and 7 Roslyn CodeFixes.
layout: page
sidebar: false
---

<script setup>
import DocsHome from './.vitepress/theme/DocsHome.vue'
</script>

<DocsHome>
<template #minimal>

<<< ../Samples/MinimalGameLoop/GameArchitecture.cs#game-architecture{csharp}

</template>
<template #godot>

<<< ../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

</template>
<template #cqrs>

<<< ../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline{csharp}

</template>
<template #config>

<<< ../Samples/GodotIntegration/schemas/gameplay.schema.json{json}

<<< ../Samples/GodotIntegration/config/gameplay/default.yaml{yaml}

</template>
</DocsHome>
