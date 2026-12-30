// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs'
import { basename, dirname, extname, posix, relative, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { allNavigationRoutes, LLMS_BUNDLES } from '../.vitepress/navigation.mts'

const __dirname = dirname(fileURLToPath(import.meta.url))
const DEFAULT_DOCS_ROOT = resolve(__dirname, '..')
const DEFAULT_REPO_ROOT = resolve(DEFAULT_DOCS_ROOT, '..')

const VALID_DOC_TYPES = new Set(['landing', 'tutorial', 'manual', 'migration', 'reference'])
const MAX_PROSE_PARAGRAPH_CHARS = 1600
const MAX_MODULE_README_LINES = 80
const MAX_MODULE_README_BYTES = 7168
const REPO_WALK_SKIP_DIRS = new Set([
  '.git',
  '.worktrees',
  '.local',
  '.idea',
  'node_modules',
  '.vitepress',
  'bin',
  'obj',
  'ai-libs',
  'third-party-licenses',
  'artifacts',
  'TestResults',
  'BenchmarkDotNet.Artifacts'
])
const IMAGE_EXTENSIONS = new Set(['.png', '.jpg', '.jpeg', '.webp', '.gif', '.svg'])
const EXCLUDED_PUBLIC_IMAGE_PREFIXES = /^(?:favicon|logo|og-|social-)/i
const HISTORICAL_TFMS = ['net6.0', 'net7.0', 'net8.0', 'net9.0', 'netstandard2.1']

const RETIRED_API_PATTERNS = [
  { label: 'AbstractArchitecture', regex: /\bAbstractArchitecture\b/ },
  { label: 'DataRepository', regex: /\bDataRepository\b/ },
  { label: 'SaveRepository', regex: /\bSaveRepository\b/ },
  { label: 'IStorageBackup', regex: /\bIStorageBackup\b/ },
  { label: 'GodotSettingsRuntime', regex: /\bGodotSettingsRuntime\b/ },
  { label: 'wireInputBridge', regex: /\bwireInputBridge\b/ },
  { label: 'QueueFreeX', regex: /\bQueueFreeX\b/ },
  { label: 'FindChildX', regex: /\bFindChildX\b/ },
  { label: 'AddChildXAsync', regex: /\bAddChildXAsync\b/ }
]

const RETIRED_TOOLING_PATTERNS = [
  { label: 'gframework-config-tool', regex: /\bgframework-config-tool\b/i },
  { label: 'config-tool.md', regex: /\bconfig-tool(?:\.md|\.html)\b/i }
]

const RETIRED_DIAGNOSTIC_PATTERNS = [
  { label: 'GF_Common_Class_*', regex: /\bGF_Common_Class_\d+\b/ },
  { label: 'GF_Common_Trace_*', regex: /\bGF_Common_Trace_\d+\b/ },
  { label: 'GF_Priority_Usage_*', regex: /\bGF_Priority_Usage_\d+\b/ },
  { label: 'GF_AutoBehavior_*', regex: /\bGF_AutoBehavior_\d+\b/ },
  { label: 'GF_AutoExport_*', regex: /\bGF_AutoExport_\d+\b/ },
  { label: 'GF_Godot_GetNode_*', regex: /\bGF_Godot_GetNode_\d+\b/ },
  { label: 'GF_Godot_BindNodeSignal_*', regex: /\bGF_Godot_BindNodeSignal_\d+\b/ },
  { label: 'GF_Godot_Project_*', regex: /\bGF_Godot_Project_\d+\b/ },
  { label: 'GF_Godot_SceneTree_*', regex: /\bGF_Godot_SceneTree_\d+\b/ },
  { label: 'GF_Godot_L10n_*', regex: /\bGF_Godot_L10n_\d+\b/ }
]

const RETIRED_SOURCE_GEN_ABS_STRICT = [
  {
    label: 'GeWuYou.GFramework.(Core|Godot).SourceGenerators.Abstractions',
    regex: /\bGeWuYou\.GFramework\.(?:Core|Godot)\.SourceGenerators\.Abstractions\b/
  },
  {
    label: 'GFramework.(Core|Godot).SourceGenerators.Abstractions.(dll|csproj)',
    regex: /\bGFramework\.(?:Core|Godot)\.SourceGenerators\.Abstractions\.(?:dll|csproj)\b/
  }
]

const ALLOWED_SOURCE_GEN_ABS_LINE =
  /^\s*using\s+GFramework\.(?:Core|Godot)\.SourceGenerators\.Abstractions(?:\.[A-Za-z0-9_]+)*\s*;|\bNamespace:\s*`GFramework\.(?:Core|Godot)\.SourceGenerators\.Abstractions(?:\.[A-Za-z0-9_]+)*`|命名空间：`GFramework\.(?:Core|Godot)\.SourceGenerators\.Abstractions(?:\.[A-Za-z0-9_]+)*`|`GFramework\.(?:Core|Godot)\.SourceGenerators\.Abstractions\.(?:Bases|Enums|UI)\.[A-Za-z0-9_]+Attribute`/

const DEFAULT_REQUIRED_ANCHORS = [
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

function walkMarkdown(dir, prefix = '') {
  const results = []
  if (!existsSync(dir)) return results
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === 'node_modules' || entry.name === '.vitepress' || entry.name === 'public') continue
    const rel = prefix ? `${prefix}/${entry.name}` : entry.name
    const abs = resolve(dir, entry.name)
    if (entry.isDirectory()) {
      results.push(...walkMarkdown(abs, rel))
    } else if (entry.isFile() && entry.name.endsWith('.md') && entry.name !== 'AGENTS.md') {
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

function isClosingFence(trimmedLine, fenceChar, fenceLen) {
  if (!trimmedLine.startsWith(fenceChar.repeat(fenceLen))) return false
  const rest = trimmedLine.slice(fenceLen)
  const allowedTail = fenceChar === '`' ? /^`*[ \t]*$/ : /^~*[ \t]*$/
  return allowedTail.test(rest)
}

export function stripCodeFences(markdown) {
  const lines = markdown.replace(/\r\n/g, '\n').split('\n')
  const out = []
  let inFence = false
  let fenceChar = ''
  let fenceLen = 0
  for (const line of lines) {
    const trimmed = line.trimStart()
    if (!inFence) {
      const m = trimmed.match(/^(```+|~~~+)/)
      if (m) {
        inFence = true
        fenceChar = m[1][0]
        fenceLen = m[1].length
        continue
      }
      out.push(line)
    } else if (isClosingFence(trimmed, fenceChar, fenceLen)) {
      inFence = false
      fenceChar = ''
      fenceLen = 0
    }
  }
  return out.join('\n')
}

export function extractExplicitAnchors(markdown) {
  const withoutFences = stripCodeFences(markdown)
  const withoutInlineCode = withoutFences.replace(/`[^`\n]+`/g, '')
  const anchors = new Set()
  for (const m of withoutInlineCode.matchAll(/\{#([a-zA-Z0-9_-]+)\}/g)) {
    anchors.add(m[1])
  }
  return anchors
}

function stripQuotes(value) {
  const trimmed = value.trim()
  if (
    (trimmed.startsWith('"') && trimmed.endsWith('"')) ||
    (trimmed.startsWith("'") && trimmed.endsWith("'"))
  ) {
    return trimmed.slice(1, -1).trim()
  }
  return trimmed
}

export function findLongProseParagraphs(body) {
  const cleaned = body
    .replace(/\r\n/g, '\n')
    .replace(/<!--[\s\S]*?-->/g, '')
    .replace(/<script\b[^>]*>[\s\S]*?<\/script>/gi, '')
    .replace(/<style\b[^>]*>[\s\S]*?<\/style>/gi, '')
    .replace(/<(?:NextStepCards|PackageCardGrid)\b[\s\S]*?\/>/g, '')

  const violations = []
  let inFence = false
  let fenceChar = ''
  let fenceLen = 0
  let buffer = []

  const flush = () => {
    if (buffer.length === 0) return
    const paragraph = buffer.join(' ').replace(/\s+/g, ' ').trim()
    buffer = []
    if (paragraph.length > MAX_PROSE_PARAGRAPH_CHARS) {
      violations.push({ length: paragraph.length, preview: paragraph.slice(0, 80) })
    }
  }

  for (const line of cleaned.split('\n')) {
    const trimmed = line.trim()
    if (!inFence) {
      const m = trimmed.match(/^(```+|~~~+)/)
      if (m) {
        flush()
        inFence = true
        fenceChar = m[1][0]
        fenceLen = m[1].length
        continue
      }
    } else {
      if (isClosingFence(trimmed, fenceChar, fenceLen)) {
        inFence = false
        fenceChar = ''
        fenceLen = 0
      }
      continue
    }

    if (
      !trimmed ||
      trimmed.startsWith('#') ||
      trimmed.startsWith('|') ||
      trimmed.startsWith('>') ||
      trimmed.startsWith(':::') ||
      trimmed.startsWith('<<<') ||
      trimmed.startsWith('<') ||
      /^[-*+]\s+/.test(trimmed) ||
      /^\d+\.\s+/.test(trimmed) ||
      /^(?:-{3,}|\*{3,}|_{3,})$/.test(trimmed)
    ) {
      flush()
      continue
    }

    buffer.push(trimmed)
  }
  flush()
  return violations
}

export function discoverPackablePackageIds(rootDir) {
  const csprojs = []
  if (!existsSync(rootDir)) return []
  const rootProj = resolve(rootDir, 'GFramework.csproj')
  if (existsSync(rootProj)) csprojs.push(rootProj)

  for (const entry of readdirSync(rootDir, { withFileTypes: true })) {
    if (!entry.isDirectory() || !entry.name.startsWith('GFramework.')) continue
    const dirAbs = resolve(rootDir, entry.name)
    for (const child of readdirSync(dirAbs, { withFileTypes: true })) {
      if (child.isFile() && child.name.endsWith('.csproj')) {
        csprojs.push(resolve(dirAbs, child.name))
      }
    }
  }

  const packageIds = []
  for (const csproj of csprojs.sort()) {
    const xml = readFileSync(csproj, 'utf8')
    if (/<IsPackable>\s*false\s*<\/IsPackable>/i.test(xml)) continue
    const stem = basename(csproj, '.csproj')
    const asmMatch = xml.match(/<AssemblyName>\s*([^<\s]+)\s*<\/AssemblyName>/i)
    const assemblyName = asmMatch ? asmMatch[1].trim() : stem
    const pkgMatch = xml.match(/<PackageId>\s*([^<\s]+)\s*<\/PackageId>/i)
    const rawPkg = pkgMatch ? pkgMatch[1].trim() : assemblyName
    const pkgId = rawPkg
      .replaceAll('$(AssemblyName)', assemblyName)
      .replaceAll('$(MSBuildProjectName)', stem)
    packageIds.push(pkgId)
  }
  return [...new Set(packageIds)].sort()
}

function walkFiles(dir, prefix = '', skipDirs = new Set()) {
  const results = []
  if (!existsSync(dir)) return results
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (skipDirs.has(entry.name)) continue
    const rel = prefix ? `${prefix}/${entry.name}` : entry.name
    const abs = resolve(dir, entry.name)
    if (entry.isDirectory()) {
      results.push(...walkFiles(abs, rel, skipDirs))
    } else if (entry.isFile()) {
      results.push({ rel, abs })
    }
  }
  return results
}

function normalizePosixRelative(rawPath) {
  const normalized = posix.normalize(rawPath).replace(/^(?:\.\/|\/)+/, '')
  if (!normalized || normalized === '.' || normalized === '..' || normalized.startsWith('../')) {
    return null
  }
  return normalized
}

export function normalizePublicImageRef(
  rawRef,
  { sourceAbs, publicDir, allowRelativeToPublic = false }
) {
  if (!rawRef || typeof rawRef !== 'string') return null
  let ref = rawRef.trim()
  if (ref.startsWith('<') && ref.endsWith('>')) {
    ref = ref.slice(1, -1).trim()
  }
  ref = ref.split(/[?#]/, 1)[0].trim().replace(/\\/g, '/')
  if (!ref) return null

  if (/^https?:\/\//i.test(ref)) {
    try {
      const parsed = new URL(ref)
      let pathname = parsed.pathname
      try {
        pathname = decodeURIComponent(pathname)
      } catch {
        // Keep raw pathname when percent-encoding is malformed
      }
      const docsPublicIdx = pathname.indexOf('/docs/public/')
      if (docsPublicIdx !== -1) {
        ref = '/' + pathname.slice(docsPublicIdx + '/docs/public/'.length)
      } else if (pathname.startsWith('/GFramework/')) {
        ref = pathname
      } else {
        return null
      }
    } catch {
      return null
    }
  } else if (/^[a-zA-Z][a-zA-Z0-9+.-]*:/.test(ref)) {
    return null
  } else {
    try {
      ref = decodeURIComponent(ref)
    } catch {
      // Keep raw reference when percent-encoding is malformed
    }
  }

  const ext = extname(ref).toLowerCase()
  if (!IMAGE_EXTENSIONS.has(ext) || basename(ref, ext) === '') return null

  if (ref.startsWith('/')) {
    let sub = ref.replace(/^\/+/, '')
    if (sub.startsWith('GFramework/')) sub = sub.slice('GFramework/'.length)
    if (sub.startsWith('docs/public/')) sub = sub.slice('docs/public/'.length)
    return normalizePosixRelative(sub)
  }

  if (sourceAbs) {
    const resolvedFromSource = resolve(dirname(sourceAbs), ref)
    const relFromPublic = relative(publicDir, resolvedFromSource).replace(/\\/g, '/')
    if (
      relFromPublic &&
      !relFromPublic.startsWith('..') &&
      !posix.isAbsolute(relFromPublic)
    ) {
      return normalizePosixRelative(relFromPublic)
    }
  }

  const withoutDot = ref.replace(/^(?:\.\/)+/, '')
  if (withoutDot.startsWith('docs/public/')) {
    return normalizePosixRelative(withoutDot.slice('docs/public/'.length))
  }

  if (allowRelativeToPublic) {
    return normalizePosixRelative(withoutDot)
  }

  return null
}

export function extractPublicImageRefs(
  text,
  { sourceAbs, publicDir, stripFences = true, includeQuotedLiterals = false, allowRelativeToPublic = false }
) {
  const refs = new Set()
  const content = stripFences
    ? stripCodeFences(text).replace(/`[^`\n]+`/g, '')
    : text

  const addCandidate = candidate => {
    const normalized = normalizePublicImageRef(candidate, {
      sourceAbs,
      publicDir,
      allowRelativeToPublic
    })
    if (normalized) refs.add(normalized)
  }

  if (stripFences) {
    for (const m of content.matchAll(/!?\[[^\]]*\]\(([^)\s]+)[^)]*\)/g)) {
      addCandidate(m[1])
    }
  }

  for (const m of content.matchAll(/\b(?:src|href)\s*=\s*(?:"([^"]+)"|'([^']+)')/gi)) {
    addCandidate(m[1] ?? m[2])
  }

  for (const m of content.matchAll(/\bsrcset\s*=\s*(?:"([^"]+)"|'([^']+)')/gi)) {
    const rawSet = m[1] ?? m[2] ?? ''
    for (const part of rawSet.split(',')) {
      const token = part.trim().split(/\s+/, 1)[0]
      if (token) addCandidate(token)
    }
  }

  if (includeQuotedLiterals) {
    for (const m of content.matchAll(/(?:"([^"\r\n]+)"|'([^'\r\n]+)')/g)) {
      const literal = m[1] ?? m[2] ?? ''
      const withoutQuery = literal.split(/[?#]/, 1)[0]
      if (IMAGE_EXTENSIONS.has(extname(withoutQuery).toLowerCase())) {
        addCandidate(literal)
      }
    }
  }

  return refs
}

export function discoverActiveRuntimeTfms(repoRoot) {
  const tfms = new Set()
  const csprojPaths = [
    resolve(repoRoot, 'GFramework.Core/GFramework.Core.csproj'),
    resolve(repoRoot, 'GFramework.Core.Abstractions/GFramework.Core.Abstractions.csproj')
  ]
  for (const csprojPath of csprojPaths) {
    if (!existsSync(csprojPath)) continue
    const xml = readFileSync(csprojPath, 'utf8')
    for (const m of xml.matchAll(/<TargetFrameworks?>\s*([^<]+?)\s*<\/TargetFrameworks?>/gi)) {
      for (const token of m[1].split(';')) {
        const trimmed = token.trim()
        if (trimmed) tfms.add(trimmed)
      }
    }
  }
  return [...tfms].sort()
}

export function discoverCurrentMajorVersion(docsRoot) {
  const guidesDir = resolve(docsRoot, 'guides')
  if (!existsSync(guidesDir)) return null
  let highest = null
  for (const entry of readdirSync(guidesDir, { withFileTypes: true })) {
    if (!entry.isFile()) continue
    const m = entry.name.match(/^migration-v(\d+)\.md$/i)
    if (!m) continue
    const major = Number.parseInt(m[1], 10)
    if (Number.isFinite(major) && (highest === null || major > highest)) {
      highest = major
    }
  }
  return highest
}

function stripFreshnessIgnoredLines(content) {
  return content
    .replace(/\r\n/g, '\n')
    .split('\n')
    .filter(line => !line.includes('freshness:ignore') && !line.includes('docs-gate:ignore'))
    .join('\n')
}

export function collectFreshnessCheckFiles(repoRoot, docsRoot, allMd) {
  const targets = []
  const seen = new Set()
  const addIfExists = (abs, displayPath) => {
    const resolved = resolve(abs)
    if (seen.has(resolved) || !existsSync(resolved)) return
    seen.add(resolved)
    targets.push({ abs: resolved, displayPath })
  }

  addIfExists(resolve(repoRoot, 'README.md'), 'README.md')
  addIfExists(resolve(repoRoot, 'README.zh-CN.md'), 'README.zh-CN.md')
  addIfExists(resolve(repoRoot, 'CLAUDE.md'), 'CLAUDE.md')
  addIfExists(resolve(repoRoot, 'AGENTS.md'), 'AGENTS.md')

  if (existsSync(repoRoot)) {
    for (const entry of readdirSync(repoRoot, { withFileTypes: true }).sort((a, b) => a.name.localeCompare(b.name))) {
      if (!entry.isDirectory() || !entry.name.startsWith('GFramework.')) continue
      addIfExists(resolve(repoRoot, entry.name, 'README.md'), `${entry.name}/README.md`)
    }

    // Discover nested **/AGENTS.md files across the repository
    for (const file of walkFiles(repoRoot, '', REPO_WALK_SKIP_DIRS)) {
      if (basename(file.rel) === 'AGENTS.md') {
        addIfExists(file.abs, file.rel)
      }
    }

    // Discover engineering/**/*.md contributor documents
    const engineeringDir = resolve(repoRoot, 'engineering')
    if (existsSync(engineeringDir)) {
      for (const file of walkFiles(engineeringDir, 'engineering', REPO_WALK_SKIP_DIRS)) {
        if (file.rel.endsWith('.md')) {
          addIfExists(file.abs, file.rel)
        }
      }
    }
  }

  addIfExists(resolve(docsRoot, '.vitepress/theme/DocsHome.vue'), 'docs/.vitepress/theme/DocsHome.vue')

  for (const rel of allMd) {
    if (rel === '404.md') continue
    if (/^migration-v\d+\.md$/i.test(basename(rel))) continue
    addIfExists(resolve(docsRoot, rel), `docs/${rel}`)
  }

  return targets
}

export function validateModuleReadmesAndCasing(repoRoot) {
  const errors = []
  if (!existsSync(repoRoot)) return errors

  // 1. Enforce 30-second package card ceiling on GFramework.*/README.md
  for (const entry of readdirSync(repoRoot, { withFileTypes: true }).sort((a, b) => a.name.localeCompare(b.name))) {
    if (!entry.isDirectory() || !entry.name.startsWith('GFramework.')) continue
    const readmeAbs = resolve(repoRoot, entry.name, 'README.md')
    if (!existsSync(readmeAbs)) continue
    const text = readFileSync(readmeAbs, 'utf8')
    const lineCount = text.replace(/\r\n/g, '\n').split('\n').filter((_, idx, arr) => !(idx === arr.length - 1 && arr[idx] === '')).length
    const byteCount = Buffer.byteLength(text, 'utf8')
    if (lineCount > MAX_MODULE_README_LINES) {
      errors.push(
        `Module README card ceiling violation in ${entry.name}/README.md: ${lineCount} lines > ${MAX_MODULE_README_LINES} lines`
      )
    }
    if (byteCount > MAX_MODULE_README_BYTES) {
      errors.push(
        `Module README card ceiling violation in ${entry.name}/README.md: ${byteCount} bytes > ${MAX_MODULE_README_BYTES} bytes`
      )
    }
  }

  // 2. Reject non-canonical ReadMe.md / readme.md casing variants
  for (const file of walkFiles(repoRoot, '', REPO_WALK_SKIP_DIRS)) {
    const name = basename(file.rel)
    if (name.toLowerCase() === 'readme.md' && name !== 'README.md') {
      errors.push(
        `Non-canonical README filename "${file.rel}": use canonical "README.md" or remove if redundant`
      )
    }
  }

  return errors
}

function findRetiredSourceGenAbstractionsLine(content) {
  for (const rule of RETIRED_SOURCE_GEN_ABS_STRICT) {
    const m = content.match(rule.regex)
    if (m) return m[0]
  }
  const lines = content.replace(/\r\n/g, '\n').split('\n')
  for (const line of lines) {
    const m = line.match(/\b(?:GFramework\.)?(?:Core|Godot)\.SourceGenerators\.Abstractions\b/)
    if (!m) continue
    if (ALLOWED_SOURCE_GEN_ABS_LINE.test(line)) continue
    return m[0]
  }
  return null
}

function buildRetiredTfmRegexes(retiredTfms) {
  const patterns = []
  for (const tfm of retiredTfms) {
    patterns.push({
      tfm,
      regex: new RegExp(`\\b${escapeRegex(tfm)}\\b`)
    })
    const netMajorMatch = tfm.match(/^net(\d+)\.0$/)
    if (netMajorMatch) {
      const major = netMajorMatch[1]
      patterns.push({
        tfm,
        regex: new RegExp(
          `\\.NET(?:\\s+|-)(?:\\d+(?:\\.\\d+)?(?:\\s*[\\/|]\\s*|%20%7C%20))*${major}(?:\\.0)?(?![\\d.])`
        )
      })
    } else if (tfm === 'netstandard2.1') {
      patterns.push({
        tfm,
        regex: /\b(?:any-dotnet-)?netstandard21\b/i
      })
    }
  }
  return patterns
}

export function validateDocsFreshness({ repoRoot, docsRoot, allMd }) {
  const errors = []
  const targets = collectFreshnessCheckFiles(repoRoot, docsRoot, allMd)
  const fileCache = new Map()
  const readCached = abs => {
    if (!fileCache.has(abs)) fileCache.set(abs, stripFreshnessIgnoredLines(readFileSync(abs, 'utf8')))
    return fileCache.get(abs)
  }

  // 1. Runtime & Abstractions TFM SSOT
  const activeTfms = new Set(discoverActiveRuntimeTfms(repoRoot))
  if (activeTfms.size > 0) {
    const retiredTfms = HISTORICAL_TFMS.filter(tfm => !activeTfms.has(tfm))
    const retiredTfmRegexes = buildRetiredTfmRegexes(retiredTfms)
    for (const target of targets) {
      const content = readCached(target.abs)
      const reportedTfms = new Set()
      for (const { tfm, regex } of retiredTfmRegexes) {
        if (reportedTfms.has(tfm)) continue
        if (regex.test(content)) {
          reportedTfms.add(tfm)
          errors.push(
            `TFM freshness violation in ${target.displayPath}: references retired TFM "${tfm}" (active Core/Abstractions TFMs: ${[...activeTfms].join(', ')})`
          )
        }
      }
    }
  }

  // 2. Current major version headline alignment
  const currentMajor = discoverCurrentMajorVersion(docsRoot)
  if (currentMajor !== null && currentMajor >= 2) {
    const currentVersionRegex = new RegExp(`\\bv${currentMajor}\\.`)
    const supersededVersionRegex = new RegExp(`\\bv${currentMajor - 1}\\.0(?:\\.\\d+)?\\b`)
    const currentMigrationLink = `migration-v${currentMajor}.html`
    const supersededMigrationLink = `migration-v${currentMajor - 1}.html`

    const headlineFiles = [
      { abs: resolve(repoRoot, 'README.md'), displayPath: 'README.md', requireLinkAlways: true },
      { abs: resolve(repoRoot, 'README.zh-CN.md'), displayPath: 'README.zh-CN.md', requireLinkAlways: true },
      { abs: resolve(docsRoot, 'index.md'), displayPath: 'docs/index.md', requireLinkAlways: false },
      { abs: resolve(docsRoot, 'zh-CN/index.md'), displayPath: 'docs/zh-CN/index.md', requireLinkAlways: false },
      {
        abs: resolve(docsRoot, '.vitepress/theme/DocsHome.vue'),
        displayPath: 'docs/.vitepress/theme/DocsHome.vue',
        requireLinkAlways: true
      }
    ]

    for (const entry of headlineFiles) {
      if (!existsSync(entry.abs)) continue
      const content = readCached(entry.abs)
      if (!currentVersionRegex.test(content)) {
        errors.push(
          `Version headline freshness violation in ${entry.displayPath}: must advertise current major version "v${currentMajor}."`
        )
      }
      const delegatesToDocsHome = !entry.requireLinkAlways && content.includes('<DocsHome')
      if (!delegatesToDocsHome && !content.includes(currentMigrationLink)) {
        errors.push(
          `Version headline freshness violation in ${entry.displayPath}: must link to "${currentMigrationLink}"`
        )
      }
      if (supersededVersionRegex.test(content)) {
        errors.push(
          `Version headline freshness violation in ${entry.displayPath}: still advertises superseded major version "v${currentMajor - 1}.0"`
        )
      }
      if (content.includes(supersededMigrationLink)) {
        errors.push(
          `Version headline freshness violation in ${entry.displayPath}: still links to superseded "${supersededMigrationLink}"`
        )
      }
    }
  }

  // 3. Retired packages, removed APIs, and renamed v4 diagnostic IDs
  for (const target of targets) {
    const content = readCached(target.abs)
    const retiredPkgMatch = findRetiredSourceGenAbstractionsLine(content)
    if (retiredPkgMatch) {
      errors.push(
        `Retired package reference in ${target.displayPath}: "${retiredPkgMatch}" (source generators emit internal attributes via RegisterPostInitializationOutput with zero runtime DLLs)`
      )
    }
    for (const { label, regex } of RETIRED_API_PATTERNS) {
      if (regex.test(content)) {
        errors.push(`Retired API reference in ${target.displayPath}: "${label}" was removed`)
      }
    }
    for (const { label, regex } of RETIRED_TOOLING_PATTERNS) {
      if (regex.test(content)) {
        errors.push(`Retired tooling reference in ${target.displayPath}: "${label}" was removed`)
      }
    }
    for (const { label, regex } of RETIRED_DIAGNOSTIC_PATTERNS) {
      const m = content.match(regex)
      if (m) {
        errors.push(
          `Retired diagnostic ID in ${target.displayPath}: "${m[0]}" (${label}) was renamed in v5.0.0`
        )
      }
    }
  }

  return errors
}

export function validateDocs({
  docsRoot = DEFAULT_DOCS_ROOT,
  repoRoot = DEFAULT_REPO_ROOT,
  navRoutes = allNavigationRoutes(),
  llmsBundles = LLMS_BUNDLES,
  sourceOnly = false,
  requiredAnchors = undefined
} = {}) {
  const resolvedDocsRoot = resolve(docsRoot)
  const resolvedRepoRoot = resolve(repoRoot)
  const distRoot = resolve(resolvedDocsRoot, '.vitepress/dist')
  const isDefaultRepoDocs = resolvedDocsRoot === DEFAULT_DOCS_ROOT
  const effectiveRequiredAnchors =
    requiredAnchors !== undefined ? requiredAnchors : isDefaultRepoDocs ? DEFAULT_REQUIRED_ANCHORS : []

  const errors = []
  const fail = msg => errors.push(msg)

  // 1. Bilingual parity & navigation integrity
  const allMd = walkMarkdown(resolvedDocsRoot)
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

  const navRouteSet = new Set(navRoutes)
  const navFiles = new Set([...navRouteSet].map(r => `${r}.md`))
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

  // 1b. EN <-> zh-CN explicit {#anchor} parity
  for (const f of enSet) {
    if (!zhSet.has(f)) continue
    const enAnchors = extractExplicitAnchors(readFileSync(resolve(resolvedDocsRoot, f), 'utf8'))
    const zhAnchors = extractExplicitAnchors(readFileSync(resolve(resolvedDocsRoot, 'zh-CN', f), 'utf8'))
    for (const anchor of enAnchors) {
      if (!zhAnchors.has(anchor)) {
        fail(`Anchor parity mismatch in zh-CN/${f}: missing explicit anchor {#${anchor}} present in ${f}`)
      }
    }
    for (const anchor of zhAnchors) {
      if (!enAnchors.has(anchor)) {
        fail(`Anchor parity mismatch in ${f}: missing explicit anchor {#${anchor}} present in zh-CN/${f}`)
      }
    }
  }

  // 1c. Package SSOT check against packable .csproj projects
  const packablePackageIds = discoverPackablePackageIds(resolvedRepoRoot)
  if (packablePackageIds.length > 0 || isDefaultRepoDocs) {
    for (const apiIndexRel of ['api-reference/index.md', 'zh-CN/api-reference/index.md']) {
      const apiIndexAbs = resolve(resolvedDocsRoot, apiIndexRel)
      if (!existsSync(apiIndexAbs)) {
        fail(`Missing API reference index required for Package SSOT check: ${apiIndexRel}`)
        continue
      }
      const apiIndexText = readFileSync(apiIndexAbs, 'utf8')
      const parsedApiIndex = parseFrontmatter(apiIndexText)
      const apiBody = parsedApiIndex ? parsedApiIndex.body : apiIndexText
      for (const pkgId of packablePackageIds) {
        if (!apiBody.includes(`\`${pkgId}\``)) {
          fail(`Package SSOT mismatch: packable package "${pkgId}" is missing from ${apiIndexRel}`)
        }
      }
    }
  }

  // 1d. Orphan public image check
  const publicDir = resolve(resolvedDocsRoot, 'public')
  const publicImages = walkFiles(publicDir).filter(file => {
    const ext = extname(file.rel).toLowerCase()
    if (!IMAGE_EXTENSIONS.has(ext)) return false
    return !EXCLUDED_PUBLIC_IMAGE_PREFIXES.test(basename(file.rel))
  })

  if (publicImages.length > 0) {
    const referencedPaths = new Set()
    const collectRefs = (content, opts) => {
      for (const ref of extractPublicImageRefs(content, { publicDir, ...opts })) {
        referencedPaths.add(ref)
      }
    }

    for (const rel of allMd) {
      const abs = resolve(resolvedDocsRoot, rel)
      collectRefs(readFileSync(abs, 'utf8'), {
        sourceAbs: abs,
        stripFences: true,
        includeQuotedLiterals: false,
        allowRelativeToPublic: false
      })
    }
    for (const file of walkFiles(
      resolve(resolvedDocsRoot, '.vitepress'),
      '',
      new Set(['dist', 'cache', 'node_modules'])
    )) {
      collectRefs(readFileSync(file.abs, 'utf8'), {
        sourceAbs: file.abs,
        stripFences: false,
        includeQuotedLiterals: true,
        allowRelativeToPublic: true
      })
    }
    if (existsSync(resolvedRepoRoot)) {
      for (const entry of readdirSync(resolvedRepoRoot, { withFileTypes: true })) {
        if (entry.isFile() && /^README.*\.md$/i.test(entry.name)) {
          const abs = resolve(resolvedRepoRoot, entry.name)
          collectRefs(readFileSync(abs, 'utf8'), {
            sourceAbs: abs,
            stripFences: true,
            includeQuotedLiterals: true,
            allowRelativeToPublic: false
          })
        }
      }
    }
    for (const img of publicImages) {
      if (!referencedPaths.has(img.rel)) {
        fail(`Orphaned public image not referenced in docs, .vitepress, or README*.md: docs/public/${img.rel}`)
      }
    }
  }

  // 2. Frontmatter, relative links, and <<< includes
  for (const [rel, anchor] of effectiveRequiredAnchors) {
    const abs = resolve(resolvedDocsRoot, rel)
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
    const abs = resolve(resolvedDocsRoot, rel)
    const text = readFileSync(abs, 'utf8')
    const parsed = parseFrontmatter(text)
    if (!parsed) {
      fail(`Missing YAML frontmatter in ${rel}`)
      continue
    }
    if (!parsed.data.title) fail(`Missing frontmatter title in ${rel}`)
    if (!parsed.data.description) fail(`Missing frontmatter description in ${rel}`)

    // Validate doc_type taxonomy when present
    if (parsed.data.doc_type !== undefined && parsed.data.doc_type !== '') {
      const docType = stripQuotes(parsed.data.doc_type)
      if (!VALID_DOC_TYPES.has(docType)) {
        fail(
          `Invalid frontmatter doc_type "${docType}" in ${rel} (allowed: ${[...VALID_DOC_TYPES].join(', ')})`
        )
      }
    }

    // Calibrated wall-of-text prose guard
    for (const violation of findLongProseParagraphs(parsed.body)) {
      fail(
        `Wall-of-text prose paragraph (${violation.length} chars > ${MAX_PROSE_PARAGRAPH_CHARS}) in ${rel}: "${violation.preview}..."`
      )
    }

    // Validate <<< includes
    for (const m of parsed.body.matchAll(/^<<<\s+([^\s{#]+)(?:#([^\s{]+))?/gm)) {
      const [, rawTarget, region] = m
      const targetAbs = rawTarget.startsWith('@/')
        ? resolve(resolvedDocsRoot, rawTarget.slice(2))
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
    const noCode = stripCodeFences(parsed.body)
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
          candidate = resolve(resolvedDocsRoot, localeAdjusted)
        } else {
          candidate = resolve(dirname(abs), pathPart)
        }
        const cleanCand = candidate.replace(/\.html$/i, '')
        const cardVariants = [candidate, `${cleanCand}.md`, resolve(cleanCand, 'index.md')]
        if (!cardVariants.some(v => existsSync(v))) {
          fail(`Broken card component href in ${rel}: ${rawHref}`)
        }
      }
    }

    // Validate relative and root-relative links outside code fences
    for (const m of noCode.matchAll(/!?\[[^\]]*\]\(([^)\s]+)[^)]*\)/g)) {
      const href = m[1]
      if (
        href.startsWith('http://') ||
        href.startsWith('https://') ||
        href.startsWith('mailto:') ||
        href.startsWith('#')
      ) {
        continue
      }
      const [pathPart] = href.split(/[?#]/, 1)
      if (!pathPart) continue
      const candidates = pathPart.startsWith('/')
        ? [resolve(resolvedDocsRoot, pathPart.slice(1)), resolve(resolvedDocsRoot, 'public', pathPart.slice(1))]
        : [resolve(dirname(abs), pathPart)]

      const variants = candidates.flatMap(candidate => {
        const clean = candidate.replace(/\.html$/i, '')
        return [candidate, `${clean}.md`, resolve(clean, 'index.md')]
      })
      if (!variants.some(v => existsSync(v))) {
        fail(`Broken relative link in ${rel}: ${href}`)
      }
    }
  }

  // 2b. Version, TFM SSOT & retired-symbol freshness gate
  for (const freshnessError of validateDocsFreshness({
    repoRoot: resolvedRepoRoot,
    docsRoot: resolvedDocsRoot,
    allMd
  })) {
    fail(freshnessError)
  }

  // 2c. Module README card ceiling & canonical README.md casing check
  for (const readmeError of validateModuleReadmesAndCasing(resolvedRepoRoot)) {
    fail(readmeError)
  }

  // 3. Built dist/ AI artifacts checks
  if (!sourceOnly) {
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
        ...llmsBundles.flatMap(b => [`llms-${b.id}.txt`, `zh-CN/llms-${b.id}.txt`])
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
        fail(
          `Chinese zh-CN/llms.txt main sections contain non-zh-CN links: ${nonZhLinks.slice(0, 5).join(', ')}`
        )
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
            fail(
              `llms-manifest.json page count (${manifest.pages?.length}) does not match expected (${expectedCount})`
            )
          }
        } catch (err) {
          fail(`Invalid JSON in llms-manifest.json: ${err.message}`)
        }
      }
    }
  }

  return {
    errors,
    enCount: enFiles.length,
    zhCount: zhFiles.length,
    packablePackageCount: packablePackageIds.length
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const sourceOnly = process.argv.includes('--source-only')
  const { errors, enCount, zhCount, packablePackageCount } = validateDocs({ sourceOnly })

  if (errors.length > 0) {
    console.error(`Documentation validation failed with ${errors.length} error(s):`)
    for (const err of errors) console.error(`  - ${err}`)
    process.exit(1)
  }

  if (sourceOnly) {
    console.log(
      `Documentation source validation passed (--source-only): ${enCount} EN + ${zhCount} ZH pages, ${packablePackageCount} packable packages, anchor parity, doc_type, prose guard, and public images verified.`
    )
  } else {
    console.log(
      `Documentation validation passed: ${enCount} EN + ${zhCount} ZH pages, ${packablePackageCount} packable packages, ${LLMS_BUNDLES.length * 2} modular LLM bundles, clean .md mirrors, and llms-manifest.json verified.`
    )
  }
}
