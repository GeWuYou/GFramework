// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import { spawnSync } from 'node:child_process'
import { existsSync, statSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { defineConfig, type DefaultTheme } from 'vitepress'
import { generateLlmsArtifacts } from './llms.mts'
import { navigation } from './navigation.mts'

const base = '/GFramework/'
const site = 'https://gewuyou.github.io'
const zhPrefix = '/zh-CN'

const samplesRoot = new URL('../../Samples/', import.meta.url)
const commitSha = /^[0-9a-f]{40}$/i
const sampleLink = /^(?:\.\.\/){2,4}Samples\/(.+)$/

function buildRevision() {
  const checkout = new URL('../../', import.meta.url)
  if (existsSync(fileURLToPath(new URL('.git', checkout)))) {
    const git = spawnSync('git', ['rev-parse', 'HEAD'], { cwd: fileURLToPath(checkout), encoding: 'utf8' })
    const revision = git.stdout?.trim()
    if (revision && commitSha.test(revision)) return revision
  }

  const archiveRevision = process.env.GFRAMEWORK_DOCS_SOURCE_SHA
  return archiveRevision && commitSha.test(archiveRevision) ? archiveRevision.toLowerCase() : null
}

const search: DefaultTheme.Config['search'] = {
  provider: 'local',
  options: {
    locales: {
      'zh-CN': {
        translations: {
          button: { buttonText: '搜索文档', buttonAriaLabel: '搜索文档' },
          modal: {
            displayDetails: '显示详细结果',
            resetButtonTitle: '清除搜索',
            backButtonTitle: '关闭搜索',
            noResultsText: '未找到结果',
            footer: {
              selectText: '选择',
              navigateText: '移动',
              closeText: '关闭'
            }
          }
        }
      }
    }
  }
}

function publishedUrl(relativePath: string) {
  const route = relativePath.replace(/(^|\/)index\.md$/, '$1').replace(/\.md$/, '.html')
  return new URL(base + route, site).href
}

function publishedMarkdownUrl(relativePath: string) {
  return new URL(base + relativePath, site).href
}

export default defineConfig({
  title: 'GFramework',
  base,
  srcExclude: ['AGENTS.md', '**/AGENTS.md'],
  sitemap: { hostname: site + base },
  markdown: {
    config(md) {
      const renderLink = md.renderer.rules.link_open
      let revision: string | null | undefined
      md.renderer.rules.link_open = (tokens, index, options, env, self) => {
        const token = tokens[index]
        const match = token.attrGet('href')?.match(sampleLink)
        // GitHub resolves the relative source link itself. Pages needs a URL at the build revision.
        if (match) {
          const path = match[1]
          const target = new URL(path, samplesRoot)
          if (!target.href.startsWith(samplesRoot.href)) throw new Error('Invalid sample link: ' + path)
          const kind = statSync(fileURLToPath(target)).isDirectory() ? 'tree' : 'blob'
          if (revision === undefined) revision = buildRevision()
          if (revision) {
            token.attrSet('href', `https://github.com/GeWuYou/GFramework/${kind}/${revision}/Samples/${path}`)
          } else {
            // Source archives can still render the included code without a Git revision.
            token.attrs?.splice(token.attrIndex('href'), 1)
          }
        }
        return renderLink?.(tokens, index, options, env, self) ?? self.renderToken(tokens, index, options)
      }

      const defaultFence = md.renderer.rules.fence
      md.renderer.rules.fence = (tokens, idx, options, env, self) => {
        const token = tokens[idx]
        if (token.info.trim().toLowerCase() === 'mermaid') {
          const encoded = encodeURIComponent(token.content.trim())
          return `<MermaidDiagram code="${encoded}" />\n`
        }
        return defaultFence ? defaultFence(tokens, idx, options, env, self) : self.renderToken(tokens, idx, options)
      }
    }
  },
  head: [
    ['link', { rel: 'icon', type: 'image/svg+xml', href: base + 'logo-icon.svg' }],
    ['link', { rel: 'icon', type: 'image/png', href: base + 'favicon.png' }],
    ['meta', { property: 'og:site_name', content: 'GFramework' }],
    ['meta', { name: 'twitter:card', content: 'summary' }]
  ],
  themeConfig: {
    logo: '/logo-icon.svg',
    search,
    outline: { level: [2, 3] },
    socialLinks: [{ icon: 'github', link: 'https://github.com/GeWuYou/GFramework' }]
  },
  locales: {
    root: {
      lang: 'en',
      description: 'A modular C# framework for Godot 4.8 .NET and engine-independent game projects.',
      themeConfig: {
        ...navigation('en', ''),
        footer: {
          message: 'Released under the Apache 2.0 License · <a href="/GFramework/llms.txt">llms.txt</a>',
          copyright: '© 2025-2026 GeWuYou'
        }
      }
    },
    'zh-CN': {
      lang: 'zh-CN',
      description: '面向 C# 与 Godot 4.8 .NET 游戏开发的模块化开源框架。',
      themeConfig: {
        ...navigation('zh', zhPrefix),
        sidebarMenuLabel: '目录',
        outlineTitle: '本页目录',
        returnToTopLabel: '返回顶部',
        darkModeSwitchLabel: '外观',
        docFooter: { prev: '上一篇', next: '下一篇' },
        footer: {
          message: '基于 Apache 2.0 许可证发布 · <a href="/GFramework/zh-CN/llms.txt">llms.txt</a>',
          copyright: '© 2025-2026 GeWuYou'
        }
      }
    }
  },
  transformPageData(page) {
    if (page.relativePath === '404.md') return
    const isZh = page.relativePath.startsWith('zh-CN/')
    const source = page.relativePath.replace(/^zh-CN\//, '')
    const translated = 'zh-CN/' + source
    const docsRoot = new URL('../', import.meta.url)
    const hasBothLocales = [source, translated].every(
      path => existsSync(fileURLToPath(new URL(path, docsRoot)))
    )

    const canonical = publishedUrl(page.relativePath)
    const mdAlternate = publishedMarkdownUrl(page.relativePath)
    const llmsIndex = new URL(base + (isZh ? 'zh-CN/llms.txt' : 'llms.txt'), site).href
    const title = page.frontmatter.title ? `${page.frontmatter.title} | GFramework` : 'GFramework'
    const description =
      page.frontmatter.description ||
      (isZh
        ? '面向 C# 与 Godot 4.8 .NET 游戏开发的模块化开源框架。'
        : 'A modular C# framework for Godot 4.8 .NET and engine-independent game projects.')

    const jsonLd = {
      '@context': 'https://schema.org',
      '@type': source === 'index.md' ? 'WebSite' : 'TechArticle',
      name: page.frontmatter.title || 'GFramework',
      headline: page.frontmatter.title || 'GFramework',
      description,
      inLanguage: isZh ? 'zh-CN' : 'en',
      url: canonical,
      isPartOf: {
        '@type': 'WebSite',
        name: 'GFramework',
        url: new URL(base, site).href
      }
    }

    const headEntries: Array<[string, Record<string, string>, string?]> = [
      ['link', { rel: 'canonical', href: canonical }],
      ['link', { rel: 'alternate', type: 'text/markdown', href: mdAlternate }],
      ['link', { rel: 'describedby', type: 'text/markdown', href: llmsIndex }],
      ['meta', { property: 'og:title', content: title }],
      ['meta', { property: 'og:description', content: description }],
      ['meta', { property: 'og:type', content: source === 'index.md' ? 'website' : 'article' }],
      ['meta', { property: 'og:url', content: canonical }],
      ['script', { type: 'application/ld+json' }, JSON.stringify(jsonLd)]
    ]

    if (hasBothLocales) {
      headEntries.push(
        ['link', { rel: 'alternate', hreflang: 'en', href: publishedUrl(source) }],
        ['link', { rel: 'alternate', hreflang: 'zh-CN', href: publishedUrl(translated) }]
      )
    }

    page.frontmatter.head = [...(page.frontmatter.head ?? []), ...headEntries]
  },
  buildEnd: generateLlmsArtifacts
})
