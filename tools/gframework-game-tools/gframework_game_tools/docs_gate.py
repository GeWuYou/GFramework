# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-stdlib documentation hygiene, link/anchor, budget, SSOT, and topology gate (DOC001..DOC006)."""
from __future__ import annotations

import argparse
from collections import deque
from collections.abc import Mapping
from dataclasses import dataclass, field
import json
import os
from pathlib import Path
import re
import sys
import unicodedata
from urllib.parse import unquote
import xml.etree.ElementTree as ET

from .ai_sync import AI_INDEX_END, AI_INDEX_MAX_BYTES, AI_INDEX_START

DEFAULT_SKIP_DIR_SEGMENTS: tuple[str, ...] = (
    "/.git/",
    "/node_modules/",
    "/.vitepress/",
    "/obj/",
    "/bin/",
    "/.godot/",
    "/artifacts/",
    "/.local/",
)
DEFAULT_REPO_PATH_PREFIXES: tuple[str, ...] = ("src/", "game/", "scripts/", "docs/")
DEFAULT_ENTRYPOINT_DOCS: tuple[str, ...] = ("README.md", "docs/README.md", "docs/index.md", "AGENTS.md")
DEFAULT_ARCHIVE_BANNER_MARKERS: tuple[str, ...] = ("archive", "archived", "read-only", "历史归档", "只读")

_FENCE_OPEN_RE = re.compile(r"^(```+|~~~+)")
_MD_LINK_RE = re.compile(r"!?\[[^\]]*\]\(([^)\r\n]+)\)")
_INLINE_CODE_RE = re.compile(r"`([^`\r\n]+)`")
_HEADING_RE = re.compile(r"^(#{1,6})\s+(.+?)\s*$")
_EXPLICIT_ANCHOR_RE = re.compile(r"\{#([a-zA-Z0-9_-]+)\}")
_HTML_ID_RE = re.compile(r'\b(?:id|name)\s*=\s*"([^"]+)"')
_IGNORE_MARKER = "docs-gate:ignore"
_WHEEL_VER_RE = re.compile(
    r"(?:gframework_game_tools-|gframework-game-tools==)([0-9]+\.[0-9]+\.[0-9]+(?:[A-Za-z0-9._-]*)?)"
)
_EDITORCONFIG_DIAG_RE = re.compile(
    r"^\s*dotnet_diagnostic\.(GF_[A-Za-z0-9_]+)\.severity\s*=\s*(error|warning|suggestion|silent|none)\b",
    re.IGNORECASE,
)
_DOC_SEVERITY_CLAIM_RE = re.compile(
    r"`?(GF_[A-Za-z0-9_]+)`?\s*(?:=|is\s+set\s+to|:)\s*`?(error|warning|suggestion|silent|none)`?(?!\w)",
    re.IGNORECASE,
)
_GATE_RANGE_RE = re.compile(r"\b([A-Z]{2,8})(\d{3})\s*(?:\.\.|–|-)\s*\1(\d{3})\b")
_AI_INDEX_VER_RE = re.compile(r"^##\s+GFramework AI Index \(v([0-9]+\.[0-9]+\.[0-9]+[^)]*)\)", re.MULTILINE)
_BINARY_EXTENSIONS: frozenset[str] = frozenset({
    ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".ico", ".psd", ".pdf",
    ".mp4", ".webm", ".mov", ".wav", ".ogg", ".mp3", ".zip", ".tar", ".gz", ".7z", ".pck", ".ttf", ".otf",
})


@dataclass(frozen=True)
class DocsDiagnostic:
    """Single documentation hygiene diagnostic."""

    path: str
    line: int
    code: str
    message: str
    severity: str = "error"


@dataclass(frozen=True)
class DocsSsotRule:
    """Declarative single-source-of-truth constant parity rule (DOC003)."""

    name: str
    source: str
    targets: tuple[str, ...]
    pattern: str = ""
    json_path: str | None = None
    xml_tag: str | None = None
    doc_pattern: str = "{value}"
    use_regex: bool = False


@dataclass(frozen=True)
class DocsGateConfig:
    """Configuration for pure-stdlib documentation hygiene gate (DOC001..DOC006)."""

    agents_file: str = "AGENTS.md"
    docs_dir: str = "docs"
    archive_dir: str = "docs/archive"
    skills_dir: str = ".agents/skills"
    entrypoint_docs: tuple[str, ...] = DEFAULT_ENTRYPOINT_DOCS
    repo_path_prefixes: tuple[str, ...] = DEFAULT_REPO_PATH_PREFIXES
    max_total_bytes: int = 12288
    max_handwritten_bytes: int = 8192
    max_lines: int = 0
    max_nested_agents_bytes: int = 0
    max_nested_agents_lines: int = 0
    companion_files: Mapping[str, int] = field(default_factory=dict)
    max_line_chars: int = 350
    max_paragraph_chars: int = 1600
    max_binary_file_bytes: int = 2 * 1024 * 1024
    archive_banner_marker: str = ""
    ssot: tuple[DocsSsotRule, ...] = ()
    banned_stale_terms: tuple[str, ...] = ()
    expected_gate_ranges: Mapping[str, str] = field(default_factory=dict)
    check_ci_wheel_parity: bool = True
    check_editorconfig_parity: bool = True
    check_orphan_docs: bool = True
    orphan_allowlist: tuple[str, ...] = ()
    check_ai_index_offline: bool = True
    fail_on_warnings: bool = False
    disabled_rules: tuple[str, ...] = ()
    skip_dir_segments: tuple[str, ...] = DEFAULT_SKIP_DIR_SEGMENTS


def _is_closing_fence(trimmed: str, fence_char: str, fence_len: int) -> bool:
    if not trimmed.startswith(fence_char * fence_len):
        return False
    rest = trimmed[fence_len:]
    return all(ch == fence_char for ch in rest.rstrip(" \t"))


def _iter_non_fenced_lines(text: str) -> list[tuple[int, str]]:
    """Return ``(1-based line_no, raw_line)`` tuples outside Markdown fenced code blocks."""
    out: list[tuple[int, str]] = []
    in_fence = False
    fence_char = ""
    fence_len = 0
    for idx, line in enumerate(text.replace("\r\n", "\n").split("\n"), start=1):
        trimmed = line.lstrip()
        if not in_fence:
            m = _FENCE_OPEN_RE.match(trimmed)
            if m:
                in_fence = True
                fence_char = m.group(1)[0]
                fence_len = len(m.group(1))
                continue
            out.append((idx, line))
        elif _is_closing_fence(trimmed, fence_char, fence_len):
            in_fence = False
            fence_char = ""
            fence_len = 0
    return out


def slugify_gfm_heading(heading_text: str) -> str:
    """Compute a GitHub-Flavored Markdown heading anchor slug (supports ASCII & Unicode/CJK)."""
    cleaned = _EXPLICIT_ANCHOR_RE.sub("", heading_text)
    cleaned = re.sub(r"`([^`]*)`", r"\1", cleaned)
    cleaned = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", cleaned)
    cleaned = re.sub(r"<[^>]+>", "", cleaned).strip().lower()
    out: list[str] = []
    for ch in cleaned:
        if ch.isspace() or ch == "-":
            out.append("-")
            continue
        cat = unicodedata.category(ch)
        if cat[0] in ("L", "N") or ch == "_":
            out.append(ch)
    return "".join(out)


def extract_markdown_anchors(text: str) -> set[str]:
    """Extract all valid ``#anchor`` targets from a Markdown file (GFM headings, ``{#id}``, HTML ``id=``)."""
    anchors: set[str] = set()
    slug_counts: dict[str, int] = {}
    for _, line in _iter_non_fenced_lines(text):
        for m in _EXPLICIT_ANCHOR_RE.finditer(line):
            anchors.add(m.group(1))
        for m in _HTML_ID_RE.finditer(line):
            anchors.add(m.group(1))
        hm = _HEADING_RE.match(line.strip())
        if hm:
            base = slugify_gfm_heading(hm.group(2))
            if base:
                count = slug_counts.get(base, 0)
                slug_counts[base] = count + 1
                anchors.add(base if count == 0 else f"{base}-{count}")
    return anchors


def _normalize_skip_dir_segments(segments: tuple[str, ...]) -> tuple[str, ...]:
    """Normalize directory skip segments into canonical ``/<segment>/`` substrings."""
    normalized: list[str] = []
    for raw in segments:
        stripped = raw.strip().strip("/")
        if stripped:
            normalized.append(f"/{stripped}/")
    return tuple(normalized)


def _discover_nested_agents_files(root: Path, cfg: DocsGateConfig) -> list[Path]:
    """Discover nested ``**/AGENTS.md`` files excluding root ``cfg.agents_file`` and skipped directories."""
    root_agents = (root / cfg.agents_file).resolve() if cfg.agents_file else None
    skip_segments = _normalize_skip_dir_segments(cfg.skip_dir_segments)
    found: list[Path] = []
    for dirpath, dirnames, filenames in os.walk(root):
        cur = Path(dirpath)
        dirnames[:] = sorted(
            d for d in dirnames
            if not any(seg in f"/{(cur / d).relative_to(root).as_posix()}/" for seg in skip_segments)
        )
        if "AGENTS.md" in filenames:
            candidate = (cur / "AGENTS.md").resolve()
            if candidate == root_agents or not candidate.is_relative_to(root):
                continue
            rel_slash = "/" + candidate.relative_to(root).as_posix()
            if any(seg in rel_slash for seg in skip_segments):
                continue
            found.append(candidate)
    found.sort(key=lambda p: p.relative_to(root).as_posix())
    return found


def _discover_markdown_files(root: Path, cfg: DocsGateConfig) -> tuple[list[Path], list[Path]]:
    """Return ``(all_checked_md, docs_dir_md)`` in deterministic sorted order."""
    seen: set[Path] = set()
    all_md: list[Path] = []
    docs_md: list[Path] = []
    docs_path = (root / cfg.docs_dir).resolve() if cfg.docs_dir else None
    has_docs_dir = bool(docs_path is not None and docs_path.is_dir())
    skip_segments = _normalize_skip_dir_segments(cfg.skip_dir_segments)

    def add_file(p: Path, *, include_in_docs_md: bool = True) -> None:
        resolved = p.resolve()
        if not resolved.is_file() or resolved in seen:
            return
        if not resolved.is_relative_to(root):
            return
        rel_slash = "/" + resolved.relative_to(root).as_posix()
        if any(seg in rel_slash for seg in skip_segments):
            return
        seen.add(resolved)
        all_md.append(resolved)
        if (
            include_in_docs_md
            and resolved.name != "AGENTS.md"
            and has_docs_dir
            and docs_path is not None
            and resolved.is_relative_to(docs_path)
        ):
            docs_md.append(resolved)

    for top_name in (cfg.agents_file, "README.md", *cfg.entrypoint_docs):
        if top_name:
            add_file(root / top_name)

    for comp_name in cfg.companion_files:
        if comp_name:
            add_file(root / comp_name, include_in_docs_md=False)

    if cfg.max_nested_agents_bytes > 0 or cfg.max_nested_agents_lines > 0:
        for nested in _discover_nested_agents_files(root, cfg):
            add_file(nested, include_in_docs_md=False)

    if has_docs_dir and docs_path is not None:
        for md in sorted(docs_path.rglob("*.md")):
            add_file(md)

    skills_path = root / cfg.skills_dir
    if skills_path.is_dir():
        for skill_md in sorted(skills_path.rglob("SKILL.md")):
            add_file(skill_md)

    all_md.sort(key=lambda p: p.relative_to(root).as_posix())
    docs_md.sort(key=lambda p: p.relative_to(root).as_posix())
    return all_md, docs_md


def _is_archive_path(rel: str, archive_prefix: str) -> bool:
    if not archive_prefix:
        return False
    norm = archive_prefix.strip("/")
    return rel == norm or rel.startswith(norm + "/")


def _is_template_or_glob(token: str) -> bool:
    return any(ch in token for ch in ("*", "?", "<", ">", "{", "}", "$", "...")) or ".." in token.split("/")


def _resolve_doc_link_target(
    root: Path,
    md_path: Path,
    path_part: str,
    cfg: DocsGateConfig,
) -> tuple[Path | None, bool]:
    """Resolve a relative or site-root Markdown link against repo root, ``docs_dir``, and ``docs_dir/public``."""

    def try_candidate(cand: Path, *, allow_md_variants: bool) -> tuple[Path | None, bool]:
        resolved = cand.resolve()
        if not resolved.is_relative_to(root):
            return None, True
        if resolved.exists():
            return resolved, False
        if allow_md_variants and resolved.name:
            if resolved.suffix.lower() == ".html":
                html_md = resolved.with_suffix(".md")
                if html_md.is_file() and html_md.is_relative_to(root):
                    return html_md, False
            md_alt = resolved.parent / f"{resolved.name}.md"
            if md_alt.is_file() and md_alt.is_relative_to(root):
                return md_alt, False
        return None, False

    if not path_part.startswith("/"):
        return try_candidate(md_path.parent / path_part, allow_md_variants=True)

    stripped = path_part.lstrip("/")
    escaped = False
    search_bases: list[tuple[Path, bool]] = [(root, True)]
    if cfg.docs_dir:
        docs_root = root / cfg.docs_dir
        if docs_root.is_dir():
            search_bases.append((docs_root, True))
            public_root = docs_root / "public"
            if public_root.is_dir():
                search_bases.append((public_root, False))

    for base_dir, allow_md in search_bases:
        cand = base_dir / stripped if stripped else base_dir
        target, did_escape = try_candidate(cand, allow_md_variants=allow_md)
        if target is not None:
            return target, False
        escaped = escaped or did_escape
    return None, escaped


def _check_doc001_links_and_paths(
    root: Path,
    md_files: list[Path],
    texts: dict[Path, str],
    cfg: DocsGateConfig,
    diags: list[DocsDiagnostic],
) -> dict[str, set[str]]:
    """Validate relative links, #anchors, and backtick repo paths; return link adjacency graph for DOC005."""
    anchors_cache: dict[Path, set[str]] = {}
    link_graph: dict[str, set[str]] = {}
    prefixes = tuple(re.sub(r"^(?:\./)+", "", p) for p in cfg.repo_path_prefixes if p)
    skip_segments = _normalize_skip_dir_segments(cfg.skip_dir_segments)

    def get_anchors(target: Path) -> set[str]:
        if target not in anchors_cache:
            content = texts.get(target)
            if content is None:
                content = target.read_text(encoding="utf-8", errors="replace")
            anchors_cache[target] = extract_markdown_anchors(content)
        return anchors_cache[target]

    for md_path in md_files:
        rel = md_path.relative_to(root).as_posix()
        text = texts[md_path]
        neighbors = link_graph.setdefault(rel, set())
        for line_no, line in _iter_non_fenced_lines(text):
            if _IGNORE_MARKER in line:
                continue
            # Strip inline code before scanning Markdown links so `[a](b)` in code isn't treated as a link.
            no_inline = _INLINE_CODE_RE.sub("", line)
            for lm in _MD_LINK_RE.finditer(no_inline):
                raw_target = lm.group(1).strip()
                if raw_target.startswith("<") and ">" in raw_target:
                    raw_target = raw_target[1 : raw_target.index(">")].strip()
                else:
                    raw_target = raw_target.split(None, 1)[0].strip()
                if not raw_target or re.match(r"^[a-zA-Z][a-zA-Z0-9+.-]*:", raw_target):
                    continue
                path_part, _, frag = raw_target.partition("#")
                path_part = unquote(path_part.split("?", 1)[0].strip())
                frag = unquote(frag.strip())

                if not path_part:
                    if frag and frag not in get_anchors(md_path):
                        diags.append(DocsDiagnostic(rel, line_no, "DOC001", f"Broken in-page anchor '#{frag}'."))
                    continue

                target_path, escaped_root = _resolve_doc_link_target(root, md_path, path_part, cfg)
                if escaped_root:
                    diags.append(DocsDiagnostic(rel, line_no, "DOC001", f"Relative link escapes repository root: '{raw_target}'."))
                    continue
                if target_path is None:
                    diags.append(DocsDiagnostic(rel, line_no, "DOC001", f"Broken relative link '{raw_target}'."))
                    continue
                if target_path.is_file() and target_path.suffix.lower() == ".md":
                    neighbors.add(target_path.relative_to(root).as_posix())
                    if frag and frag not in get_anchors(target_path):
                        diags.append(
                            DocsDiagnostic(
                                rel,
                                line_no,
                                "DOC001",
                                f"Broken anchor '#{frag}' in link '{raw_target}'.",
                            )
                        )
                elif target_path.is_dir():
                    idx_files: list[Path] = []
                    for idx_name in ("README.md", "index.md"):
                        idx_file = target_path / idx_name
                        if idx_file.is_file():
                            neighbors.add(idx_file.relative_to(root).as_posix())
                            idx_files.append(idx_file)
                    if frag and idx_files and not any(frag in get_anchors(idx_f) for idx_f in idx_files):
                        diags.append(
                            DocsDiagnostic(
                                rel,
                                line_no,
                                "DOC001",
                                f"Broken anchor '#{frag}' in link '{raw_target}'.",
                            )
                        )

            # Validate explicit backtick repo paths (e.g. `src/...`, `game/...`, `scripts/...`, `docs/...`)
            if prefixes:
                for cm in _INLINE_CODE_RE.finditer(line):
                    token = cm.group(1).strip()
                    if not token or " " in token or "\t" in token:
                        continue
                    candidate = re.sub(r"^(?:\./)+", "", token)
                    if not candidate.startswith(prefixes):
                        continue
                    if _is_template_or_glob(candidate):
                        continue
                    path_only = candidate.split("#", 1)[0]
                    path_only = re.sub(r":\d+(?::\d+)?$", "", path_only).rstrip("/")
                    if not path_only or path_only + "/" in prefixes:
                        continue
                    # Skip ephemeral/generated directory segments (e.g. /.godot/, /bin/, /obj/) so clean CI
                    # checkouts match local workspaces where build/import directories may exist on disk.
                    if skip_segments and any(seg in f"/{path_only}/" for seg in skip_segments):
                        continue
                    target = (root / path_only).resolve()
                    if not target.is_relative_to(root) or not target.exists():
                        diags.append(
                            DocsDiagnostic(
                                rel,
                                line_no,
                                "DOC001",
                                f"Referenced repository path `{token}` does not exist.",
                            )
                        )
    return link_graph


def _check_prose_line_lengths(
    rel: str,
    text: str,
    max_line_chars: int,
    diags: list[DocsDiagnostic],
    *,
    skip_start_line: int = -1,
    skip_end_line: int = -1,
) -> None:
    for line_no, line in _iter_non_fenced_lines(text):
        if skip_start_line <= line_no <= skip_end_line:
            continue
        stripped = line.strip()
        if not stripped or stripped.startswith("|") or stripped.startswith("#"):
            continue
        if _IGNORE_MARKER in line:
            continue
        if len(line) > max_line_chars:
            diags.append(
                DocsDiagnostic(
                    rel,
                    line_no,
                    "DOC002",
                    f"{rel} line length {len(line)} chars exceeds max_line_chars={max_line_chars}.",
                )
            )


def _check_doc002_agents_budget(
    root: Path,
    cfg: DocsGateConfig,
    diags: list[DocsDiagnostic],
) -> None:
    agents_path = root / cfg.agents_file
    if agents_path.is_file():
        rel = agents_path.relative_to(root).as_posix()
        text = agents_path.read_text(encoding="utf-8", errors="replace")
        total_bytes = len(text.encode("utf-8"))
        total_lines = len(text.splitlines())
        if total_bytes > cfg.max_total_bytes:
            diags.append(
                DocsDiagnostic(
                    rel,
                    1,
                    "DOC002",
                    f"{rel} total size {total_bytes} B exceeds budget {cfg.max_total_bytes} B.",
                )
            )
        if cfg.max_lines > 0 and total_lines > cfg.max_lines:
            diags.append(
                DocsDiagnostic(
                    rel,
                    1,
                    "DOC002",
                    f"{rel} line count {total_lines} exceeds budget max_lines={cfg.max_lines}.",
                )
            )

        start_idx = text.find(AI_INDEX_START)
        end_idx = text.find(AI_INDEX_END)
        if start_idx != -1 and end_idx != -1 and end_idx >= start_idx:
            managed_block = text[start_idx : end_idx + len(AI_INDEX_END)]
            handwritten_bytes = total_bytes - len(managed_block.encode("utf-8"))
            managed_start_line = text.count("\n", 0, start_idx) + 1
            managed_end_line = text.count("\n", 0, end_idx + len(AI_INDEX_END)) + 1
        else:
            handwritten_bytes = total_bytes
            managed_start_line = -1
            managed_end_line = -1

        if handwritten_bytes > cfg.max_handwritten_bytes:
            diags.append(
                DocsDiagnostic(
                    rel,
                    1,
                    "DOC002",
                    f"{rel} handwritten size {handwritten_bytes} B exceeds budget {cfg.max_handwritten_bytes} B.",
                )
            )

        _check_prose_line_lengths(
            rel,
            text,
            cfg.max_line_chars,
            diags,
            skip_start_line=managed_start_line,
            skip_end_line=managed_end_line,
        )

    # Nested **/AGENTS.md budgets
    if cfg.max_nested_agents_bytes > 0 or cfg.max_nested_agents_lines > 0:
        for nested in _discover_nested_agents_files(root, cfg):
            rel = nested.relative_to(root).as_posix()
            text = nested.read_text(encoding="utf-8", errors="replace")
            size_b = len(text.encode("utf-8"))
            line_cnt = len(text.splitlines())
            if cfg.max_nested_agents_bytes > 0 and size_b > cfg.max_nested_agents_bytes:
                diags.append(
                    DocsDiagnostic(
                        rel,
                        1,
                        "DOC002",
                        f"{rel} size {size_b} B exceeds nested AGENTS.md budget {cfg.max_nested_agents_bytes} B.",
                    )
                )
            if cfg.max_nested_agents_lines > 0 and line_cnt > cfg.max_nested_agents_lines:
                diags.append(
                    DocsDiagnostic(
                        rel,
                        1,
                        "DOC002",
                        f"{rel} line count {line_cnt} exceeds nested AGENTS.md budget max_nested_agents_lines={cfg.max_nested_agents_lines}.",
                    )
                )
            _check_prose_line_lengths(rel, text, cfg.max_line_chars, diags)

    # Companion instruction file byte budgets (e.g. CLAUDE.md)
    resolved_root = root.resolve()
    for comp_rel, max_bytes in sorted(cfg.companion_files.items()):
        if max_bytes <= 0:
            continue
        comp_path = (resolved_root / comp_rel).resolve()
        if not comp_path.is_relative_to(resolved_root) or not comp_path.is_file():
            continue
        rel = comp_path.relative_to(resolved_root).as_posix()
        text = comp_path.read_text(encoding="utf-8", errors="replace")
        size_b = len(text.encode("utf-8"))
        if size_b > max_bytes:
            diags.append(
                DocsDiagnostic(
                    rel,
                    1,
                    "DOC002",
                    f"{rel} size {size_b} B exceeds companion budget {max_bytes} B.",
                )
            )
        _check_prose_line_lengths(rel, text, cfg.max_line_chars, diags)


def _extract_ssot_value(source_path: Path, rule: DocsSsotRule) -> str | None:
    if not source_path.is_file():
        return None
    raw = source_path.read_text(encoding="utf-8", errors="replace")
    if rule.json_path:
        try:
            obj: object = json.loads(raw)
        except json.JSONDecodeError:
            return None
        for part in rule.json_path.split("."):
            if isinstance(obj, dict) and part in obj:
                obj = obj[part]
            else:
                return None
        return str(obj)
    if rule.xml_tag:
        try:
            root_el = ET.fromstring(raw)
        except ET.ParseError:
            return None
        for elem in root_el.iter():
            tag_name = elem.tag.rsplit("}", 1)[-1]
            if tag_name == rule.xml_tag and elem.text and elem.text.strip():
                return elem.text.strip()
        return None
    if rule.pattern:
        m = re.search(rule.pattern, raw, re.MULTILINE)
        if m:
            return m.group(1) if m.lastindex and m.lastindex >= 1 else m.group(0)
    return None


def _check_doc003_ssot_and_stale(
    root: Path,
    md_files: list[Path],
    texts: dict[Path, str],
    cfg: DocsGateConfig,
    diags: list[DocsDiagnostic],
) -> None:
    resolved_root = root.resolve()
    for rule in cfg.ssot:
        src = (resolved_root / rule.source).resolve()
        if not src.is_relative_to(resolved_root):
            diags.append(
                DocsDiagnostic(
                    rule.source,
                    1,
                    "DOC003",
                    f"SSOT rule '{rule.name}' source path '{rule.source}' escapes repository root.",
                )
            )
            continue
        value = _extract_ssot_value(src, rule)
        if value is None:
            diags.append(
                DocsDiagnostic(
                    rule.source,
                    1,
                    "DOC003",
                    f"SSOT rule '{rule.name}' could not extract fact from '{rule.source}'.",
                )
            )
            continue
        target_paths: list[Path] = []
        for t in rule.targets:
            if any(ch in t for ch in "*?["):
                target_paths.extend(sorted(resolved_root.glob(t)))
            else:
                target_paths.append(resolved_root / t)
        for target in target_paths:
            resolved_target = target.resolve()
            if not resolved_target.is_relative_to(resolved_root):
                diags.append(
                    DocsDiagnostic(
                        str(target),
                        1,
                        "DOC003",
                        f"SSOT rule '{rule.name}' target path '{target}' escapes repository root.",
                    )
                )
                continue
            rel_t = resolved_target.relative_to(resolved_root).as_posix()
            if not resolved_target.is_file():
                diags.append(
                    DocsDiagnostic(
                        rel_t,
                        1,
                        "DOC003",
                        f"SSOT rule '{rule.name}' target document '{rel_t}' does not exist.",
                    )
                )
                continue
            doc_text = texts.get(resolved_target) or resolved_target.read_text(encoding="utf-8", errors="replace")
            if rule.use_regex:
                pat = rule.doc_pattern.replace("{value}", re.escape(value))
                matched = bool(re.search(pat, doc_text, re.MULTILINE))
            else:
                expected = rule.doc_pattern.replace("{value}", value)
                matched = expected in doc_text
            if not matched:
                diags.append(
                    DocsDiagnostic(
                        rel_t,
                        1,
                        "DOC003",
                        f"SSOT rule '{rule.name}' expects '{value}' (from {rule.source}) in '{rel_t}'.",
                    )
                )

    if cfg.banned_stale_terms:
        for md_path in md_files:
            rel = md_path.relative_to(root).as_posix()
            if _is_archive_path(rel, cfg.archive_dir):
                continue
            for line_no, line in _iter_non_fenced_lines(texts[md_path]):
                if _IGNORE_MARKER in line:
                    continue
                for term in cfg.banned_stale_terms:
                    if term and term in line:
                        diags.append(
                            DocsDiagnostic(
                                rel,
                                line_no,
                                "DOC003",
                                f"Stale banned term '{term}' found in active documentation '{rel}'.",
                            )
                        )


def _check_doc004_parity(
    root: Path,
    md_files: list[Path],
    texts: dict[Path, str],
    cfg: DocsGateConfig,
    diags: list[DocsDiagnostic],
) -> None:
    # 1. Dual-CI (.gitea + .github) gft wheel version parity
    if cfg.check_ci_wheel_parity:
        ci_versions: dict[str, set[str]] = {}
        for wf_dir_rel in (".gitea/workflows", ".github/workflows"):
            wf_dir = root / wf_dir_rel
            if not wf_dir.is_dir():
                continue
            for wf in sorted(list(wf_dir.glob("*.yml")) + list(wf_dir.glob("*.yaml"))):
                rel = wf.relative_to(root).as_posix()
                content = wf.read_text(encoding="utf-8", errors="replace")
                for m in _WHEEL_VER_RE.finditer(content):
                    ci_versions.setdefault(m.group(1), set()).add(rel)
        if len(ci_versions) > 1:
            summary = ", ".join(f"{ver} ({', '.join(sorted(files))})" for ver, files in sorted(ci_versions.items()))
            first_file = sorted(next(iter(ci_versions.values())))[0]
            diags.append(
                DocsDiagnostic(
                    first_file,
                    1,
                    "DOC004",
                    f"Dual-CI gft wheel version mismatch across workflows: {summary}.",
                )
            )

    # 2. .editorconfig GF_* severity parity
    if cfg.check_editorconfig_parity:
        ec_path = root / ".editorconfig"
        if ec_path.is_file():
            ec_severities: dict[str, str] = {}
            for line in ec_path.read_text(encoding="utf-8", errors="replace").splitlines():
                m = _EDITORCONFIG_DIAG_RE.match(line)
                if m:
                    ec_severities[m.group(1)] = m.group(2).lower()
            if ec_severities:
                for md_path in md_files:
                    rel = md_path.relative_to(root).as_posix()
                    if _is_archive_path(rel, cfg.archive_dir):
                        continue
                    for line_no, line in _iter_non_fenced_lines(texts[md_path]):
                        if _IGNORE_MARKER in line:
                            continue
                        for cm in _DOC_SEVERITY_CLAIM_RE.finditer(line):
                            diag_id, claimed = cm.group(1), cm.group(2).lower()
                            actual = ec_severities.get(diag_id)
                            if actual is not None and actual != claimed:
                                diags.append(
                                    DocsDiagnostic(
                                        rel,
                                        line_no,
                                        "DOC004",
                                        f"Document claims {diag_id} severity '{claimed}', but .editorconfig sets '{actual}'.",
                                    )
                                )

    # 3. Gate-ID range validity & expected range parity
    for md_path in md_files:
        rel = md_path.relative_to(root).as_posix()
        if _is_archive_path(rel, cfg.archive_dir):
            continue
        for line_no, line in _iter_non_fenced_lines(texts[md_path]):
            if _IGNORE_MARKER in line:
                continue
            for gm in _GATE_RANGE_RE.finditer(line):
                prefix, start_s, end_s = gm.group(1), gm.group(2), gm.group(3)
                if int(start_s) > int(end_s):
                    diags.append(
                        DocsDiagnostic(
                            rel,
                            line_no,
                            "DOC004",
                            f"Inverted gate ID range '{gm.group(0)}' ({start_s} > {end_s}).",
                        )
                    )
                expected = cfg.expected_gate_ranges.get(prefix)
                if expected:
                    actual_range = f"{prefix}{start_s}-{prefix}{end_s}"
                    if actual_range != expected.replace("..", "-").replace("–", "-"):
                        diags.append(
                            DocsDiagnostic(
                                rel,
                                line_no,
                                "DOC004",
                                f"Gate range '{gm.group(0)}' drifts from configured SSOT '{expected}'.",
                            )
                        )


def _find_long_paragraphs(text: str, max_chars: int) -> list[tuple[int, int]]:
    violations: list[tuple[int, int]] = []
    in_fence = False
    fence_char = ""
    fence_len = 0
    buf: list[str] = []
    start_line = 0

    def flush() -> None:
        nonlocal buf, start_line
        if not buf:
            return
        para = " ".join(buf)
        para = re.sub(r"\s+", " ", para).strip()
        if len(para) > max_chars:
            violations.append((start_line, len(para)))
        buf = []
        start_line = 0

    for line_no, raw in enumerate(text.replace("\r\n", "\n").split("\n"), start=1):
        trimmed = raw.strip()
        if not in_fence:
            fm = _FENCE_OPEN_RE.match(trimmed)
            if fm:
                flush()
                in_fence = True
                fence_char = fm.group(1)[0]
                fence_len = len(fm.group(1))
                continue
        else:
            if _is_closing_fence(trimmed, fence_char, fence_len):
                in_fence = False
                fence_char = ""
                fence_len = 0
            continue

        if (
            not trimmed
            or trimmed.startswith(("#", "|", ">", ":::", "<<<", "<", "<!--"))
            or re.match(r"^[-*+]\s+", trimmed)
            or re.match(r"^\d+\.\s+", trimmed)
            or re.match(r"^(?:-{3,}|\*{3,}|_{3,})$", trimmed)
        ):
            flush()
            continue

        if not buf:
            start_line = line_no
        buf.append(trimmed)
    flush()
    return violations


def _check_doc005_topology(
    root: Path,
    docs_md: list[Path],
    texts: dict[Path, str],
    link_graph: dict[str, set[str]],
    cfg: DocsGateConfig,
    diags: list[DocsDiagnostic],
) -> None:
    # 1. Zero orphan docs/**/*.md unreachable from entrypoints
    if cfg.check_orphan_docs and docs_md:
        seeds = [e for e in cfg.entrypoint_docs if (root / e).is_file()]
        reachable: set[str] = set()
        queue: deque[str] = deque(seeds)
        while queue:
            cur = queue.popleft()
            if cur in reachable:
                continue
            reachable.add(cur)
            for nxt in link_graph.get(cur, ()):
                if nxt not in reachable:
                    queue.append(nxt)
        allow = set(cfg.orphan_allowlist)
        for md in docs_md:
            rel = md.relative_to(root).as_posix()
            if rel in reachable or rel in allow:
                continue
            diags.append(
                DocsDiagnostic(
                    rel,
                    1,
                    "DOC005",
                    f"Orphan documentation file '{rel}' is unreachable from entrypoints ({', '.join(seeds) or 'none'}).",
                )
            )

    # 2. Mandatory archive banner on docs/archive/**/*.md
    for md in docs_md:
        rel = md.relative_to(root).as_posix()
        text = texts[md]
        if _is_archive_path(rel, cfg.archive_dir):
            head = "\n".join(text.replace("\r\n", "\n").splitlines()[:10])
            if cfg.archive_banner_marker:
                has_banner = cfg.archive_banner_marker in head
            else:
                low = head.lower()
                has_banner = any(marker in low for marker in DEFAULT_ARCHIVE_BANNER_MARKERS)
            if not has_banner:
                expected_hint = cfg.archive_banner_marker or "archive/read-only/历史归档"
                diags.append(
                    DocsDiagnostic(
                        rel,
                        1,
                        "DOC005",
                        f"Archived document '{rel}' must start with a read-only archive banner (matching '{expected_hint}').",
                    )
                )
            continue

        # 3. Wall-of-text paragraph guard on active docs
        if cfg.max_paragraph_chars > 0:
            for line_no, length in _find_long_paragraphs(text, cfg.max_paragraph_chars):
                diags.append(
                    DocsDiagnostic(
                        rel,
                        line_no,
                        "DOC005",
                        f"Wall-of-text paragraph ({length} chars > {cfg.max_paragraph_chars}) in '{rel}'; break into shorter paragraphs or bullets.",
                    )
                )

    # 4. Warning on multi-MB binary files under docs/
    docs_root = root / cfg.docs_dir
    skip_segments = _normalize_skip_dir_segments(cfg.skip_dir_segments)
    if docs_root.is_dir() and cfg.max_binary_file_bytes > 0:
        for dirpath, dirnames, filenames in os.walk(docs_root):
            cur = Path(dirpath)
            dirnames[:] = sorted(
                d for d in dirnames
                if not any(seg in f"/{(cur / d).relative_to(root).as_posix()}/" for seg in skip_segments)
            )
            for fname in sorted(filenames):
                full = cur / fname
                if full.suffix.lower() not in _BINARY_EXTENSIONS:
                    continue
                try:
                    size = full.stat().st_size
                except OSError:
                    continue
                if size > cfg.max_binary_file_bytes:
                    rel = full.relative_to(root).as_posix()
                    diags.append(
                        DocsDiagnostic(
                            rel,
                            1,
                            "DOC005",
                            f"Large binary asset under docs/ ({size} bytes > {cfg.max_binary_file_bytes} bytes); optimize or host externally.",
                            severity="warning",
                        )
                    )


def _check_doc006_ai_index_offline(
    root: Path,
    cfg: DocsGateConfig,
    diags: list[DocsDiagnostic],
) -> None:
    agents_path = root / cfg.agents_file
    if not agents_path.is_file():
        return
    rel = agents_path.relative_to(root).as_posix()
    text = agents_path.read_text(encoding="utf-8", errors="replace")
    start_idx = text.find(AI_INDEX_START)
    end_idx = text.find(AI_INDEX_END)
    if start_idx == -1 and end_idx == -1:
        return
    if (start_idx == -1) != (end_idx == -1) or end_idx < start_idx:
        diags.append(
            DocsDiagnostic(
                rel,
                1,
                "DOC006",
                f"Unbalanced or misordered GFramework AI index markers in '{rel}'.",
            )
        )
        return
    block = text[start_idx : end_idx + len(AI_INDEX_END)]
    block_bytes = len(block.encode("utf-8"))
    if block_bytes > AI_INDEX_MAX_BYTES:
        diags.append(
            DocsDiagnostic(
                rel,
                text.count("\n", 0, start_idx) + 1,
                "DOC006",
                f"Managed GFramework AI index block is {block_bytes} B (max {AI_INDEX_MAX_BYTES} B).",
            )
        )

    # Cross-check version label in managed block against lockfile primary_version (offline, zero restore required)
    from .ai_discovery import discover_package_graph

    block_line = text.count("\n", 0, start_idx) + 1
    ver_m = _AI_INDEX_VER_RE.search(block)
    graph = discover_package_graph(root)
    if graph.version_conflicts:
        diags.append(
            DocsDiagnostic(
                rel,
                block_line,
                "DOC006",
                "Conflicting GeWuYou.GFramework package versions detected across lockfiles/project assets.",
            )
        )
    elif graph.primary_version:
        if ver_m is None:
            diags.append(
                DocsDiagnostic(
                    rel,
                    block_line,
                    "DOC006",
                    f"AI index header is missing a resolved version (unrestored or malformed), while lockfile resolves v{graph.primary_version}; run `gft ai sync`.",
                )
            )
        elif ver_m.group(1) != graph.primary_version:
            diags.append(
                DocsDiagnostic(
                    rel,
                    block_line,
                    "DOC006",
                    f"AI index header version v{ver_m.group(1)} disagrees with lockfile version v{graph.primary_version}; run `gft ai sync`.",
                )
            )


def check_docs_gate(
    root: Path,
    config: DocsGateConfig | None = None,
) -> tuple[list[DocsDiagnostic], dict[str, int]]:
    """Run DOC001..DOC006 pure-stdlib documentation hygiene checks."""
    cfg = config or DocsGateConfig()
    resolved_root = root.resolve()
    disabled = set(cfg.disabled_rules)
    diags: list[DocsDiagnostic] = []

    md_files, docs_md = _discover_markdown_files(resolved_root, cfg)
    texts = {p: p.read_text(encoding="utf-8", errors="replace") for p in md_files}

    link_graph = _check_doc001_links_and_paths(resolved_root, md_files, texts, cfg, diags)
    if "DOC001" in disabled:
        diags = [d for d in diags if d.code != "DOC001"]

    if "DOC002" not in disabled:
        _check_doc002_agents_budget(resolved_root, cfg, diags)
    if "DOC003" not in disabled:
        _check_doc003_ssot_and_stale(resolved_root, md_files, texts, cfg, diags)
    if "DOC004" not in disabled:
        _check_doc004_parity(resolved_root, md_files, texts, cfg, diags)
    if "DOC005" not in disabled:
        _check_doc005_topology(resolved_root, docs_md, texts, link_graph, cfg, diags)
    if "DOC006" not in disabled and cfg.check_ai_index_offline:
        _check_doc006_ai_index_offline(resolved_root, cfg, diags)

    diags = sorted(set(diags), key=lambda d: (d.path, d.line, d.code, d.severity, d.message))
    error_count = sum(1 for d in diags if d.severity == "error")
    warning_count = sum(1 for d in diags if d.severity != "error")
    stats = {
        "markdownFilesScanned": len(md_files),
        "docsFilesScanned": len(docs_md),
        "errors": error_count,
        "warnings": warning_count,
    }
    return diags, stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for pure-stdlib DOC001..DOC006 documentation hygiene checks."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--max-total-bytes", type=int, default=12288)
    parser.add_argument("--max-handwritten-bytes", type=int, default=8192)
    parser.add_argument("--max-line-chars", type=int, default=350)
    parser.add_argument("--max-paragraph-chars", type=int, default=1600)
    parser.add_argument("--fail-on-warnings", action="store_true")
    parser.add_argument("--json", action="store_true")
    args = parser.parse_args(argv)

    cfg = DocsGateConfig(
        max_total_bytes=args.max_total_bytes,
        max_handwritten_bytes=args.max_handwritten_bytes,
        max_line_chars=args.max_line_chars,
        max_paragraph_chars=args.max_paragraph_chars,
        fail_on_warnings=args.fail_on_warnings,
    )
    diags, stats = check_docs_gate(args.root.resolve(), cfg)
    failed = stats["errors"] > 0 or (cfg.fail_on_warnings and stats["warnings"] > 0)
    if args.json:
        print(json.dumps({
            "verdict": "fail" if failed else "pass",
            "stats": stats,
            "diagnostics": [
                {
                    "path": d.path,
                    "line": d.line,
                    "code": d.code,
                    "severity": d.severity,
                    "message": d.message,
                }
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            stream = sys.stderr if d.severity == "error" else sys.stdout
            print(f"{d.path}:{d.line}:1: {d.code} [{d.severity}] {d.message}", file=stream)
        print(
            f"DocsGate: {stats['markdownFilesScanned']} markdown file(s), "
            f"{stats['errors']} error(s), {stats['warnings']} warning(s)."
        )
    return 1 if failed else 0
