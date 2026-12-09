#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for scripts/benchmark_compare.py."""
from __future__ import annotations

import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest import mock

import benchmark_compare


def _write_report(directory: Path, filename: str, benchmarks: list[dict]) -> Path:
    directory.mkdir(parents=True, exist_ok=True)
    path = directory / filename
    path.write_text(json.dumps({"Title": filename, "Benchmarks": benchmarks}), encoding="utf-8")
    return path


class BenchmarkCompareTests(unittest.TestCase):
    def test_summary_renders_scaled_units_and_writes_output(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            _write_report(
                root / "results",
                "Runtime-report-full.json",
                [
                    {
                        "FullName": "GFramework.Benchmarks.Gameplay.StatEvaluatorBenchmarks.Evaluate_ReadOnlySpan [OperationCount=16]",
                        "Statistics": {"Mean": 42.5, "StandardError": 0.4, "StandardDeviation": 1.2},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "GFramework.Benchmarks.Ecs.ArchRuntimeBenchmarks.Update_DirectNativePath [EntityCount=10000]",
                        "Statistics": {"Mean": 1_250_000.0, "StandardError": 2_500.0, "StandardDeviation": 9_000.0},
                        "Memory": {"BytesAllocatedPerOperation": 2048},
                    },
                ],
            )
            output = root / "summary.md"
            buf = io.StringIO()
            with mock.patch("sys.stdout", buf):
                code = benchmark_compare.main([str(root), "--title", "Custom Title", "--output", str(output)])

            self.assertEqual(code, 0)
            text = output.read_text(encoding="utf-8")
            self.assertEqual(text, buf.getvalue())
            self.assertIn("## Custom Title", text)
            self.assertIn("42.50 ns", text)
            self.assertIn("0 B", text)
            self.assertIn("1.25 ms", text)
            self.assertIn("2.00 KB", text)

    def test_comparison_classifies_ok_improved_regression_new_and_removed(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            base_dir = root / "base"
            curr_dir = root / "curr"
            _write_report(
                base_dir,
                "Suite-report-full.json",
                [
                    {
                        "FullName": "Bench.Stable",
                        "Statistics": {"Mean": 100.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.Faster",
                        "Statistics": {"Mean": 200.0},
                        "Memory": {"BytesAllocatedPerOperation": 64},
                    },
                    {
                        "FullName": "Bench.Slower",
                        "Statistics": {"Mean": 100.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.AllocRegression",
                        "Statistics": {"Mean": 100.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.OldRemoved",
                        "Statistics": {"Mean": 50.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                ],
            )
            _write_report(
                curr_dir,
                "Suite-report-full.json",
                [
                    {
                        "FullName": "Bench.Stable",
                        "Statistics": {"Mean": 105.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.Faster",
                        "Statistics": {"Mean": 120.0},
                        "Memory": {"BytesAllocatedPerOperation": 64},
                    },
                    {
                        "FullName": "Bench.Slower",
                        "Statistics": {"Mean": 135.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.AllocRegression",
                        "Statistics": {"Mean": 100.0},
                        "Memory": {"BytesAllocatedPerOperation": 32},
                    },
                    {
                        "FullName": "Bench.BrandNew",
                        "Statistics": {"Mean": 25.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                ],
            )

            out_buf = io.StringIO()
            err_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf), mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main(
                    [str(curr_dir), "--baseline", str(base_dir), "--mean-threshold", "15", "--fail-on-regression"]
                )

            self.assertEqual(code, 1)
            report = out_buf.getvalue()
            self.assertIn("`Bench.Stable` | 100.00 ns | 105.00 ns | +5.00% | 0 B | 0 B | 0 B | OK", report)
            self.assertIn("`Bench.Faster` | 200.00 ns | 120.00 ns | -40.00% | 64 B | 64 B | 0 B | IMPROVED", report)
            self.assertIn("`Bench.Slower` | 100.00 ns | 135.00 ns | +35.00% | 0 B | 0 B | 0 B | REGRESSION", report)
            self.assertIn("`Bench.AllocRegression` | 100.00 ns | 100.00 ns | +0.00% | 0 B | 32 B | +32 B | REGRESSION", report)
            self.assertIn("`Bench.BrandNew` | N/A | 25.00 ns | N/A | N/A | 0 B | N/A | NEW", report)
            self.assertIn("`Bench.OldRemoved` | 50.00 ns | N/A | N/A | 0 B | N/A | N/A | REMOVED", report)
            self.assertIn("Detected 2 benchmark regression(s).", err_buf.getvalue())

    def test_missing_measurements_marked_incomplete_and_fails_regression_check(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            base_dir = root / "base"
            curr_dir = root / "curr"
            _write_report(
                base_dir,
                "Suite-report-full.json",
                [
                    {
                        "FullName": "Bench.IncompleteStats",
                        "Statistics": {"Mean": 100.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.IncompleteMemory",
                        "Statistics": {"Mean": 100.0},
                        "Memory": None,
                    },
                ],
            )
            _write_report(
                curr_dir,
                "Suite-report-full.json",
                [
                    {
                        "FullName": "Bench.IncompleteStats",
                        "Statistics": None,
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                    {
                        "FullName": "Bench.IncompleteMemory",
                        "Statistics": {"Mean": 100.0},
                        "Memory": {"BytesAllocatedPerOperation": 0},
                    },
                ],
            )

            out_buf = io.StringIO()
            err_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf), mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main(
                    [str(curr_dir), "--baseline", str(base_dir), "--fail-on-regression"]
                )

            self.assertEqual(code, 1)
            report = out_buf.getvalue()
            self.assertIn("`Bench.IncompleteStats` | 100.00 ns | N/A | N/A | 0 B | 0 B | 0 B | FAILED", report)
            self.assertIn("`Bench.IncompleteMemory` | 100.00 ns | 100.00 ns | +0.00% | N/A | 0 B | N/A | INCOMPLETE", report)
            self.assertIn("Detected 1 benchmark(s) without valid timing measurements.", err_buf.getvalue())

    def test_new_entry_without_timing_statistics_fails_even_with_fail_on_regression(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            base_dir = root / "base"
            curr_dir = root / "curr"
            _write_report(
                base_dir,
                "Suite-report-full.json",
                [{"FullName": "Bench.Existing", "Statistics": {"Mean": 100.0}, "Memory": {"BytesAllocatedPerOperation": 0}}],
            )
            _write_report(
                curr_dir,
                "Suite-report-full.json",
                [
                    {"FullName": "Bench.Existing", "Statistics": {"Mean": 100.0}, "Memory": {"BytesAllocatedPerOperation": 0}},
                    {"FullName": "Bench.BrokenNew", "Statistics": None, "Memory": None},
                ],
            )
            out_buf = io.StringIO()
            err_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf), mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main(
                    [str(curr_dir), "--baseline", str(base_dir), "--fail-on-regression"]
                )

            self.assertEqual(code, 1)
            self.assertIn("`Bench.BrokenNew` | N/A | N/A | N/A | N/A | N/A | N/A | FAILED", out_buf.getvalue())
            self.assertIn("Detected 1 benchmark(s) without valid timing measurements.", err_buf.getvalue())

    def test_baseline_only_missing_timing_fails_even_without_fail_on_regression(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            base_dir = root / "base"
            curr_dir = root / "curr"
            _write_report(
                base_dir,
                "Suite-report-full.json",
                [{"FullName": "Bench.BrokenBase", "Statistics": None, "Memory": {"BytesAllocatedPerOperation": 0}}],
            )
            _write_report(
                curr_dir,
                "Suite-report-full.json",
                [{"FullName": "Bench.BrokenBase", "Statistics": {"Mean": 100.0}, "Memory": {"BytesAllocatedPerOperation": 0}}],
            )
            out_buf = io.StringIO()
            err_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf), mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main([str(curr_dir), "--baseline", str(base_dir)])

            self.assertEqual(code, 1)
            self.assertIn("`Bench.BrokenBase` | N/A | 100.00 ns | N/A | 0 B | 0 B | 0 B | FAILED", out_buf.getvalue())
            self.assertIn("Detected 1 benchmark(s) without valid timing measurements.", err_buf.getvalue())

    def test_shared_job_matches_across_multi_job_baseline_and_single_job_current(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            base_dir = root / "base"
            curr_dir = root / "curr"
            _write_report(
                base_dir,
                "Startup-report-full.json",
                [
                    {
                        "FullName": "Bench.Startup",
                        "DisplayInfo": "Bench.Startup: ColdStart",
                        "Statistics": {"Mean": 1_000.0},
                        "Memory": {"BytesAllocatedPerOperation": 64},
                    },
                    {
                        "FullName": "Bench.Startup",
                        "DisplayInfo": "Bench.Startup: Dry",
                        "Statistics": {"Mean": 2_000.0},
                        "Memory": {"BytesAllocatedPerOperation": 128},
                    },
                ],
            )
            _write_report(
                curr_dir,
                "Startup-report-full.json",
                [
                    {
                        "FullName": "Bench.Startup",
                        "DisplayInfo": "Bench.Startup: ColdStart",
                        "Statistics": {"Mean": 1_500.0},
                        "Memory": {"BytesAllocatedPerOperation": 64},
                    },
                ],
            )
            out_buf = io.StringIO()
            err_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf), mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main(
                    [str(curr_dir), "--baseline", str(base_dir), "--fail-on-regression"]
                )

            self.assertEqual(code, 1)
            report = out_buf.getvalue()
            self.assertIn(
                "`Bench.Startup [Bench.Startup: ColdStart]` | 1.00 us | 1.50 us | +50.00% | 64 B | 64 B | 0 B | REGRESSION",
                report,
            )
            self.assertIn(
                "`Bench.Startup [Bench.Startup: Dry]` | 2.00 us | N/A | N/A | 128 B | N/A | N/A | REMOVED",
                report,
            )
            self.assertIn("Detected 1 benchmark regression(s).", err_buf.getvalue())

    def test_summary_fails_when_timing_statistics_missing(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            _write_report(
                root,
                "Failed-report-full.json",
                [
                    {
                        "FullName": "Bench.Broken",
                        "Statistics": None,
                        "Memory": None,
                    },
                ],
            )
            out_buf = io.StringIO()
            err_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf), mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main([str(root)])

            self.assertEqual(code, 1)
            self.assertIn("`Bench.Broken` | N/A | N/A | N/A | N/A | FAILED", out_buf.getvalue())
            self.assertIn("Detected 1 benchmark(s) without valid timing measurements.", err_buf.getvalue())

    def test_comparison_allows_both_sides_without_memory_diagnoser(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            base_dir = root / "base"
            curr_dir = root / "curr"
            _write_report(
                base_dir,
                "NoMem-report-full.json",
                [{"FullName": "Bench.TimingOnly", "Statistics": {"Mean": 100.0}, "Memory": None}],
            )
            _write_report(
                curr_dir,
                "NoMem-report-full.json",
                [{"FullName": "Bench.TimingOnly", "Statistics": {"Mean": 105.0}, "Memory": None}],
            )
            out_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf):
                code = benchmark_compare.main(
                    [str(curr_dir), "--baseline", str(base_dir), "--fail-on-regression"]
                )

            self.assertEqual(code, 0)
            self.assertIn("`Bench.TimingOnly` | 100.00 ns | 105.00 ns | +5.00% | N/A | N/A | N/A | OK", out_buf.getvalue())

    def test_multi_job_reports_disambiguate_same_fullname_without_overwrite(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            _write_report(
                root,
                "MultiJob-report-full.json",
                [
                    {
                        "FullName": "Bench.Startup",
                        "DisplayInfo": "Bench.Startup: ColdStart",
                        "Statistics": {"Mean": 1_000.0},
                        "Memory": {"BytesAllocatedPerOperation": 64},
                    },
                    {
                        "FullName": "Bench.Startup",
                        "DisplayInfo": "Bench.Startup: Dry",
                        "Statistics": {"Mean": 2_000.0},
                        "Memory": {"BytesAllocatedPerOperation": 128},
                    },
                ],
            )
            out_buf = io.StringIO()
            with mock.patch("sys.stdout", out_buf):
                code = benchmark_compare.main([str(root)])

            self.assertEqual(code, 0)
            report = out_buf.getvalue()
            self.assertIn("`Bench.Startup [Bench.Startup: ColdStart]`", report)
            self.assertIn("`Bench.Startup [Bench.Startup: Dry]`", report)

    def test_duplicate_unqualified_entries_fail_instead_of_silent_overwrite(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            _write_report(
                root,
                "Dup-report-full.json",
                [
                    {"FullName": "Bench.Same", "Statistics": {"Mean": 100.0}},
                    {"FullName": "Bench.Same", "Statistics": {"Mean": 200.0}},
                ],
            )
            err_buf = io.StringIO()
            with mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main([str(root)])

            self.assertEqual(code, 2)
            self.assertIn("Duplicate benchmark key 'Bench.Same'", err_buf.getvalue())

    def test_missing_reports_exits_with_code_2(self):
        with tempfile.TemporaryDirectory() as folder:
            err_buf = io.StringIO()
            with mock.patch("sys.stderr", err_buf):
                code = benchmark_compare.main([folder])
            self.assertEqual(code, 2)
            self.assertIn("No BenchmarkDotNet Full JSON reports", err_buf.getvalue())


if __name__ == "__main__":
    unittest.main()
