#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for scripts/generate-api-docs.py."""

from __future__ import annotations

import importlib.util
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import textwrap
import unittest


SCRIPT_PATH = Path(__file__).resolve().parent / "generate-api-docs.py"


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
            for locale in ("en", "zh-CN"):
                md = GEN.render_package_markdown(doc, locale)
                # Raw mustache braces must never appear anywhere in rendered markdown
                self.assertNotIn("{{", md)
                self.assertNotIn("}}", md)
                # Outside backtick spans, raw angle brackets / HTML tags must never appear
                prose = _strip_inline_code_and_fences(md)
                self.assertNotIn("<script>", prose)
                self.assertNotIn("<T>", prose)
                self.assertNotIn("<TKey, TValue>", prose)
                self.assertNotIn("<=", prose)
                # Verify escaped forms exist
                self.assertIn("&lt;script&gt;", md)
                self.assertIn("&lt;T&gt;", md)
                self.assertIn("&lt;=", md)
                self.assertIn("&#123;&#123;mustache&#125;&#125;", md)
                self.assertIn("<code>&#123;&#123;inline_mustache&#125;&#125;</code>", md)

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
                <member name="M:GFramework.LongSig.Runner.Execute(System.Func{System.String,System.Collections.Generic.IReadOnlyDictionary{System.String,System.Collections.Generic.IReadOnlyList{System.Int32}}},System.Action{System.Collections.Generic.Dictionary{System.String,System.Object}},System.Collections.Generic.IEqualityComparer{System.String},System.Threading.CancellationToken)">
                  <summary>Writes into <see cref="T:System.Span`1"/> and returns <see langword="true"/>.</summary>
                  <param name="resolverFactory">Factory parameter.</param>
                  <param name="diagnosticsCallback">Diagnostics callback parameter.</param>
                  <param name="keyComparer">Key comparer parameter.</param>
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
            for locale in ("en", "zh-CN"):
                md = GEN.render_package_markdown(doc, locale)
                for line in md.splitlines():
                    if line.startswith("| "):
                        self.assertEqual(line.count("`") % 2, 0, f"Unbalanced backticks in line: {line}")
                prose = _strip_inline_code_and_fences(md)
                self.assertNotIn("<", prose)
                self.assertNotIn(">", prose)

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

            def add_proj(
                name: str,
                props: str,
                tfms: list[str],
            ) -> None:
                pdir = root / name
                pdir.mkdir(parents=True, exist_ok=True)
                (pdir / f"{name}.csproj").write_text(
                    f"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>{props}</PropertyGroup></Project>",
                    encoding="utf-8",
                )
                for tfm in tfms:
                    out = pdir / "bin" / "Release" / tfm
                    out.mkdir(parents=True, exist_ok=True)
                    (out / f"{name}.xml").write_text(
                        f"<doc><assembly><name>{name}</name></assembly><members>"
                        f'<member name="T:{name}.Root"><summary>From {tfm}.</summary></member>'
                        "</members></doc>",
                        encoding="utf-8",
                    )

            # Multi-TFM library -> should pick net10.0 over net9.0/net8.0
            add_proj(
                "GFramework.Core",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><TargetFrameworks>net8.0;net9.0;net10.0</TargetFrameworks><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                ["net8.0", "net9.0", "net10.0"],
            )
            # Abstractions library -> netstandard2.1
            add_proj(
                "GFramework.Core.Abstractions",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                ["netstandard2.1"],
            )
            # Excluded: IsPackable=false
            add_proj(
                "GFramework.Core.Tests",
                "<IsPackable>false</IsPackable><TargetFramework>net10.0</TargetFramework>",
                ["net10.0"],
            )
            # Excluded: IncludeBuildOutput=false (analyzer / generator / meta-package)
            add_proj(
                "GFramework.Analyzers",
                "<PackageId>GeWuYou.$(AssemblyName)</PackageId><IncludeBuildOutput>false</IncludeBuildOutput><GenerateDocumentationFile>true</GenerateDocumentationFile>",
                ["netstandard2.0"],
            )

            discovered = GEN.discover_from_repo(root)
            self.assertEqual(
                [(p.package_id, p.tfm) for p in discovered],
                [
                    ("GeWuYou.GFramework.Core", "net10.0"),
                    ("GeWuYou.GFramework.Core.Abstractions", "netstandard2.1"),
                ],
            )


if __name__ == "__main__":
    unittest.main()
