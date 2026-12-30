// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import assert from 'node:assert/strict'
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join } from 'node:path'
import { test } from 'node:test'
import {
  discoverActiveRuntimeTfms,
  discoverCurrentMajorVersion,
  discoverPackablePackageIds,
  extractExplicitAnchors,
  findLongProseParagraphs,
  stripCodeFences,
  validateDocs
} from './validate-docs.mjs'

function writeText(filePath, content) {
  mkdirSync(dirname(filePath), { recursive: true })
  writeFileSync(filePath, content, 'utf8')
}

function withFixture(fn) {
  const root = mkdtempSync(join(tmpdir(), 'gframework-docs-test-'))
  const docsRoot = join(root, 'docs')
  mkdirSync(docsRoot, { recursive: true })
  try {
    return fn({ repoRoot: root, docsRoot })
  } finally {
    rmSync(root, { recursive: true, force: true })
  }
}

function makePage({ title = 'Title', description = 'Description', docType = undefined, body = '# Heading {#top}\n\nHello.\n' } = {}) {
  const lines = ['---', `title: "${title}"`, `description: "${description}"`]
  if (docType !== undefined) {
    lines.push(`doc_type: "${docType}"`)
  }
  lines.push('---', '', body)
  return lines.join('\n')
}

test('1. Fence parsing (3-backtick, nested 4-backtick, tilde, inline code) & anchor extraction', () => {
  const md = [
    '# Overview {#overview}',
    '',
    'Inline code `{#ignored-inline}` and text.',
    '',
    '```markdown',
    '## Inside 3-backtick {#ignored-3}',
    '```',
    '',
    '````markdown',
    'Outer fence start {#ignored-outer-1}',
    '```csharp',
    '// inner 3-backtick must NOT close the 4-backtick fence {#ignored-inner}',
    '```',
    'Still inside 4-backtick outer fence! {#ignored-outer-2}',
    '````',
    '',
    '~~~yaml',
    '# Inside tilde fence {#ignored-tilde}',
    '~~~',
    '',
    '## Real Section {#real-section}'
  ].join('\n')

  const stripped = stripCodeFences(md)
  assert.doesNotMatch(stripped, /ignored-3/)
  assert.doesNotMatch(stripped, /ignored-outer-1/)
  assert.doesNotMatch(stripped, /ignored-inner/)
  assert.doesNotMatch(stripped, /ignored-outer-2/)
  assert.doesNotMatch(stripped, /ignored-tilde/)
  assert.match(stripped, /# Overview \{#overview\}/)
  assert.match(stripped, /## Real Section \{#real-section\}/)

  const anchors = extractExplicitAnchors(md)
  assert.deepEqual([...anchors].sort(), ['overview', 'real-section'])
})

test('2. EN <-> ZH explicit {#anchor} parity', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n\n## Intro {#intro}\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n\n## 介绍 {#intro}\n' }))

    const ok = validateDocs({ docsRoot, repoRoot, navRoutes: [], llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    // Missing anchor in ZH fails
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n\n## 介绍\n' }))
    const missingZh = validateDocs({ docsRoot, repoRoot, navRoutes: [], llmsBundles: [], sourceOnly: true })
    assert.ok(
      missingZh.errors.some(e => e.includes('zh-CN/index.md') && e.includes('{#intro}')),
      `Expected missing ZH anchor error, got: ${missingZh.errors.join('; ')}`
    )

    // Missing anchor in EN fails
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n\n## 额外 {#zh-only}\n' }))
    const missingEn = validateDocs({ docsRoot, repoRoot, navRoutes: [], llmsBundles: [], sourceOnly: true })
    assert.ok(
      missingEn.errors.some(e => e.includes('Anchor parity mismatch in index.md') && e.includes('{#zh-only}')),
      `Expected missing EN anchor error, got: ${missingEn.errors.join('; ')}`
    )
  })
})

test('3. Package SSOT discovery and EN/ZH api-reference/index.md validation', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    // Root meta-package with $(MSBuildProjectName)
    writeText(
      join(repoRoot, 'GFramework.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><PackageId>GeWuYou.$(MSBuildProjectName)</PackageId></PropertyGroup></Project>'
    )
    // Library using $(AssemblyName)
    writeText(
      join(repoRoot, 'GFramework.Core/GFramework.Core.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><AssemblyName>GFramework.Core</AssemblyName><PackageId>GeWuYou.$(AssemblyName)</PackageId></PropertyGroup></Project>'
    )
    // Non-packable test project must be skipped
    writeText(
      join(repoRoot, 'GFramework.Core.Tests/GFramework.Core.Tests.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><IsPackable>false</IsPackable></PropertyGroup></Project>'
    )

    const discovered = discoverPackablePackageIds(repoRoot)
    assert.deepEqual(discovered, ['GeWuYou.GFramework', 'GeWuYou.GFramework.Core'])

    writeText(join(docsRoot, 'index.md'), makePage())
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage())
    writeText(
      join(docsRoot, 'api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework`\n- `GeWuYou.GFramework.Core`\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework`\n- `GeWuYou.GFramework.Core`\n' })
    )

    const ok = validateDocs({
      docsRoot,
      repoRoot,
      navRoutes: ['api-reference/index'],
      llmsBundles: [],
      sourceOnly: true
    })
    assert.deepEqual(ok.errors, [])
    assert.equal(ok.packablePackageCount, 2)

    // Missing package in EN fails
    writeText(join(docsRoot, 'api-reference/index.md'), makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework`\n' }))
    const missingEn = validateDocs({
      docsRoot,
      repoRoot,
      navRoutes: ['api-reference/index'],
      llmsBundles: [],
      sourceOnly: true
    })
    assert.ok(
      missingEn.errors.some(e => e.includes('GeWuYou.GFramework.Core') && e.includes('api-reference/index.md')),
      `Expected missing EN package SSOT error, got: ${missingEn.errors.join('; ')}`
    )

    // Restore EN, break ZH -> missing package in ZH fails
    writeText(
      join(docsRoot, 'api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework`\n- `GeWuYou.GFramework.Core`\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n' })
    )
    const missingZh = validateDocs({
      docsRoot,
      repoRoot,
      navRoutes: ['api-reference/index'],
      llmsBundles: [],
      sourceOnly: true
    })
    assert.ok(
      missingZh.errors.some(e => e.includes('GeWuYou.GFramework') && e.includes('zh-CN/api-reference/index.md')),
      `Expected missing ZH package SSOT error, got: ${missingZh.errors.join('; ')}`
    )
  })
})

test('4. doc_type taxonomy accepts all 5 valid values + omitted and rejects invalid values', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    const cases = [
      ['index', undefined],
      ['p-landing', 'landing'],
      ['p-tutorial', 'tutorial'],
      ['p-manual', 'manual'],
      ['p-migration', 'migration'],
      ['p-reference', 'reference']
    ]
    const navRoutes = []
    for (const [route, docType] of cases) {
      writeText(join(docsRoot, `${route}.md`), makePage({ docType }))
      writeText(join(docsRoot, `zh-CN/${route}.md`), makePage({ docType }))
      if (route !== 'index') navRoutes.push(route)
    }

    const ok = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    writeText(join(docsRoot, 'p-manual.md'), makePage({ docType: 'guide-invalid' }))
    const invalid = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      invalid.errors.some(e => e.includes('Invalid frontmatter doc_type "guide-invalid"')),
      `Expected invalid doc_type error, got: ${invalid.errors.join('; ')}`
    )
  })
})

test('5. Wall-of-text prose guard ignores fences/nested fences/tables/lists and flags >1600-char prose', () => {
  const longText = 'word '.repeat(350) // 1,750 chars
  assert.ok(longText.length > 1600)

  // Normal prose passes
  assert.deepEqual(findLongProseParagraphs('Short paragraph one.\n\nShort paragraph two.\n'), [])

  // Long 3-backtick code fence passes
  assert.deepEqual(findLongProseParagraphs(`\`\`\`txt\n${longText}\n\`\`\`\n`), [])

  // Long nested 4-backtick fence containing inner 3-backtick fences passes
  const nestedFence = [
    '````markdown',
    '```csharp',
    'var x = 1;',
    '```',
    longText,
    '````'
  ].join('\n')
  assert.deepEqual(findLongProseParagraphs(nestedFence), [])

  // Long table and long list pass
  assert.deepEqual(findLongProseParagraphs(`| Col |\n| --- |\n| ${longText} |\n`), [])
  assert.deepEqual(findLongProseParagraphs(`- ${longText}\n`), [])

  // >1600-char prose paragraph fails
  const violations = findLongProseParagraphs(`# Heading\n\n${longText}\n`)
  assert.equal(violations.length, 1)
  assert.ok(violations[0].length > 1600)

  // Also verified through validateDocs end-to-end
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(join(docsRoot, 'index.md'), makePage({ body: `# Home {#home}\n\n${longText}\n` }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n\n简短段落。\n' }))
    const res = validateDocs({ docsRoot, repoRoot, navRoutes: [], llmsBundles: [], sourceOnly: true })
    assert.ok(
      res.errors.some(e => e.includes('Wall-of-text prose paragraph')),
      `Expected wall-of-text error, got: ${res.errors.join('; ')}`
    )
  })
})

test('6. Orphan public image check skips brand assets, allows md/.vitepress/README refs, fails unreferenced png', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    // Brand prefixes skipped even when unreferenced
    writeText(join(docsRoot, 'public/favicon.ico'), 'ico')
    writeText(join(docsRoot, 'public/favicon.png'), 'png')
    writeText(join(docsRoot, 'public/logo.svg'), 'svg')
    writeText(join(docsRoot, 'public/og-card.png'), 'png')
    writeText(join(docsRoot, 'public/social-banner.webp'), 'webp')

    // Images referenced from markdown, .vitepress config, and root README.md
    writeText(join(docsRoot, 'public/images/in-md.png'), 'png')
    writeText(join(docsRoot, 'public/images/in-vitepress.png'), 'png')
    writeText(join(docsRoot, 'public/images/in-readme.png'), 'png')

    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n\n![md](/images/in-md.png)\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n\n![md](/images/in-md.png)\n' }))
    writeText(join(docsRoot, '.vitepress/theme.ts'), "export const hero = '/images/in-vitepress.png'\n")
    writeText(join(repoRoot, 'README.md'), '![banner](docs/public/images/in-readme.png)\n')

    const ok = validateDocs({ docsRoot, repoRoot, navRoutes: [], llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    // Adding an unreferenced .png must fail
    writeText(join(docsRoot, 'public/images/unused-shot.png'), 'png')
    const orphan = validateDocs({ docsRoot, repoRoot, navRoutes: [], llmsBundles: [], sourceOnly: true })
    assert.ok(
      orphan.errors.some(e => e.includes('Orphaned public image') && e.includes('images/unused-shot.png')),
      `Expected orphan image error, got: ${orphan.errors.join('; ')}`
    )
  })
})

test('6b. Nested image path reference does not mask an unreferenced root public image with matching basename', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(join(docsRoot, 'public/images/tutorials/dodge-the-creeps/menu.png'), 'png')
    writeText(join(docsRoot, 'public/images/html-shot.png'), 'png')
    writeText(join(docsRoot, 'public/images/rel-shot.png'), 'png')
    writeText(join(docsRoot, 'public/images/code-only.png'), 'png')
    writeText(join(docsRoot, 'public/menu.png'), 'png')

    writeText(
      join(docsRoot, 'index.md'),
      makePage({
        body: [
          '# Home {#home}',
          '',
          '![menu](/images/tutorials/dodge-the-creeps/menu.png?v=1#hero)',
          '',
          '<img src="/GFramework/images/html-shot.png?raw=1" alt="html" />',
          '',
          '```csharp',
          'var unused = "/images/code-only.png";',
          '```'
        ].join('\n')
      })
    )
    writeText(
      join(docsRoot, 'zh-CN/index.md'),
      makePage({
        body: '# 首页 {#home}\n\n![menu](/images/tutorials/dodge-the-creeps/menu.png)\n'
      })
    )
    writeText(
      join(docsRoot, 'guides/shot.md'),
      makePage({
        body: '# Shot {#shot}\n\n![rel](../public/images/rel-shot.png)\n'
      })
    )
    writeText(
      join(docsRoot, 'zh-CN/guides/shot.md'),
      makePage({
        body: '# 截图 {#shot}\n\n![rel](../../public/images/rel-shot.png)\n'
      })
    )

    const res = validateDocs({
      docsRoot,
      repoRoot,
      navRoutes: ['guides/shot'],
      llmsBundles: [],
      sourceOnly: true
    })
    assert.ok(
      res.errors.some(e => e.includes('Orphaned public image') && e.endsWith('docs/public/menu.png')),
      `Expected docs/public/menu.png to fail as orphaned, got: ${res.errors.join('; ')}`
    )
    assert.ok(
      res.errors.some(e => e.includes('Orphaned public image') && e.endsWith('docs/public/images/code-only.png')),
      `Expected fenced-only docs/public/images/code-only.png to fail as orphaned, got: ${res.errors.join('; ')}`
    )
    assert.ok(
      !res.errors.some(e => e.includes('images/tutorials/dodge-the-creeps/menu.png')),
      `Nested referenced image should not be flagged as orphaned: ${res.errors.join('; ')}`
    )
    assert.ok(
      !res.errors.some(e => e.includes('images/html-shot.png')),
      `HTML src /GFramework/ image should not be flagged as orphaned: ${res.errors.join('; ')}`
    )
    assert.ok(
      !res.errors.some(e => e.includes('images/rel-shot.png')),
      `Relative ../public image should not be flagged as orphaned: ${res.errors.join('; ')}`
    )
  })
})

test('7. --source-only vs full mode and cross-locale root-relative links', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n' }))
    writeText(
      join(docsRoot, 'api-reference/packages/gframework-core.md'),
      makePage({
        docType: 'reference',
        body: '# GFramework.Core {#overview}\n\nSee [ZH](/zh-CN/api-reference/packages/gframework-core).\n'
      })
    )
    writeText(
      join(docsRoot, 'zh-CN/api-reference/packages/gframework-core.md'),
      makePage({
        docType: 'reference',
        body: '# GFramework.Core {#overview}\n\n查看[英文](/api-reference/packages/gframework-core)。\n'
      })
    )

    const navRoutes = ['api-reference/packages/gframework-core']

    // sourceOnly: true passes without dist/
    const srcOnly = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(srcOnly.errors, [])
    assert.equal(srcOnly.enCount, 2)
    assert.equal(srcOnly.zhCount, 2)

    // sourceOnly: false fails when dist/ is missing
    const fullMissingDist = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: false })
    assert.ok(
      fullMissingDist.errors.some(e => e.includes('Build output directory not found')),
      `Expected missing dist error, got: ${fullMissingDist.errors.join('; ')}`
    )

    // Broken root-relative extensionless link fails
    writeText(
      join(docsRoot, 'api-reference/packages/gframework-core.md'),
      makePage({
        docType: 'reference',
        body: '# GFramework.Core {#overview}\n\nSee [Broken](/zh-CN/api-reference/packages/does-not-exist).\n'
      })
    )
    const brokenLink = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      brokenLink.errors.some(e => e.includes('Broken relative link') && e.includes('does-not-exist')),
      `Expected broken link error, got: ${brokenLink.errors.join('; ')}`
    )
  })
})

test('8. Freshness gate: TFM SSOT catches retired TFMs in non-historical docs and allows migration-v*.md', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(
      join(repoRoot, 'GFramework.Core/GFramework.Core.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageId>GeWuYou.GFramework.Core</PackageId></PropertyGroup></Project>'
    )
    writeText(
      join(repoRoot, 'GFramework.Core.Abstractions/GFramework.Core.Abstractions.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageId>GeWuYou.GFramework.Core.Abstractions</PackageId></PropertyGroup></Project>'
    )
    assert.deepEqual(discoverActiveRuntimeTfms(repoRoot), ['net10.0'])

    writeText(join(repoRoot, 'README.md'), 'GFramework targets `net10.0`.\n')
    writeText(join(repoRoot, 'GFramework.Core/README.md'), 'Core targets `net10.0`.\n')
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n\nTargets `net10.0`.\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n\n面向 `net10.0`。\n' }))
    writeText(
      join(docsRoot, 'api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n- `GeWuYou.GFramework.Core.Abstractions`\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n- `GeWuYou.GFramework.Core.Abstractions`\n' })
    )
    // Historical migration page may reference retired TFMs freely
    writeText(
      join(docsRoot, 'guides/migration-v4.md'),
      makePage({ body: '# Migration v4 {#m4}\n\nPreviously supported `net8.0` and `netstandard2.1`.\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/guides/migration-v4.md'),
      makePage({ body: '# 迁移 v4 {#m4}\n\n此前支持 `net8.0` 与 `netstandard2.1`。\n' })
    )

    // Ensure headline passes for major 4 discovered from migration-v4.md
    writeText(join(repoRoot, 'README.md'), 'GFramework v4.0.0 ([migration](guides/migration-v4.html)) targets `net10.0`.\n')
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home v4.0.0 {#home}\n\n[migration](guides/migration-v4.html) `net10.0`.\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 v4.0.0 {#home}\n\n[迁移](guides/migration-v4.html) `net10.0`。\n' }))

    const navRoutes = ['api-reference/index', 'guides/migration-v4']
    const ok = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    // Introducing net8.0 inside a code fence in a module README must fail
    writeText(join(repoRoot, 'GFramework.Core/README.md'), '```xml\n<TargetFramework>net8.0</TargetFramework>\n```\n')
    // Introducing netstandard2.1 in CLAUDE.md must also fail
    writeText(join(repoRoot, 'CLAUDE.md'), 'Abstractions target `netstandard2.1`.\n')
    // Introducing prose/frontmatter forms (.NET 8/9/10 and any-dotnet-netstandard21) must also fail
    writeText(
      join(docsRoot, 'api-reference/index.md'),
      makePage({
        body: 'host: any-dotnet-netstandard21\n\n# API {#api}\n\nSupports .NET 8/9/10.\n\n- `GeWuYou.GFramework.Core`\n- `GeWuYou.GFramework.Core.Abstractions`\n'
      })
    )

    const failed = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      failed.errors.some(e => e.includes('GFramework.Core/README.md') && e.includes('net8.0')),
      `Expected net8.0 TFM freshness failure in module README, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('CLAUDE.md') && e.includes('netstandard2.1')),
      `Expected netstandard2.1 TFM freshness failure in CLAUDE.md, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/api-reference/index.md') && e.includes('net8.0')),
      `Expected .NET 8/9/10 prose TFM freshness failure, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/api-reference/index.md') && e.includes('net9.0')),
      `Expected .NET 8/9/10 net9.0 TFM freshness failure, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/api-reference/index.md') && e.includes('netstandard2.1')),
      `Expected any-dotnet-netstandard21 TFM freshness failure, got: ${failed.errors.join('; ')}`
    )
  })
})

test('9. Freshness gate: major-version headline alignment checks current vM and rejects superseded v(M-1).0', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(join(docsRoot, 'guides/migration-v4.md'), makePage({ body: '# v4 {#m4}\n' }))
    writeText(join(docsRoot, 'zh-CN/guides/migration-v4.md'), makePage({ body: '# v4 {#m4}\n' }))
    writeText(join(docsRoot, 'guides/migration-v5.md'), makePage({ body: '# v5 {#m5}\n' }))
    writeText(join(docsRoot, 'zh-CN/guides/migration-v5.md'), makePage({ body: '# v5 {#m5}\n' }))

    assert.equal(discoverCurrentMajorVersion(docsRoot), 5)

    writeText(join(repoRoot, 'README.md'), 'GFramework v5.0.0 — [v5 Migration](https://example.invalid/guides/migration-v5.html)\n')
    writeText(join(repoRoot, 'README.zh-CN.md'), 'GFramework v5.0.0 — [v5 迁移](https://example.invalid/zh-CN/guides/migration-v5.html)\n')
    writeText(
      join(docsRoot, 'index.md'),
      makePage({ description: 'GFramework v5.0.0', body: '<DocsHome />\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/index.md'),
      makePage({ description: 'GFramework v5.0.0', body: '<DocsHome />\n' })
    )
    writeText(
      join(docsRoot, '.vitepress/theme/DocsHome.vue'),
      `<template><a href="/guides/migration-v5.html">v5.0.0</a></template>\n`
    )

    const navRoutes = ['guides/migration-v4', 'guides/migration-v5']
    const ok = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    // Stale v4.0.0 and migration-v4.html in DocsHome.vue and README.md must fail
    writeText(
      join(repoRoot, 'README.md'),
      'GFramework v4.0.0 — [v4 Migration](https://example.invalid/guides/migration-v4.html)\n'
    )
    writeText(
      join(docsRoot, '.vitepress/theme/DocsHome.vue'),
      `<template><a href="/guides/migration-v4.html">v4.0.0</a></template>\n`
    )

    const stale = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      stale.errors.some(e => e.includes('README.md') && e.includes('v5.')),
      `Expected missing v5. error in README.md, got: ${stale.errors.join('; ')}`
    )
    assert.ok(
      stale.errors.some(e => e.includes('README.md') && e.includes('v4.0')),
      `Expected superseded v4.0 error in README.md, got: ${stale.errors.join('; ')}`
    )
    assert.ok(
      stale.errors.some(e => e.includes('DocsHome.vue') && e.includes('migration-v5.html')),
      `Expected missing migration-v5.html error in DocsHome.vue, got: ${stale.errors.join('; ')}`
    )
    assert.ok(
      stale.errors.some(e => e.includes('DocsHome.vue') && e.includes('migration-v4.html')),
      `Expected superseded migration-v4.html error in DocsHome.vue, got: ${stale.errors.join('; ')}`
    )
  })
})

test('10. Freshness gate: retired packages, removed APIs, and renamed v4 diagnostic IDs (including code fences)', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n' }))

    // Valid v5 symbols & post-init attribute namespaces must pass
    writeText(
      join(docsRoot, 'guide.md'),
      makePage({
        body: [
          '# Guide {#guide}',
          '',
          'Uses `UnifiedSettingsDataRepository`, `ISettingsDataRepository`, and `DataRepositoryOptions`.',
          '',
          'Namespace: `GFramework.Godot.SourceGenerators.Abstractions`',
          '',
          '```csharp',
          'using GFramework.Core.SourceGenerators.Abstractions.Enums;',
          'using GFramework.Godot.SourceGenerators.Abstractions;',
          '```'
        ].join('\n')
      })
    )
    writeText(
      join(docsRoot, 'zh-CN/guide.md'),
      makePage({
        body: [
          '# 指南 {#guide}',
          '',
          '使用 `UnifiedSettingsDataRepository`、`ISettingsDataRepository` 与 `DataRepositoryOptions`。',
          '',
          '命名空间：`GFramework.Godot.SourceGenerators.Abstractions`',
          '',
          '```csharp',
          'using GFramework.Core.SourceGenerators.Abstractions.Enums;',
          'using GFramework.Godot.SourceGenerators.Abstractions;',
          '```'
        ].join('\n')
      })
    )

    // Historical migration-v5.md may freely list all retired symbols & old diagnostic IDs
    writeText(
      join(docsRoot, 'guides/migration-v5.md'),
      makePage({
        body: '# v5 {#m5}\n\nRemoved `AbstractArchitecture`, `DataRepository`, `SaveRepository`, `IStorageBackup`, `GodotSettingsRuntime`, `QueueFreeX`, `GF_Common_Class_001`, `GF_Godot_GetNode_001`, and `GeWuYou.GFramework.Core.SourceGenerators.Abstractions`.\n'
      })
    )
    writeText(
      join(docsRoot, 'zh-CN/guides/migration-v5.md'),
      makePage({
        body: '# v5 {#m5}\n\n移除了 `AbstractArchitecture`、`DataRepository`、`SaveRepository`、`IStorageBackup`、`GodotSettingsRuntime`、`QueueFreeX`、`GF_Common_Class_001`、`GF_Godot_GetNode_001` 与 `GeWuYou.GFramework.Core.SourceGenerators.Abstractions`。\n'
      })
    )
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home v5.0.0 {#home}\n\n[m5](guides/migration-v5.html)\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 v5.0.0 {#home}\n\n[m5](guides/migration-v5.html)\n' }))

    const navRoutes = ['guide', 'guides/migration-v5']
    const ok = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    // Now inject retired package, removed APIs inside code fence, retired tooling, and renamed diagnostic ID
    writeText(
      join(docsRoot, 'guide.md'),
      makePage({
        body: [
          '# Guide {#guide}',
          '',
          'Install `GeWuYou.GFramework.Core.SourceGenerators.Abstractions` or `gframework-config-tool`.',
          '',
          '```csharp',
          'public sealed class LegacyHost : AbstractArchitecture { }',
          'var repo = new SaveRepository<int>();',
          'node.QueueFreeX();',
          '// #pragma warning disable GF_Godot_GetNode_006',
          '```'
        ].join('\n')
      })
    )
    writeText(join(repoRoot, 'CLAUDE.md'), 'GFramework.Core.SourceGenerators -> Core.SourceGenerators.Abstractions\n')

    const failed = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      failed.errors.some(e => e.includes('docs/guide.md') && e.includes('GeWuYou.GFramework.Core.SourceGenerators.Abstractions')),
      `Expected retired package error in docs/guide.md, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/guide.md') && e.includes('Retired tooling reference') && e.includes('gframework-config-tool')),
      `Expected retired tooling error for gframework-config-tool in docs/guide.md, got: ${failed.errors.join('; ')}`
    )

    // Separately verify retired config-tool.md and config-tool.html page patterns emit retired-tooling errors (not broken-link errors)
    for (const retiredPage of ['config-tool.md', 'config-tool.html']) {
      writeText(
        join(docsRoot, 'guide.md'),
        makePage({ body: `# Guide {#guide}\n\nMentioned as plain code: \`${retiredPage}\`.\n` })
      )
      const retiredRes = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
      assert.ok(
        retiredRes.errors.some(
          e => e.includes('docs/guide.md') && e.includes('Retired tooling reference') && e.includes('config-tool.md')
        ),
        `Expected retired tooling error for ${retiredPage}, got: ${retiredRes.errors.join('; ')}`
      )
      assert.ok(
        !retiredRes.errors.some(e => e.includes('Broken relative link')),
        `Did not expect broken-link error for ${retiredPage}, got: ${retiredRes.errors.join('; ')}`
      )
    }
    assert.ok(
      failed.errors.some(e => e.includes('CLAUDE.md') && e.includes('Core.SourceGenerators.Abstractions')),
      `Expected retired dependency error in CLAUDE.md, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/guide.md') && e.includes('AbstractArchitecture')),
      `Expected AbstractArchitecture error, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/guide.md') && e.includes('SaveRepository')),
      `Expected SaveRepository error, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/guide.md') && e.includes('QueueFreeX')),
      `Expected QueueFreeX error, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('docs/guide.md') && e.includes('GF_Godot_GetNode_006')),
      `Expected GF_Godot_GetNode_006 diagnostic ID error, got: ${failed.errors.join('; ')}`
    )
  })
})

test('11. Freshness gate: AGENTS.md is validated alongside CLAUDE.md for retired TFMs, packages, APIs, and diagnostics', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(
      join(repoRoot, 'GFramework.Core/GFramework.Core.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageId>GeWuYou.GFramework.Core</PackageId></PropertyGroup></Project>'
    )
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n' }))
    writeText(
      join(docsRoot, 'api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n' })
    )
    writeText(join(repoRoot, 'AGENTS.md'), '# AGENTS.md\n\nAll runtime packages target `net10.0`.\n')

    const navRoutes = ['api-reference/index']
    const ok = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    writeText(
      join(repoRoot, 'AGENTS.md'),
      '# AGENTS.md\n\nLegacy target `net8.0`, `AbstractArchitecture`, `GF_Godot_GetNode_001`, and `GeWuYou.GFramework.Godot.SourceGenerators.Abstractions`.\n'
    )
    const failed = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      failed.errors.some(e => e.includes('AGENTS.md') && e.includes('net8.0')),
      `Expected net8.0 freshness violation in AGENTS.md, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('AGENTS.md') && e.includes('AbstractArchitecture')),
      `Expected AbstractArchitecture freshness violation in AGENTS.md, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('AGENTS.md') && e.includes('GF_Godot_GetNode_001')),
      `Expected GF_Godot_GetNode_001 freshness violation in AGENTS.md, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('AGENTS.md') && e.includes('GeWuYou.GFramework.Godot.SourceGenerators.Abstractions')),
      `Expected retired package violation in AGENTS.md, got: ${failed.errors.join('; ')}`
    )
  })
})

test('12. Governance extensions: nested AGENTS.md, engineering/**/*.md freshness opt-out, module README ceiling & ReadMe.md casing', () => {
  withFixture(({ repoRoot, docsRoot }) => {
    writeText(
      join(repoRoot, 'GFramework.Core/GFramework.Core.csproj'),
      '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageId>GeWuYou.GFramework.Core</PackageId></PropertyGroup></Project>'
    )
    writeText(join(docsRoot, 'index.md'), makePage({ body: '# Home {#home}\n' }))
    writeText(join(docsRoot, 'zh-CN/index.md'), makePage({ body: '# 首页 {#home}\n' }))
    writeText(
      join(docsRoot, 'api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n' })
    )
    writeText(
      join(docsRoot, 'zh-CN/api-reference/index.md'),
      makePage({ body: '# API {#api}\n\n- `GeWuYou.GFramework.Core`\n' })
    )
    // docs/AGENTS.md must NOT trigger bilingual parity or frontmatter failures
    writeText(join(docsRoot, 'AGENTS.md'), '# AGENTS.md — docs/\n\nTargets `net10.0`.\n')
    writeText(join(repoRoot, 'Samples/AGENTS.md'), '# AGENTS.md — Samples/\n\nTargets `net10.0`.\n')
    writeText(join(repoRoot, 'GFramework.Core/README.md'), '# GFramework.Core\n\nConcise card.\n')
    // Historical opt-out line in engineering/ passes
    writeText(
      join(repoRoot, 'engineering/roadmap/retained-followups.md'),
      '# Followups\n\nRemoved `gframework-config-tool`. <!-- freshness:ignore -->\n'
    )

    const navRoutes = ['api-reference/index']
    const ok = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.deepEqual(ok.errors, [])

    // Inject nested AGENTS.md retired TFM, active engineering/ retired API, oversized module README, and ReadMe.md casing
    writeText(join(docsRoot, 'AGENTS.md'), '# AGENTS.md — docs/\n\nLegacy `net8.0` reference.\n')
    writeText(join(repoRoot, 'engineering/guide.md'), '# Guide\n\nUse `AbstractArchitecture`.\n')
    writeText(
      join(repoRoot, 'GFramework.Core/README.md'),
      Array.from({ length: 85 }, (_, i) => `Line ${i + 1}`).join('\n') + '\n'
    )
    writeText(join(repoRoot, 'GFramework.Game/Storage/ReadMe.md'), '# Bad Casing\n')

    const failed = validateDocs({ docsRoot, repoRoot, navRoutes, llmsBundles: [], sourceOnly: true })
    assert.ok(
      failed.errors.some(e => e.includes('docs/AGENTS.md') && e.includes('net8.0')),
      `Expected nested docs/AGENTS.md freshness violation, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('engineering/guide.md') && e.includes('AbstractArchitecture')),
      `Expected engineering/guide.md freshness violation, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('GFramework.Core/README.md') && e.includes('85 lines > 80')),
      `Expected module README ceiling violation, got: ${failed.errors.join('; ')}`
    )
    assert.ok(
      failed.errors.some(e => e.includes('GFramework.Game/Storage/ReadMe.md') && e.includes('Non-canonical README')),
      `Expected ReadMe.md casing violation, got: ${failed.errors.join('; ')}`
    )
  })
})
