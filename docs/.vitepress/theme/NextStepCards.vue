<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import { useData, withBase } from 'vitepress'

export interface CardItem {
  title: string
  description: string
  href: string
  badge?: string
}

const props = defineProps<{
  items: CardItem[]
  columns?: 2 | 3
}>()

const { lang } = useData()

const STATIC_EXT = /\.(?:html|md|txt|json|xml|png|jpe?g|svg|webp)$/i

function resolveHref(raw: string): string {
  if (raw.startsWith('http://') || raw.startsWith('https://') || raw.startsWith('mailto:') || raw.startsWith('#')) {
    return raw
  }

  const hashIdx = raw.indexOf('#')
  const rawPath = hashIdx === -1 ? raw : raw.slice(0, hashIdx)
  const hash = hashIdx === -1 ? '' : raw.slice(hashIdx)

  let path = rawPath.replace(/\.md$/i, '').replace(/(^|\/)index(?:\.html)?$/i, '$1')
  if (path && !path.endsWith('/') && !STATIC_EXT.test(path)) {
    path += '.html'
  }

  if (path.startsWith('/')) {
    const isZh = lang.value === 'zh-CN'
    if (isZh && !path.startsWith('/zh-CN/') && path !== '/llms-manifest.json' && path !== '/llms.txt') {
      path = '/zh-CN' + path
    }
    return withBase(path) + hash
  }

  return path + hash
}
</script>

<template>
  <ul class="gf-card-grid" :class="{ 'gf-card-grid-two': props.columns === 2 }">
    <li v-for="item in props.items" :key="item.href + item.title">
      <a class="gf-card-link" :href="resolveHref(item.href)">
        <span v-if="item.badge" class="gf-card-badge">{{ item.badge }}</span>
        <span class="gf-card-title">{{ item.title }}</span>
        <p class="gf-card-desc">{{ item.description }}</p>
      </a>
    </li>
  </ul>
</template>
