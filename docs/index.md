---
title: GFramework
description: A modular C# framework for games and Godot 4.8 .NET projects, with AI-ready Markdown and llms.txt documentation.
layout: page
sidebar: false
---

<script setup>
import DocsHome from './.vitepress/theme/DocsHome.vue'
</script>

<DocsHome>
<template #minimal>

<<< ../Samples/MinimalApp/Program.cs#minimal-architecture{csharp}

</template>
<template #cqrs>

<<< ../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline{csharp}

</template>
<template #godot>

<<< ../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

</template>
<template #config>

<<< ../Samples/GodotIntegration/schemas/gameplay.schema.json{json}

<<< ../Samples/GodotIntegration/config/gameplay/default.yaml{yaml}

</template>
</DocsHome>
