<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useData } from 'vitepress'

const props = defineProps<{ code: string }>()

const { isDark } = useData()
const svg = ref('')
const failed = ref(false)
const decoded = computed(() => {
  try {
    return decodeURIComponent(props.code)
  } catch {
    return props.code
  }
})

let renderCounter = 0

async function renderDiagram() {
  if (typeof window === 'undefined') return
  try {
    const { default: mermaid } = await import('mermaid')
    mermaid.initialize({
      startOnLoad: false,
      securityLevel: 'loose',
      theme: isDark.value ? 'dark' : 'neutral',
      fontFamily: 'Inter, "Segoe UI", "PingFang SC", "Microsoft YaHei", system-ui, sans-serif',
      themeVariables: isDark.value
        ? {
            primaryColor: '#1e293b',
            primaryTextColor: '#e2e8f0',
            primaryBorderColor: '#6366f1',
            lineColor: '#94a3b8',
            secondaryColor: '#162033',
            tertiaryColor: '#0f172a'
          }
        : {
            primaryColor: '#eef2ff',
            primaryTextColor: '#0f172a',
            primaryBorderColor: '#4f46e5',
            lineColor: '#475569',
            secondaryColor: '#f0f9ff',
            tertiaryColor: '#f8fafc'
          }
    })
    const id = `gf-mmd-${Date.now()}-${++renderCounter}`
    const result = await mermaid.render(id, decoded.value)
    svg.value = result.svg
    failed.value = false
  } catch {
    svg.value = ''
    failed.value = true
  }
}

onMounted(renderDiagram)
watch([isDark, decoded], renderDiagram)
</script>

<template>
  <figure class="gf-mermaid">
    <div v-if="svg && !failed" class="gf-mermaid-canvas" role="img" v-html="svg" />
    <pre v-else class="gf-mermaid-fallback"><code>{{ decoded }}</code></pre>
  </figure>
</template>
