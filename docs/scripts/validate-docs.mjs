// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs'
import { dirname, posix, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { allNavigationRoutes, LLMS_BUNDLES } from '../.vitepress/navigation.mts'

const __dirname = dirname(fileURLToPath(import.meta.url))
const docsRoot = resolve(__dirname, '..')
const distRoot = resolve(docsRoot, '.vitepress/dist')

const errors = []

function fail(msg) {
  errors.push(msg)
}

function walkMarkdown(dir, prefix = '') {
  const results = []
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === 'node_modules' || entry.name === '.vitepress' || entry.name === 'public') continue
    const rel = prefix ? `${prefix}/${entry.name}` : entry.name
    const abs = resolve(dir, entry.name)
    if (entry.isDirectory()) {
      results.push(...walkMarkdown(abs, rel))
    } else if (entry.isFile() && entry.name.endsWith('.md')) {
      results.push(rel)
    }
  }
  return results.sort()
}

function parseFrontmatter(text) {
  const norm = text.replace(/\r\n/g, '\n')
  if (!norm.startsWith('---\n')) return null
  const end = norm.indexOf('\n---\n', 4)
  if (end === -1) return null
  const block = norm.slice(4, end)
  const data = {}
  for (const line of block.split('\n')) {
    const m = line.match(/^([a-zA-Z0-9_-]+):\s*(.*)$/)
    if (m) data[m[1]] = m[2].trim()
  }
  return { data, body: norm.slice(end + 5) }
}

function escapeRegex(value) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

function regionExists(source, regionName) {
  const startRegex = new RegExp(`^\\s*(?://\\s*)?#region\\s+${escapeRegex(regionName)}\\b`, 'm')
  return startRegex.test(source)
}

// 1. Bilingual parity & navigation integrity
const allMd = walkMarkdown(docsRoot)
const enFiles = allMd.filter(f => !f.startsWith('zh-CN/') && f !== '404.md')
const zhFiles = allMd.filter(f => f.startsWith('zh-CN/')).map(f => f.slice('zh-CN/'.length))

const enSet = new Set(enFiles)
const zhSet = new Set(zhFiles)

for (const f of enSet) {
  if (!zhSet.has(f)) fail(`Missing Simplified Chinese translation for: ${f}`)
}
for (const f of zhSet) {
  if (!enSet.has(f)) fail(`Missing English source page for: zh-CN/${f}`)
}

const navRoutes = new Set(allNavigationRoutes())
const navFiles = new Set([...navRoutes].map(r => `${r}.md`))
navFiles.add('index.md')

for (const f of navFiles) {
  if (!enSet.has(f)) fail(`Navigation route missing EN file: ${f}`)
  if (!zhSet.has(f)) fail(`Navigation route missing ZH file: zh-CN/${f}`)
}

for (const f of enSet) {
  if (!navFiles.has(f)) fail(`Orphaned EN page not listed in navigation.mts: ${f}`)
}
for (const f of zhSet) {
  if (!navFiles.has(f)) fail(`Orphaned ZH page not listed in navigation.mts: zh-CN/${f}`)
}

// 2. Frontmatter, relative links, and <<< includes
const requiredAnchors = [
  ['core/architecture.md', 'core-only'],
  ['zh-CN/core/architecture.md', 'core-only'],
  ['godot/ui.md', 'page-subscriptions'],
  ['zh-CN/godot/ui.md', 'page-subscriptions'],
  ['guides/index.md', 'pinning'],
  ['zh-CN/guides/index.md', 'pinning'],
  ['guides/index.md', 'legacy-1-1-0'],
  ['zh-CN/guides/index.md', 'legacy-1-1-0'],
  ['getting-started/installation.md', 'requirements'],
  ['zh-CN/getting-started/installation.md', 'requirements'],
  ['getting-started/installation.md', 'migration-godot-4-8'],
  ['zh-CN/getting-started/installation.md', 'migration-godot-4-8']
]

for (const [rel, anchor] of requiredAnchors) {
  const abs = resolve(docsRoot, rel)
  if (!existsSync(abs)) {
    fail(`Missing file required for stable anchor check: ${rel}`)
    continue
  }
  const content = readFileSync(abs, 'utf8')
  const hasAnchor =
    content.includes(`{#${anchor}}`) ||
    content.includes(`id="${anchor}"`) ||
    content.includes(`name="${anchor}"`)
  if (!hasAnchor) {
    fail(`Missing required stable anchor #${anchor} in ${rel}`)
  }
}

for (const rel of allMd) {
  if (rel === '404.md') continue
  const abs = resolve(docsRoot, rel)
  const text = readFileSync(abs, 'utf8')
  const parsed = parseFrontmatter(text)
  if (!parsed) {
    fail(`Missing YAML frontmatter in ${rel}`)
    continue
  }
  if (!parsed.data.title) fail(`Missing frontmatter title in ${rel}`)
  if (!parsed.data.description) fail(`Missing frontmatter description in ${rel}`)

  // Validate <<< includes
  for (const m of parsed.body.matchAll(/^<<<\s+([^\s{#]+)(?:#([^\s{]+))?/gm)) {
    const [, rawTarget, region] = m
    const targetAbs = rawTarget.startsWith('@/')
      ? resolve(docsRoot, rawTarget.slice(2))
      : resolve(dirname(abs), rawTarget)
    if (!existsSync(targetAbs)) {
      fail(`Broken <<< include in ${rel}: ${rawTarget}`)
      continue
    }
    if (region) {
      const src = readFileSync(targetAbs, 'utf8')
      if (!regionExists(src, region)) {
        fail(`Missing #region ${region} in ${rawTarget} (included from ${rel})`)
      }
    }
  }

  // Validate <NextStepCards> and <PackageCardGrid> JSON and target hrefs
  const noCode = parsed.body.replace(/```[\s\S]*?```|~~~[\s\S]*?~~~/g, '')
  for (const m of noCode.matchAll(/<(?:NextStepCards|PackageCardGrid)\b([\s\S]*?)\/>/g)) {
    const attrs = m[1]
    const itemsMatch = attrs.match(/:items=(?:'([\s\S]*?)'|"([\s\S]*?)")/)
    if (!itemsMatch) {
      fail(`Card component missing :items JSON attribute in ${rel}`)
      continue
    }
    let items
    try {
      items = JSON.parse((itemsMatch[1] ?? itemsMatch[2] ?? '').trim())
    } catch (err) {
      fail(`Invalid JSON in card component :items in ${rel}: ${err.message}`)
      continue
    }
    if (!Array.isArray(items)) {
      fail(`Card component :items must be an array in ${rel}`)
      continue
    }
    const isZhPage = rel.startsWith('zh-CN/')
    for (const item of items) {
      if (!item || typeof item.href !== 'string' || !item.href.trim()) {
        fail(`Card component item missing href in ${rel}`)
        continue
      }
      const rawHref = item.href.trim()
      if (rawHref.startsWith('http://') || rawHref.startsWith('https://') || rawHref.startsWith('#')) {
        continue
      }
      const [pathPart] = rawHref.split('#', 2)
      if (!pathPart || pathPart.endsWith('.txt') || pathPart.endsWith('.json')) continue
      let candidate
      if (pathPart.startsWith('/')) {
        const stripped = pathPart.slice(1)
        const localeAdjusted = isZhPage && !stripped.startsWith('zh-CN/') ? `zh-CN/${stripped}` : stripped
        candidate = resolve(docsRoot, localeAdjusted)
      } else {
        candidate = resolve(dirname(abs), pathPart)
      }
      const cleanCand = candidate.replace(/\.html$/i, '')
      const cardVariants = [
        candidate,
        `${cleanCand}.md`,
        resolve(cleanCand, 'index.md')
      ]
      if (!cardVariants.some(v => existsSync(v))) {
        fail(`Broken card component href in ${rel}: ${rawHref}`)
      }
    }
  }

  // Validate relative links outside code fences
  for (const m of noCode.matchAll(/!?\[[^\]]*\]\(([^)\s]+)[^)]*\)/g)) {
    const href = m[1]
    if (href.startsWith('http://') || href.startsWith('https://') || href.startsWith('mailto:') || href.startsWith('#')) {
      continue
    }
    const [pathPart] = href.split('#', 2)
    if (!pathPart) continue
    let candidate
    if (pathPart.startsWith('/')) {
      const stripped = pathPart.slice(1)
      candidate = resolve(docsRoot, stripped)
      if (!existsSync(candidate)) candidate = resolve(docsRoot, 'public', stripped)
    } else {
      candidate = resolve(dirname(abs), pathPart)
    }
    const variants = [
      candidate,
      candidate.replace(/\.html$/, '.md'),
      resolve(candidate, 'index.md')
    ]
    if (!variants.some(v => existsSync(v))) {
      fail(`Broken relative link in ${rel}: ${href}`)
    }
  }
}

// 3. Built dist/ AI artifacts checks
if (!existsSync(distRoot)) {
  fail(`Build output directory not found at ${distRoot}. Run "bun run build" before "bun run check".`)
} else {
  const requiredDistFiles = [
    'sitemap.xml',
    'robots.txt',
    'llms.txt',
    'llms-full.txt',
    'zh-CN/llms.txt',
    'zh-CN/llms-full.txt',
    'llms-manifest.json',
    ...LLMS_BUNDLES.flatMap(b => [`llms-${b.id}.txt`, `zh-CN/llms-${b.id}.txt`])
  ]

  for (const f of requiredDistFiles) {
    const abs = resolve(distRoot, f)
    if (!existsSync(abs) || statSync(abs).size === 0) {
      fail(`Missing or empty built AI artifact: ${f}`)
    }
  }

  // Verify locale isolation in llms.txt main sections (before ## Optional)
  const enLlms = existsSync(resolve(distRoot, 'llms.txt'))
    ? readFileSync(resolve(distRoot, 'llms.txt'), 'utf8')
    : ''
  const enMain = enLlms.split('\n## Optional')[0] ?? enLlms
  if (enMain.includes('/GFramework/zh-CN/')) {
    fail('English llms.txt main sections contain /zh-CN/ links (locale contamination).')
  }

  const zhLlms = existsSync(resolve(distRoot, 'zh-CN/llms.txt'))
    ? readFileSync(resolve(distRoot, 'zh-CN/llms.txt'), 'utf8')
    : ''
  const zhMain = zhLlms.split('\n## Optional')[0] ?? zhLlms
  const nonZhLinks = [...zhMain.matchAll(/https:\/\/gewuyou\.github\.io\/GFramework\/([^\s)]+)/g)]
    .map(m => m[1])
    .filter(path => path !== 'llms-manifest.json' && !path.startsWith('zh-CN/'))
  if (nonZhLinks.length > 0) {
    fail(`Chinese zh-CN/llms.txt main sections contain non-zh-CN links: ${nonZhLinks.slice(0, 5).join(', ')}`)
  }

  // Verify every page has a clean .md mirror with expanded <<< includes and no Vue tags
  for (const rel of allMd) {
    if (rel === '404.md') continue
    const mirrorAbs = resolve(distRoot, rel)
    if (!existsSync(mirrorAbs)) {
      fail(`Missing built markdown mirror: ${rel}`)
      continue
    }
    const content = readFileSync(mirrorAbs, 'utf8')
    if (/^<<<\s+/m.test(content)) {
      fail(`Unexpanded <<< include directive remained in built markdown mirror: ${rel}`)
    }
    if (
      content.includes('<DocsHome') ||
      content.includes('<NextStepCards') ||
      content.includes('<PackageCardGrid') ||
      content.includes('<script setup')
    ) {
      fail(`Raw Vue component markup remained in built markdown mirror: ${rel}`)
    }
  }

  // Verify llms-manifest.json validity
  const manifestPath = resolve(distRoot, 'llms-manifest.json')
  if (existsSync(manifestPath)) {
    try {
      const manifest = JSON.parse(readFileSync(manifestPath, 'utf8'))
      if (manifest.schema_version !== 1) fail('llms-manifest.json schema_version must be 1')
      const expectedCount = enFiles.length + zhFiles.length
      if (!Array.isArray(manifest.pages) || manifest.pages.length !== expectedCount) {
        fail(`llms-manifest.json page count (${manifest.pages?.length}) does not match expected (${expectedCount})`)
      }
    } catch (err) {
      fail(`Invalid JSON in llms-manifest.json: ${err.message}`)
    }
  }
}

if (errors.length > 0) {
  console.error(`Documentation validation failed with ${errors.length} error(s):`)
  for (const err of errors) console.error(`  - ${err}`)
  process.exit(1)
}

console.log(
  `Documentation validation passed: ${enFiles.length} EN + ${zhFiles.length} ZH pages, ${LLMS_BUNDLES.length * 2} modular LLM bundles, clean .md mirrors, and llms-manifest.json verified.`
)
void posix
