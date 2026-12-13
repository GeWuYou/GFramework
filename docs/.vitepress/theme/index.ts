// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import { h } from 'vue'
import type { Theme } from 'vitepress'
import DefaultTheme from 'vitepress/theme'
import DocPageActions from './DocPageActions.vue'
import LocaleSwitch from './LocaleSwitch.vue'
import MermaidDiagram from './MermaidDiagram.vue'
import NextStepCards from './NextStepCards.vue'
import NotFound from './NotFound.vue'
import PackageCardGrid from './PackageCardGrid.vue'
import './style.css'

export default {
  extends: DefaultTheme,
  Layout: () =>
    h(DefaultTheme.Layout, null, {
      'doc-before': () => h(DocPageActions),
      'nav-bar-content-after': () => h(LocaleSwitch),
      'nav-screen-content-after': () => h(LocaleSwitch, { mobile: true }),
      'not-found': () => h(NotFound)
    }),
  enhanceApp({ app }) {
    app.component('MermaidDiagram', MermaidDiagram)
    app.component('NextStepCards', NextStepCards)
    app.component('PackageCardGrid', PackageCardGrid)
  }
} satisfies Theme
