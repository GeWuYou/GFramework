#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for Cobertura XML coverage merging and summary reporting."""
from contextlib import redirect_stdout
from io import StringIO
import json
from pathlib import Path
import tempfile
import unittest

import coverage_report


SAMPLE_A = """<?xml version="1.0" encoding="utf-8"?>
<coverage>
  <sources><source>/repo/</source></sources>
  <packages>
    <package name="GFramework.Core">
      <classes>
        <class name="Foo" filename="GFramework.Core/Foo.cs">
          <lines>
            <line number="10" hits="1" branch="true" condition-coverage="50% (1/2)" />
            <line number="11" hits="0" branch="false" />
          </lines>
        </class>
        <class name="Gen" filename="GFramework.Core/obj/Release/net10.0/Gen.cs">
          <lines>
            <line number="1" hits="0" branch="false" />
          </lines>
        </class>
      </classes>
    </package>
    <package name="GFramework.Core.Tests">
      <classes>
        <class name="FooTests" filename="GFramework.Core.Tests/FooTests.cs">
          <lines><line number="5" hits="1" branch="false" /></lines>
        </class>
      </classes>
    </package>
  </packages>
</coverage>
"""

SAMPLE_B = """<?xml version="1.0" encoding="utf-8"?>
<coverage>
  <sources><source>/</source></sources>
  <packages>
    <package name="GFramework.Core">
      <classes>
        <class name="Foo" filename="repo/GFramework.Core/Foo.cs">
          <lines>
            <line number="10" hits="0" branch="true" condition-coverage="100% (2/2)" />
            <line number="11" hits="2" branch="false" />
          </lines>
        </class>
      </classes>
    </package>
  </packages>
</coverage>
"""


class CoverageReportTests(unittest.TestCase):
    def test_merges_across_differing_source_roots_and_skips_in_mirrors(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "run1").mkdir()
            (root / "run1/coverage.cobertura.xml").write_text(SAMPLE_A, encoding="utf-8")
            (root / "run1/In/host").mkdir(parents=True)
            (root / "run1/In/host/coverage.cobertura.xml").write_text(SAMPLE_A, encoding="utf-8")
            (root / "run2").mkdir()
            (root / "run2/coverage.cobertura.xml").write_text(SAMPLE_B, encoding="utf-8")

            files = coverage_report.discover_cobertura_files(root)
            self.assertEqual(len(files), 2)
            summary = coverage_report.merge_cobertura(files, repo_root=Path("/repo"))
            self.assertEqual(len(summary["assemblies"]), 1)
            core = summary["assemblies"][0]
            self.assertEqual(core["assembly"], "GFramework.Core")
            self.assertEqual(core["lines_covered"], 2)
            self.assertEqual(core["lines_total"], 2)
            self.assertEqual(core["branches_covered"], 2)
            self.assertEqual(core["branches_total"], 2)
            self.assertEqual(summary["total"]["line_rate"], 100.0)

    def test_empty_results_directory_is_graceful_noop(self):
        with tempfile.TemporaryDirectory() as folder:
            buf = StringIO()
            with redirect_stdout(buf):
                summary, code = coverage_report.generate_report(Path(folder))
            self.assertIsNone(summary)
            self.assertEqual(code, 0)

    def test_threshold_and_artifact_outputs(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "run1").mkdir()
            (root / "run1/coverage.cobertura.xml").write_text(SAMPLE_A, encoding="utf-8")
            md_out = root / "out/summary.md"
            json_out = root / "out/summary.json"
            buf = StringIO()
            with redirect_stdout(buf):
                summary, code = coverage_report.generate_report(
                    root,
                    repo_root=Path("/repo"),
                    output_path=md_out,
                    json_output=json_out,
                    min_line=80.0,
                )
            self.assertEqual(code, 1)
            self.assertEqual(summary["total"]["line_rate"], 50.0)
            self.assertIn("GFramework.Core", md_out.read_text(encoding="utf-8"))
            loaded = json.loads(json_out.read_text(encoding="utf-8"))
            self.assertEqual(loaded["total"]["lines_covered"], 1)


if __name__ == "__main__":
    unittest.main()
