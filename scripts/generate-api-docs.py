#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Generate deterministic, Vue-safe VitePress API reference pages from C# XML docs."""

from __future__ import annotations

import argparse
from dataclasses import dataclass, field
import difflib
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET


REPO_ROOT = Path(__file__).resolve().parent.parent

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
class PackageSource:
    """Resolved packable library package and its compiled XML doc file."""

    package_id: str
    assembly_name: str
    slug: str
    xml_path: Path
    tfm: str
    target_frameworks: str
    description: str


@dataclass
class MemberDoc:
    """Parsed XML documentation entry for a type member."""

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
    """Parsed XML documentation entry for a CLR type and its members."""

    raw_id: str
    namespace: str
    display_name: str
    anchor: str
    type_params: list[str]
    summary_en: str
    summary_zh: str
    remarks: str
    members: list[MemberDoc] = field(default_factory=list)

    @property
    def inferred_kind(self) -> str:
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
    """Parsed assembly XML documentation grouped by namespace."""

    package: PackageSource
    namespaces: dict[str, list[TypeDoc]]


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


def parse_xml_doc(package: PackageSource) -> AssemblyDoc:
    """Parse a compiled C# XML documentation file into grouped namespaces and types."""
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

    # Build helper to split any type full name into (namespace, local_type_path)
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
        existing = type_docs.get(type_full)
        if existing is not None:
            return existing
        ns, local_path = split_namespace_and_type(type_full)
        type_params: list[str] = []
        summary_en = ""
        summary_zh = ""
        remarks = ""
        if node is not None:
            type_params = [
                (tp.get("name") or "").strip()
                for tp in node.findall("typeparam")
                if (tp.get("name") or "").strip()
            ]
            summary_el = node.find("summary")
            if summary_el is not None:
                rendered = render_xml_inline(summary_el, block_paragraphs=True)
                summary_en = rendered
                summary_zh = rendered
            elif node.find("inheritdoc") is not None:
                summary_en = "Inherited documentation."
                summary_zh = "继承自基类或接口文档。"
            remarks_el = node.find("remarks")
            if remarks_el is not None:
                remarks = render_xml_inline(remarks_el, block_paragraphs=True)
        display_name = format_type_display_name(local_path, type_params)
        anchor = unique_anchor("type", type_full)
        td = TypeDoc(
            raw_id=f"T:{type_full}",
            namespace=ns,
            display_name=display_name,
            anchor=anchor,
            type_params=type_params,
            summary_en=summary_en,
            summary_zh=summary_zh,
            remarks=remarks,
        )
        type_docs[type_full] = td
        return td

    for type_full in sorted(raw_types.keys(), key=lambda s: (s.casefold(), s)):
        ensure_type_doc(type_full, raw_types[type_full])

    # Resolve declaring type for each member using longest known T: prefix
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

        summary_el = node.find("summary")
        if summary_el is not None:
            m_summary_en = render_xml_inline(summary_el, block_paragraphs=False)
            m_summary_zh = m_summary_en
        elif node.find("inheritdoc") is not None:
            m_summary_en = "Inherited documentation."
            m_summary_zh = "继承自基类或接口文档。"
        else:
            m_summary_en = ""
            m_summary_zh = ""

        returns_el = node.find("returns")
        returns_text = render_xml_inline(returns_el, block_paragraphs=False) if returns_el is not None else ""

        owner_doc.members.append(
            MemberDoc(
                raw_id=f"{prefix}:{body}",
                kind=kind,
                signature=sig,
                summary_en=m_summary_en,
                summary_zh=m_summary_zh,
                returns_en=returns_text,
                returns_zh=returns_text,
                params=param_elements,
            )
        )

    # Group types by namespace deterministically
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

    return AssemblyDoc(package=package, namespaces=ordered_namespaces)


def render_package_markdown(doc: AssemblyDoc, locale: str) -> str:
    """Render a deterministic, Vue-safe VitePress Markdown page for one package."""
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

    if pkg.description:
        lines.append(escape_vue_prose(pkg.description))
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

            summary = td.summary_zh if is_zh else td.summary_en
            if summary:
                for para in summary.split("\n\n"):
                    bounded = truncate_markdown_safely(para.strip(), 1200)
                    if bounded:
                        lines.append(bounded)
                        lines.append("")
            else:
                lines.append(f"*{kind_label}*")
                lines.append("")

            if td.remarks:
                for para in td.remarks.split("\n\n"):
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
                    raw_sig = member.signature
                    if len(raw_sig) > 220:
                        raw_sig = raw_sig[:217].rstrip(" ,;:-") + "..."
                    m_sig = format_inline_code(raw_sig).replace("|", r"\|")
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
        lines.append(f"  [{json.dumps(label, ensure_ascii=False)}, {json.dumps(label, ensure_ascii=False)}, {json.dumps(route, ensure_ascii=False)}],")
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


def discover_from_repo(repo_root: Path) -> list[PackageSource]:
    """Discover packable library projects in `repo_root` and locate Release XML docs."""
    candidates: list[Path] = []
    root_csproj = repo_root / "GFramework.csproj"
    if root_csproj.is_file():
        candidates.append(root_csproj)
    for csproj in sorted(repo_root.glob("GFramework.*/*.csproj")):
        if csproj.is_file():
            candidates.append(csproj)

    packages: list[PackageSource] = []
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

        release_dir = csproj.parent / "bin" / "Release"
        if not release_dir.is_dir():
            continue

        xml_candidates: list[tuple[tuple[int, str], str, Path]] = []
        for tfm_dir in release_dir.iterdir():
            if not tfm_dir.is_dir():
                continue
            xml_file = tfm_dir / f"{assembly_name}.xml"
            if xml_file.is_file():
                xml_candidates.append((tfm_rank(tfm_dir.name), tfm_dir.name, xml_file))

        if not xml_candidates:
            continue

        xml_candidates.sort(key=lambda item: item[0], reverse=True)
        _, best_tfm, best_xml = xml_candidates[0]

        packages.append(
            PackageSource(
                package_id=package_id,
                assembly_name=assembly_name,
                slug=slugify(assembly_name),
                xml_path=best_xml,
                tfm=best_tfm,
                target_frameworks=tfms or best_tfm,
                description=description,
            )
        )

    packages.sort(key=lambda p: (p.package_id.casefold(), p.package_id))
    return packages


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
        packages.append(
            PackageSource(
                package_id=package_id,
                assembly_name=assembly_name,
                slug=slugify(assembly_name),
                xml_path=xml_file,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="",
            )
        )
    packages.sort(key=lambda p: (p.package_id.casefold(), p.package_id))
    return packages


def build_expected_outputs(packages: list[PackageSource]) -> dict[str, str]:
    """Compute all expected output files keyed by docs-relative POSIX paths."""
    expected: dict[str, str] = {}
    for pkg in packages:
        parsed = parse_xml_doc(pkg)
        expected[f"api-reference/packages/{pkg.slug}.md"] = render_package_markdown(parsed, "en")
        expected[f"zh-CN/api-reference/packages/{pkg.slug}.md"] = render_package_markdown(parsed, "zh-CN")
    expected[".vitepress/api-reference-nav.mts"] = render_nav_manifest(packages)
    return expected


def check_outputs(docs_dir: Path, expected: dict[str, str]) -> list[str]:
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
        "--check",
        action="store_true",
        help="Verify checked-in generated API docs match compiled XML docs without writing.",
    )
    args = parser.parse_args(argv)

    root = args.root.resolve()
    docs_dir = (args.docs_dir if args.docs_dir is not None else root / "docs").resolve()

    packages = (
        discover_from_xml_dir(args.xml_dir.resolve())
        if args.xml_dir is not None
        else discover_from_repo(root)
    )

    if not packages:
        source_hint = f"--xml-dir {args.xml_dir}" if args.xml_dir is not None else str(root)
        print(
            f"Error: No compiled XML documentation files found in {source_hint}.\n"
            "Run `dotnet build GFramework.sln -c Release` first to generate Release XML documentation files.",
            file=sys.stderr,
        )
        return 1

    expected = build_expected_outputs(packages)

    if args.check:
        issues = check_outputs(docs_dir, expected)
        if issues:
            print(
                f"API reference documentation check failed with {len(issues)} issue(s):\n"
                + "\n".join(f"  - {issue}" for issue in issues)
                + "\nRun `python3 scripts/generate-api-docs.py` to regenerate.",
                file=sys.stderr,
            )
            return 1
        print(
            f"API reference documentation check passed: {len(packages)} packages "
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
