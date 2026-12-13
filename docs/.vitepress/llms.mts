// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import { spawnSync } from 'node:child_process'
import { existsSync, mkdirSync, readFileSync, statSync, writeFileSync } from 'node:fs'
import { dirname, extname, posix, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import type { SiteConfig } from 'vitepress'
import { DOC_SECTIONS, LLMS_BUNDLES, type DocSection } from './navigation.mts'

const SITE_ORIGIN = 'https://gewuyou.github.io'
const BASE_PATH = '/GFramework/'
const GITHUB_REPO = 'https://github.com/GeWuYou/GFramework'
const COMMIT_SHA = /^[0-9a-f]{40}$/i

interface ParsedFrontmatter {
  title: string
  description: string
  packages: string[]
  host: string
  keyApis: string[]
  difficulty: string
  layout: string
}

interface ProcessedPage {
  locale: 'en' | 'zh-CN'
  relativePath: string
  route: string
  htmlUrl: string
  markdownUrl: string
  distMarkdownPath: string
  sectionId: string
  sectionTitle: string
  bundleId: string
  frontmatter: ParsedFrontmatter
  headings: string[]
  cleanMarkdown: string
  approxTokens: number
}

const EXT_LANG_MAP: Record<string, string> = {
  '.cs': 'csharp',
  '.json': 'json',
  '.yaml': 'yaml',
  '.yml': 'yaml',
  '.xml': 'xml',
  '.csproj': 'xml',
  '.props': 'xml',
  '.sh': 'bash',
  '.bash': 'bash',
  '.py': 'python',
  '.ts': 'typescript',
  '.mts': 'typescript',
  '.js': 'javascript',
  '.mjs': 'javascript',
  '.ini': 'ini',
  '.cfg': 'ini',
  '.tscn': 'ini',
  '.tres': 'ini',
  '.md': 'markdown'
}

function resolveRevision(repoRoot: string): string | null {
  if (existsSync(resolve(repoRoot, '.git'))) {
    const git = spawnSync('git', ['rev-parse', 'HEAD'], { cwd: repoRoot, encoding: 'utf8' })
    const rev = git.stdout?.trim()
    if (rev && COMMIT_SHA.test(rev)) return rev
  }
  const archiveRevision = process.env.GFRAMEWORK_DOCS_SOURCE_SHA
  return archiveRevision && COMMIT_SHA.test(archiveRevision) ? archiveRevision.toLowerCase() : null
}

function unquote(value: string): string {
  const trimmed = value.trim()
  if ((trimmed.startsWith('"') && trimmed.endsWith('"')) || (trimmed.startsWith("'") && trimmed.endsWith("'"))) {
    return trimmed.slice(1, -1).replace(/\\"/g, '"').replace(/\\'/g, "'")
  }
  return trimmed
}

function parseInlineArray(raw: string): string[] {
  const trimmed = raw.trim()
  if (!trimmed.startsWith('[') || !trimmed.endsWith(']')) return []
  const inner = trimmed.slice(1, -1).trim()
  if (!inner) return []

  // Try strict JSON first (fast path for standard double-quoted arrays)
  try {
    const parsed = JSON.parse(trimmed)
    if (Array.isArray(parsed)) {
      return parsed.map(item => String(item).trim()).filter(Boolean)
    }
  } catch {
    // Fall back to quote-aware splitting for single-quoted or unquoted YAML inline arrays
  }

  const items: string[] = []
  let current = ''
  let quote: '"' | "'" | null = null
  let escaped = false

  for (let i = 0; i < inner.length; i++) {
    const ch = inner[i]
    if (escaped) {
      current += ch
      escaped = false
      continue
    }
    if (ch === '\\' && quote !== null) {
      current += ch
      escaped = true
      continue
    }
    if ((ch === '"' || ch === "'") && quote === null) {
      quote = ch
      current += ch
      continue
    }
    if (ch === quote) {
      quote = null
      current += ch
      continue
    }
    if (ch === ',' && quote === null) {
      const val = unquote(current)
      if (val) items.push(val)
      current = ''
      continue
    }
    current += ch
  }

  const last = unquote(current)
  if (last) items.push(last)
  return items
}

function parseFrontmatter(content: string): { frontmatter: ParsedFrontmatter; body: string } {
  const fm: ParsedFrontmatter = {
    title: '',
    description: '',
    packages: [],
    host: '',
    keyApis: [],
    difficulty: '',
    layout: ''
  }

  if (!content.startsWith('---\n') && !content.startsWith('---\r\n')) {
    return { frontmatter: fm, body: content }
  }

  const normalized = content.replace(/\r\n/g, '\n')
  const end = normalized.indexOf('\n---\n', 4)
  if (end === -1) return { frontmatter: fm, body: normalized }

  const block = normalized.slice(4, end)
  const body = normalized.slice(end + 5)
  const lines = block.split('\n')

  for (let i = 0; i < lines.length; i++) {
    const line = lines[i]
    const match = line.match(/^([a-zA-Z0-9_-]+):\s*(.*)$/)
    if (!match) continue
    const [, key, rawVal] = match
    const val = rawVal.trim()

    if (key === 'packages' || key === 'key_apis') {
      let arr: string[] = []
      if (val.startsWith('[')) {
        arr = parseInlineArray(val)
      } else if (!val) {
        while (i + 1 < lines.length && /^\s+-\s+/.test(lines[i + 1])) {
          i++
          arr.push(unquote(lines[i].replace(/^\s+-\s+/, '')))
        }
      }
      if (key === 'packages') fm.packages = arr
      if (key === 'key_apis') fm.keyApis = arr
      continue
    }

    if (key === 'title') fm.title = unquote(val)
    else if (key === 'description') fm.description = unquote(val)
    else if (key === 'host') fm.host = unquote(val)
    else if (key === 'difficulty') fm.difficulty = unquote(val)
    else if (key === 'layout') fm.layout = unquote(val)
  }

  return { frontmatter: fm, body }
}

function dedent(lines: string[]): string[] {
  const nonEmpty = lines.filter(line => line.trim().length > 0)
  if (nonEmpty.length === 0) return lines
  const minIndent = Math.min(...nonEmpty.map(line => line.match(/^(\s*)/)?.[1].length ?? 0))
  return minIndent > 0 ? lines.map(line => line.slice(minIndent)) : lines
}

function extractRegion(source: string, regionName: string): string {
  const lines = source.replace(/\r\n/g, '\n').split('\n')
  const startRegex = new RegExp(`^\\s*(?://\\s*)?#region\\s+${escapeRegex(regionName)}\\b`)
  const endRegex = /^\s*(?:\/\/\s*)?#endregion\b/

  let capturing = false
  let depth = 0
  const captured: string[] = []

  for (const line of lines) {
    if (!capturing) {
      if (startRegex.test(line)) {
        capturing = true
        depth = 1
      }
      continue
    }

    if (/^\s*(?:\/\/\s*)?#region\b/.test(line)) {
      depth++
      captured.push(line)
      continue
    }

    if (endRegex.test(line)) {
      depth--
      if (depth === 0) break
      captured.push(line)
      continue
    }

    captured.push(line)
  }

  if (!capturing) {
    throw new Error(`Region "#${regionName}" not found in included source file.`)
  }

  return dedent(captured).join('\n').trimEnd()
}

function escapeRegex(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

function expandSnippetDirective(line: string, mdAbsPath: string, docsRoot: string, repoRoot: string): string {
  // Matches: <<< path[#region][{lang or meta}] [title]
  const match = line.match(/^<<<\s+([^\s{#]+)(?:#([^\s{]+))?(?:\{([^}]*)\})?/)
  if (!match) return line

  const [, rawTarget, regionName, meta] = match
  const absTarget = rawTarget.startsWith('@/')
    ? resolve(docsRoot, rawTarget.slice(2))
    : resolve(dirname(mdAbsPath), rawTarget)

  if (!existsSync(absTarget)) {
    throw new Error(`Included file does not exist: ${rawTarget} (from ${mdAbsPath})`)
  }

  const rawSource = readFileSync(absTarget, 'utf8').replace(/\r\n/g, '\n')
  let code = regionName ? extractRegion(rawSource, regionName) : rawSource.trimEnd()

  // Optional line range inside {1-10} or {csharp}
  let lang = ''
  if (meta) {
    const parts = meta.trim().split(/\s+/)
    for (const part of parts) {
      if (/^\d+-\d+$/.test(part)) {
        const [startStr, endStr] = part.split('-')
        const start = Math.max(1, Number(startStr))
        const end = Number(endStr)
        code = dedent(code.split('\n').slice(start - 1, end)).join('\n').trimEnd()
      } else if (/^[a-zA-Z0-9_-]+$/.test(part) && !lang) {
        lang = part
      }
    }
  }

  if (!lang) {
    lang = EXT_LANG_MAP[extname(absTarget).toLowerCase()] ?? ''
  }

  const repoRel = absTarget.startsWith(repoRoot)
    ? absTarget.slice(repoRoot.length + 1).replace(/\\/g, '/')
    : rawTarget

  const sourceHeader =
    lang === 'csharp' || lang === 'typescript' || lang === 'javascript'
      ? `// Source: ${repoRel}${regionName ? `#${regionName}` : ''}\n`
      : lang === 'yaml' || lang === 'python' || lang === 'bash' || lang === 'ini'
        ? `# Source: ${repoRel}${regionName ? `#${regionName}` : ''}\n`
        : ''

  return `\`\`\`${lang}\n${sourceHeader}${code}\n\`\`\``
}

function convertVitePressContainers(markdown: string): string {
  const lines = markdown.split('\n')
  const out: string[] = []
  let inCodeFence = false
  let inContainer = false
  let containerTitle = ''

  const defaultLabels: Record<string, string> = {
    tip: 'Tip',
    info: 'Info',
    note: 'Note',
    warning: 'Warning',
    danger: 'Danger',
    caution: 'Caution',
    details: 'Details'
  }

  for (const line of lines) {
    if (/^(```|~~~)/.test(line.trim())) {
      inCodeFence = !inCodeFence
      out.push(inContainer ? `> ${line}` : line)
      continue
    }

    if (!inCodeFence) {
      const open = line.match(/^:::\s*(tip|info|note|warning|danger|caution|details)(?:\s+(.*))?$/)
      if (open && !inContainer) {
        inContainer = true
        containerTitle = open[2]?.trim() || defaultLabels[open[1]] || open[1]
        out.push(`> **${containerTitle}**`)
        out.push('>')
        continue
      }

      if (/^:::\s*$/.test(line) && inContainer) {
        inContainer = false
        containerTitle = ''
        out.push('')
        continue
      }
    }

    if (inContainer) {
      out.push(line.trim().length === 0 ? '>' : `> ${line}`)
    } else {
      out.push(line)
    }
  }

  return out.join('\n')
}

function publishedHtmlUrl(relativePath: string): string {
  const route = relativePath.replace(/(^|\/)index\.md$/, '$1').replace(/\.md$/, '.html')
  return new URL(BASE_PATH + route, SITE_ORIGIN).href
}

function publishedMarkdownUrl(relativePath: string): string {
  return new URL(BASE_PATH + relativePath, SITE_ORIGIN).href
}

function rewriteLinksForAi(
  markdown: string,
  relativePath: string,
  docsRoot: string,
  repoRoot: string,
  revision: string | null
): string {
  const lines = markdown.split('\n')
  let inCodeFence = false

  return lines
    .map(line => {
      if (/^(```|~~~)/.test(line.trim())) {
        inCodeFence = !inCodeFence
        return line
      }
      if (inCodeFence) return line

      return line.replace(/(!?\[[^\]]*\]\()([^)\s]+)([^)]*\))/g, (full, prefix, href: string, suffix) => {
        if (href.startsWith('http://') || href.startsWith('https://') || href.startsWith('mailto:') || href.startsWith('#')) {
          return full
        }

        const [pathPart, hashPart] = href.split('#', 2)
        const hash = hashPart ? `#${hashPart}` : ''

        const sampleMatch = pathPart.match(/^(?:\.\.\/){1,4}Samples\/(.+)$/)
        if (sampleMatch) {
          const sampleSubpath = sampleMatch[1]
          const absSample = resolve(repoRoot, 'Samples', sampleSubpath)
          const kind = existsSync(absSample) && statSync(absSample).isDirectory() ? 'tree' : 'blob'
          const ref = revision ?? 'main'
          return `${prefix}${GITHUB_REPO}/${kind}/${ref}/Samples/${sampleSubpath}${hash}${suffix}`
        }

        if (pathPart.endsWith('.png') || pathPart.endsWith('.jpg') || pathPart.endsWith('.svg') || pathPart.endsWith('.webp')) {
          if (pathPart.startsWith('/')) {
            return `${prefix}${SITE_ORIGIN}${BASE_PATH}${pathPart.slice(1)}${suffix}`
          }
          return full
        }

        const currentDir = posix.dirname(relativePath)
        let targetRel = pathPart.startsWith('/')
          ? pathPart.slice(1)
          : posix.normalize(posix.join(currentDir === '.' ? '' : currentDir, pathPart))

        if (targetRel.endsWith('/')) targetRel += 'index.md'
        else if (targetRel.endsWith('.html')) targetRel = targetRel.replace(/\.html$/, '.md')
        else if (!targetRel.endsWith('.md') && existsSync(resolve(docsRoot, targetRel + '.md'))) {
          targetRel += '.md'
        } else if (!targetRel.endsWith('.md') && existsSync(resolve(docsRoot, targetRel, 'index.md'))) {
          targetRel = posix.join(targetRel, 'index.md')
        }

        if (targetRel.endsWith('.md') && existsSync(resolve(docsRoot, targetRel))) {
          return `${prefix}${publishedMarkdownUrl(targetRel)}${hash}${suffix}`
        }

        return full
      })
    })
    .join('\n')
}

function synthesizeHomeMarkdown(
  locale: 'en' | 'zh-CN',
  expandedBody: string
): string {
  const isZh = locale === 'zh-CN'
  const prefix = isZh ? 'zh-CN/' : ''
  const mdUrl = (rel: string) => publishedMarkdownUrl(prefix + rel)

  if (isZh) {
    return [
      '# GFramework 文档中心',
      '',
      '> 面向 C# 游戏开发与 Godot 4.8 .NET 的模块化开源框架。按需组合应用生命周期、CQRS、类型化 YAML 配置、版本化存档、场景与 UI 路由、Arch ECS 以及 ENet / Steam 联机能力。',
      '',
      '## 核心架构分层',
      '',
      '- **宿主适配层**：[Godot 4.8 集成](' + mdUrl('godot/index.md') + ') · [联机网络（ENet / Steam）](' + mdUrl('networking/index.md') + ') · [Arch ECS](' + mdUrl('ecs/index.md') + ')',
      '- **游戏业务层**：[Game 业务系统](' + mdUrl('game/index.md') + ') · [独立玩法规则包（Stats / Timing / Grid / Common）](' + mdUrl('game/gameplay-packages.md') + ')',
      '- **核心基座层**：[Core 基础框架](' + mdUrl('core/index.md') + ') · [CQRS 管道](' + mdUrl('core/cqrs.md') + ') · [抽象契约包](' + mdUrl('abstractions/index.md') + ')',
      '- **编译期与工具链**：[源码生成器](' + mdUrl('source-generators/index.md') + ') · [静态分析器](' + mdUrl('analyzers/index.md') + ') · [开发工具集](' + mdUrl('tools/index.md') + ')',
      '',
      '## 快速入口',
      '',
      `- [架构与核心概念](${mdUrl('getting-started/architecture-overview.md')})：5 分钟理解模块边界与选型`,
      `- [安装与选包](${mdUrl('getting-started/installation.md')})：按 .NET 8/9/10 或 Godot 4.8 (net10.0) 选择 NuGet 包`,
      `- [5 分钟快速开始](${mdUrl('getting-started/quick-start.md')})：运行 MinimalApp 观察组合根与生命周期`,
      `- [接入 Godot](${mdUrl('tutorials/godot-integration.md')})：运行首个 Godot 4.8 原生页面与对话框示例`,
      `- [任务速查指南](${mdUrl('guides/index.md')})：按开发任务定位公开 API 与版本固定方式`,
      `- [AI 文档与索引入口](${mdUrl('ai-docs.md')})：llms.txt、分模块包、单页 Markdown 与 Context7 配置`,
      '',
      '## 核心代码示例',
      '',
      expandedBody.trim()
    ].join('\n')
  }

  return [
    '# GFramework Documentation',
    '',
    '> A modular open-source C# framework for games and Godot 4.8 .NET projects. Compose application lifecycle, CQRS, typed YAML configuration, versioned saves, scene & UI routing, Arch ECS, and ENet / Steam networking on demand.',
    '',
    '## Layered Architecture',
    '',
    `- **Host Adapters**: [Godot 4.8 Integration](${mdUrl('godot/index.md')}) · [Networking (ENet / Steam)](${mdUrl('networking/index.md')}) · [Arch ECS](${mdUrl('ecs/index.md')})`,
    `- **Game Capabilities**: [Game Systems](${mdUrl('game/index.md')}) · [Standalone Gameplay Packages (Stats / Timing / Grid / Common)](${mdUrl('game/gameplay-packages.md')})`,
    `- **Core Foundation**: [Core Framework](${mdUrl('core/index.md')}) · [CQRS Pipelines](${mdUrl('core/cqrs.md')}) · [Abstractions](${mdUrl('abstractions/index.md')})`,
    `- **Compile-Time & Tooling**: [Source Generators](${mdUrl('source-generators/index.md')}) · [Roslyn Analyzers](${mdUrl('analyzers/index.md')}) · [Developer Tools](${mdUrl('tools/index.md')})`,
    '',
    '## Starting Points',
    '',
    `- [Architecture & Concepts](${mdUrl('getting-started/architecture-overview.md')}): Understand module boundaries and selection matrices`,
    `- [Installation & Packages](${mdUrl('getting-started/installation.md')}): Choose NuGet packages for .NET 8/9/10 or Godot 4.8 (net10.0)`,
    `- [Quickstart](${mdUrl('getting-started/quick-start.md')}): Run MinimalApp to observe the composition root and lifecycle`,
    `- [Integrate Godot](${mdUrl('tutorials/godot-integration.md')}): Launch the first Godot 4.8 native page and dialog sample`,
    `- [Task Index & Guides](${mdUrl('guides/index.md')}): Find public APIs by task and pin docs to a release tag`,
    `- [AI & LLM Docs Guide](${mdUrl('ai-docs.md')}): llms.txt, modular bundles, page-level Markdown mirrors, and Context7 setup`,
    '',
    '## Core Code Examples',
    '',
    expandedBody.trim()
  ].join('\n')
}

function resolveCardHrefForAi(
  rawHref: string,
  locale: 'en' | 'zh-CN',
  relativePath: string,
  docsRoot: string
): string {
  if (rawHref.startsWith('http://') || rawHref.startsWith('https://') || rawHref.startsWith('#')) {
    return rawHref
  }

  const [rawPath, hashPart] = rawHref.split('#', 2)
  const hash = hashPart ? `#${hashPart}` : ''

  if (rawPath.endsWith('.txt') || rawPath.endsWith('.json')) {
    const clean = rawPath.replace(/^\//, '')
    return new URL(BASE_PATH + clean, SITE_ORIGIN).href + hash
  }

  let targetRel: string
  if (rawPath.startsWith('/')) {
    const stripped = rawPath.slice(1)
    if (locale === 'zh-CN' && !stripped.startsWith('zh-CN/')) {
      targetRel = `zh-CN/${stripped}`
    } else {
      targetRel = stripped
    }
  } else {
    const currentDir = posix.dirname(relativePath)
    targetRel = posix.normalize(posix.join(currentDir === '.' ? '' : currentDir, rawPath))
  }

  targetRel = targetRel.replace(/\.html$/i, '.md')
  if (targetRel.endsWith('/')) targetRel += 'index.md'
  else if (!targetRel.endsWith('.md')) {
    if (existsSync(resolve(docsRoot, targetRel + '.md'))) targetRel += '.md'
    else if (existsSync(resolve(docsRoot, targetRel, 'index.md'))) targetRel = posix.join(targetRel, 'index.md')
    else targetRel += '.md'
  }

  return publishedMarkdownUrl(targetRel) + hash
}

function convertCardComponentsToMarkdown(
  markdown: string,
  locale: 'en' | 'zh-CN',
  relativePath: string,
  docsRoot: string
): string {
  // Process outside fenced code blocks so documented component examples stay untouched.
  const segments = markdown.split(/(```[\s\S]*?```|~~~[\s\S]*?~~~)/g)
  return segments
    .map((segment, index) => {
      if (index % 2 === 1) return segment
      return segment.replace(/<(?:NextStepCards|PackageCardGrid)\b([\s\S]*?)\/>/g, (_full, attrs: string) => {
        const itemsMatch = attrs.match(/:items=(?:'([\s\S]*?)'|"([\s\S]*?)")/)
        if (!itemsMatch) return ''
        const jsonRaw = (itemsMatch[1] ?? itemsMatch[2] ?? '').trim()
        try {
          const parsed = JSON.parse(jsonRaw) as Array<{
            title?: string
            description?: string
            href?: string
            badge?: string
          }>
          if (!Array.isArray(parsed) || parsed.length === 0) return ''
          return parsed
            .filter(item => item && item.title && item.href)
            .map(item => {
              const url = resolveCardHrefForAi(item.href!, locale, relativePath, docsRoot)
              const desc = item.description ? `: ${item.description}` : ''
              return `- [${item.title}](${url})${desc}`
            })
            .join('\n')
        } catch {
          return ''
        }
      })
    })
    .join('')
}

function stripVueMarkup(markdown: string): string {
  const lines = markdown.split('\n')
  const out: string[] = []
  let inCodeFence = false
  let inScript = false
  let inStyle = false

  for (const line of lines) {
    if (/^(```|~~~)/.test(line.trim())) {
      inCodeFence = !inCodeFence
      out.push(line)
      continue
    }
    if (inCodeFence) {
      out.push(line)
      continue
    }

    if (/^<script\b/i.test(line.trim())) {
      inScript = !/<\/script>/i.test(line)
      continue
    }
    if (inScript) {
      if (/<\/script>/i.test(line)) inScript = false
      continue
    }
    if (/^<style\b/i.test(line.trim())) {
      inStyle = !/<\/style>/i.test(line)
      continue
    }
    if (inStyle) {
      if (/<\/style>/i.test(line)) inStyle = false
      continue
    }

    // Strip custom Vue UI wrapper components while keeping content inside slots
    const trimmed = line.trim()
    if (
      /^<\/?DocsHome\b[^>]*>$/.test(trimmed) ||
      /^<template\s+#[a-zA-Z0-9_-]+>$/.test(trimmed) ||
      trimmed === '</template>' ||
      /^<(?:NextStepCards|PackageCardGrid)\b[^>]*\/>$/.test(trimmed)
    ) {
      continue
    }

    // Preserve VitePress custom heading anchors as portable HTML anchors so fragment links stay valid
    const headingAnchor = line.match(/^(#{1,6}\s+.+?)\s*\{#([^}]+)\}\s*$/)
    if (headingAnchor) {
      out.push(`<a id="${headingAnchor[2].trim()}"></a>`)
      out.push(headingAnchor[1])
      continue
    }

    out.push(line)
  }

  return out
    .join('\n')
    .replace(/\n{3,}/g, '\n\n')
    .trim()
}

function extractHeadings(markdown: string): string[] {
  const headings: string[] = []
  let inCodeFence = false
  for (const line of markdown.split('\n')) {
    if (/^(```|~~~)/.test(line.trim())) {
      inCodeFence = !inCodeFence
      continue
    }
    if (inCodeFence) continue
    const m = line.match(/^#{1,3}\s+(.+)$/)
    if (m) headings.push(m[1].trim())
  }
  return headings
}

function findSectionForRoute(route: string): { id: string; section: DocSection | null } {
  for (const section of DOC_SECTIONS) {
    if (section.items?.some(([, , r]) => r === route)) {
      return { id: section.id, section }
    }
    if (section.subgroups?.some(sub => sub.items.some(([, , r]) => r === route))) {
      return { id: section.id, section }
    }
  }
  return { id: 'overview', section: null }
}

function findBundleForRoute(route: string): string {
  for (const bundle of LLMS_BUNDLES) {
    if (bundle.exactRoutes?.includes(route)) return bundle.id
    if (bundle.routePrefixes.some(prefix => route.startsWith(prefix))) return bundle.id
  }
  return 'getting-started'
}

function estimateTokens(text: string): number {
  // Lightweight heuristic: ~1 token per 3.5 UTF-16 code units across EN/ZH + code.
  return Math.max(1, Math.ceil(text.length / 3.5))
}

function buildPageMetadataHeader(page: Omit<ProcessedPage, 'cleanMarkdown' | 'approxTokens' | 'headings'>): string {
  const isZh = page.locale === 'zh-CN'
  const llmsRoot = new URL(BASE_PATH + (isZh ? 'zh-CN/llms.txt' : 'llms.txt'), SITE_ORIGIN).href
  const lines: string[] = [
    `<!-- GFramework Documentation Markdown Mirror | locale=${page.locale} -->`,
    `> **${isZh ? '页面' : 'Page'}**: ${page.frontmatter.title || page.route}`,
    `> **${isZh ? '摘要' : 'Summary'}**: ${page.frontmatter.description}`
  ]
  if (page.frontmatter.packages.length > 0) {
    lines.push(`> **${isZh ? '适用包' : 'Packages'}**: ${page.frontmatter.packages.map(p => `\`${p}\``).join(', ')}`)
  }
  if (page.frontmatter.host) {
    lines.push(`> **${isZh ? '运行宿主' : 'Host'}**: ${page.frontmatter.host}`)
  }
  if (page.frontmatter.keyApis.length > 0) {
    lines.push(`> **${isZh ? '核心 API' : 'Key APIs'}**: ${page.frontmatter.keyApis.map(a => `\`${a}\``).join(', ')}`)
  }
  lines.push(`> **HTML**: ${page.htmlUrl}`)
  lines.push(`> **Markdown**: ${page.markdownUrl}`)
  lines.push(`> **LLMs Index**: ${llmsRoot}`)
  lines.push('')
  return lines.join('\n')
}

function buildLlmsTxt(locale: 'en' | 'zh-CN', pages: ProcessedPage[]): string {
  const isZh = locale === 'zh-CN'
  const prefix = isZh ? 'zh-CN/' : ''
  const pageByRoute = new Map(pages.map(p => [p.route, p]))

  const lines: string[] = isZh
    ? [
        '# GFramework',
        '',
        '> 面向 C# 游戏开发与 Godot 4.8 .NET 的模块化开源框架，提供引擎无关的应用生命周期、CQRS、类型化 YAML/Schema 配置、版本化存档、场景/UI 路由、Arch ECS、ENet/Steam 联机、Roslyn 源码生成器与静态分析器。',
        '',
        '## 面向 AI 的高效读取入口',
        '',
        `- [全站合并文档 (zh-CN/llms-full.txt)](${SITE_ORIGIN}${BASE_PATH}zh-CN/llms-full.txt): 完整简体中文文档（已展开全部可编译样例代码）。`,
        `- [机器可读索引清单 (llms-manifest.json)](${SITE_ORIGIN}${BASE_PATH}llms-manifest.json): 包含全部页面的包、宿主、核心 API 与估算 Token 的 JSON 图谱。`,
        ...LLMS_BUNDLES.map(
          b =>
            `- [模块包：${b.zhTitle}](${SITE_ORIGIN}${BASE_PATH}zh-CN/llms-${b.id}.txt): ${b.zhDescription}`
        ),
        ''
      ]
    : [
        '# GFramework',
        '',
        '> A modular open-source C# framework for games and Godot 4.8 .NET projects, providing engine-independent application lifecycle, CQRS, typed YAML/Schema configuration, versioned saves, scene/UI routing, Arch ECS, ENet/Steam networking, Roslyn source generators, and static analyzers.',
        '',
        '## AI-Optimized Entry Points',
        '',
        `- [Full Documentation Bundle (llms-full.txt)](${SITE_ORIGIN}${BASE_PATH}llms-full.txt): Complete English documentation with all compiled sample includes expanded.`,
        `- [Machine-Readable Manifest (llms-manifest.json)](${SITE_ORIGIN}${BASE_PATH}llms-manifest.json): Structured JSON catalog with packages, hosts, key APIs, headings, and token estimates.`,
        ...LLMS_BUNDLES.map(
          b =>
            `- [Bundle: ${b.enTitle}](${SITE_ORIGIN}${BASE_PATH}llms-${b.id}.txt): ${b.enDescription}`
        ),
        ''
      ]

  const homePage = pageByRoute.get('index')
  if (homePage) {
    lines.push(isZh ? '## 文档首页' : '## Documentation Home', '')
    lines.push(`- [${homePage.frontmatter.title || 'GFramework'}](${homePage.markdownUrl}): ${homePage.frontmatter.description}`)
    lines.push('')
  }

  for (const section of DOC_SECTIONS) {
    const routes: string[] = []
    if (section.items) {
      for (const [, , route] of section.items) routes.push(route)
    }
    if (section.subgroups) {
      for (const sub of section.subgroups) {
        for (const [, , route] of sub.items) routes.push(route)
      }
    }

    const sectionPages = routes.map(r => pageByRoute.get(r)).filter((p): p is ProcessedPage => Boolean(p))
    if (sectionPages.length === 0) continue

    lines.push(`## ${isZh ? section.zh : section.en}`, '')
    for (const p of sectionPages) {
      const pkgHint = p.frontmatter.packages.length > 0 ? ` [${p.frontmatter.packages.join(', ')}]` : ''
      lines.push(`- [${p.frontmatter.title || p.route}](${p.markdownUrl}): ${p.frontmatter.description}${pkgHint}`)
    }
    lines.push('')
  }

  lines.push(isZh ? '## Optional' : '## Optional', '')
  if (isZh) {
    lines.push(`- [English Documentation Index (llms.txt)](${SITE_ORIGIN}${BASE_PATH}llms.txt): 英文版文档总索引。`)
  } else {
    lines.push(`- [简体中文文档索引 (zh-CN/llms.txt)](${SITE_ORIGIN}${BASE_PATH}zh-CN/llms.txt): Simplified Chinese documentation index.`)
  }
  lines.push(`- [GitHub Repository](${GITHUB_REPO}): Source code, runnable samples, and release tags.`)
  lines.push('')

  void prefix
  return lines.join('\n')
}

function buildConcatenatedBundle(
  title: string,
  description: string,
  pages: ProcessedPage[]
): string {
  const header = [
    `# ${title}`,
    '',
    `> ${description}`,
    `> Pages: ${pages.length}`,
    ''
  ].join('\n')

  const chunks = pages.map(
    page =>
      `================================================================================\n` +
      `SECTION: ${page.sectionTitle} | TITLE: ${page.frontmatter.title || page.route}\n` +
      `URL: ${page.htmlUrl}\n` +
      `MARKDOWN: ${page.markdownUrl}\n` +
      `================================================================================\n\n` +
      page.cleanMarkdown
  )

  return header + '\n' + chunks.join('\n\n') + '\n'
}

export async function generateLlmsArtifacts(siteConfig: SiteConfig): Promise<void> {
  const docsRoot = siteConfig.srcDir
  const outDir = siteConfig.outDir
  const repoRoot = resolve(docsRoot, '..')
  const revision = resolveRevision(repoRoot)

  const allPages: ProcessedPage[] = []

  for (const relPath of siteConfig.pages) {
    if (relPath === '404.md') continue
    const absPath = resolve(docsRoot, relPath)
    if (!existsSync(absPath)) continue

    const isZh = relPath.startsWith('zh-CN/')
    const locale: 'en' | 'zh-CN' = isZh ? 'zh-CN' : 'en'
    const route = relPath.replace(/^zh-CN\//, '').replace(/\.md$/, '')
    const raw = readFileSync(absPath, 'utf8')
    const { frontmatter, body } = parseFrontmatter(raw)

    // 1. Expand VitePress <<< includes
    const expandedLines = body.split('\n').map(line =>
      line.startsWith('<<< ') ? expandSnippetDirective(line, absPath, docsRoot, repoRoot) : line
    )
    let processed = expandedLines.join('\n')

    // 2. Convert VitePress containers to portable Markdown blockquotes
    processed = convertVitePressContainers(processed)

    // 3. Rewrite relative Samples/ and internal .md links to absolute URLs
    processed = rewriteLinksForAi(processed, relPath, docsRoot, repoRoot, revision)

    // 4. Convert Vue card components to Markdown links, strip remaining Vue markup, and synthesize homepage Markdown
    processed = convertCardComponentsToMarkdown(processed, locale, relPath, docsRoot)
    processed = stripVueMarkup(processed)
    if (route === 'index') {
      processed = synthesizeHomeMarkdown(locale, processed)
    }

    const { id: sectionId, section } = findSectionForRoute(route)
    const sectionTitle = section ? (isZh ? section.zh : section.en) : isZh ? '文档首页' : 'Documentation Home'
    const bundleId = findBundleForRoute(route)

    const baseMeta = {
      locale,
      relativePath: relPath,
      route,
      htmlUrl: publishedHtmlUrl(relPath),
      markdownUrl: publishedMarkdownUrl(relPath),
      distMarkdownPath: resolve(outDir, relPath),
      sectionId,
      sectionTitle,
      bundleId,
      frontmatter
    }

    const finalMarkdown = buildPageMetadataHeader(baseMeta) + processed + '\n'
    const headings = extractHeadings(processed)

    mkdirSync(dirname(baseMeta.distMarkdownPath), { recursive: true })
    writeFileSync(baseMeta.distMarkdownPath, finalMarkdown, 'utf8')

    allPages.push({
      ...baseMeta,
      headings,
      cleanMarkdown: finalMarkdown,
      approxTokens: estimateTokens(finalMarkdown)
    })
  }

  // Deterministic ordering by navigation order, then route
  const navOrder = new Map<string, number>()
  navOrder.set('index', -1)
  let idx = 0
  for (const section of DOC_SECTIONS) {
    if (section.items) {
      for (const [, , route] of section.items) navOrder.set(route, idx++)
    }
    if (section.subgroups) {
      for (const sub of section.subgroups) {
        for (const [, , route] of sub.items) navOrder.set(route, idx++)
      }
    }
  }

  const sortPages = (pages: ProcessedPage[]) =>
    [...pages].sort((a, b) => {
      const oa = navOrder.get(a.route) ?? 9999
      const ob = navOrder.get(b.route) ?? 9999
      return oa !== ob ? oa - ob : a.route.localeCompare(b.route)
    })

  const enPages = sortPages(allPages.filter(p => p.locale === 'en'))
  const zhPages = sortPages(allPages.filter(p => p.locale === 'zh-CN'))

  // Emit locale-isolated llms.txt & llms-full.txt
  writeFileSync(resolve(outDir, 'llms.txt'), buildLlmsTxt('en', enPages), 'utf8')
  writeFileSync(
    resolve(outDir, 'llms-full.txt'),
    buildConcatenatedBundle('GFramework Documentation (English - Full)', 'Complete English documentation bundle for GFramework.', enPages),
    'utf8'
  )

  mkdirSync(resolve(outDir, 'zh-CN'), { recursive: true })
  writeFileSync(resolve(outDir, 'zh-CN/llms.txt'), buildLlmsTxt('zh-CN', zhPages), 'utf8')
  writeFileSync(
    resolve(outDir, 'zh-CN/llms-full.txt'),
    buildConcatenatedBundle('GFramework 文档全集（简体中文）', 'GFramework 完整简体中文文档合集（已展开可编译代码样例）。', zhPages),
    'utf8'
  )

  // Emit modular per-topic bundles for both locales
  const bundleSummaries: Array<Record<string, unknown>> = []
  for (const bundle of LLMS_BUNDLES) {
    const enSubset = enPages.filter(p => p.bundleId === bundle.id)
    const zhSubset = zhPages.filter(p => p.bundleId === bundle.id)

    const enContent = buildConcatenatedBundle(`GFramework — ${bundle.enTitle}`, bundle.enDescription, enSubset)
    const zhContent = buildConcatenatedBundle(`GFramework — ${bundle.zhTitle}`, bundle.zhDescription, zhSubset)

    writeFileSync(resolve(outDir, `llms-${bundle.id}.txt`), enContent, 'utf8')
    writeFileSync(resolve(outDir, `zh-CN/llms-${bundle.id}.txt`), zhContent, 'utf8')

    bundleSummaries.push({
      id: bundle.id,
      en_title: bundle.enTitle,
      zh_title: bundle.zhTitle,
      en_url: `${SITE_ORIGIN}${BASE_PATH}llms-${bundle.id}.txt`,
      zh_url: `${SITE_ORIGIN}${BASE_PATH}zh-CN/llms-${bundle.id}.txt`,
      en_pages: enSubset.length,
      zh_pages: zhSubset.length,
      en_approx_tokens: estimateTokens(enContent),
      zh_approx_tokens: estimateTokens(zhContent)
    })
  }

  // Emit machine-readable llms-manifest.json
  const manifest = {
    schema_version: 1,
    project: 'GFramework',
    site: `${SITE_ORIGIN}${BASE_PATH}`,
    repository: GITHUB_REPO,
    source_sha: revision,
    entrypoints: {
      en: {
        llms_txt: `${SITE_ORIGIN}${BASE_PATH}llms.txt`,
        llms_full_txt: `${SITE_ORIGIN}${BASE_PATH}llms-full.txt`
      },
      'zh-CN': {
        llms_txt: `${SITE_ORIGIN}${BASE_PATH}zh-CN/llms.txt`,
        llms_full_txt: `${SITE_ORIGIN}${BASE_PATH}zh-CN/llms-full.txt`
      }
    },
    bundles: bundleSummaries,
    pages: [...enPages, ...zhPages].map(p => ({
      locale: p.locale,
      route: p.route,
      section: p.sectionId,
      bundle: p.bundleId,
      title: p.frontmatter.title,
      description: p.frontmatter.description,
      packages: p.frontmatter.packages,
      host: p.frontmatter.host || null,
      key_apis: p.frontmatter.keyApis,
      difficulty: p.frontmatter.difficulty || null,
      html_url: p.htmlUrl,
      markdown_url: p.markdownUrl,
      headings: p.headings,
      approx_tokens: p.approxTokens
    }))
  }

  writeFileSync(resolve(outDir, 'llms-manifest.json'), JSON.stringify(manifest, null, 2) + '\n', 'utf8')
  void fileURLToPath
}
