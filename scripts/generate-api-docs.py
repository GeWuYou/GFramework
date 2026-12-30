#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Generate deterministic, Vue-safe VitePress API reference pages from C# metadata and XML docs."""

from __future__ import annotations

import argparse
from dataclasses import dataclass, field
import difflib
import json
from pathlib import Path
import re
import subprocess
import sys
import xml.etree.ElementTree as ET


REPO_ROOT = Path(__file__).resolve().parent.parent

CJK_RE = re.compile(r"[\u4e00-\u9fff]")
XML_LANG_ATTR = "{http://www.w3.org/XML/1998/namespace}lang"

TFM_PRIORITY: dict[str, int] = {
    "net10.0": 500,
    "net9.0": 400,
    "net8.0": 300,
    "netstandard2.1": 200,
    "netstandard2.0": 100,
}

BUILTIN_TYPE_ALIASES: dict[str, str] = {
    "System.Void": "void",
    "System.Boolean": "bool",
    "System.Byte": "byte",
    "System.SByte": "sbyte",
    "System.Char": "char",
    "System.Decimal": "decimal",
    "System.Double": "double",
    "System.Single": "float",
    "System.Int16": "short",
    "System.UInt16": "ushort",
    "System.Int32": "int",
    "System.UInt32": "uint",
    "System.Int64": "long",
    "System.UInt64": "ulong",
    "System.Object": "object",
    "System.String": "string",
    "System.IntPtr": "nint",
    "System.UIntPtr": "nuint",
}

OPERATOR_NAMES: dict[str, str] = {
    "op_Equality": "operator ==",
    "op_Inequality": "operator !=",
    "op_Addition": "operator +",
    "op_Subtraction": "operator -",
    "op_Multiply": "operator *",
    "op_Division": "operator /",
    "op_Modulus": "operator %",
    "op_LessThan": "operator <",
    "op_GreaterThan": "operator >",
    "op_LessThanOrEqual": "operator <=",
    "op_GreaterThanOrEqual": "operator >=",
    "op_UnaryNegation": "operator -",
    "op_UnaryPlus": "operator +",
    "op_LogicalNot": "operator !",
    "op_BitwiseAnd": "operator &",
    "op_BitwiseOr": "operator |",
    "op_ExclusiveOr": "operator ^",
    "op_OnesComplement": "operator ~",
    "op_LeftShift": "operator <<",
    "op_RightShift": "operator >>",
    "op_Implicit": "implicit operator",
    "op_Explicit": "explicit operator",
    "op_True": "operator true",
    "op_False": "operator false",
}

MEMBER_KIND_ORDER: dict[str, int] = {
    "constructor": 0,
    "property": 1,
    "method": 2,
    "event": 3,
    "field": 4,
}

MEMBER_KIND_LABELS: dict[str, tuple[str, str]] = {
    "constructor": ("Constructor", "构造函数"),
    "property": ("Property", "属性"),
    "method": ("Method", "方法"),
    "event": ("Event", "事件"),
    "field": ("Field", "字段"),
}

TYPE_KIND_LABELS: dict[str, tuple[str, str]] = {
    "interface": ("Interface", "接口"),
    "enum": ("Enum", "枚举"),
    "delegate": ("Delegate", "委托"),
    "type": ("Type", "类型"),
}


@dataclass(frozen=True)
class ProjectSpec:
    """Eligible packable library project discovered from repository .csproj files."""

    csproj_rel: str
    csproj_path: Path
    package_id: str
    assembly_name: str
    slug: str
    target_frameworks: str
    description: str


@dataclass(frozen=True)
class PackageSource:
    """Resolved packable library package and its compiled Release artifacts."""

    package_id: str
    assembly_name: str
    slug: str
    xml_path: Path
    tfm: str
    target_frameworks: str
    description: str
    dll_path: Path | None = None
    csproj_rel: str = ""


@dataclass
class MemberDoc:
    """Parsed documentation entry for a visible type member."""

    raw_id: str
    kind: str  # constructor | property | method | event | field
    signature: str
    summary_en: str
    summary_zh: str
    returns_en: str = ""
    returns_zh: str = ""
    params: list[tuple[str, str]] = field(default_factory=list)


@dataclass
class TypeDoc:
    """Parsed documentation entry for a visible CLR type and its members."""

    raw_id: str
    namespace: str
    display_name: str
    anchor: str
    type_params: list[str]
    summary_en: str
    summary_zh: str
    remarks_en: str = ""
    remarks_zh: str = ""
    kind: str = ""
    declaration: str = ""
    members: list[MemberDoc] = field(default_factory=list)

    @property
    def remarks(self) -> str:
        return self.remarks_en or self.remarks_zh

    @property
    def inferred_kind(self) -> str:
        if self.kind:
            lowered = self.kind.lower()
            if "interface" in lowered:
                return "interface"
            if "enum" in lowered:
                return "enum"
            if "delegate" in lowered:
                return "delegate"
            return "type"
        base_name = self.display_name.split(".")[-1].split("<")[0]
        kinds = {m.kind for m in self.members}
        if (
            len(base_name) >= 2
            and base_name[0] == "I"
            and base_name[1].isupper()
            and "constructor" not in kinds
            and "field" not in kinds
        ):
            return "interface"
        if kinds == {"field"}:
            return "enum"
        if not self.members and base_name.endswith(("Handler", "Callback", "Delegate")):
            return "delegate"
        return "type"


@dataclass
class AssemblyDoc:
    """Parsed assembly documentation grouped by namespace."""

    package: PackageSource
    namespaces: dict[str, list[TypeDoc]]
    has_peer_locale_docs_en: bool = False
    has_peer_locale_docs_zh: bool = False
    package_description_en: str = ""
    package_description_zh: str = ""


def slugify(value: str) -> str:
    """Produce a deterministic ASCII slug suitable for filenames and anchors."""
    lowered = value.lower().replace("``", "-").replace("`", "-")
    slug = re.sub(r"[^a-z0-9]+", "-", lowered).strip("-")
    return slug or "item"


def tfm_rank(tfm: str) -> tuple[int, str]:
    """Rank target frameworks preferring highest supported modern TFM."""
    normalized = tfm.strip().lower()
    if normalized in TFM_PRIORITY:
        return (TFM_PRIORITY[normalized], normalized)
    m = re.match(r"^net(\d+)\.(\d+)", normalized)
    if m:
        return (int(m.group(1)) * 50 + int(m.group(2)), normalized)
    m_std = re.match(r"^netstandard(\d+)\.(\d+)", normalized)
    if m_std:
        return (int(m_std.group(1)) * 40 + int(m_std.group(2)), normalized)
    return (0, normalized)


def escape_vue_prose(text: str) -> str:
    """Escape HTML and Vue template interpolation hazards in Markdown prose."""
    return (
        text.replace("&", "&amp;")
        .replace("<", "&lt;")
        .replace(">", "&gt;")
        .replace("{", "&#123;")
        .replace("}", "&#125;")
    )


def escape_vue_preserving_code(text: str) -> str:
    """Escape Vue/HTML hazards in prose while preserving inline backtick code spans."""
    parts = re.split(r"(`[^`\n]+`)", text)
    rendered: list[str] = []
    for part in parts:
        if len(part) >= 2 and part.startswith("`") and part.endswith("`"):
            rendered.append(format_inline_code(part[1:-1]))
        else:
            rendered.append(escape_vue_prose(part))
    return "".join(rendered)


def format_inline_code(code: str) -> str:
    """Wrap a code fragment safely for VitePress Markdown without Vue interpolation."""
    cleaned = re.sub(r"\s+", " ", code).strip()
    if not cleaned:
        return ""
    if "{{" in cleaned or "}}" in cleaned:
        return f"<code>{escape_vue_prose(cleaned)}</code>"
    if "`" in cleaned:
        fence = "``"
        while fence in cleaned:
            fence += "`"
        padded = f" {cleaned} " if (cleaned.startswith("`") or cleaned.endswith("`")) else cleaned
        return f"{fence}{padded}{fence}"
    return f"`{cleaned}`"


def escape_table_cell(text: str, max_len: int = 420) -> str:
    """Normalize text for safe single-line Markdown table cells."""
    collapsed = re.sub(r"\s+", " ", text).strip()
    collapsed = collapsed.replace("|", r"\|")
    if len(collapsed) <= max_len:
        return collapsed
    return truncate_markdown_safely(collapsed, max_len)


def truncate_markdown_safely(text: str, max_len: int) -> str:
    """Truncate text without breaking inline code spans or HTML entities."""
    if len(text) <= max_len:
        return text
    limit = max(32, max_len - 3)
    cut = text[:limit]
    # Avoid splitting inside an HTML entity like &#123; or &lt;
    entity_idx = cut.rfind("&")
    if entity_idx != -1 and ";" not in cut[entity_idx:]:
        cut = cut[:entity_idx]
    # Avoid leaving an unclosed inline code span or <code> tag
    if cut.count("`") % 2 == 1:
        last_tick = cut.rfind("`")
        if last_tick >= 0:
            cut = cut[:last_tick]
    last_open_code = cut.rfind("<code")
    last_close_code = cut.rfind("</code>")
    if last_open_code > last_close_code:
        cut = cut[:last_open_code]
    cut = cut.rstrip(" ,;:-")
    return f"{cut}..."


def detect_text_locale(text: str) -> str:
    """Detect locale by script: presence of CJK ideographs -> zh-CN, otherwise en."""
    return "zh-CN" if CJK_RE.search(text) else "en"


def normalize_xml_lang(lang: str | None) -> str | None:
    """Normalize an xml:lang attribute value to 'en' or 'zh-CN' when recognized."""
    if not lang:
        return None
    norm = lang.strip().lower().replace("_", "-")
    if not norm:
        return None
    if norm.startswith("zh"):
        return "zh-CN"
    if norm.startswith("en"):
        return "en"
    return None


def _format_sidecar_text(raw: str, *, block_paragraphs: bool) -> str:
    escaped = escape_vue_preserving_code(raw)
    if block_paragraphs:
        paragraphs = [re.sub(r"\s+", " ", p).strip() for p in re.split(r"\n\s*\n", escaped)]
        return "\n\n".join(p for p in paragraphs if p)
    return re.sub(r"\s+", " ", escaped).strip()


def load_translations(docs_dir: Path | None, slug: str) -> dict[str, object]:
    """Load optional translation sidecar `docs/api-reference/translations/<slug>.json`."""
    if docs_dir is None:
        return {}
    sidecar = docs_dir / "api-reference" / "translations" / f"{slug}.json"
    if not sidecar.is_file():
        return {}
    data = json.loads(sidecar.read_text(encoding="utf-8"))
    return data if isinstance(data, dict) else {}


def resolve_localized_text(
    xml_elements: list[ET.Element] | ET.Element | None,
    doc_id: str,
    locale: str,
    translations: dict[str, object] | None,
    *,
    section: str = "summary",
    block_paragraphs: bool = True,
) -> tuple[str, bool]:
    """Resolve locale-pure documentation text for one doc_id and section.

    Priority:
      1. Optional translation sidecar (`translations/<slug>.json`)
      2. Explicit `xml:lang` attribute on XML elements
      3. Script detection on untagged XML elements (CJK -> zh-CN, else -> en)

    Returns `(rendered_text, peer_locale_only)`. Never leaks foreign-locale prose.
    """
    peer_exists = False

    if isinstance(translations, dict):
        entry = translations.get(doc_id)
        if isinstance(entry, dict):
            section_entry = entry.get(section)
            if isinstance(section_entry, dict):
                val = section_entry.get(locale)
                if isinstance(val, str) and val.strip():
                    return _format_sidecar_text(val, block_paragraphs=block_paragraphs), False
                if any(isinstance(v, str) and v.strip() for k, v in section_entry.items() if k != locale):
                    peer_exists = True
            elif section == "summary":
                val = entry.get(locale)
                if isinstance(val, str) and val.strip():
                    return _format_sidecar_text(val, block_paragraphs=block_paragraphs), False
                if any(
                    isinstance(v, str) and v.strip()
                    for k, v in entry.items()
                    if k in {"en", "zh-CN"} and k != locale
                ):
                    peer_exists = True

    if xml_elements is None:
        elems: list[ET.Element] = []
    elif isinstance(xml_elements, ET.Element):
        elems = [xml_elements]
    else:
        elems = list(xml_elements)

    tagged: dict[str, str] = {}
    untagged: list[str] = []
    for el in elems:
        rendered = render_xml_inline(el, block_paragraphs=block_paragraphs)
        if not rendered:
            continue
        lang = normalize_xml_lang(el.get(XML_LANG_ATTR) or el.get("lang"))
        if lang is not None:
            tagged.setdefault(lang, rendered)
        else:
            untagged.append(rendered)

    if locale in tagged:
        return tagged[locale], False

    for rendered in untagged:
        if detect_text_locale(rendered) == locale:
            return rendered, False

    if tagged or untagged or peer_exists:
        return "", True
    return "", False


def resolve_package_description(
    description: str,
    package_id: str,
    locale: str,
    translations: dict[str, object] | None,
) -> str:
    """Resolve locale-pure package description without leaking foreign prose."""
    if isinstance(translations, dict):
        for key in ("$package", package_id):
            entry = translations.get(key)
            if isinstance(entry, dict):
                val = entry.get(locale)
                if isinstance(val, str) and val.strip():
                    return _format_sidecar_text(val, block_paragraphs=True)
    cleaned = description.strip()
    if not cleaned:
        return ""
    if detect_text_locale(cleaned) == locale:
        return escape_vue_prose(cleaned)
    return ""


def _make_generic_placeholder_list(arity: int, names: list[str] | None = None) -> str:
    if names and len(names) == arity:
        return ", ".join(names)
    if arity == 1:
        return "T"
    return ", ".join(f"T{i}" for i in range(1, arity + 1))


def split_top_level(text: str, sep: str = ",") -> list[str]:
    """Split a string on `sep` only outside nested `{...}` or `[...]` groups."""
    parts: list[str] = []
    depth_brace = 0
    depth_bracket = 0
    current: list[str] = []
    for ch in text:
        if ch == "{":
            depth_brace += 1
        elif ch == "}":
            depth_brace = max(0, depth_brace - 1)
        elif ch == "[":
            depth_bracket += 1
        elif ch == "]":
            depth_bracket = max(0, depth_bracket - 1)
        if ch == sep and depth_brace == 0 and depth_bracket == 0:
            parts.append("".join(current).strip())
            current = []
        else:
            current.append(ch)
    tail = "".join(current).strip()
    if tail:
        parts.append(tail)
    return parts


def format_clr_type_ref(
    raw: str,
    type_params: list[str] | None = None,
    method_params: list[str] | None = None,
) -> str:
    """Convert an XML doc CLR type reference into a concise, readable C# type name."""
    s = raw.strip()
    if not s:
        return ""

    by_ref = False
    if s.endswith("@"):
        by_ref = True
        s = s[:-1]

    array_suffix = ""
    while True:
        m_arr = re.search(r"(\[[,0-9:]*\])$", s)
        if not m_arr:
            break
        dims = m_arr.group(1)
        commas = dims.count(",")
        array_suffix = ("[" + "," * commas + "]") + array_suffix
        s = s[: m_arr.start()]

    # Positional generic parameter references (`0 for type, ``0 for method)
    m_mparam = re.fullmatch(r"``(\d+)", s)
    if m_mparam:
        idx = int(m_mparam.group(1))
        name = (
            method_params[idx]
            if method_params and idx < len(method_params)
            else ("TMethod" if idx == 0 else f"TMethod{idx + 1}")
        )
        result = f"{name}{array_suffix}"
        return f"ref {result}" if by_ref else result

    m_tparam = re.fullmatch(r"`(\d+)", s)
    if m_tparam:
        idx = int(m_tparam.group(1))
        name = (
            type_params[idx]
            if type_params and idx < len(type_params)
            else ("T" if idx == 0 else f"T{idx + 1}")
        )
        result = f"{name}{array_suffix}"
        return f"ref {result}" if by_ref else result

    # Generic instantiation Foo.Bar{Arg1,Arg2}
    brace_start = s.find("{")
    if brace_start != -1 and s.endswith("}"):
        outer = s[:brace_start]
        inner = s[brace_start + 1 : -1]
        args = [format_clr_type_ref(a, type_params, method_params) for a in split_top_level(inner)]
        if outer == "System.Nullable" and len(args) == 1:
            result = f"{args[0]}?{array_suffix}"
            return f"ref {result}" if by_ref else result
        short_outer = outer.split(".")[-1]
        short_outer = re.sub(r"`+\d+$", "", short_outer)
        result = f"{short_outer}<{', '.join(args)}>{array_suffix}"
        return f"ref {result}" if by_ref else result

    if s in BUILTIN_TYPE_ALIASES:
        result = f"{BUILTIN_TYPE_ALIASES[s]}{array_suffix}"
        return f"ref {result}" if by_ref else result

    short = s.split(".")[-1]
    m_arity = re.search(r"`(\d+)$", short)
    if m_arity:
        arity = int(m_arity.group(1))
        short = f"{short[:m_arity.start()]}<{_make_generic_placeholder_list(arity)}>"
    result = f"{short}{array_suffix}"
    return f"ref {result}" if by_ref else result


def format_cref(cref: str) -> str:
    """Format an XML doc `cref` attribute into a short, readable C# symbol string."""
    raw = cref.strip()
    if not raw:
        return ""
    if len(raw) >= 2 and raw[1] == ":":
        prefix, body = raw[0], raw[2:]
    else:
        prefix, body = "", raw

    if prefix == "T" or not prefix:
        return format_clr_type_ref(body)

    # Strip return type suffix for conversion operators
    ret_type = ""
    if "~" in body:
        body, ret_raw = body.split("~", 1)
        ret_type = format_clr_type_ref(ret_raw)

    params_str = ""
    paren_idx = body.find("(")
    if paren_idx != -1 and body.endswith(")"):
        raw_params = body[paren_idx + 1 : -1]
        body = body[:paren_idx]
        parsed_params = [format_clr_type_ref(p) for p in split_top_level(raw_params)]
        params_str = f"({', '.join(parsed_params)})"
    elif prefix == "M":
        params_str = "()"

    # Split owner type + member name
    if "." in body:
        owner_raw, member_raw = body.rsplit(".", 1)
        owner = format_clr_type_ref(owner_raw)
    else:
        owner, member_raw = "", body

    member_raw = member_raw.replace("#ctor", owner.split("<")[0] if owner else "ctor")
    member_raw = member_raw.replace("#cctor", "static ctor")
    if "#" in member_raw:
        member_raw = member_raw.split("#")[-1]

    m_gen = re.search(r"``(\d+)$", member_raw)
    if m_gen:
        arity = int(m_gen.group(1))
        member_name = f"{member_raw[:m_gen.start()]}<{_make_generic_placeholder_list(arity)}>"
    elif member_raw in OPERATOR_NAMES:
        member_name = OPERATOR_NAMES[member_raw]
        if ret_type and member_raw in {"op_Implicit", "op_Explicit"}:
            member_name = f"{member_name} {ret_type}"
    else:
        member_name = member_raw

    if owner and member_raw != owner.split("<")[0]:
        return f"{owner}.{member_name}{params_str}"
    return f"{member_name}{params_str}"


def render_xml_inline(node: ET.Element, *, block_paragraphs: bool = True) -> str:
    """Convert an XML doc element subtree into Vue-safe Markdown text."""
    pieces: list[str] = []

    def append_text(raw: str | None) -> None:
        if raw:
            pieces.append(escape_vue_prose(raw))

    append_text(node.text)
    for child in node:
        tag = child.tag.split("}")[-1].lower()
        if tag in {"see", "seealso"}:
            langword = child.get("langword")
            cref = child.get("cref")
            href = child.get("href")
            inner = "".join(child.itertext()).strip()
            if langword:
                pieces.append(format_inline_code(langword))
            elif cref:
                label = inner or format_cref(cref)
                pieces.append(format_inline_code(label))
            elif href:
                safe_href = href.strip()
                if safe_href.startswith(("http://", "https://")):
                    link_text = escape_vue_prose(inner or safe_href)
                    pieces.append(f"[{link_text}]({safe_href})")
                else:
                    pieces.append(format_inline_code(inner or safe_href))
            elif inner:
                pieces.append(format_inline_code(inner))
        elif tag in {"paramref", "typeparamref"}:
            name = (child.get("name") or "".join(child.itertext())).strip()
            if name:
                pieces.append(format_inline_code(name))
        elif tag in {"c", "code"}:
            code_text = "".join(child.itertext())
            pieces.append(format_inline_code(code_text))
        elif tag == "para":
            inner_rendered = render_xml_inline(child, block_paragraphs=False).strip()
            if inner_rendered:
                sep = "\n\n" if block_paragraphs else " "
                pieces.append(f"{sep}{inner_rendered}{sep}")
        elif tag == "br":
            pieces.append(" ")
        elif tag == "list":
            items: list[str] = []
            for item in child.findall("item"):
                term_el = item.find("term")
                desc_el = item.find("description")
                term = render_xml_inline(term_el, block_paragraphs=False).strip() if term_el is not None else ""
                desc = render_xml_inline(desc_el, block_paragraphs=False).strip() if desc_el is not None else ""
                if term and desc:
                    items.append(f"{term}: {desc}")
                elif desc:
                    items.append(desc)
                elif term:
                    items.append(term)
                else:
                    fallback = render_xml_inline(item, block_paragraphs=False).strip()
                    if fallback:
                        items.append(fallback)
            if items:
                pieces.append(" " + "; ".join(items) + " ")
        elif tag == "inheritdoc":
            pass
        else:
            nested = render_xml_inline(child, block_paragraphs=False).strip()
            if nested:
                pieces.append(nested)
        append_text(child.tail)

    joined = "".join(pieces)
    if block_paragraphs:
        paragraphs = [re.sub(r"\s+", " ", p).strip() for p in re.split(r"\n\s*\n", joined)]
        return "\n\n".join(p for p in paragraphs if p)
    return re.sub(r"\s+", " ", joined).strip()


def format_type_display_name(raw_type_path: str, type_params: list[str]) -> str:
    """Format a type's local/nested name with readable generic parameters."""
    segments = raw_type_path.split(".")
    formatted: list[str] = []
    for idx, seg in enumerate(segments):
        m = re.search(r"`(\d+)$", seg)
        if m:
            arity = int(m.group(1))
            names = type_params if idx == len(segments) - 1 else None
            formatted.append(f"{seg[:m.start()]}<{_make_generic_placeholder_list(arity, names)}>")
        else:
            formatted.append(seg)
    return ".".join(formatted)


def is_compiler_generated(raw_name: str) -> bool:
    """Skip compiler-synthesized names like `<>c` or `<PrivateImplementationDetails>`."""
    return "<" in raw_name or ">" in raw_name


def _load_xml_member_map(xml_path: Path) -> dict[str, ET.Element]:
    """Load XML `<member name='...'>` nodes keyed by exact CLR docId."""
    tree = ET.parse(xml_path)
    root = tree.getroot()
    members_el = root.find("members")
    if members_el is None:
        return {}
    result: dict[str, ET.Element] = {}
    for node in members_el.findall("member"):
        raw_id = (node.get("name") or "").strip()
        if raw_id:
            result[raw_id] = node
    return result


def _extract_localized_summary_and_remarks(
    node: ET.Element | None,
    doc_id: str,
    translations: dict[str, object] | None,
    *,
    block_paragraphs: bool,
) -> tuple[str, str, str, str, bool, bool]:
    """Return (summary_en, summary_zh, remarks_en, remarks_zh, peer_en, peer_zh)."""
    summary_elems = node.findall("summary") if node is not None else []
    remarks_elems = node.findall("remarks") if node is not None else []
    has_inheritdoc = node is not None and node.find("inheritdoc") is not None

    summary_en, peer_sum_en = resolve_localized_text(
        summary_elems, doc_id, "en", translations, section="summary", block_paragraphs=block_paragraphs
    )
    summary_zh, peer_sum_zh = resolve_localized_text(
        summary_elems, doc_id, "zh-CN", translations, section="summary", block_paragraphs=block_paragraphs
    )
    if has_inheritdoc and not summary_en and not summary_zh and not peer_sum_en and not peer_sum_zh:
        summary_en = "Inherited documentation."
        summary_zh = "继承自基类或接口文档。"

    remarks_en, peer_rem_en = resolve_localized_text(
        remarks_elems, doc_id, "en", translations, section="remarks", block_paragraphs=block_paragraphs
    )
    remarks_zh, peer_rem_zh = resolve_localized_text(
        remarks_elems, doc_id, "zh-CN", translations, section="remarks", block_paragraphs=block_paragraphs
    )

    return (
        summary_en,
        summary_zh,
        remarks_en,
        remarks_zh,
        peer_sum_en or peer_rem_en,
        peer_sum_zh or peer_rem_zh,
    )


def _extract_localized_member_docs(
    node: ET.Element | None,
    doc_id: str,
    translations: dict[str, object] | None,
) -> tuple[str, str, str, str, bool, bool]:
    """Return (summary_en, summary_zh, returns_en, returns_zh, peer_en, peer_zh)."""
    summary_elems = node.findall("summary") if node is not None else []
    returns_elems = node.findall("returns") if node is not None else []
    has_inheritdoc = node is not None and node.find("inheritdoc") is not None

    summary_en, peer_sum_en = resolve_localized_text(
        summary_elems, doc_id, "en", translations, section="summary", block_paragraphs=False
    )
    summary_zh, peer_sum_zh = resolve_localized_text(
        summary_elems, doc_id, "zh-CN", translations, section="summary", block_paragraphs=False
    )
    if has_inheritdoc and not summary_en and not summary_zh and not peer_sum_en and not peer_sum_zh:
        summary_en = "Inherited documentation."
        summary_zh = "继承自基类或接口文档。"

    returns_en, peer_ret_en = resolve_localized_text(
        returns_elems, doc_id, "en", translations, section="returns", block_paragraphs=False
    )
    returns_zh, peer_ret_zh = resolve_localized_text(
        returns_elems, doc_id, "zh-CN", translations, section="returns", block_paragraphs=False
    )

    return (
        summary_en,
        summary_zh,
        returns_en,
        returns_zh,
        peer_sum_en or peer_ret_en,
        peer_sum_zh or peer_ret_zh,
    )


def parse_assembly_from_metadata(
    package: PackageSource,
    assembly_metadata: dict[str, object],
    translations: dict[str, object] | None = None,
) -> AssemblyDoc:
    """Build AssemblyDoc strictly from extracted assembly metadata joined with XML docs."""
    xml_map = _load_xml_member_map(package.xml_path)
    used_anchors: set[str] = set()

    def unique_anchor(prefix: str, seed: str) -> str:
        base = f"{prefix}-{slugify(seed)}"
        candidate = base
        counter = 2
        while candidate in used_anchors:
            candidate = f"{base}-{counter}"
            counter += 1
        used_anchors.add(candidate)
        return candidate

    has_peer_en = False
    has_peer_zh = False
    namespaces: dict[str, list[TypeDoc]] = {}

    raw_types = assembly_metadata.get("types") or []
    sorted_type_entries = sorted(
        raw_types,
        key=lambda item: (
            str(item.get("docId") or "").casefold(),
            str(item.get("docId") or ""),
        ),
    )

    for type_meta in sorted_type_entries:
        doc_id = str(type_meta.get("docId") or "").strip()
        if not doc_id:
            continue
        seed = doc_id[2:] if len(doc_id) >= 2 and doc_id[1] == ":" else doc_id
        if is_compiler_generated(seed):
            continue

        ns = str(type_meta.get("namespace") or "").strip() or "(Global)"
        display_name = str(type_meta.get("displayName") or "").strip() or seed.split(".")[-1]
        type_params = [str(tp) for tp in (type_meta.get("typeParams") or []) if str(tp).strip()]
        kind = str(type_meta.get("kind") or "").strip()
        declaration = str(type_meta.get("declaration") or "").strip()

        node = xml_map.get(doc_id)
        summary_en, summary_zh, remarks_en, remarks_zh, p_en, p_zh = _extract_localized_summary_and_remarks(
            node, doc_id, translations, block_paragraphs=True
        )
        has_peer_en |= p_en
        has_peer_zh |= p_zh

        td = TypeDoc(
            raw_id=doc_id,
            namespace=ns,
            display_name=display_name,
            anchor=unique_anchor("type", seed),
            type_params=type_params,
            summary_en=summary_en,
            summary_zh=summary_zh,
            remarks_en=remarks_en,
            remarks_zh=remarks_zh,
            kind=kind,
            declaration=declaration,
        )

        for member_meta in type_meta.get("members") or []:
            m_doc_id = str(member_meta.get("docId") or "").strip()
            m_kind = str(member_meta.get("kind") or "method").strip().lower()
            if m_kind not in MEMBER_KIND_ORDER:
                m_kind = "method"
            m_sig = str(member_meta.get("signature") or "").strip()
            if not m_doc_id or not m_sig:
                continue

            m_node = xml_map.get(m_doc_id)
            m_sum_en, m_sum_zh, m_ret_en, m_ret_zh, mp_en, mp_zh = _extract_localized_member_docs(
                m_node, m_doc_id, translations
            )
            has_peer_en |= mp_en
            has_peer_zh |= mp_zh

            param_elements = (
                [
                    (
                        (p.get("name") or "").strip(),
                        render_xml_inline(p, block_paragraphs=False),
                    )
                    for p in m_node.findall("param")
                    if (p.get("name") or "").strip()
                ]
                if m_node is not None
                else []
            )

            td.members.append(
                MemberDoc(
                    raw_id=m_doc_id,
                    kind=m_kind,
                    signature=m_sig,
                    summary_en=m_sum_en,
                    summary_zh=m_sum_zh,
                    returns_en=m_ret_en,
                    returns_zh=m_ret_zh,
                    params=param_elements,
                )
            )

        td.members.sort(key=lambda m: (MEMBER_KIND_ORDER[m.kind], m.signature.casefold(), m.raw_id))
        namespaces.setdefault(td.namespace, []).append(td)

    ordered_namespaces: dict[str, list[TypeDoc]] = {}
    for ns in sorted(namespaces.keys(), key=lambda s: (s == "(Global)", s.casefold(), s)):
        ordered_namespaces[ns] = sorted(
            namespaces[ns],
            key=lambda t: (t.display_name.casefold(), t.display_name, t.raw_id),
        )

    return AssemblyDoc(
        package=package,
        namespaces=ordered_namespaces,
        has_peer_locale_docs_en=has_peer_en,
        has_peer_locale_docs_zh=has_peer_zh,
        package_description_en=resolve_package_description(package.description, package.package_id, "en", translations),
        package_description_zh=resolve_package_description(
            package.description, package.package_id, "zh-CN", translations
        ),
    )


def parse_xml_doc(
    package: PackageSource,
    assembly_metadata: dict[str, object] | None = None,
    translations: dict[str, object] | None = None,
) -> AssemblyDoc:
    """Parse an assembly using metadata + XML docs, or XML-only fallback for fixture tests."""
    if assembly_metadata is not None:
        return parse_assembly_from_metadata(package, assembly_metadata, translations=translations)

    tree = ET.parse(package.xml_path)
    root = tree.getroot()
    members_el = root.find("members")
    member_nodes = members_el.findall("member") if members_el is not None else []

    raw_types: dict[str, ET.Element] = {}
    raw_members: list[tuple[str, str, ET.Element]] = []

    for node in member_nodes:
        raw_id = (node.get("name") or "").strip()
        if len(raw_id) < 3 or raw_id[1] != ":":
            continue
        prefix, body = raw_id[0], raw_id[2:]
        if is_compiler_generated(body):
            continue
        if prefix == "T":
            raw_types[body] = node
        elif prefix in {"M", "P", "F", "E"}:
            raw_members.append((prefix, body, node))

    known_type_names = set(raw_types.keys())

    def split_namespace_and_type(type_full: str) -> tuple[str, str]:
        outermost = type_full
        probe = type_full
        while "." in probe:
            parent = probe.rsplit(".", 1)[0]
            if parent in known_type_names:
                outermost = parent
            probe = parent
        if "." in outermost:
            ns = outermost.rsplit(".", 1)[0]
            local_path = type_full[len(ns) + 1 :]
            return ns, local_path
        return "(Global)", type_full

    type_docs: dict[str, TypeDoc] = {}
    used_anchors: set[str] = set()
    has_peer_en = False
    has_peer_zh = False

    def unique_anchor(prefix: str, seed: str) -> str:
        base = f"{prefix}-{slugify(seed)}"
        candidate = base
        counter = 2
        while candidate in used_anchors:
            candidate = f"{base}-{counter}"
            counter += 1
        used_anchors.add(candidate)
        return candidate

    def ensure_type_doc(type_full: str, node: ET.Element | None = None) -> TypeDoc:
        nonlocal has_peer_en, has_peer_zh
        existing = type_docs.get(type_full)
        if existing is not None:
            return existing
        ns, local_path = split_namespace_and_type(type_full)
        doc_id = f"T:{type_full}"
        type_params: list[str] = []
        if node is not None:
            type_params = [
                (tp.get("name") or "").strip()
                for tp in node.findall("typeparam")
                if (tp.get("name") or "").strip()
            ]
        summary_en, summary_zh, remarks_en, remarks_zh, p_en, p_zh = _extract_localized_summary_and_remarks(
            node, doc_id, translations, block_paragraphs=True
        )
        has_peer_en |= p_en
        has_peer_zh |= p_zh

        display_name = format_type_display_name(local_path, type_params)
        anchor = unique_anchor("type", type_full)
        td = TypeDoc(
            raw_id=doc_id,
            namespace=ns,
            display_name=display_name,
            anchor=anchor,
            type_params=type_params,
            summary_en=summary_en,
            summary_zh=summary_zh,
            remarks_en=remarks_en,
            remarks_zh=remarks_zh,
        )
        type_docs[type_full] = td
        return td

    for type_full in sorted(raw_types.keys(), key=lambda s: (s.casefold(), s)):
        ensure_type_doc(type_full, raw_types[type_full])

    sorted_known = sorted(known_type_names, key=len, reverse=True)

    def resolve_owner(member_full_without_params: str) -> tuple[str, str]:
        for tname in sorted_known:
            if member_full_without_params.startswith(tname + "."):
                return tname, member_full_without_params[len(tname) + 1 :]
        if "." in member_full_without_params:
            return member_full_without_params.rsplit(".", 1)
        return "(Global)", member_full_without_params

    for prefix, body, node in raw_members:
        ret_type_raw = ""
        work = body
        if "~" in work:
            work, ret_type_raw = work.split("~", 1)

        raw_params_str: str | None = None
        paren_idx = work.find("(")
        if paren_idx != -1 and work.endswith(")"):
            raw_params_str = work[paren_idx + 1 : -1]
            work = work[:paren_idx]

        owner_full, member_name_raw = resolve_owner(work)
        if member_name_raw == "#cctor":
            continue

        owner_doc = ensure_type_doc(owner_full)
        method_type_params = [
            (tp.get("name") or "").strip()
            for tp in node.findall("typeparam")
            if (tp.get("name") or "").strip()
        ]
        param_elements = [
            (
                (p.get("name") or "").strip(),
                render_xml_inline(p, block_paragraphs=False),
            )
            for p in node.findall("param")
            if (p.get("name") or "").strip()
        ]
        param_names = [name for name, _ in param_elements]

        formatted_params: list[str] = []
        if raw_params_str is not None:
            raw_param_types = split_top_level(raw_params_str) if raw_params_str.strip() else []
            for idx, pt in enumerate(raw_param_types):
                t_str = format_clr_type_ref(pt, owner_doc.type_params, method_type_params)
                if len(param_names) == len(raw_param_types) and param_names[idx]:
                    formatted_params.append(f"{t_str} {param_names[idx]}")
                else:
                    formatted_params.append(t_str)

        short_owner = owner_doc.display_name.split(".")[-1].split("<")[0]
        if prefix == "M":
            if member_name_raw == "#ctor":
                kind = "constructor"
                sig = f"{short_owner}({', '.join(formatted_params)})"
            else:
                kind = "method"
                clean_member = member_name_raw.split("#")[-1] if "#" in member_name_raw else member_name_raw
                m_gen = re.search(r"``(\d+)$", clean_member)
                if m_gen:
                    arity = int(m_gen.group(1))
                    gen_list = _make_generic_placeholder_list(arity, method_type_params)
                    clean_member = f"{clean_member[:m_gen.start()]}<{gen_list}>"
                elif clean_member in OPERATOR_NAMES:
                    op_label = OPERATOR_NAMES[clean_member]
                    if ret_type_raw and clean_member in {"op_Implicit", "op_Explicit"}:
                        ret_fmt = format_clr_type_ref(ret_type_raw, owner_doc.type_params, method_type_params)
                        clean_member = f"{op_label} {ret_fmt}"
                    else:
                        clean_member = op_label
                sig = f"{clean_member}({', '.join(formatted_params)})"
        elif prefix == "P":
            kind = "property"
            clean_prop = member_name_raw.split("#")[-1] if "#" in member_name_raw else member_name_raw
            if raw_params_str is not None:
                sig = f"this[{', '.join(formatted_params)}]"
            else:
                sig = clean_prop
        elif prefix == "E":
            kind = "event"
            sig = member_name_raw.split("#")[-1] if "#" in member_name_raw else member_name_raw
        else:
            kind = "field"
            sig = member_name_raw

        doc_id = f"{prefix}:{body}"
        m_summary_en, m_summary_zh, m_returns_en, m_returns_zh, mp_en, mp_zh = _extract_localized_member_docs(
            node, doc_id, translations
        )
        has_peer_en |= mp_en
        has_peer_zh |= mp_zh

        owner_doc.members.append(
            MemberDoc(
                raw_id=doc_id,
                kind=kind,
                signature=sig,
                summary_en=m_summary_en,
                summary_zh=m_summary_zh,
                returns_en=m_returns_en,
                returns_zh=m_returns_zh,
                params=param_elements,
            )
        )

    namespaces: dict[str, list[TypeDoc]] = {}
    for td in type_docs.values():
        td.members.sort(key=lambda m: (MEMBER_KIND_ORDER[m.kind], m.signature.casefold(), m.raw_id))
        namespaces.setdefault(td.namespace, []).append(td)

    ordered_namespaces: dict[str, list[TypeDoc]] = {}
    for ns in sorted(namespaces.keys(), key=lambda s: (s == "(Global)", s.casefold(), s)):
        ordered_namespaces[ns] = sorted(
            namespaces[ns],
            key=lambda t: (t.display_name.casefold(), t.display_name, t.raw_id),
        )

    return AssemblyDoc(
        package=package,
        namespaces=ordered_namespaces,
        has_peer_locale_docs_en=has_peer_en,
        has_peer_locale_docs_zh=has_peer_zh,
        package_description_en=resolve_package_description(package.description, package.package_id, "en", translations),
        package_description_zh=resolve_package_description(
            package.description, package.package_id, "zh-CN", translations
        ),
    )


def render_package_markdown(doc: AssemblyDoc, locale: str) -> str:
    """Render a deterministic, Vue-safe, locale-pure VitePress Markdown page for one package."""
    is_zh = locale == "zh-CN"
    pkg = doc.package
    title = f"{pkg.assembly_name} API 参考" if is_zh else f"{pkg.assembly_name} API Reference"
    desc = (
        f"{pkg.package_id} 的自动生成 XML API 参考文档。"
        if is_zh
        else f"Auto-generated XML API reference for {pkg.package_id}."
    )

    lines: list[str] = [
        "---",
        f"title: {json.dumps(title, ensure_ascii=False)}",
        f"description: {json.dumps(desc, ensure_ascii=False)}",
        "packages:",
        f"  - {json.dumps(pkg.package_id, ensure_ascii=False)}",
        'doc_type: "reference"',
        "generated: true",
        "---",
        "",
        f"# {pkg.assembly_name} API 参考 {{#overview}}" if is_zh else f"# {pkg.assembly_name} {{#overview}}",
        "",
    ]

    pkg_desc = doc.package_description_zh if is_zh else doc.package_description_en
    if pkg_desc:
        lines.append(pkg_desc)
        lines.append("")

    total_types = sum(len(ts) for ts in doc.namespaces.values())
    tfm_display = pkg.target_frameworks or pkg.tfm or "net10.0"

    if is_zh:
        lines.extend(
            [
                "| 属性 | 值 |",
                "| --- | --- |",
                f"| NuGet 包 | {format_inline_code(pkg.package_id)} |",
                f"| 程序集 | {format_inline_code(pkg.assembly_name)} |",
                f"| 目标框架 | {format_inline_code(tfm_display)} |",
                f"| 命名空间数 | {len(doc.namespaces)} |",
                f"| 已记录类型数 | {total_types} |",
                "",
            ]
        )
    else:
        lines.extend(
            [
                "| Property | Value |",
                "| --- | --- |",
                f"| NuGet Package | {format_inline_code(pkg.package_id)} |",
                f"| Assembly | {format_inline_code(pkg.assembly_name)} |",
                f"| Target Frameworks | {format_inline_code(tfm_display)} |",
                f"| Namespaces | {len(doc.namespaces)} |",
                f"| Documented Types | {total_types} |",
                "",
            ]
        )

    has_peer_locale_docs = doc.has_peer_locale_docs_zh if is_zh else doc.has_peer_locale_docs_en
    if has_peer_locale_docs:
        if is_zh:
            lines.extend(
                [
                    "::: info 源码 XML 注释语言说明",
                    f"该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/{pkg.slug})或 IDE IntelliSense。",
                    ":::",
                    "",
                ]
            )
        else:
            lines.extend(
                [
                    "::: info Source XML documentation language",
                    f"Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/{pkg.slug}) or IDE IntelliSense for those XML notes.",
                    ":::",
                    "",
                ]
            )

    if not doc.namespaces:
        lines.append("此程序集暂无已记录的公开类型。" if is_zh else "No documented public types were found in this assembly.")
        lines.append("")
        return "\n".join(lines)

    # Pre-compute unique namespace anchors identically across locales
    ns_anchors: dict[str, str] = {}
    used_ns_anchors: set[str] = set()
    for ns in doc.namespaces:
        base = f"ns-{slugify(ns)}"
        cand = base
        idx = 2
        while cand in used_ns_anchors:
            cand = f"{base}-{idx}"
            idx += 1
        used_ns_anchors.add(cand)
        ns_anchors[ns] = cand

    lines.append("## 命名空间索引 {#namespaces}" if is_zh else "## Namespaces {#namespaces}")
    lines.append("")
    if is_zh:
        lines.append("| 命名空间 | 类型数 |")
        lines.append("| --- | --- |")
    else:
        lines.append("| Namespace | Types |")
        lines.append("| --- | --- |")
    for ns, types in doc.namespaces.items():
        lines.append(f"| [{format_inline_code(ns)}](#{ns_anchors[ns]}) | {len(types)} |")
    lines.append("")

    for ns, types in doc.namespaces.items():
        lines.append(f"## {format_inline_code(ns)} {{#{ns_anchors[ns]}}}")
        lines.append("")
        for td in types:
            kind_en, kind_zh = TYPE_KIND_LABELS[td.inferred_kind]
            kind_label = kind_zh if is_zh else kind_en
            lines.append(f"### {format_inline_code(td.display_name)} {{#{td.anchor}}}")
            lines.append("")

            if td.declaration:
                lines.append(format_inline_code(td.declaration))
                lines.append("")

            summary = td.summary_zh if is_zh else td.summary_en
            if summary:
                for para in summary.split("\n\n"):
                    bounded = truncate_markdown_safely(para.strip(), 1200)
                    if bounded:
                        lines.append(bounded)
                        lines.append("")
            elif not td.declaration:
                lines.append(f"*{kind_label}*")
                lines.append("")

            remarks = td.remarks_zh if is_zh else td.remarks_en
            if remarks:
                for para in remarks.split("\n\n"):
                    bounded = truncate_markdown_safely(para.strip(), 1200)
                    if bounded:
                        lines.append(f"> {bounded}")
                lines.append("")

            if td.members:
                if is_zh:
                    lines.append("| 类别 | 成员 | 说明 |")
                    lines.append("| --- | --- | --- |")
                else:
                    lines.append("| Kind | Member | Summary |")
                    lines.append("| --- | --- | --- |")

                for member in td.members:
                    m_kind_en, m_kind_zh = MEMBER_KIND_LABELS[member.kind]
                    m_kind = m_kind_zh if is_zh else m_kind_en
                    m_sig = format_inline_code(member.signature).replace("|", r"\|")
                    m_desc = member.summary_zh if is_zh else member.summary_en
                    ret = member.returns_zh if is_zh else member.returns_en
                    if ret:
                        ret_prefix = "返回：" if is_zh else "Returns: "
                        m_desc = f"{m_desc} {ret_prefix}{ret}".strip() if m_desc else f"{ret_prefix}{ret}"
                    m_desc_cell = escape_table_cell(m_desc) if m_desc else "—"
                    lines.append(f"| {m_kind} | {m_sig} | {m_desc_cell} |")
                lines.append("")

    return "\n".join(lines).rstrip() + "\n"


def render_nav_manifest(packages: list[PackageSource]) -> str:
    """Render deterministic `docs/.vitepress/api-reference-nav.mts`."""
    lines = [
        "// Copyright (c) 2025-2026 GeWuYou",
        "// SPDX-License-Identifier: Apache-2.0",
        "// Auto-generated by scripts/generate-api-docs.py. Do not edit by hand.",
        "",
        "import type { DocItem } from './navigation.mts'",
        "",
    ]
    if not packages:
        lines.append("export const GENERATED_API_ITEMS: readonly DocItem[] = []")
        lines.append("")
        return "\n".join(lines)

    lines.append("export const GENERATED_API_ITEMS: readonly DocItem[] = [")
    for pkg in packages:
        route = f"api-reference/packages/{pkg.slug}"
        label = pkg.assembly_name
        lines.append(
            f"  [{json.dumps(label, ensure_ascii=False)}, {json.dumps(label, ensure_ascii=False)}, {json.dumps(route, ensure_ascii=False)}],"
        )
    lines.append("]")
    lines.append("")
    return "\n".join(lines)


def _csproj_prop(root: ET.Element, name: str) -> str:
    for group in root:
        if group.tag.split("}")[-1] != "PropertyGroup":
            continue
        for child in group:
            if child.tag.split("}")[-1] == name and child.text and child.text.strip():
                return child.text.strip()
    return ""


def discover_eligible_projects(repo_root: Path) -> list[ProjectSpec]:
    """Return every packable library `.csproj` eligible for API reference generation."""
    candidates: list[Path] = []
    root_csproj = repo_root / "GFramework.csproj"
    if root_csproj.is_file():
        candidates.append(root_csproj)
    for csproj in sorted(repo_root.glob("GFramework.*/*.csproj")):
        if csproj.is_file():
            candidates.append(csproj)

    eligible: list[ProjectSpec] = []
    for csproj in candidates:
        try:
            xml_root = ET.fromstring(csproj.read_text(encoding="utf-8-sig"))
        except ET.ParseError:
            continue

        if _csproj_prop(xml_root, "IsPackable").lower() == "false":
            continue
        if _csproj_prop(xml_root, "IncludeBuildOutput").lower() == "false":
            continue
        if _csproj_prop(xml_root, "GenerateDocumentationFile").lower() == "false":
            continue

        proj_name = csproj.stem
        assembly_name = _csproj_prop(xml_root, "AssemblyName") or proj_name
        raw_pkg_id = _csproj_prop(xml_root, "PackageId") or assembly_name
        package_id = (
            raw_pkg_id.replace("$(AssemblyName)", assembly_name)
            .replace("$(MSBuildProjectName)", proj_name)
        )
        tfms = _csproj_prop(xml_root, "TargetFrameworks") or _csproj_prop(xml_root, "TargetFramework")
        description = _csproj_prop(xml_root, "Description")

        eligible.append(
            ProjectSpec(
                csproj_rel=csproj.relative_to(repo_root).as_posix(),
                csproj_path=csproj,
                package_id=package_id,
                assembly_name=assembly_name,
                slug=slugify(assembly_name),
                target_frameworks=tfms,
                description=description,
            )
        )

    eligible.sort(key=lambda p: (p.package_id.casefold(), p.package_id))
    return eligible


def discover_all_packable_package_ids(repo_root: Path) -> set[str]:
    """Return every packable NuGet PackageId in `repo_root` (including meta-packages, analyzers, and generators)."""
    candidates: list[Path] = []
    root_csproj = repo_root / "GFramework.csproj"
    if root_csproj.is_file():
        candidates.append(root_csproj)
    for csproj in sorted(repo_root.glob("GFramework.*/*.csproj")):
        if csproj.is_file():
            candidates.append(csproj)

    package_ids: set[str] = set()
    for csproj in candidates:
        try:
            xml_root = ET.fromstring(csproj.read_text(encoding="utf-8-sig"))
        except ET.ParseError:
            continue
        if _csproj_prop(xml_root, "IsPackable").lower() == "false":
            continue
        proj_name = csproj.stem
        assembly_name = _csproj_prop(xml_root, "AssemblyName") or proj_name
        raw_pkg_id = _csproj_prop(xml_root, "PackageId") or assembly_name
        package_id = (
            raw_pkg_id.replace("$(AssemblyName)", assembly_name)
            .replace("$(MSBuildProjectName)", proj_name)
        )
        package_ids.add(package_id)
    return package_ids


def _parse_skill_frontmatter(skill_md: Path) -> tuple[dict[str, str], str | None]:
    """Parse simple YAML frontmatter (`name`, `description`) from a `SKILL.md` file."""
    text = skill_md.read_text(encoding="utf-8").replace("\r\n", "\n")
    if not text.startswith("---\n"):
        return {}, "missing YAML frontmatter opening '---'"
    end_idx = text.find("\n---\n", 4)
    if end_idx == -1:
        return {}, "unterminated YAML frontmatter (missing closing '---')"
    fields: dict[str, str] = {}
    for raw_line in text[4:end_idx].splitlines():
        line = raw_line.strip()
        if not line or line.startswith("#") or ":" not in line:
            continue
        key, value = line.split(":", 1)
        fields[key.strip()] = value.strip().strip('"').strip("'")
    return fields, None


def validate_ai_assets(
    repo_root: Path,
    packages: list[PackageSource],
    metadata_payload: dict[str, object] | None,
    *,
    targeted_mode: bool = False,
) -> list[str]:
    """Validate `ai/capability-map.json` and `ai/skills/gframework-*/SKILL.md` against compiled metadata."""
    ai_dir = repo_root / "ai"
    if not ai_dir.is_dir():
        return []

    issues: list[str] = []
    cap_path = ai_dir / "capability-map.json"
    skills_dir = ai_dir / "skills"

    # 1. Validate ai/skills/gframework-*/SKILL.md
    discovered_skills: set[str] = set()
    if not skills_dir.is_dir():
        issues.append("AI_ASSET: missing ai/skills directory")
    else:
        skill_dirs = sorted(
            p for p in skills_dir.iterdir()
            if p.is_dir() and p.name.startswith("gframework-")
        )
        if not skill_dirs:
            issues.append("AI_ASSET: ai/skills contains no gframework-* skill directories")
        for sdir in skill_dirs:
            discovered_skills.add(sdir.name)
            skill_md = sdir / "SKILL.md"
            if not skill_md.is_file():
                issues.append(f"AI_ASSET: missing {skill_md.relative_to(repo_root).as_posix()}")
                continue
            fields, fm_err = _parse_skill_frontmatter(skill_md)
            if fm_err:
                issues.append(f"AI_ASSET: {skill_md.relative_to(repo_root).as_posix()} ({fm_err})")
                continue
            if fields.get("name") != sdir.name:
                issues.append(
                    f"AI_ASSET: {skill_md.relative_to(repo_root).as_posix()} frontmatter name "
                    f"{fields.get('name')!r} does not match directory {sdir.name!r}"
                )
            if not fields.get("description"):
                issues.append(
                    f"AI_ASSET: {skill_md.relative_to(repo_root).as_posix()} missing non-empty description"
                )

    # 2. Validate ai/capability-map.json structure, packageId, skill refs, and entryTypes FQNs
    if not cap_path.is_file():
        issues.append("AI_ASSET: missing ai/capability-map.json")
        return issues

    try:
        cap_data = json.loads(cap_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        issues.append(f"AI_ASSET: invalid JSON in ai/capability-map.json ({exc})")
        return issues

    if not isinstance(cap_data, dict):
        issues.append("AI_ASSET: ai/capability-map.json root must be a JSON object")
        return issues
    if cap_data.get("schemaVersion") != 1:
        issues.append(f"AI_ASSET: ai/capability-map.json schemaVersion must be 1, got {cap_data.get('schemaVersion')!r}")
    capabilities = cap_data.get("capabilities")
    if not isinstance(capabilities, list) or not capabilities:
        issues.append("AI_ASSET: ai/capability-map.json must declare a non-empty 'capabilities' list")
        return issues

    packable_ids = discover_all_packable_package_ids(repo_root)
    by_dll: dict[str, dict[str, object]] = {}
    by_name: dict[str, dict[str, object]] = {}
    if metadata_payload is not None:
        by_dll, by_name = index_metadata_payload(metadata_payload)

    types_by_pkg: dict[str, set[str]] = {}
    all_extracted_types: set[str] = set()

    def _collect_type_names(asm_meta: dict[str, object]) -> set[str]:
        names: set[str] = set()
        for tmeta in asm_meta.get("types") or []:
            if not isinstance(tmeta, dict):
                continue
            doc_id = str(tmeta.get("docId") or "").strip()
            seed = doc_id[2:] if len(doc_id) >= 2 and doc_id[1] == ":" else doc_id
            if seed:
                names.add(seed)
            ns = str(tmeta.get("namespace") or "").strip()
            disp = str(tmeta.get("displayName") or "").strip()
            if ns and disp:
                names.add(f"{ns}.{disp}")
            elif disp:
                names.add(disp)
        return names

    for pkg in packages:
        asm_meta = lookup_package_metadata(pkg, by_dll, by_name) if metadata_payload is not None else None
        if asm_meta is None:
            continue
        names = _collect_type_names(asm_meta)
        types_by_pkg[pkg.package_id] = names
        all_extracted_types.update(names)

    # Also index any additional assemblies present in metadata_payload so targeted runs
    # (with filtered or empty `packages`) still validate entryTypes for all available metadata.
    if metadata_payload is not None:
        eligible_by_asm = {spec.assembly_name: spec.package_id for spec in discover_eligible_projects(repo_root)}
        for asm_name, asm_meta in by_name.items():
            pkg_id = eligible_by_asm.get(asm_name)
            if not pkg_id or pkg_id in types_by_pkg:
                continue
            names = _collect_type_names(asm_meta)
            types_by_pkg[pkg_id] = names
            all_extracted_types.update(names)

    seen_ids: set[str] = set()
    for idx, entry in enumerate(capabilities):
        if not isinstance(entry, dict):
            issues.append(f"AI_ASSET: capability[{idx}] must be an object")
            continue
        cap_id = str(entry.get("id") or "").strip()
        if not cap_id:
            issues.append(f"AI_ASSET: capability[{idx}] missing non-empty 'id'")
            continue
        if cap_id in seen_ids:
            issues.append(f"AI_ASSET: duplicate capability id '{cap_id}'")
        seen_ids.add(cap_id)

        pkg_id = str(entry.get("packageId") or "").strip()
        if not pkg_id:
            issues.append(f"AI_ASSET: capability '{cap_id}' missing 'packageId'")
        elif packable_ids and pkg_id not in packable_ids:
            issues.append(f"AI_ASSET: capability '{cap_id}' references unknown packable packageId '{pkg_id}'")

        skill_ref = str(entry.get("skill") or "").strip()
        if skill_ref and skill_ref not in discovered_skills:
            issues.append(f"AI_ASSET: capability '{cap_id}' references unknown skill '{skill_ref}'")

        entry_types = entry.get("entryTypes")
        if not isinstance(entry_types, list):
            issues.append(f"AI_ASSET: capability '{cap_id}' must declare 'entryTypes' array")
            continue

        if pkg_id in types_by_pkg:
            known_types = types_by_pkg[pkg_id]
            for fqn in entry_types:
                fqn_str = str(fqn).strip()
                if not fqn_str or fqn_str not in known_types:
                    issues.append(
                        f"AI_ASSET: capability '{cap_id}' entryType '{fqn_str}' not found in compiled metadata for '{pkg_id}'"
                    )
        elif not targeted_mode and entry_types and all_extracted_types:
            # Meta-packages (e.g. GeWuYou.GFramework / GeWuYou.GFramework.Godot.All) aggregate child assemblies
            for fqn in entry_types:
                fqn_str = str(fqn).strip()
                if not fqn_str or fqn_str not in all_extracted_types:
                    issues.append(
                        f"AI_ASSET: capability '{cap_id}' entryType '{fqn_str}' not found in any compiled library metadata"
                    )

    # 3. Validate optional generatedSymbols metadata (package IDs, bundledIn packages, skill refs, unique names)
    generated_symbols = cap_data.get("generatedSymbols")
    if generated_symbols is not None:
        if not isinstance(generated_symbols, list):
            issues.append("AI_ASSET: ai/capability-map.json 'generatedSymbols' must be a list when present")
        else:
            seen_gen_names: set[str] = set()
            for idx, sym in enumerate(generated_symbols):
                if not isinstance(sym, dict):
                    issues.append(f"AI_ASSET: generatedSymbols[{idx}] must be an object")
                    continue
                sym_name = str(sym.get("name") or "").strip()
                if not sym_name:
                    issues.append(f"AI_ASSET: generatedSymbols[{idx}] missing non-empty 'name'")
                    continue
                if sym_name in seen_gen_names:
                    issues.append(f"AI_ASSET: duplicate generatedSymbols name '{sym_name}'")
                seen_gen_names.add(sym_name)

                sym_pkg = str(sym.get("packageId") or "").strip()
                if not sym_pkg:
                    issues.append(f"AI_ASSET: generatedSymbols '{sym_name}' missing 'packageId'")
                elif packable_ids and sym_pkg not in packable_ids:
                    issues.append(
                        f"AI_ASSET: generatedSymbols '{sym_name}' references unknown packable packageId '{sym_pkg}'"
                    )

                bundled_in = sym.get("bundledIn") or []
                if not isinstance(bundled_in, list):
                    issues.append(f"AI_ASSET: generatedSymbols '{sym_name}' 'bundledIn' must be a list")
                else:
                    for b_pkg in bundled_in:
                        b_str = str(b_pkg).strip()
                        if packable_ids and b_str and b_str not in packable_ids:
                            issues.append(
                                f"AI_ASSET: generatedSymbols '{sym_name}' bundledIn references unknown packable packageId '{b_str}'"
                            )

                sym_skill = str(sym.get("skill") or "").strip()
                if sym_skill and sym_skill not in discovered_skills:
                    issues.append(
                        f"AI_ASSET: generatedSymbols '{sym_name}' references unknown skill '{sym_skill}'"
                    )

    return issues


def resolve_project_artifacts(spec: ProjectSpec) -> PackageSource | None:
    """Resolve compiled Release `.dll` and `.xml` in the same highest-priority TFM directory."""
    release_dir = spec.csproj_path.parent / "bin" / "Release"
    if not release_dir.is_dir():
        return None

    candidates: list[tuple[tuple[int, str], str, Path, Path]] = []
    for tfm_dir in release_dir.iterdir():
        if not tfm_dir.is_dir():
            continue
        dll_file = tfm_dir / f"{spec.assembly_name}.dll"
        xml_file = tfm_dir / f"{spec.assembly_name}.xml"
        if dll_file.is_file() and xml_file.is_file():
            candidates.append((tfm_rank(tfm_dir.name), tfm_dir.name, dll_file, xml_file))

    if not candidates:
        return None

    candidates.sort(key=lambda item: item[0], reverse=True)
    _, best_tfm, best_dll, best_xml = candidates[0]

    return PackageSource(
        package_id=spec.package_id,
        assembly_name=spec.assembly_name,
        slug=spec.slug,
        xml_path=best_xml,
        tfm=best_tfm,
        target_frameworks=spec.target_frameworks or best_tfm,
        description=spec.description,
        dll_path=best_dll,
        csproj_rel=spec.csproj_rel,
    )


def resolve_repo_packages(eligible: list[ProjectSpec]) -> tuple[list[PackageSource], list[ProjectSpec]]:
    """Resolve compiled Release artifacts for every eligible project, returning (resolved, missing)."""
    resolved: list[PackageSource] = []
    missing: list[ProjectSpec] = []
    for spec in eligible:
        pkg = resolve_project_artifacts(spec)
        if pkg is None:
            missing.append(spec)
        else:
            resolved.append(pkg)
    resolved.sort(key=lambda p: (p.package_id.casefold(), p.package_id))
    return resolved, missing


def discover_from_repo(repo_root: Path) -> list[PackageSource]:
    """Discover packable library projects in `repo_root` with compiled Release `.dll` and `.xml`."""
    eligible = discover_eligible_projects(repo_root)
    resolved, _ = resolve_repo_packages(eligible)
    return resolved


def discover_from_xml_dir(xml_dir: Path) -> list[PackageSource]:
    """Discover XML documentation files directly from a directory (for tests/fixtures)."""
    if not xml_dir.is_dir():
        return []
    packages: list[PackageSource] = []
    for xml_file in sorted(xml_dir.rglob("*.xml")):
        if not xml_file.is_file():
            continue
        try:
            root = ET.parse(xml_file).getroot()
        except ET.ParseError:
            continue
        if root.tag != "doc":
            continue
        assembly_name = (root.findtext("assembly/name") or xml_file.stem).strip()
        package_id = f"GeWuYou.{assembly_name}" if assembly_name.startswith("GFramework") else assembly_name
        dll_candidate = xml_file.with_suffix(".dll")
        packages.append(
            PackageSource(
                package_id=package_id,
                assembly_name=assembly_name,
                slug=slugify(assembly_name),
                xml_path=xml_file,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="",
                dll_path=dll_candidate if dll_candidate.is_file() else None,
            )
        )
    packages.sort(key=lambda p: (p.package_id.casefold(), p.package_id))
    return packages


def index_metadata_payload(payload: dict[str, object]) -> tuple[dict[str, dict[str, object]], dict[str, dict[str, object]]]:
    """Index extracted assembly metadata by resolved dllPath and assemblyName."""
    by_dll: dict[str, dict[str, object]] = {}
    by_name: dict[str, dict[str, object]] = {}
    assemblies = payload.get("assemblies")
    if not isinstance(assemblies, list):
        raise ValueError("Metadata JSON must contain an 'assemblies' array.")
    for item in assemblies:
        if not isinstance(item, dict):
            continue
        raw_dll = str(item.get("dllPath") or "").strip()
        if raw_dll:
            by_dll[raw_dll] = item
            try:
                by_dll[str(Path(raw_dll).resolve())] = item
            except OSError:
                pass
        asm_name = str(item.get("assemblyName") or "").strip()
        if asm_name:
            by_name[asm_name] = item
    return by_dll, by_name


def lookup_package_metadata(
    pkg: PackageSource,
    by_dll: dict[str, dict[str, object]],
    by_name: dict[str, dict[str, object]],
) -> dict[str, object] | None:
    """Look up extracted assembly metadata for `pkg` by dllPath first, then assemblyName."""
    if pkg.dll_path is not None:
        resolved_key = str(pkg.dll_path.resolve())
        if resolved_key in by_dll:
            return by_dll[resolved_key]
        raw_key = str(pkg.dll_path)
        if raw_key in by_dll:
            return by_dll[raw_key]
    return by_name.get(pkg.assembly_name)


def load_metadata_file(metadata_json_path: Path) -> dict[str, object]:
    """Load pre-extracted metadata JSON from disk."""
    data = json.loads(metadata_json_path.read_text(encoding="utf-8"))
    if not isinstance(data, dict) or not isinstance(data.get("assemblies"), list):
        raise ValueError(f"Invalid metadata JSON in {metadata_json_path}: expected object with 'assemblies' list.")
    return data


def _extractor_dll_is_stale(repo_root: Path, extractor_dir: Path, extractor_dll: Path) -> bool:
    """Return True when the ApiDocExtractor DLL is missing or older than any extractor source/build input."""
    if not extractor_dll.is_file():
        return True
    try:
        dll_mtime = extractor_dll.stat().st_mtime
    except OSError:
        return True

    # Check shared repo build files that affect extractor compilation.
    for shared_name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json"):
        shared_file = repo_root / shared_name
        if shared_file.is_file():
            try:
                if shared_file.stat().st_mtime > dll_mtime:
                    return True
            except OSError:
                return True

    # Check all source/project files inside GFramework.Tools.ApiDocExtractor (excluding bin/obj).
    for path in extractor_dir.rglob("*"):
        if not path.is_file():
            continue
        rel_parts = path.relative_to(extractor_dir).parts
        if any(part in {"bin", "obj"} for part in rel_parts):
            continue
        if path.suffix.lower() in {".cs", ".csproj", ".props", ".targets", ".json"}:
            try:
                if path.stat().st_mtime > dll_mtime:
                    return True
            except OSError:
                return True
    return False


def extract_metadata_via_tool(repo_root: Path, dll_paths: list[Path]) -> dict[str, object]:
    """Invoke `GFramework.Tools.ApiDocExtractor` on Release DLLs and return parsed JSON."""
    extractor_dir = repo_root / "GFramework.Tools.ApiDocExtractor"
    extractor_csproj = extractor_dir / "GFramework.Tools.ApiDocExtractor.csproj"
    extractor_dll = extractor_dir / "bin" / "Release" / "net10.0" / "GFramework.Tools.ApiDocExtractor.dll"

    if _extractor_dll_is_stale(repo_root, extractor_dir, extractor_dll):
        if not extractor_csproj.is_file():
            raise RuntimeError(
                f"API metadata extractor project not found at {extractor_csproj}. "
                "Provide --metadata-json or ensure GFramework.Tools.ApiDocExtractor exists."
            )
        build_proc = subprocess.run(
            ["dotnet", "build", str(extractor_csproj), "-c", "Release", "-v", "quiet", "--nologo"],
            cwd=repo_root,
            capture_output=True,
            text=True,
            check=False,
        )
        if build_proc.returncode != 0 or not extractor_dll.is_file():
            details = (build_proc.stderr or build_proc.stdout).strip()
            raise RuntimeError(f"Failed to build GFramework.Tools.ApiDocExtractor:\n{details}")

    run_proc = subprocess.run(
        ["dotnet", str(extractor_dll), *[str(p) for p in dll_paths]],
        cwd=repo_root,
        capture_output=True,
        text=True,
        check=False,
    )
    if run_proc.returncode != 0:
        details = (run_proc.stderr or run_proc.stdout).strip()
        raise RuntimeError(f"GFramework.Tools.ApiDocExtractor failed (exit {run_proc.returncode}):\n{details}")

    try:
        payload = json.loads(run_proc.stdout)
    except json.JSONDecodeError as exc:
        raise RuntimeError(f"Invalid JSON returned by GFramework.Tools.ApiDocExtractor: {exc}") from exc

    if not isinstance(payload, dict) or not isinstance(payload.get("assemblies"), list):
        raise RuntimeError("GFramework.Tools.ApiDocExtractor JSON output missing 'assemblies' array.")
    return payload


def build_expected_outputs(
    packages: list[PackageSource],
    *,
    metadata_payload: dict[str, object] | None = None,
    docs_dir: Path | None = None,
    include_nav: bool = True,
) -> dict[str, str]:
    """Compute expected output files keyed by docs-relative POSIX paths."""
    by_dll: dict[str, dict[str, object]] = {}
    by_name: dict[str, dict[str, object]] = {}
    if metadata_payload is not None:
        by_dll, by_name = index_metadata_payload(metadata_payload)

    expected: dict[str, str] = {}
    for pkg in packages:
        asm_meta: dict[str, object] | None = None
        if metadata_payload is not None:
            asm_meta = lookup_package_metadata(pkg, by_dll, by_name)
            if asm_meta is None:
                raise RuntimeError(
                    f"Assembly metadata not found in metadata JSON for {pkg.assembly_name} ({pkg.dll_path or pkg.xml_path})."
                )
        translations = load_translations(docs_dir, pkg.slug)
        parsed = parse_xml_doc(pkg, assembly_metadata=asm_meta, translations=translations)
        expected[f"api-reference/packages/{pkg.slug}.md"] = render_package_markdown(parsed, "en")
        expected[f"zh-CN/api-reference/packages/{pkg.slug}.md"] = render_package_markdown(parsed, "zh-CN")
    if include_nav:
        expected[".vitepress/api-reference-nav.mts"] = render_nav_manifest(packages)
    return expected


def check_outputs(
    docs_dir: Path,
    expected: dict[str, str],
    *,
    check_orphans: bool = True,
    verify_nav_routes_for: list[PackageSource] | None = None,
) -> list[str]:
    """Compare expected generated outputs against checked-in files and report drift."""
    issues: list[str] = []

    for rel_path, content in sorted(expected.items()):
        abs_path = docs_dir / rel_path
        if not abs_path.is_file():
            issues.append(f"MISSING: docs/{rel_path}")
            continue
        actual = abs_path.read_text(encoding="utf-8").replace("\r\n", "\n")
        if actual != content:
            diff_lines = list(
                difflib.unified_diff(
                    actual.splitlines(),
                    content.splitlines(),
                    fromfile=f"a/docs/{rel_path}",
                    tofile=f"b/docs/{rel_path}",
                    n=2,
                )
            )
            snippet = "\n    ".join(diff_lines[:16])
            issues.append(f"STALE: docs/{rel_path}\n    {snippet}")

    if verify_nav_routes_for:
        nav_path = docs_dir / ".vitepress" / "api-reference-nav.mts"
        if not nav_path.is_file():
            issues.append("MISSING: docs/.vitepress/api-reference-nav.mts")
        else:
            nav_text = nav_path.read_text(encoding="utf-8")
            for pkg in verify_nav_routes_for:
                route = f"api-reference/packages/{pkg.slug}"
                if route not in nav_text:
                    issues.append(
                        f"STALE: docs/.vitepress/api-reference-nav.mts (missing route {route})"
                    )

    if check_orphans:
        for pkg_dir_rel in ("api-reference/packages", "zh-CN/api-reference/packages"):
            pkg_dir = docs_dir / pkg_dir_rel
            if not pkg_dir.is_dir():
                continue
            for existing in sorted(pkg_dir.glob("*.md")):
                rel = f"{pkg_dir_rel}/{existing.name}"
                if rel not in expected:
                    issues.append(f"ORPHAN: docs/{rel}")

    return issues


def write_outputs(docs_dir: Path, expected: dict[str, str]) -> tuple[int, int]:
    """Write all generated files and remove orphaned package markdown files."""
    written = 0
    removed = 0

    for rel_path, content in sorted(expected.items()):
        abs_path = docs_dir / rel_path
        abs_path.parent.mkdir(parents=True, exist_ok=True)
        abs_path.write_text(content, encoding="utf-8", newline="\n")
        written += 1

    for pkg_dir_rel in ("api-reference/packages", "zh-CN/api-reference/packages"):
        pkg_dir = docs_dir / pkg_dir_rel
        if not pkg_dir.is_dir():
            continue
        for existing in sorted(pkg_dir.glob("*.md")):
            rel = f"{pkg_dir_rel}/{existing.name}"
            if rel not in expected:
                existing.unlink()
                removed += 1

    return written, removed


def _normalize_csproj_rel(raw: str) -> str:
    norm = raw.strip().replace("\\", "/")
    while norm.startswith("./"):
        norm = norm[2:]
    return norm


def _format_missing_projects_error(missing: list[ProjectSpec], *, targeted: bool) -> str:
    scope = "affected API library project(s)" if targeted else "eligible API library project(s)"
    lines = [
        f"Error: Missing compiled Release .dll/.xml artifacts for {len(missing)} {scope}:",
    ]
    for spec in missing:
        lines.append(f"  - {spec.csproj_rel} ({spec.package_id})")
    if targeted:
        lines.append(
            "Build every affected project in Release configuration (or run `dotnet build GFramework.sln -c Release`) before verifying API docs."
        )
    else:
        lines.append(
            "Refusing to write or delete generated API docs from a partial build. "
            "Run `dotnet build GFramework.sln -c Release` first to compile all eligible projects."
        )
    return "\n".join(lines)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--root",
        type=Path,
        default=REPO_ROOT,
        help="Repository root containing GFramework.* projects (default: repo root).",
    )
    parser.add_argument(
        "--xml-dir",
        type=Path,
        default=None,
        help="Optional directory of XML documentation files (overrides project discovery).",
    )
    parser.add_argument(
        "--docs-dir",
        type=Path,
        default=None,
        help="Target docs directory (default: <root>/docs).",
    )
    parser.add_argument(
        "--metadata-json",
        type=Path,
        default=None,
        help="Optional pre-extracted metadata JSON from GFramework.Tools.ApiDocExtractor.",
    )
    parser.add_argument(
        "--impact-file",
        type=Path,
        default=None,
        help="Optional ci_impact.py JSON plan for targeted --check verification.",
    )
    parser.add_argument(
        "--projects",
        nargs="+",
        default=None,
        help="Optional repository-relative .csproj paths for targeted --check verification.",
    )
    parser.add_argument(
        "--check",
        action="store_true",
        help="Verify checked-in generated API docs match compiled artifacts without writing.",
    )
    args = parser.parse_args(argv)

    if (args.projects or args.impact_file is not None) and not args.check:
        print(
            "Error: --projects and --impact-file are only supported with --check. "
            "Write mode requires a full build of every eligible project to avoid partial writes or orphan deletions.",
            file=sys.stderr,
        )
        return 1

    if args.xml_dir is not None and (args.projects or args.impact_file is not None):
        print(
            "Error: --projects and --impact-file cannot be combined with --xml-dir.",
            file=sys.stderr,
        )
        return 1

    root = args.root.resolve()
    docs_dir = (args.docs_dir if args.docs_dir is not None else root / "docs").resolve()

    metadata_payload: dict[str, object] | None = None
    if args.metadata_json is not None:
        try:
            metadata_payload = load_metadata_file(args.metadata_json.resolve())
        except (OSError, ValueError, json.JSONDecodeError) as exc:
            print(f"Error: {exc}", file=sys.stderr)
            return 1

    targeted_mode = False
    packages: list[PackageSource] = []

    if args.xml_dir is not None:
        packages = discover_from_xml_dir(args.xml_dir.resolve())
        if not packages:
            print(
                f"Error: No compiled XML documentation files found in --xml-dir {args.xml_dir}.\n"
                "Run `dotnet build GFramework.sln -c Release` first to generate Release XML documentation files.",
                file=sys.stderr,
            )
            return 1
    else:
        eligible = discover_eligible_projects(root)
        if not eligible:
            print(
                f"Error: No eligible packable library projects found in {root}.\n"
                "Run `dotnet build GFramework.sln -c Release` first to generate Release XML documentation files.",
                file=sys.stderr,
            )
            return 1

        selected_specs = eligible
        if args.impact_file is not None or args.projects:
            impact_full = False
            target_set: set[str] = set()

            if args.impact_file is not None:
                try:
                    plan = json.loads(args.impact_file.resolve().read_text(encoding="utf-8"))
                except (OSError, json.JSONDecodeError) as exc:
                    print(f"Error: Failed to read impact file {args.impact_file}: {exc}", file=sys.stderr)
                    return 1
                if not isinstance(plan, dict):
                    print(f"Error: Impact file {args.impact_file} must contain a JSON object.", file=sys.stderr)
                    return 1
                if plan.get("full"):
                    impact_full = True
                else:
                    for key in ("build_projects", "pack_projects"):
                        for item in plan.get(key) or []:
                            target_set.add(_normalize_csproj_rel(str(item)))

            if args.projects:
                for item in args.projects:
                    target_set.add(_normalize_csproj_rel(item))

            if not impact_full:
                targeted_mode = True
                selected_specs = [spec for spec in eligible if spec.csproj_rel in target_set]
                if not selected_specs:
                    ai_packages: list[PackageSource] = []
                    ai_metadata = metadata_payload
                    if (root / "ai").is_dir():
                        all_resolved, _ = resolve_repo_packages(eligible)
                        ai_packages = all_resolved
                        extractor_csproj = root / "GFramework.Tools.ApiDocExtractor" / "GFramework.Tools.ApiDocExtractor.csproj"
                        if ai_metadata is None and all_resolved and extractor_csproj.is_file():
                            ai_dlls = [pkg.dll_path for pkg in all_resolved if pkg.dll_path is not None]
                            try:
                                ai_metadata = extract_metadata_via_tool(root, ai_dlls)
                            except RuntimeError as exc:
                                print(f"Error: {exc}", file=sys.stderr)
                                return 1
                    ai_issues = validate_ai_assets(
                        root,
                        ai_packages,
                        ai_metadata,
                        targeted_mode=len(ai_packages) < len(eligible),
                    )
                    if ai_issues:
                        print(
                            f"AI asset validation failed with {len(ai_issues)} issue(s):\n"
                            + "\n".join(f"  - {issue}" for issue in ai_issues),
                            file=sys.stderr,
                        )
                        return 1
                    print("No affected API library projects; skipping targeted API reference check (AI asset check passed).")
                    return 0

        packages, missing = resolve_repo_packages(selected_specs)
        if missing:
            print(_format_missing_projects_error(missing, targeted=targeted_mode), file=sys.stderr)
            return 1

        ai_packages_for_check = packages
        if metadata_payload is None:
            extract_packages = packages
            if targeted_mode and args.check and (root / "ai").is_dir():
                all_resolved, _ = resolve_repo_packages(eligible)
                if len(all_resolved) > len(packages):
                    extract_packages = all_resolved
                    ai_packages_for_check = all_resolved
            dll_paths = [pkg.dll_path for pkg in extract_packages if pkg.dll_path is not None]
            try:
                metadata_payload = extract_metadata_via_tool(root, dll_paths)
            except RuntimeError as exc:
                print(f"Error: {exc}", file=sys.stderr)
                return 1

    try:
        expected = build_expected_outputs(
            packages,
            metadata_payload=metadata_payload,
            docs_dir=docs_dir,
            include_nav=not targeted_mode,
        )
    except RuntimeError as exc:
        print(f"Error: {exc}", file=sys.stderr)
        return 1

    if args.check:
        issues = check_outputs(
            docs_dir,
            expected,
            check_orphans=not targeted_mode,
            verify_nav_routes_for=packages if targeted_mode else None,
        )
        if args.xml_dir is None:
            issues.extend(
                validate_ai_assets(
                    root,
                    ai_packages_for_check,
                    metadata_payload,
                    targeted_mode=targeted_mode and len(ai_packages_for_check) < len(eligible),
                )
            )
        if issues:
            print(
                f"API reference documentation check failed with {len(issues)} issue(s):\n"
                + "\n".join(f"  - {issue}" for issue in issues)
                + "\nRun `python3 scripts/generate-api-docs.py` to regenerate.",
                file=sys.stderr,
            )
            return 1
        mode_note = "targeted " if targeted_mode else ""
        print(
            f"API reference documentation {mode_note}check passed: {len(packages)} packages "
            f"({len(expected)} generated files) are up to date."
        )
        return 0

    written, removed = write_outputs(docs_dir, expected)
    print(
        f"Generated API reference docs for {len(packages)} packages "
        f"({written} files written, {removed} orphans removed)."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
