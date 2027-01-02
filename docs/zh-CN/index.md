---
title: GFramework
description: 面向 C# 与 Godot 4.8 .NET 游戏开发的模块化开源框架 v5.7.0——.NET 10 NativeAOT 核心、零反射 CQRS 与全异步存储、Godot.All、Godot.Acceptance、Game.Modding、8 项 Roslyn 自动修复、gft 2.5.1 统一门禁与套件运行器及随 NuGet 分发的离线 AI 技能。
layout: page
sidebar: false
---

<script setup>
import DocsHome from '../.vitepress/theme/DocsHome.vue'
</script>

<DocsHome>
<template #minimal>

<<< ../../Samples/MinimalGameLoop/GameArchitecture.cs#game-architecture{csharp}

</template>
<template #godot>

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

</template>
<template #cqrs>

<<< ../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline{csharp}

</template>
<template #config>

<<< ../../Samples/GodotIntegration/schemas/gameplay.schema.json{json}

<<< ../../Samples/GodotIntegration/config/gameplay/default.yaml{yaml}

</template>
</DocsHome>
