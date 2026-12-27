---
title: GFramework
description: 面向 C# 与 Godot 4.8 .NET 游戏开发的模块化开源框架 v4.0.0——Godot.All 一站式包、NativeAOT 核心、玩法规则包、Testing 测试替身与 5 项 Roslyn 自动修复。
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
