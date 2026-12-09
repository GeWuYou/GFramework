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


    def test_opencover_merges_opposite_branch_arms_across_projects(self):
        opencover_a = """<?xml version="1.0" encoding="utf-8"?>
<CoverageSession>
  <Modules>
    <Module>
      <ModuleName>GFramework.Core</ModuleName>
      <Files>
        <File uid="1" fullPath="/repo/GFramework.Core/Branch.cs" />
        <File uid="2" fullPath="/repo/GFramework.Core/obj/Release/net10.0/Gen.cs" />
      </Files>
      <Classes>
        <Class>
          <FullName>GFramework.Core.Branch</FullName>
          <Methods>
            <Method>
              <Name>System.Int32 GFramework.Core.Branch::Eval(System.Boolean)</Name>
              <SequencePoints>
                <SequencePoint vc="1" sl="10" fileid="1" />
                <SequencePoint vc="0" sl="1" fileid="2" />
              </SequencePoints>
              <BranchPoints>
                <BranchPoint vc="1" sl="10" offset="12" offsetend="20" path="0" fileid="1" />
                <BranchPoint vc="0" sl="10" offset="12" offsetend="28" path="1" fileid="1" />
              </BranchPoints>
            </Method>
          </Methods>
        </Class>
      </Classes>
    </Module>
    <Module>
      <ModuleName>GFramework.Core.Tests</ModuleName>
      <Files><File uid="1" fullPath="/repo/GFramework.Core.Tests/BranchTests.cs" /></Files>
      <Classes><Class><FullName>BranchTests</FullName><Methods><Method><Name>Test</Name>
        <SequencePoints><SequencePoint vc="1" sl="5" fileid="1" /></SequencePoints>
        <BranchPoints />
      </Method></Methods></Class></Classes>
    </Module>
  </Modules>
</CoverageSession>
"""
        opencover_b = """<?xml version="1.0" encoding="utf-8"?>
<CoverageSession>
  <Modules>
    <Module>
      <ModuleName>GFramework.Core</ModuleName>
      <Files>
        <File uid="7" fullPath="/repo/GFramework.Core/Branch.cs" />
      </Files>
      <Classes>
        <Class>
          <FullName>GFramework.Core.Branch</FullName>
          <Methods>
            <Method>
              <Name>System.Int32 GFramework.Core.Branch::Eval(System.Boolean)</Name>
              <SequencePoints>
                <SequencePoint vc="2" sl="10" fileid="7" />
              </SequencePoints>
              <BranchPoints>
                <BranchPoint vc="0" sl="10" offset="12" offsetend="20" path="0" fileid="7" />
                <BranchPoint vc="2" sl="10" offset="12" offsetend="28" path="1" fileid="7" />
              </BranchPoints>
            </Method>
          </Methods>
        </Class>
      </Classes>
    </Module>
  </Modules>
</CoverageSession>
"""
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "run1").mkdir()
            (root / "run1/coverage.opencover.xml").write_text(opencover_a, encoding="utf-8")
            # Cobertura alongside OpenCover should be ignored in favor of exact OpenCover branch union.
            (root / "run1/coverage.cobertura.xml").write_text(SAMPLE_A, encoding="utf-8")
            (root / "run1/In/host").mkdir(parents=True)
            (root / "run1/In/host/coverage.opencover.xml").write_text(opencover_a, encoding="utf-8")
            (root / "run2").mkdir()
            (root / "run2/coverage.opencover.xml").write_text(opencover_b, encoding="utf-8")

            fmt, files = coverage_report.discover_coverage_files(root)
            self.assertEqual(fmt, "opencover")
            self.assertEqual(len(files), 2)
            summary = coverage_report.merge_opencover(files, repo_root=Path("/repo"))
            self.assertEqual(len(summary["assemblies"]), 1)
            core = summary["assemblies"][0]
            self.assertEqual(core["lines_covered"], 1)
            self.assertEqual(core["lines_total"], 1)
            self.assertEqual(core["branches_covered"], 2)
            self.assertEqual(core["branches_total"], 2)
            self.assertEqual(core["branch_rate"], 100.0)


if __name__ == "__main__":
    unittest.main()
