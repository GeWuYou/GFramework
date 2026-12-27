<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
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

const hasMeta = computed(() => packages.value.length > 0 || Boolean(host.value) || Boolean(difficultyLabel.value))

const mdHref = computed(() => withBase('/' + page.value.relativePath))
const llmsHref = computed(() => withBase(isZh.value ? '/zh-CN/llms.txt' : '/llms.txt'))
const aiGuideHref = computed(() => withBase(isZh.value ? '/zh-CN/ai-docs.html' : '/ai-docs.html'))

const detailsEl = ref<HTMLDetailsElement | null>(null)
const copyState = ref<'idle' | 'copied' | 'copied-url' | 'failed'>('idle')
let resetTimer: ReturnType<typeof setTimeout> | undefined

function closeMenu() {
  if (detailsEl.value) {
    detailsEl.value.open = false
  }
}

function handleDocumentClick(event: MouseEvent) {
  if (!detailsEl.value?.open) return
  if (event.target instanceof Node && !detailsEl.value.contains(event.target)) {
    closeMenu()
  }
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && detailsEl.value?.open) {
    closeMenu()
  }
}

onMounted(() => {
  document.addEventListener('click', handleDocumentClick)
  document.addEventListener('keydown', handleKeydown)
})

onBeforeUnmount(() => {
  document.removeEventListener('click', handleDocumentClick)
  document.removeEventListener('keydown', handleKeydown)
  if (resetTimer) clearTimeout(resetTimer)
})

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
  if (copyState.value === 'copied-url') return isZh.value ? '已复制页面链接' : 'Copied page URL'
  if (copyState.value === 'failed') return isZh.value ? '复制失败' : 'Copy failed'
  return isZh.value ? '复制本页 Markdown' : 'Copy Markdown'
})

const triggerLabel = computed(() => {
  if (copyState.value === 'copied') return isZh.value ? '已复制 .md' : 'Copied .md'
  return isZh.value ? '页面源码 / AI' : 'Markdown / AI'
})
</script>

<template>
  <div
    v-if="visible"
    class="gf-page-actions"
    :class="{ 'gf-page-actions--compact': !hasMeta }"
    role="region"
    :aria-label="isZh ? '页面元信息与源码工具' : 'Page metadata and source utilities'"
  >
    <div v-if="hasMeta" class="gf-page-meta">
      <span v-for="pkg in packages" :key="pkg" class="gf-pill gf-pill-pkg">{{ pkg }}</span>
      <span v-if="host" class="gf-pill gf-pill-host">{{ host }}</span>
      <span v-if="difficultyLabel" class="gf-pill gf-pill-diff">{{ difficultyLabel }}</span>
    </div>

    <details ref="detailsEl" class="gf-page-tools">
      <summary class="gf-page-tools-trigger" :class="{ 'is-copied': copyState === 'copied' }">
        <span>{{ triggerLabel }}</span>
        <svg class="gf-page-tools-caret" viewBox="0 0 12 12" width="11" height="11" aria-hidden="true">
          <path d="M2.5 4.25 6 7.75l3.5-3.5" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
        </svg>
      </summary>
      <div class="gf-page-tools-menu" role="menu">
        <button
          type="button"
          role="menuitem"
          class="gf-page-tools-item"
          :class="{ 'is-copied': copyState === 'copied' }"
          @click="copyMarkdown"
        >
          {{ copyLabel }}
        </button>
        <a class="gf-page-tools-item" role="menuitem" :href="mdHref" target="_blank" rel="noopener" @click="closeMenu">
          {{ isZh ? '打开原始 .md' : 'Open raw .md' }}
        </a>
        <a class="gf-page-tools-item" role="menuitem" :href="llmsHref" target="_blank" rel="noopener" @click="closeMenu">
          {{ isZh ? 'LLM 索引（llms.txt）' : 'LLM index (llms.txt)' }}
        </a>
        <a class="gf-page-tools-item gf-page-tools-item--muted" role="menuitem" :href="aiGuideHref" @click="closeMenu">
          {{ isZh ? 'AI 文档使用说明' : 'AI & LLM docs guide' }}
        </a>
      </div>
    </details>
  </div>
</template>
