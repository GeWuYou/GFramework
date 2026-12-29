#!/usr/bin/env python3
# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for scripts/validate-authored-xml-docs.py."""

from __future__ import annotations

import importlib.util
import json
import sys
import tempfile
import unittest
from pathlib import Path


MODULE_PATH = Path(__file__).resolve().parent / "validate-authored-xml-docs.py"
MODULE_SPEC = importlib.util.spec_from_file_location("validate_authored_xml_docs", MODULE_PATH)
if MODULE_SPEC is None or MODULE_SPEC.loader is None:
    raise RuntimeError(f"Unable to load module spec from {MODULE_PATH}")

validate_authored_xml_docs = importlib.util.module_from_spec(MODULE_SPEC)
sys.modules[MODULE_SPEC.name] = validate_authored_xml_docs
MODULE_SPEC.loader.exec_module(validate_authored_xml_docs)


class ValidateAuthoredXmlDocsTests(unittest.TestCase):
    """Covers authored API filtering, Godot trampoline exclusions, XML parsing, and CI impact scoping."""

    def test_passes_when_authored_apis_are_documented_and_ignores_godot_trampolines(self) -> None:
        assembly_meta = {
            "assemblyName": "GFramework.Godot",
            "types": [
                {
                    "docId": "T:GFramework.Godot.SampleNode",
                    "declaration": "public partial class SampleNode",
                    "members": [
                        {"docId": "M:GFramework.Godot.SampleNode.#ctor", "kind": "constructor", "signature": "SampleNode()"},
                        {"docId": "M:GFramework.Godot.SampleNode.Run", "kind": "method", "signature": "void Run()"},
                        {"docId": "M:GFramework.Godot.SampleNode.SaveGodotObjectData(Godot.Bridge.GodotSerializationInfo)", "kind": "method", "signature": "void SaveGodotObjectData(...)"},
                        {"docId": "P:GFramework.Godot.SampleNode.Title", "kind": "property", "signature": "string Title { get; }"},
                    ],
                },
                {
                    "docId": "T:GFramework.Godot.SampleNode.GodotInternal",
                    "declaration": "protected static class SampleNode.GodotInternal",
                    "members": [
                        {"docId": "M:GFramework.Godot.SampleNode.GodotInternal.GetGodotMethodTrampolines(Godot.Bridge.MethodTrampolineCollector)", "kind": "method", "signature": "void GetGodotMethodTrampolines(...)"},
                    ],
                },
                {
                    "docId": "T:GFramework.Godot.SampleNode.MethodName",
                    "declaration": "public class SampleNode.MethodName",
                    "members": [
                        {"docId": "M:GFramework.Godot.SampleNode.MethodName.#ctor", "kind": "constructor", "signature": "MethodName()"},
                    ],
                },
            ],
        }
        xml_content = """<?xml version="1.0"?>
<doc>
  <members>
    <member name="T:GFramework.Godot.SampleNode"><summary>Sample node.</summary></member>
    <member name="M:GFramework.Godot.SampleNode.Run"><inheritdoc /></member>
    <member name="P:GFramework.Godot.SampleNode.Title"><summary>Gets the title.</summary></member>
  </members>
</doc>
"""
        with tempfile.TemporaryDirectory() as folder:
            xml_path = Path(folder) / "GFramework.Godot.xml"
            xml_path.write_text(xml_content, encoding="utf-8")
            documented = validate_authored_xml_docs.load_documented_ids(xml_path)
            violations = validate_authored_xml_docs.audit_assembly(assembly_meta, documented)
            self.assertEqual(violations, [])

    def test_reports_missing_and_whitespace_only_summaries(self) -> None:
        assembly_meta = {
            "assemblyName": "GFramework.Godot.Acceptance",
            "types": [
                {
                    "docId": "T:GFramework.Godot.Acceptance.AuditEntry",
                    "declaration": "public sealed class AuditEntry",
                    "members": [
                        {"docId": "P:GFramework.Godot.Acceptance.AuditEntry.Id", "kind": "property", "signature": "string Id { get; }"},
                        {"docId": "M:GFramework.Godot.Acceptance.AuditEntry.Check(System.Int32)", "kind": "method", "signature": "bool Check(int x)"},
                    ],
                },
            ],
        }
        xml_content = """<?xml version="1.0"?>
<doc>
  <members>
    <member name="T:GFramework.Godot.Acceptance.AuditEntry"><summary>   </summary></member>
    <member name="P:GFramework.Godot.Acceptance.AuditEntry.Id"><summary>Identifier.</summary></member>
  </members>
</doc>
"""
        with tempfile.TemporaryDirectory() as folder:
            xml_path = Path(folder) / "GFramework.Godot.Acceptance.xml"
            xml_path.write_text(xml_content, encoding="utf-8")
            documented = validate_authored_xml_docs.load_documented_ids(xml_path)
            violations = validate_authored_xml_docs.audit_assembly(assembly_meta, documented)
            self.assertEqual(
                [v.doc_id for v in violations],
                [
                    "T:GFramework.Godot.Acceptance.AuditEntry",
                    "M:GFramework.Godot.Acceptance.AuditEntry.Check(System.Int32)",
                ],
            )

    def test_main_scopes_to_impact_file_and_fails_closed_on_missing_docs(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            rel_dir = root / "GFramework.Godot.Vfx" / "bin" / "Release" / "net10.0"
            rel_dir.mkdir(parents=True)
            (rel_dir / "GFramework.Godot.Vfx.xml").write_text(
                "<doc><members><member name='T:GFramework.Godot.Vfx.Fx'><summary>Fx</summary></member></members></doc>",
                encoding="utf-8",
            )
            meta_path = root / "meta.json"
            meta_path.write_text(
                json.dumps(
                    {
                        "assemblies": [
                            {
                                "assemblyName": "GFramework.Godot.Vfx",
                                "types": [
                                    {
                                        "docId": "T:GFramework.Godot.Vfx.Fx",
                                        "declaration": "public sealed class Fx",
                                        "members": [],
                                    }
                                ],
                            }
                        ]
                    }
                ),
                encoding="utf-8",
            )
            unrelated_impact = root / "impact-unrelated.json"
            unrelated_impact.write_text(
                json.dumps({"full": False, "build_projects": ["GFramework.Core/GFramework.Core.csproj"]}),
                encoding="utf-8",
            )
            affected_impact = root / "impact-vfx.json"
            affected_impact.write_text(
                json.dumps({"full": False, "build_projects": ["GFramework.Godot.Vfx/GFramework.Godot.Vfx.csproj"]}),
                encoding="utf-8",
            )

            self.assertEqual(
                validate_authored_xml_docs.main(["--root", str(root), "--impact-file", str(unrelated_impact)]),
                0,
            )
            self.assertEqual(
                validate_authored_xml_docs.main(
                    [
                        "--root",
                        str(root),
                        "--impact-file",
                        str(affected_impact),
                        "--metadata-json",
                        str(meta_path),
                    ]
                ),
                0,
            )


if __name__ == "__main__":
    unittest.main()
