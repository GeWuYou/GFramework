#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for scripts/generate-api-docs.py."""

from __future__ import annotations

import importlib.util
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import textwrap
import unittest


SCRIPT_PATH = Path(__file__).resolve().parent / "generate-api-docs.py"
CJK_RE = re.compile(r"[\u4e00-\u9fff]")


def _load_module():
    spec = importlib.util.spec_from_file_location("generate_api_docs", SCRIPT_PATH)
    assert spec is not None and spec.loader is not None
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


GEN = _load_module()


SAMPLE_XML = textwrap.dedent(
    """\
    <?xml version="1.0"?>
    <doc>
      <assembly>
        <name>GFramework.Sample</name>
      </assembly>
      <members>
        <member name="T:GFramework.Sample.Alpha.Registry`2">
          <summary>
            Stores <typeparamref name="TValue"/> entries indexed by <typeparamref name="TKey"/>.
            See <see cref="T:GFramework.Sample.Alpha.Entry`1"/> and <see langword="null"/>.
            <para>Ensure count &lt;= limit and never emit &lt;T&gt; or &lt;script&gt;alert(1)&lt;/script&gt; or {{mustache}} raw.</para>
          </summary>
          <typeparam name="TKey">Lookup key type.</typeparam>
          <typeparam name="TValue">Stored value type.</typeparam>
          <remarks>
            Uses <c>Dictionary&lt;TKey, TValue&gt;</c> internally; avoid raw {{x}} in prose.
          </remarks>
        </member>
        <member name="M:GFramework.Sample.Alpha.Registry`2.#ctor(System.Int32)">
          <summary>Creates a registry with <paramref name="capacity"/> slots.</summary>
          <param name="capacity">Initial capacity (&gt;= 0).</param>
        </member>
        <member name="P:GFramework.Sample.Alpha.Registry`2.Count">
          <summary>Gets the number of active items.</summary>
        </member>
        <member name="M:GFramework.Sample.Alpha.Registry`2.TryGet``1(`0,``0@)">
          <summary>Attempts to resolve <paramref name="key"/> into <paramref name="result"/> | pipe safe.</summary>
          <typeparam name="TResult">Target subtype.</typeparam>
          <param name="key">Key to look up.</param>
          <param name="result">Resolved value or <see langword="null"/>.</param>
          <returns><see langword="true"/> when found; otherwise <see langword="false"/>.</returns>
        </member>
        <member name="E:GFramework.Sample.Alpha.Registry`2.Changed">
          <summary>Raised whenever <see cref="P:GFramework.Sample.Alpha.Registry`2.Count"/> changes.</summary>
        </member>
        <member name="F:GFramework.Sample.Alpha.Registry`2.DefaultCapacity">
          <summary>Default initial capacity.</summary>
        </member>
        <member name="T:GFramework.Sample.Alpha.Entry`1">
          <summary>Represents a single typed entry.</summary>
          <typeparam name="T">Payload type.</typeparam>
        </member>
        <member name="M:GFramework.Sample.Alpha.Entry`1.op_Equality(GFramework.Sample.Alpha.Entry{`0},GFramework.Sample.Alpha.Entry{`0})">
          <summary>Checks value equality.</summary>
        </member>
        <member name="T:GFramework.Sample.Beta.IHandler">
          <summary>Processes incoming items using <c>{{inline_mustache}}</c>.</summary>
        </member>
        <member name="M:GFramework.Sample.Beta.IHandler.Handle(System.Collections.Generic.IReadOnlyList{System.String})">
          <inheritdoc/>
        </member>
        <member name="T:GFramework.Sample.Beta.Mode">
          <summary>Execution mode flags.</summary>
        </member>
        <member name="F:GFramework.Sample.Beta.Mode.Fast">
          <summary>Prioritizes throughput.</summary>
        </member>
        <member name="T:GFramework.Sample.Beta.&lt;&gt;c">
          <summary>Compiler generated closure must be skipped.</summary>
        </member>
      </members>
    </doc>
    """
)


def _strip_inline_code_and_fences(markdown: str) -> str:
    """Remove YAML frontmatter, fenced blocks, inline code, and safe <code> tags."""
    text = markdown
    if text.startswith("---\n"):
        end = text.find("\n---\n", 4)
        if end != -1:
            text = text[end + 5 :]
    text = re.sub(r"```[\s\S]*?```", "", text)
    text = re.sub(r"<code>[^<]*</code>", "", text)
    text = re.sub(r"`[^`\n]+`", "", text)
    return text


def _extract_anchors(markdown: str) -> list[str]:
    cleaned = _strip_inline_code_and_fences(markdown)
    return re.findall(r"\{#([a-zA-Z0-9_-]+)\}", cleaned)


def _add_repo_project(
    root: Path,
    name: str,
    props: str,
    *,
    built_tfms: list[str] | None = None,
    create_dll: bool = True,
    create_xml: bool = True,
    xml_body: str | None = None,
) -> Path:
    """Create a synthetic project directory with optional Release .dll and .xml outputs."""
    pdir = root / name
    pdir.mkdir(parents=True, exist_ok=True)
    csproj = pdir / f"{name}.csproj"
    csproj.write_text(
        f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>{props}</PropertyGroup></Project>',
        encoding="utf-8",
    )
    for tfm in built_tfms or []:
        out = pdir / "bin" / "Release" / tfm
        out.mkdir(parents=True, exist_ok=True)
        if create_dll:
            (out / f"{name}.dll").write_bytes(b"stub-dll")
        if create_xml:
            body = xml_body or (
                f"<doc><assembly><name>{name}</name></assembly><members>"
                f'<member name="T:{name}.Root"><summary>Root type for {name} ({tfm}).</summary></member>'
                "</members></doc>"
            )
            (out / f"{name}.xml").write_text(body, encoding="utf-8")
    return csproj


class GenerateApiDocsTests(unittest.TestCase):
    def _run_cli(self, *args: str) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(SCRIPT_PATH), *args],
            capture_output=True,
            text=True,
            check=False,
        )

    def test_xml_parsing_and_formatting_of_members_generics_and_tags(self):
        with tempfile.TemporaryDirectory() as tmp:
            xml_path = Path(tmp) / "GFramework.Sample.xml"
            xml_path.write_text(SAMPLE_XML, encoding="utf-8")
            pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.Sample",
                assembly_name="GFramework.Sample",
                slug="gframework-sample",
                xml_path=xml_path,
                tfm="net10.0",
                target_frameworks="net8.0;net9.0;net10.0",
                description="Sample package description with <T> and {{x}}.",
            )
            doc = GEN.parse_xml_doc(pkg)

            self.assertEqual(
                list(doc.namespaces.keys()),
                ["GFramework.Sample.Alpha", "GFramework.Sample.Beta"],
            )
            alpha_types = {t.display_name: t for t in doc.namespaces["GFramework.Sample.Alpha"]}
            self.assertIn("Registry<TKey, TValue>", alpha_types)
            self.assertIn("Entry<T>", alpha_types)

            # Compiler-generated closure is excluded
            beta_types = {t.display_name: t for t in doc.namespaces["GFramework.Sample.Beta"]}
            self.assertEqual(set(beta_types.keys()), {"IHandler", "Mode"})
            self.assertEqual(beta_types["IHandler"].inferred_kind, "interface")
            self.assertEqual(beta_types["Mode"].inferred_kind, "enum")

            registry = alpha_types["Registry<TKey, TValue>"]
            self.assertIn("`Entry<T>`", registry.summary_en)
            self.assertIn("`null`", registry.summary_en)
            self.assertIn("`TKey`", registry.summary_en)
            self.assertIn("`TValue`", registry.summary_en)
            self.assertIn("`Dictionary<TKey, TValue>`", registry.remarks)

            sigs = {m.kind: [] for m in registry.members}
            for m in registry.members:
                sigs[m.kind].append(m.signature)
            self.assertEqual(sigs["constructor"], ["Registry(int capacity)"])
            self.assertEqual(sigs["property"], ["Count"])
            self.assertEqual(sigs["method"], ["TryGet<TResult>(TKey key, ref TResult result)"])
            self.assertEqual(sigs["event"], ["Changed"])
            self.assertEqual(sigs["field"], ["DefaultCapacity"])

            entry = alpha_types["Entry<T>"]
            self.assertEqual([m.signature for m in entry.members], ["operator ==(Entry<T>, Entry<T>)"])

            ihandler = beta_types["IHandler"]
            self.assertEqual(ihandler.members[0].signature, "Handle(IReadOnlyList<string>)")
            self.assertEqual(ihandler.members[0].summary_en, "Inherited documentation.")
            self.assertEqual(ihandler.members[0].summary_zh, "继承自基类或接口文档。")

            en_md = GEN.render_package_markdown(doc, "en")
            zh_md = GEN.render_package_markdown(doc, "zh-CN")

            # Pipe inside table cell summary must be escaped
            self.assertIn(r"\| pipe safe.", en_md)
            # Frontmatter fields
            for md in (en_md, zh_md):
                self.assertIn('doc_type: "reference"', md)
                self.assertIn("generated: true", md)
                self.assertIn("title:", md)
                self.assertIn("description:", md)
                self.assertIn("{#overview}", md)
                self.assertIn("{#ns-gframework-sample-alpha}", md)
                self.assertIn("{#ns-gframework-sample-beta}", md)

            # Exact EN <-> ZH anchor parity
            self.assertEqual(_extract_anchors(en_md), _extract_anchors(zh_md))

    def test_vue_template_hazards_are_escaped_everywhere(self):
        zh_hazard_xml = textwrap.dedent(
            """\
            <?xml version="1.0"?>
            <doc>
              <assembly><name>GFramework.ZhHazard</name></assembly>
              <members>
                <member name="T:GFramework.ZhHazard.Guard">
                  <summary>确保数量 &lt;= 上限，禁止输出 &lt;T&gt;、&lt;script&gt;alert(1)&lt;/script&gt; 或 {{mustache}}，支持 <c>{{inline_mustache}}</c>。</summary>
                </member>
              </members>
            </doc>
            """
        )
        with tempfile.TemporaryDirectory() as tmp:
            xml_path = Path(tmp) / "GFramework.Sample.xml"
            xml_path.write_text(SAMPLE_XML, encoding="utf-8")
            pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.Sample",
                assembly_name="GFramework.Sample",
                slug="gframework-sample",
                xml_path=xml_path,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="Package with <TKey, TValue>, <=, {{x}}, and <script>bad()</script>.",
            )
            doc = GEN.parse_xml_doc(pkg)
            en_md = GEN.render_package_markdown(doc, "en")
            self.assertNotIn("{{", en_md)
            self.assertNotIn("}}", en_md)
            prose_en = _strip_inline_code_and_fences(en_md)
            self.assertNotIn("<script>", prose_en)
            self.assertNotIn("<T>", prose_en)
            self.assertNotIn("<TKey, TValue>", prose_en)
            self.assertNotIn("<=", prose_en)
            self.assertIn("&lt;script&gt;", en_md)
            self.assertIn("&lt;T&gt;", en_md)
            self.assertIn("&lt;=", en_md)
            self.assertIn("&#123;&#123;mustache&#125;&#125;", en_md)
            self.assertIn("<code>&#123;&#123;inline_mustache&#125;&#125;</code>", en_md)

            # Verify Chinese prose Vue template hazards are equally escaped on zh-CN pages
            zh_xml_path = Path(tmp) / "GFramework.ZhHazard.xml"
            zh_xml_path.write_text(zh_hazard_xml, encoding="utf-8")
            zh_pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.ZhHazard",
                assembly_name="GFramework.ZhHazard",
                slug="gframework-zhhazard",
                xml_path=zh_xml_path,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="包含 <TKey, TValue>、<=、{{x}} 与 <script>bad()</script> 的包描述。",
            )
            zh_md = GEN.render_package_markdown(GEN.parse_xml_doc(zh_pkg), "zh-CN")
            self.assertNotIn("{{", zh_md)
            self.assertNotIn("}}", zh_md)
            prose_zh = _strip_inline_code_and_fences(zh_md)
            self.assertNotIn("<script>", prose_zh)
            self.assertNotIn("<T>", prose_zh)
            self.assertNotIn("<=", prose_zh)
            self.assertIn("&lt;script&gt;", zh_md)
            self.assertIn("&#123;&#123;mustache&#125;&#125;", zh_md)
            self.assertIn("<code>&#123;&#123;inline_mustache&#125;&#125;</code>", zh_md)

    def test_long_generic_method_signature_keeps_balanced_backticks(self):
        long_xml = textwrap.dedent(
            """\
            <?xml version="1.0"?>
            <doc>
              <assembly><name>GFramework.LongSig</name></assembly>
              <members>
                <member name="T:GFramework.LongSig.Runner">
                  <summary>Long signature test type.</summary>
                </member>
                <member name="M:GFramework.LongSig.Runner.Execute(System.Func{System.String,System.Collections.Generic.IReadOnlyDictionary{System.String,System.Collections.Generic.IReadOnlyList{System.Int32}}},System.Action{System.Collections.Generic.Dictionary{System.String,System.Object}},System.Collections.Generic.IEqualityComparer{System.String},System.IFormatProvider,System.Threading.CancellationToken)">
                  <summary>Writes into <see cref="T:System.Span`1"/> and returns <see langword="true"/>.</summary>
                  <param name="resolverFactory">Factory parameter.</param>
                  <param name="diagnosticsCallback">Diagnostics callback parameter.</param>
                  <param name="keyComparer">Key comparer parameter.</param>
                  <param name="formatProvider">Format provider parameter.</param>
                  <param name="cancellationToken">Cancellation token parameter.</param>
                </member>
              </members>
            </doc>
            """
        )
        with tempfile.TemporaryDirectory() as tmp:
            xml_path = Path(tmp) / "GFramework.LongSig.xml"
            xml_path.write_text(long_xml, encoding="utf-8")
            pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.LongSig",
                assembly_name="GFramework.LongSig",
                slug="gframework-longsig",
                xml_path=xml_path,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="",
            )
            doc = GEN.parse_xml_doc(pkg)
            expected_sig = (
                "Execute("
                "Func<string, IReadOnlyDictionary<string, IReadOnlyList<int>>> resolverFactory, "
                "Action<Dictionary<string, object>> diagnosticsCallback, "
                "IEqualityComparer<string> keyComparer, "
                "IFormatProvider formatProvider, "
                "CancellationToken cancellationToken)"
            )
            self.assertGreater(len(expected_sig), 220)
            for locale in ("en", "zh-CN"):
                md = GEN.render_package_markdown(doc, locale)
                self.assertIn(f"`{expected_sig}`", md)
                member_lines = [line for line in md.splitlines() if "`Execute(" in line]
                self.assertEqual(len(member_lines), 1)
                self.assertNotIn("...", member_lines[0])
                for line in md.splitlines():
                    if line.startswith("| "):
                        self.assertEqual(line.count("`") % 2, 0, f"Unbalanced backticks in line: {line}")
                prose = _strip_inline_code_and_fences(md)
                self.assertNotIn("<", prose)
                self.assertNotIn(">", prose)

    def test_metadata_visibility_filtering_and_exact_signatures(self):
        harmony_xml = textwrap.dedent(
            """\
            <?xml version="1.0"?>
            <doc>
              <assembly><name>GFramework.Game.Harmony</name></assembly>
              <members>
                <member name="T:GFramework.Game.Harmony.HarmonyModExtension">
                  <summary>Public extension entry point for Harmony mods.</summary>
                </member>
                <member name="M:GFramework.Game.Harmony.HarmonyModExtension.TryGet(System.String,System.String@)">
                  <summary>Looks up a value by key.</summary>
                  <returns><see langword="true"/> when found.</returns>
                </member>
                <member name="M:GFramework.Game.Harmony.HarmonyModExtension.Process(System.ReadOnlySpan{System.Byte}@,System.Int32@,GFramework.Game.Harmony.PatchOptions@,System.String[])">
                  <summary>Processes incoming buffers with ref modifiers.</summary>
                </member>
                <member name="T:GFramework.Game.Harmony.HarmonyEngine">
                  <summary>Internal engine implementation that must not appear in public docs.</summary>
                </member>
                <member name="M:GFramework.Game.Harmony.HarmonyEngine.ApplyInternal">
                  <summary>Internal helper.</summary>
                </member>
                <member name="T:GFramework.Game.Harmony.HarmonyPatchScope">
                  <summary>Public patch lifecycle scope.</summary>
                </member>
                <member name="M:GFramework.Game.Harmony.HarmonyPatchScope.Dispose">
                  <summary>Releases active patches.</summary>
                </member>
                <member name="M:GFramework.Game.Harmony.HarmonyPatchScope.RequireUsable">
                  <summary>Private guard method that must be excluded.</summary>
                </member>
              </members>
            </doc>
            """
        )

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            xml_dir = root / "xmls"
            docs_dir = root / "docs"
            xml_dir.mkdir()
            xml_path = xml_dir / "GFramework.Game.Harmony.xml"
            xml_path.write_text(harmony_xml, encoding="utf-8")

            metadata = {
                "assemblies": [
                    {
                        "assemblyName": "GFramework.Game.Harmony",
                        "dllPath": str(xml_dir / "GFramework.Game.Harmony.dll"),
                        "types": [
                            {
                                "docId": "T:GFramework.Game.Harmony.HarmonyModExtension",
                                "namespace": "GFramework.Game.Harmony",
                                "displayName": "HarmonyModExtension",
                                "typeParams": [],
                                "kind": "sealed class",
                                "declaration": "public sealed class HarmonyModExtension",
                                "members": [
                                    {
                                        "docId": "M:GFramework.Game.Harmony.HarmonyModExtension.TryGet(System.String,System.String@)",
                                        "kind": "method",
                                        "signature": "bool TryGet(string key, out string text)",
                                    },
                                    {
                                        "docId": "M:GFramework.Game.Harmony.HarmonyModExtension.Process(System.ReadOnlySpan{System.Byte}@,System.Int32@,GFramework.Game.Harmony.PatchOptions@,System.String[])",
                                        "kind": "method",
                                        "signature": "ref readonly PatchResult Process(in ReadOnlySpan<byte> data, ref int cursor, ref readonly PatchOptions options, params string[] tags)",
                                    },
                                ],
                            },
                            {
                                "docId": "T:GFramework.Game.Harmony.HarmonyPatchScope",
                                "namespace": "GFramework.Game.Harmony",
                                "displayName": "HarmonyPatchScope",
                                "typeParams": [],
                                "kind": "sealed class",
                                "declaration": "public sealed class HarmonyPatchScope : IDisposable",
                                "members": [
                                    {
                                        "docId": "M:GFramework.Game.Harmony.HarmonyPatchScope.Dispose",
                                        "kind": "method",
                                        "signature": "void Dispose()",
                                    }
                                ],
                            },
                        ],
                    }
                ]
            }
            meta_path = root / "metadata.json"
            meta_path.write_text(json.dumps(metadata), encoding="utf-8")

            res = self._run_cli(
                "--xml-dir",
                str(xml_dir),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
            )
            self.assertEqual(res.returncode, 0, res.stderr)

            en_md = (docs_dir / "api-reference/packages/gframework-game-harmony.md").read_text(encoding="utf-8")
            zh_md = (docs_dir / "zh-CN/api-reference/packages/gframework-game-harmony.md").read_text(encoding="utf-8")

            # Internal type and private method are completely excluded
            for md in (en_md, zh_md):
                self.assertNotIn("HarmonyEngine", md)
                self.assertNotIn("ApplyInternal", md)
                self.assertNotIn("RequireUsable", md)

                # Exact type declarations and exact C# parameter modifiers & return types are preserved verbatim
                self.assertIn("`public sealed class HarmonyModExtension`", md)
                self.assertIn("`public sealed class HarmonyPatchScope : IDisposable`", md)
                self.assertIn("`bool TryGet(string key, out string text)`", md)
                self.assertIn(
                    "`ref readonly PatchResult Process(in ReadOnlySpan<byte> data, ref int cursor, ref readonly PatchOptions options, params string[] tags)`",
                    md,
                )
                self.assertIn("`void Dispose()`", md)

            # XML summary & returns joined by exact docId
            self.assertIn("Looks up a value by key. Returns: `true` when found.", en_md)
            self.assertEqual(_extract_anchors(en_md), _extract_anchors(zh_md))

    def test_partial_build_refusal_in_write_mode_preserves_existing_docs(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            docs_dir = root / "docs"

            _add_repo_project(
                root,
                "GFramework.Alpha",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
            )
            # Beta has NO Release build output
            _add_repo_project(
                root,
                "GFramework.Beta",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework>",
                built_tfms=[],
            )

            # Pre-populate existing checked-in docs (must NOT be modified or deleted!)
            existing_alpha = docs_dir / "api-reference/packages/gframework-alpha.md"
            existing_beta = docs_dir / "api-reference/packages/gframework-beta.md"
            existing_nav = docs_dir / ".vitepress/api-reference-nav.mts"
            existing_alpha.parent.mkdir(parents=True, exist_ok=True)
            existing_nav.parent.mkdir(parents=True, exist_ok=True)
            existing_alpha.write_text("# sentinel alpha\n", encoding="utf-8")
            existing_beta.write_text("# sentinel beta\n", encoding="utf-8")
            existing_nav.write_text("// sentinel nav\n", encoding="utf-8")

            meta_path = root / "metadata.json"
            meta_path.write_text(json.dumps({"assemblies": []}), encoding="utf-8")

            res = self._run_cli("--root", str(root), "--docs-dir", str(docs_dir), "--metadata-json", str(meta_path))
            self.assertNotEqual(res.returncode, 0)
            self.assertIn("GFramework.Beta/GFramework.Beta.csproj", res.stderr)
            self.assertIn("dotnet build GFramework.sln -c Release", res.stderr)

            # Existing checked-in files must remain completely untouched
            self.assertEqual(existing_alpha.read_text(encoding="utf-8"), "# sentinel alpha\n")
            self.assertEqual(existing_beta.read_text(encoding="utf-8"), "# sentinel beta\n")
            self.assertEqual(existing_nav.read_text(encoding="utf-8"), "// sentinel nav\n")

            # Also refuse when .xml exists without matching .dll in the same TFM dir
            _add_repo_project(
                root,
                "GFramework.Beta",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
                create_dll=False,
                create_xml=True,
            )
            res_no_dll = self._run_cli("--root", str(root), "--docs-dir", str(docs_dir), "--metadata-json", str(meta_path))
            self.assertNotEqual(res_no_dll.returncode, 0)
            self.assertIn("GFramework.Beta/GFramework.Beta.csproj", res_no_dll.stderr)

            # Refuse --projects or --impact-file without --check
            res_write_targeted = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--projects",
                "GFramework.Alpha/GFramework.Alpha.csproj",
            )
            self.assertNotEqual(res_write_targeted.returncode, 0)
            self.assertIn("--check", res_write_targeted.stderr)

    def test_targeted_and_full_impact_file_check_modes(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            docs_dir = root / "docs"

            _add_repo_project(
                root,
                "GFramework.Alpha",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
            )
            _add_repo_project(
                root,
                "GFramework.Beta",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
            )
            _add_repo_project(
                root,
                "GFramework.Alpha.Tests",
                "<IsPackable>false</IsPackable><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
            )

            full_metadata = {
                "assemblies": [
                    {
                        "assemblyName": "GFramework.Alpha",
                        "dllPath": str((root / "GFramework.Alpha/bin/Release/net10.0/GFramework.Alpha.dll").resolve()),
                        "types": [
                            {
                                "docId": "T:GFramework.Alpha.Root",
                                "namespace": "GFramework.Alpha",
                                "displayName": "Root",
                                "typeParams": [],
                                "kind": "class",
                                "declaration": "public class Root",
                                "members": [],
                            }
                        ],
                    },
                    {
                        "assemblyName": "GFramework.Beta",
                        "dllPath": str((root / "GFramework.Beta/bin/Release/net10.0/GFramework.Beta.dll").resolve()),
                        "types": [
                            {
                                "docId": "T:GFramework.Beta.Root",
                                "namespace": "GFramework.Beta",
                                "displayName": "Root",
                                "typeParams": [],
                                "kind": "class",
                                "declaration": "public class Root",
                                "members": [],
                            }
                        ],
                    },
                ]
            }
            meta_path = root / "metadata.json"
            meta_path.write_text(json.dumps(full_metadata), encoding="utf-8")

            # Generate full baseline first
            gen_res = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
            )
            self.assertEqual(gen_res.returncode, 0, gen_res.stderr)

            # Remove Beta's build outputs to simulate partial PR build where only Alpha was built!
            (root / "GFramework.Beta/bin/Release/net10.0/GFramework.Beta.dll").unlink()
            (root / "GFramework.Beta/bin/Release/net10.0/GFramework.Beta.xml").unlink()

            # 1) full: false with only test/sample projects -> skips cleanly with exit 0
            impact_tests_only = root / "impact-tests-only.json"
            impact_tests_only.write_text(
                json.dumps(
                    {
                        "full": False,
                        "build_projects": ["GFramework.Alpha.Tests/GFramework.Alpha.Tests.csproj"],
                        "pack_projects": [],
                    }
                ),
                encoding="utf-8",
            )
            res_skip = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_tests_only),
            )
            self.assertEqual(res_skip.returncode, 0, res_skip.stderr)
            self.assertIn("skipping", res_skip.stdout.lower())

            # 2) full: false with 1 affected library (Alpha) -> succeeds without needing Beta built and without flagging Beta as orphan!
            impact_alpha = root / "impact-alpha.json"
            impact_alpha.write_text(
                json.dumps(
                    {
                        "full": False,
                        "build_projects": [
                            "GFramework.Alpha/GFramework.Alpha.csproj",
                            "GFramework.Alpha.Tests/GFramework.Alpha.Tests.csproj",
                        ],
                        "pack_projects": ["GFramework.Alpha/GFramework.Alpha.csproj"],
                    }
                ),
                encoding="utf-8",
            )
            res_alpha_ok = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_alpha),
            )
            self.assertEqual(res_alpha_ok.returncode, 0, res_alpha_ok.stderr)

            # 2b) Stale affected library page IS detected (still without flagging Beta as orphan)
            en_alpha = docs_dir / "api-reference/packages/gframework-alpha.md"
            orig_en_alpha = en_alpha.read_text(encoding="utf-8")
            en_alpha.write_text(orig_en_alpha + "\nStale drift\n", encoding="utf-8")
            res_alpha_stale = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_alpha),
            )
            self.assertNotEqual(res_alpha_stale.returncode, 0)
            self.assertIn("STALE: docs/api-reference/packages/gframework-alpha.md", res_alpha_stale.stderr)
            self.assertNotIn("ORPHAN:", res_alpha_stale.stderr)
            en_alpha.write_text(orig_en_alpha, encoding="utf-8")

            # 2c) Nav manifest missing affected route IS detected
            nav_path = docs_dir / ".vitepress/api-reference-nav.mts"
            orig_nav = nav_path.read_text(encoding="utf-8")
            nav_path.write_text("// empty\n", encoding="utf-8")
            res_nav_missing_route = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_alpha),
            )
            self.assertNotEqual(res_nav_missing_route.returncode, 0)
            self.assertIn("api-reference/packages/gframework-alpha", res_nav_missing_route.stderr)
            nav_path.write_text(orig_nav, encoding="utf-8")

            # 2d) Affected library missing Release build output fails targeted check
            impact_beta = root / "impact-beta.json"
            impact_beta.write_text(
                json.dumps(
                    {
                        "full": False,
                        "build_projects": ["GFramework.Beta/GFramework.Beta.csproj"],
                        "pack_projects": [],
                    }
                ),
                encoding="utf-8",
            )
            res_beta_missing = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_beta),
            )
            self.assertNotEqual(res_beta_missing.returncode, 0)
            self.assertIn("GFramework.Beta/GFramework.Beta.csproj", res_beta_missing.stderr)

            # 3) full: true requires ALL eligible libraries built
            impact_full = root / "impact-full.json"
            impact_full.write_text(
                json.dumps({"full": True, "build_projects": [], "pack_projects": []}),
                encoding="utf-8",
            )
            res_full_missing = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_full),
            )
            self.assertNotEqual(res_full_missing.returncode, 0)
            self.assertIn("GFramework.Beta/GFramework.Beta.csproj", res_full_missing.stderr)

            # Rebuild Beta and verify full: true detects orphan files
            _add_repo_project(
                root,
                "GFramework.Beta",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
            )
            orphan = docs_dir / "api-reference/packages/gframework-obsolete.md"
            orphan.write_text("# orphan\n", encoding="utf-8")
            res_full_orphan = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_full),
            )
            self.assertNotEqual(res_full_orphan.returncode, 0)
            self.assertIn("ORPHAN: docs/api-reference/packages/gframework-obsolete.md", res_full_orphan.stderr)
            orphan.unlink()
            res_full_ok = self._run_cli(
                "--root",
                str(root),
                "--docs-dir",
                str(docs_dir),
                "--metadata-json",
                str(meta_path),
                "--check",
                "--impact-file",
                str(impact_full),
            )
            self.assertEqual(res_full_ok.returncode, 0, res_full_ok.stderr)

    def test_strict_locale_purity_for_zh_only_en_only_xml_lang_and_sidecar(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            docs_dir = root / "docs"

            # 1) Chinese-only XML -> EN page has ZERO CJK characters + peer link callout; ZH shows Chinese prose
            zh_only_xml = textwrap.dedent(
                """\
                <?xml version="1.0"?>
                <doc>
                  <assembly><name>GFramework.ZhOnly</name></assembly>
                  <members>
                    <member name="T:GFramework.ZhOnly.ConfigLoader">
                      <summary>负责从磁盘加载配置。</summary>
                      <remarks>线程安全实现。</remarks>
                    </member>
                    <member name="M:GFramework.ZhOnly.ConfigLoader.Load(System.String)">
                      <summary>按路径加载配置。</summary>
                      <returns>返回配置实例。</returns>
                    </member>
                  </members>
                </doc>
                """
            )
            zh_only_path = root / "GFramework.ZhOnly.xml"
            zh_only_path.write_text(zh_only_xml, encoding="utf-8")
            zh_only_meta = {
                "assemblyName": "GFramework.ZhOnly",
                "types": [
                    {
                        "docId": "T:GFramework.ZhOnly.ConfigLoader",
                        "namespace": "GFramework.ZhOnly",
                        "displayName": "ConfigLoader",
                        "typeParams": [],
                        "kind": "sealed class",
                        "declaration": "public sealed class ConfigLoader",
                        "members": [
                            {
                                "docId": "M:GFramework.ZhOnly.ConfigLoader.Load(System.String)",
                                "kind": "method",
                                "signature": "Config Load(string path)",
                            }
                        ],
                    }
                ],
            }
            zh_only_pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.ZhOnly",
                assembly_name="GFramework.ZhOnly",
                slug="gframework-zhonly",
                xml_path=zh_only_path,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="仅中文的包说明。",
            )
            zh_only_doc = GEN.parse_xml_doc(zh_only_pkg, assembly_metadata=zh_only_meta)
            en_md = GEN.render_package_markdown(zh_only_doc, "en")
            zh_md = GEN.render_package_markdown(zh_only_doc, "zh-CN")

            self.assertIsNone(CJK_RE.search(en_md), f"EN page leaked CJK:\n{en_md}")
            self.assertIn("::: info Source XML documentation language", en_md)
            self.assertIn("(/zh-CN/api-reference/packages/gframework-zhonly)", en_md)
            self.assertIn("`public sealed class ConfigLoader`", en_md)
            self.assertIn("| Method | `Config Load(string path)` | — |", en_md)

            self.assertIn("负责从磁盘加载配置。", zh_md)
            self.assertIn("线程安全实现。", zh_md)
            self.assertIn("按路径加载配置。 返回：返回配置实例。", zh_md)
            self.assertIn("仅中文的包说明。", zh_md)
            self.assertNotIn("::: info 源码 XML 注释语言说明", zh_md)

            # 2) English-only XML -> ZH page omits untranslated English prose + shows peer link callout
            en_only_xml = textwrap.dedent(
                """\
                <?xml version="1.0"?>
                <doc>
                  <assembly><name>GFramework.EnOnly</name></assembly>
                  <members>
                    <member name="T:GFramework.EnOnly.Router">
                      <summary>Dispatches application commands safely.</summary>
                      <remarks>Must be registered as a singleton.</remarks>
                    </member>
                    <member name="M:GFramework.EnOnly.Router.Send(System.Object)">
                      <summary>Publishes one command payload.</summary>
                      <returns>True when handled.</returns>
                    </member>
                  </members>
                </doc>
                """
            )
            en_only_path = root / "GFramework.EnOnly.xml"
            en_only_path.write_text(en_only_xml, encoding="utf-8")
            en_only_meta = {
                "assemblyName": "GFramework.EnOnly",
                "types": [
                    {
                        "docId": "T:GFramework.EnOnly.Router",
                        "namespace": "GFramework.EnOnly",
                        "displayName": "Router",
                        "typeParams": [],
                        "kind": "sealed class",
                        "declaration": "public sealed class Router",
                        "members": [
                            {
                                "docId": "M:GFramework.EnOnly.Router.Send(System.Object)",
                                "kind": "method",
                                "signature": "bool Send(object command)",
                            }
                        ],
                    }
                ],
            }
            en_only_pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.EnOnly",
                assembly_name="GFramework.EnOnly",
                slug="gframework-enonly",
                xml_path=en_only_path,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="English package description.",
            )
            en_only_doc = GEN.parse_xml_doc(en_only_pkg, assembly_metadata=en_only_meta)
            en_only_en_md = GEN.render_package_markdown(en_only_doc, "en")
            en_only_zh_md = GEN.render_package_markdown(en_only_doc, "zh-CN")

            self.assertIn("Dispatches application commands safely.", en_only_en_md)
            self.assertIn("Must be registered as a singleton.", en_only_en_md)
            self.assertIn("Publishes one command payload. Returns: True when handled.", en_only_en_md)
            self.assertNotIn("::: info Source XML documentation language", en_only_en_md)

            self.assertNotIn("Dispatches application commands safely.", en_only_zh_md)
            self.assertNotIn("Must be registered as a singleton.", en_only_zh_md)
            self.assertNotIn("Publishes one command payload.", en_only_zh_md)
            self.assertNotIn("English package description.", en_only_zh_md)
            self.assertIn("::: info 源码 XML 注释语言说明", en_only_zh_md)
            self.assertIn("(/api-reference/packages/gframework-enonly)", en_only_zh_md)
            self.assertIn("| 方法 | `bool Send(object command)` | — |", en_only_zh_md)

            # 3) Explicit xml:lang="en" / xml:lang="zh-CN" renders exact locale on BOTH pages
            bilingual_xml = textwrap.dedent(
                """\
                <?xml version="1.0"?>
                <doc>
                  <assembly><name>GFramework.Bilingual</name></assembly>
                  <members>
                    <member name="T:GFramework.Bilingual.Bus">
                      <summary xml:lang="en">Synchronous event bus.</summary>
                      <summary xml:lang="zh-CN">同步事件总线。</summary>
                      <remarks xml:lang="en">Thread-confined.</remarks>
                      <remarks xml:lang="zh-CN">限单线程使用。</remarks>
                    </member>
                    <member name="M:GFramework.Bilingual.Bus.Emit">
                      <summary xml:lang="en">Emits the current event.</summary>
                      <summary xml:lang="zh-CN">触发当前事件。</summary>
                      <returns xml:lang="en">Handled count.</returns>
                      <returns xml:lang="zh-CN">处理数量。</returns>
                    </member>
                  </members>
                </doc>
                """
            )
            bilingual_path = root / "GFramework.Bilingual.xml"
            bilingual_path.write_text(bilingual_xml, encoding="utf-8")
            bilingual_pkg = GEN.PackageSource(
                package_id="GeWuYou.GFramework.Bilingual",
                assembly_name="GFramework.Bilingual",
                slug="gframework-bilingual",
                xml_path=bilingual_path,
                tfm="net10.0",
                target_frameworks="net10.0",
                description="",
            )
            bilingual_doc = GEN.parse_xml_doc(bilingual_pkg)
            bi_en = GEN.render_package_markdown(bilingual_doc, "en")
            bi_zh = GEN.render_package_markdown(bilingual_doc, "zh-CN")

            self.assertIsNone(CJK_RE.search(bi_en))
            self.assertIn("Synchronous event bus.", bi_en)
            self.assertIn("Thread-confined.", bi_en)
            self.assertIn("Emits the current event. Returns: Handled count.", bi_en)
            self.assertNotIn("::: info", bi_en)

            self.assertIn("同步事件总线。", bi_zh)
            self.assertIn("限单线程使用。", bi_zh)
            self.assertIn("触发当前事件。 返回：处理数量。", bi_zh)
            self.assertNotIn("Synchronous event bus.", bi_zh)
            self.assertNotIn("::: info", bi_zh)

            # 4) Translation sidecar docs/api-reference/translations/<slug>.json overrides/fills both locales
            sidecar_dir = docs_dir / "api-reference" / "translations"
            sidecar_dir.mkdir(parents=True, exist_ok=True)
            sidecar = {
                "T:GFramework.ZhOnly.ConfigLoader": {
                    "summary": {
                        "en": "Loads typed configuration from disk.",
                        "zh-CN": "从磁盘加载类型化配置。",
                    },
                    "remarks": {
                        "en": "Safe for concurrent reads.",
                        "zh-CN": "支持并发读取。",
                    },
                },
                "M:GFramework.ZhOnly.ConfigLoader.Load(System.String)": {
                    "summary": {
                        "en": "Loads a config file by path.",
                        "zh-CN": "按路径读取配置文件。",
                    },
                    "returns": {
                        "en": "Parsed configuration instance.",
                        "zh-CN": "解析后的配置实例。",
                    },
                },
            }
            (sidecar_dir / "gframework-zhonly.json").write_text(
                json.dumps(sidecar, ensure_ascii=False), encoding="utf-8"
            )
            loaded_translations = GEN.load_translations(docs_dir, "gframework-zhonly")
            sidecar_doc = GEN.parse_xml_doc(
                zh_only_pkg,
                assembly_metadata=zh_only_meta,
                translations=loaded_translations,
            )
            sc_en = GEN.render_package_markdown(sidecar_doc, "en")
            sc_zh = GEN.render_package_markdown(sidecar_doc, "zh-CN")

            self.assertIsNone(CJK_RE.search(sc_en))
            self.assertIn("Loads typed configuration from disk.", sc_en)
            self.assertIn("Safe for concurrent reads.", sc_en)
            self.assertIn("Loads a config file by path. Returns: Parsed configuration instance.", sc_en)
            self.assertNotIn("::: info", sc_en)

            self.assertIn("从磁盘加载类型化配置。", sc_zh)
            self.assertIn("支持并发读取。", sc_zh)
            self.assertIn("按路径读取配置文件。 返回：解析后的配置实例。", sc_zh)
            self.assertNotIn("::: info", sc_zh)

            # Shorthand sidecar mapping docId -> {"en": "...", "zh-CN": "..."} also works
            shorthand = {
                "T:GFramework.ZhOnly.ConfigLoader": {
                    "en": "Short English summary.",
                    "zh-CN": "简短中文说明。",
                }
            }
            en_short, peer_en = GEN.resolve_localized_text([], "T:GFramework.ZhOnly.ConfigLoader", "en", shorthand)
            zh_short, peer_zh = GEN.resolve_localized_text([], "T:GFramework.ZhOnly.ConfigLoader", "zh-CN", shorthand)
            self.assertEqual((en_short, peer_en), ("Short English summary.", False))
            self.assertEqual((zh_short, peer_zh), ("简短中文说明。", False))

    def test_determinism_nav_manifest_and_check_drift_detection(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            xml_dir = root / "xmls"
            docs_dir = root / "docs"
            xml_dir.mkdir()
            (xml_dir / "GFramework.Sample.xml").write_text(SAMPLE_XML, encoding="utf-8")
            (xml_dir / "GFramework.Alpha.xml").write_text(
                "<doc><assembly><name>GFramework.Alpha</name></assembly><members>"
                '<member name="T:GFramework.Alpha.Node"><summary>Root node.</summary></member>'
                "</members></doc>",
                encoding="utf-8",
            )

            # First generation run
            res1 = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir))
            self.assertEqual(res1.returncode, 0, res1.stderr)

            nav_path = docs_dir / ".vitepress/api-reference-nav.mts"
            en_sample = docs_dir / "api-reference/packages/gframework-sample.md"
            zh_sample = docs_dir / "zh-CN/api-reference/packages/gframework-sample.md"
            self.assertTrue(nav_path.is_file())
            self.assertTrue(en_sample.is_file())
            self.assertTrue(zh_sample.is_file())

            nav_text = nav_path.read_text(encoding="utf-8")
            self.assertIn("Copyright (c) 2025-2026 GeWuYou", nav_text)
            self.assertIn("SPDX-License-Identifier: Apache-2.0", nav_text)
            self.assertIn("export const GENERATED_API_ITEMS: readonly DocItem[] = [", nav_text)
            # Alphabetical package ordering: Alpha before Sample
            self.assertLess(
                nav_text.index("api-reference/packages/gframework-alpha"),
                nav_text.index("api-reference/packages/gframework-sample"),
            )

            snapshot1 = {
                p.relative_to(docs_dir).as_posix(): p.read_text(encoding="utf-8")
                for p in sorted(docs_dir.rglob("*"))
                if p.is_file()
            }

            # Second generation run must be byte-for-byte identical
            res2 = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir))
            self.assertEqual(res2.returncode, 0, res2.stderr)
            snapshot2 = {
                p.relative_to(docs_dir).as_posix(): p.read_text(encoding="utf-8")
                for p in sorted(docs_dir.rglob("*"))
                if p.is_file()
            }
            self.assertEqual(snapshot1, snapshot2)

            # --check passes when up to date
            chk_ok = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir), "--check")
            self.assertEqual(chk_ok.returncode, 0, chk_ok.stderr)

            # 1) Drift detection: modified markdown file
            en_sample.write_text(en_sample.read_text(encoding="utf-8") + "\nDrift\n", encoding="utf-8")
            chk_stale = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir), "--check")
            self.assertNotEqual(chk_stale.returncode, 0)
            self.assertIn("STALE: docs/api-reference/packages/gframework-sample.md", chk_stale.stderr)

            # Restore and test 2) missing file
            en_sample.unlink()
            chk_missing = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir), "--check")
            self.assertNotEqual(chk_missing.returncode, 0)
            self.assertIn("MISSING: docs/api-reference/packages/gframework-sample.md", chk_missing.stderr)

            # Regenerate and test 3) orphaned extra file
            self.assertEqual(self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir)).returncode, 0)
            orphan = docs_dir / "zh-CN/api-reference/packages/gframework-obsolete.md"
            orphan.write_text("# obsolete\n", encoding="utf-8")
            chk_orphan = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir), "--check")
            self.assertNotEqual(chk_orphan.returncode, 0)
            self.assertIn("ORPHAN: docs/zh-CN/api-reference/packages/gframework-obsolete.md", chk_orphan.stderr)

            # Regenerating cleans up the orphan and restores --check pass
            self.assertEqual(self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir)).returncode, 0)
            self.assertFalse(orphan.exists())
            self.assertEqual(
                self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir), "--check").returncode,
                0,
            )

            # 4) Stale nav manifest detection
            nav_path.write_text("// stale\n", encoding="utf-8")
            chk_nav = self._run_cli("--xml-dir", str(xml_dir), "--docs-dir", str(docs_dir), "--check")
            self.assertNotEqual(chk_nav.returncode, 0)
            self.assertIn("STALE: docs/.vitepress/api-reference-nav.mts", chk_nav.stderr)

    def test_missing_xml_files_exits_nonzero_with_build_hint(self):
        with tempfile.TemporaryDirectory() as tmp:
            empty_dir = Path(tmp) / "empty"
            empty_dir.mkdir()
            res = self._run_cli("--root", str(empty_dir))
            self.assertNotEqual(res.returncode, 0)
            self.assertIn("dotnet build GFramework.sln -c Release", res.stderr)

    def test_repo_discovery_filters_projects_and_prefers_highest_tfm(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)

            # Multi-TFM library -> should pick net10.0 over net9.0/net8.0
            _add_repo_project(
                root,
                "GFramework.Core",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFrameworks>net8.0;net9.0;net10.0</TargetFrameworks><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                built_tfms=["net8.0", "net9.0", "net10.0"],
            )
            # Abstractions library -> netstandard2.1
            _add_repo_project(
                root,
                "GFramework.Core.Abstractions",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                built_tfms=["netstandard2.1"],
            )
            # Excluded: IsPackable=false
            _add_repo_project(
                root,
                "GFramework.Core.Tests",
                "<IsPackable>false</IsPackable><TargetFramework>net10.0</TargetFramework>",
                built_tfms=["net10.0"],
            )
            # Excluded: IncludeBuildOutput=false (analyzer / generator / meta-package)
            _add_repo_project(
                root,
                "GFramework.Analyzers",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><IncludeBuildOutput>false</IncludeBuildOutput><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                built_tfms=["netstandard2.0"],
            )

            eligible = GEN.discover_eligible_projects(root)
            self.assertEqual(
                [(p.csproj_rel, p.package_id) for p in eligible],
                [
                    ("GFramework.Core/GFramework.Core.csproj", "GeWuYou.GFramework.Core"),
                    (
                        "GFramework.Core.Abstractions/GFramework.Core.Abstractions.csproj",
                        "GeWuYou.GFramework.Core.Abstractions",
                    ),
                ],
            )

            discovered = GEN.discover_from_repo(root)
            self.assertEqual(
                [(p.package_id, p.tfm, p.dll_path is not None) for p in discovered],
                [
                    ("GeWuYou.GFramework.Core", "net10.0", True),
                    ("GeWuYou.GFramework.Core.Abstractions", "netstandard2.1", True),
                ],
            )

    def test_validate_ai_assets_checks_package_ids_entry_types_and_skills(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _add_repo_project(
                root,
                "GFramework.Core",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                built_tfms=["net10.0"],
            )
            _add_repo_project(
                root,
                "GFramework.Analyzers",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><IncludeBuildOutput>false</IncludeBuildOutput>",
                built_tfms=["netstandard2.0"],
            )
            skill_md = root / "ai" / "skills" / "gframework-core" / "SKILL.md"
            skill_md.parent.mkdir(parents=True)
            skill_md.write_text(
                "---\nname: gframework-core\ndescription: Core runtime guidance.\n---\n\n# Core\n",
                encoding="utf-8",
            )
            cap_path = root / "ai" / "capability-map.json"
            cap_path.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "capabilities": [
                        {
                            "id": "core",
                            "domain": "Core",
                            "intent": "Core root",
                            "packageId": "GeWuYou.GFramework.Core",
                            "entryTypes": ["GFramework.Core.Root", "GFramework.Core.Box<T>"],
                            "skill": "gframework-core",
                        },
                        {
                            "id": "analyzers",
                            "domain": "Analyzers",
                            "intent": "Compile-time rules",
                            "packageId": "GeWuYou.GFramework.Analyzers",
                            "entryTypes": [],
                            "skill": "gframework-core",
                        },
                    ],
                }),
                encoding="utf-8",
            )

            packages = GEN.discover_from_repo(root)
            meta = {
                "assemblies": [
                    {
                        "assemblyName": "GFramework.Core",
                        "dllPath": str(packages[0].dll_path),
                        "types": [
                            {"docId": "T:GFramework.Core.Root", "namespace": "GFramework.Core", "displayName": "Root"},
                            {"docId": "T:GFramework.Core.Box`1", "namespace": "GFramework.Core", "displayName": "Box<T>"},
                        ],
                    }
                ]
            }

            self.assertEqual(GEN.validate_ai_assets(root, packages, meta, targeted_mode=False), [])

            # Unknown packageId and unknown entryType fail cleanly
            bad_cap = json.loads(cap_path.read_text(encoding="utf-8"))
            bad_cap["capabilities"][0]["entryTypes"].append("GFramework.Core.MissingType")
            bad_cap["capabilities"].append({
                "id": "ghost",
                "domain": "Ghost",
                "intent": "Missing pkg",
                "packageId": "GeWuYou.GFramework.DoesNotExist",
                "entryTypes": [],
                "skill": "gframework-missing",
            })
            cap_path.write_text(json.dumps(bad_cap), encoding="utf-8")
            issues = GEN.validate_ai_assets(root, packages, meta, targeted_mode=False)
            self.assertTrue(any("MissingType" in i for i in issues))
            self.assertTrue(any("DoesNotExist" in i for i in issues))
            self.assertTrue(any("gframework-missing" in i for i in issues))

            # Mismatched skill frontmatter name fails
            skill_md.write_text("---\nname: wrong-name\ndescription: Bad.\n---\n", encoding="utf-8")
            issues_fm = GEN.validate_ai_assets(root, packages, meta, targeted_mode=False)
            self.assertTrue(any("does not match directory" in i for i in issues_fm))

            # Targeted --check touching only a non-API carrier project (0 eligible library projects)
            # must still execute skill frontmatter validation instead of early-returning 0.
            chk_skill = self._run_cli(
                "--root", str(root),
                "--docs-dir", str(root / "docs"),
                "--check",
                "--projects", "GFramework.Analyzers/GFramework.Analyzers.csproj",
            )
            self.assertNotEqual(chk_skill.returncode, 0)
            self.assertIn("does not match directory", chk_skill.stderr)

    def test_validate_ai_assets_validates_generated_symbols(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _add_repo_project(
                root,
                "GFramework.Core",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                built_tfms=["net10.0"],
            )
            _add_repo_project(
                root,
                "GFramework.Godot.All",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><IncludeBuildOutput>false</IncludeBuildOutput>",
                built_tfms=[],
            )
            _add_repo_project(
                root,
                "GFramework.Godot.SourceGenerators",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><IncludeBuildOutput>false</IncludeBuildOutput>",
                built_tfms=["netstandard2.0"],
            )
            skill_md = root / "ai" / "skills" / "gframework-sourcegen" / "SKILL.md"
            skill_md.parent.mkdir(parents=True)
            skill_md.write_text(
                "---\nname: gframework-sourcegen\ndescription: Source generator guidance.\n---\n\n# SourceGen\n",
                encoding="utf-8",
            )
            cap_path = root / "ai" / "capability-map.json"
            base_capabilities = [
                {
                    "id": "sourcegen",
                    "domain": "SourceGen",
                    "intent": "Source generators",
                    "packageId": "GeWuYou.GFramework.Godot.SourceGenerators",
                    "entryTypes": [],
                    "skill": "gframework-sourcegen",
                }
            ]
            valid_cap = {
                "schemaVersion": 1,
                "capabilities": base_capabilities,
                "generatedSymbols": [
                    {
                        "name": "GFramework.Godot.Generated.AudioBuses",
                        "kind": "static class",
                        "packageId": "GeWuYou.GFramework.Godot.SourceGenerators",
                        "bundledIn": ["GeWuYou.GFramework.Godot.All"],
                        "skill": "gframework-sourcegen",
                        "summary": "Generated audio bus constants.",
                    }
                ],
            }
            cap_path.write_text(json.dumps(valid_cap), encoding="utf-8")

            packages = GEN.discover_from_repo(root)
            meta = {"assemblies": []}
            self.assertEqual(GEN.validate_ai_assets(root, packages, meta, targeted_mode=False), [])

            # Duplicate name, missing name, unknown packageId, unknown bundledIn, unknown skill, non-list bundledIn
            invalid_cap = {
                "schemaVersion": 1,
                "capabilities": base_capabilities,
                "generatedSymbols": [
                    {
                        "name": "GFramework.Godot.Generated.AudioBuses",
                        "packageId": "GeWuYou.GFramework.Godot.SourceGenerators",
                        "bundledIn": ["GeWuYou.GFramework.Godot.All"],
                        "skill": "gframework-sourcegen",
                    },
                    {
                        "name": "GFramework.Godot.Generated.AudioBuses",
                        "packageId": "GeWuYou.GFramework.UnknownGenerator",
                        "bundledIn": ["GeWuYou.GFramework.UnknownBundle"],
                        "skill": "gframework-unknown-skill",
                    },
                    {
                        "name": "GFramework.Godot.Generated.BadBundle",
                        "packageId": "GeWuYou.GFramework.Godot.SourceGenerators",
                        "bundledIn": "not-a-list",
                    },
                    {
                        "name": "",
                        "packageId": "GeWuYou.GFramework.Godot.SourceGenerators",
                    },
                ],
            }
            cap_path.write_text(json.dumps(invalid_cap), encoding="utf-8")
            issues = GEN.validate_ai_assets(root, packages, meta, targeted_mode=False)
            self.assertTrue(any("duplicate generatedSymbols name" in i for i in issues), issues)
            self.assertTrue(any("GeWuYou.GFramework.UnknownGenerator" in i for i in issues), issues)
            self.assertTrue(any("GeWuYou.GFramework.UnknownBundle" in i for i in issues), issues)
            self.assertTrue(any("gframework-unknown-skill" in i for i in issues), issues)
            self.assertTrue(any("'bundledIn' must be a list" in i for i in issues), issues)
            self.assertTrue(any("missing non-empty 'name'" in i for i in issues), issues)

            # Non-list generatedSymbols root field fails cleanly
            cap_path.write_text(
                json.dumps({"schemaVersion": 1, "capabilities": base_capabilities, "generatedSymbols": {}}),
                encoding="utf-8",
            )
            issues_type = GEN.validate_ai_assets(root, packages, meta, targeted_mode=False)
            self.assertTrue(any("'generatedSymbols' must be a list" in i for i in issues_type), issues_type)

    def test_targeted_check_still_validates_entry_types_and_detects_stale_extractor(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _add_repo_project(
                root,
                "GFramework.Core",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFramework>net10.0</TargetFramework><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                built_tfms=["net10.0"],
            )
            _add_repo_project(
                root,
                "GFramework.Analyzers",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><IncludeBuildOutput>false</IncludeBuildOutput>",
                built_tfms=["netstandard2.0"],
            )
            skill_md = root / "ai" / "skills" / "gframework-core" / "SKILL.md"
            skill_md.parent.mkdir(parents=True)
            skill_md.write_text(
                "---\nname: gframework-core\ndescription: Core runtime guidance.\n---\n",
                encoding="utf-8",
            )
            cap_path = root / "ai" / "capability-map.json"
            cap_path.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "capabilities": [
                        {
                            "id": "core",
                            "domain": "Core",
                            "intent": "Core root",
                            "packageId": "GeWuYou.GFramework.Core",
                            "entryTypes": ["GFramework.Core.NonExistentType"],
                            "skill": "gframework-core",
                        }
                    ],
                }),
                encoding="utf-8",
            )
            core_dll = root / "GFramework.Core/bin/Release/net10.0/GFramework.Core.dll"
            meta_path = root / "metadata.json"
            meta_path.write_text(
                json.dumps({
                    "assemblies": [
                        {
                            "assemblyName": "GFramework.Core",
                            "dllPath": str(core_dll),
                            "types": [
                                {"docId": "T:GFramework.Core.Root", "namespace": "GFramework.Core", "displayName": "Root"}
                            ],
                        }
                    ]
                }),
                encoding="utf-8",
            )

            # Targeted run with 0 affected library projects MUST still validate entryTypes against available metadata.
            res = self._run_cli(
                "--root", str(root),
                "--docs-dir", str(root / "docs"),
                "--metadata-json", str(meta_path),
                "--check",
                "--projects", "GFramework.Analyzers/GFramework.Analyzers.csproj",
            )
            self.assertNotEqual(res.returncode, 0)
            self.assertIn("NonExistentType", res.stderr)

            # Verify _extractor_dll_is_stale detects newer source files cleanly.
            ext_dir = root / "GFramework.Tools.ApiDocExtractor"
            ext_dll = ext_dir / "bin/Release/net10.0/GFramework.Tools.ApiDocExtractor.dll"
            ext_cs = ext_dir / "Program.cs"
            ext_dll.parent.mkdir(parents=True, exist_ok=True)
            ext_cs.write_text("// old\n", encoding="utf-8")
            ext_dll.write_bytes(b"dll")
            import os as _os
            base_ts = ext_dll.stat().st_mtime
            _os.utime(ext_cs, (base_ts - 10, base_ts - 10))
            self.assertFalse(GEN._extractor_dll_is_stale(root, ext_dir, ext_dll))
            _os.utime(ext_cs, (base_ts + 10, base_ts + 10))
            self.assertTrue(GEN._extractor_dll_is_stale(root, ext_dir, ext_dll))


if __name__ == "__main__":
    unittest.main()
