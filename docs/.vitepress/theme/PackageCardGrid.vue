<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import NextStepCards, { type CardItem } from './NextStepCards.vue'

defineProps<{
  items: CardItem[]
  columns?: 2 | 3
}>()
</script>

<template>
  <NextStepCards :items="items" :columns="columns" />
</template>
