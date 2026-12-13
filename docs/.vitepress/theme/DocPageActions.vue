<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import { computed, ref } from 'vue'
import { useData, withBase } from 'vitepress'

const { frontmatter, lang, page } = useData()

const isZh = computed(() => lang.value === 'zh-CN')
const visible = computed(
  () => !page.value.isNotFound && frontmatter.value.layout !== 'page' && frontmatter.value.layout !== 'home'
)

const packages = computed<string[]>(() => {
  const raw = frontmatter.value.packages
  return Array.isArray(raw) ? raw.filter((item): item is string => typeof item === 'string' && item.length > 0) : []
})

const host = computed(() => (typeof frontmatter.value.host === 'string' ? frontmatter.value.host : ''))

const difficultyLabel = computed(() => {
  const raw = typeof frontmatter.value.difficulty === 'string' ? frontmatter.value.difficulty.toLowerCase() : ''
  const map: Record<string, [string, string]> = {
    beginner: ['入门', 'Beginner'],
    intermediate: ['进阶', 'Intermediate'],
    advanced: ['高级', 'Advanced'],
    reference: ['参考', 'Reference']
  }
  const entry = map[raw]
  return entry ? (isZh.value ? entry[0] : entry[1]) : ''
})

const mdHref = computed(() => withBase('/' + page.value.relativePath))
const llmsHref = computed(() => withBase(isZh.value ? '/zh-CN/llms.txt' : '/llms.txt'))

const copyState = ref<'idle' | 'copied' | 'copied-url' | 'failed'>('idle')
let resetTimer: ReturnType<typeof setTimeout> | undefined

async function copyMarkdown() {
  if (typeof window === 'undefined') return
  try {
    const response = await fetch(mdHref.value)
    if (!response.ok) throw new Error(`HTTP ${response.status}`)
    const text = await response.text()
    await navigator.clipboard.writeText(text)
    copyState.value = 'copied'
  } catch {
    try {
      await navigator.clipboard.writeText(window.location.href)
      copyState.value = 'copied-url'
    } catch {
      copyState.value = 'failed'
    }
  }
  if (resetTimer) clearTimeout(resetTimer)
  resetTimer = setTimeout(() => {
    copyState.value = 'idle'
  }, 2200)
}

const copyLabel = computed(() => {
  if (copyState.value === 'copied') return isZh.value ? '已复制 Markdown' : 'Copied Markdown'
  if (copyState.value === 'copied-url') return isZh.value ? '已复制链接' : 'Copied URL'
  if (copyState.value === 'failed') return isZh.value ? '复制失败' : 'Copy failed'
  return isZh.value ? '复制 Markdown' : 'Copy Markdown'
})
</script>

<template>
  <div v-if="visible" class="gf-page-actions" role="region" :aria-label="isZh ? '页面元信息与 AI 工具' : 'Page metadata and AI tools'">
    <div v-if="packages.length || host || difficultyLabel" class="gf-page-meta">
      <span v-for="pkg in packages" :key="pkg" class="gf-pill gf-pill-pkg">{{ pkg }}</span>
      <span v-if="host" class="gf-pill gf-pill-host">{{ host }}</span>
      <span v-if="difficultyLabel" class="gf-pill gf-pill-diff">{{ difficultyLabel }}</span>
    </div>
    <div class="gf-ai-toolbar">
      <button
        type="button"
        class="gf-ai-btn"
        :class="{ 'is-copied': copyState === 'copied' }"
        @click="copyMarkdown"
      >
        {{ copyLabel }}
      </button>
      <a class="gf-ai-btn" :href="mdHref" target="_blank" rel="noopener">
        {{ isZh ? '查看 .md' : 'View .md' }}
      </a>
      <a class="gf-ai-btn" :href="llmsHref" target="_blank" rel="noopener">
        llms.txt
      </a>
    </div>
  </div>
</template>
