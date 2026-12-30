# AGENTS.md — `docs/`

Scoped rules for the VitePress 2 (`Bun 1.4.4`) documentation site, bilingual manuals, and generated AI artifacts (`llms*.txt`, `.md` mirrors, `llms-manifest.json`). Read root [AGENTS.md](../AGENTS.md), [docs-style-guide.md](../engineering/development/docs-style-guide.md), and [documentation.md](../engineering/development/documentation.md).

## Bilingual Parity & Information Architecture

- **`zh-CN` primary + `EN` peer**: Author reader-facing pages in natural Simplified Chinese under `docs/zh-CN/**` and update idiomatic English peers under `docs/**` in the same change. Keep 1:1 file parity, identical heading levels, and matching explicit `{#...}` anchors (`docs/scripts/validate-docs.mjs`).
- **4-Pillar taxonomy & frontmatter**: Place every page under `Getting Started`, `Tutorials`, `Manual`, or `Reference`, registered in `docs/.vitepress/navigation.mts`. Include YAML frontmatter (`title`, `description`, and valid `doc_type`: `landing`, `tutorial`, `manual`, `migration`, `reference`), and keep prose paragraphs `<= 1600` chars.
- **Compiled sample embeds**: Prefer VitePress `<<<` includes pointing at non-nested `#region` blocks in `Samples/**` over hand-copied snippets. Delete or rewrite stale examples instead of patching inaccurate code.

## Reader-Facing Purity & Release Freshness

- **Zero governance noise or downstream leaks**: Never publish audit counts, review queues, batch baselines, maintainer decision records, raw file paths as link labels, AI meta-headings, or downstream game names in `docs/**`. Track maintainer decisions under `engineering/**`.
- **Freshness & version sync**: Keep `docs/index.md`, `docs/zh-CN/index.md`, `docs/.vitepress/theme/DocsHome.vue`, `docs/.vitepress/navigation.mts`, and generated API docs (`python3 scripts/generate-api-docs.py`) synced with active `.csproj` TFMs (`net10.0`), current major version, `gft` version, and active analyzer/CodeFix counts.
- **Historical boundary**: Only `guides/migration-v*.md` may reference retired TFMs, packages, APIs, or v4 diagnostic IDs.
- **Non-site files**: `docs/AGENTS.md` is excluded from VitePress via `srcExclude` in `docs/.vitepress/config.mts` and ignored by page-parity walking; do not add frontmatter or link it from `navigation.mts`.

## Verification & Preview

```bash
cd docs
bun install --frozen-lockfile
bun run test
bun run build
bun run check
# Local interactive preview (when requested)
bun run dev
```
