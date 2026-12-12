# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Contract tests for acceptance decisions. No real timers or machine-specific budgets."""

import json
import tempfile
import unittest
from pathlib import Path

from benchmark_compare import BenchmarkEntry
from benchmark_pairs import ENVIRONMENT, classify, compare
from stability import assess, complete, duration


class StabilityTests(unittest.TestCase):
    def test_terminal_duration_is_independent_of_sample_boundary(self):
        rows = [{"elapsed": 10.97}]
        self.assertTrue(complete(rows, 11.02, 11))
        self.assertFalse(complete(rows, 10.99, 11))
        self.assertFalse(complete(rows, 22, 11))
        self.assertFalse(complete([], 11, 11))

    def test_duration_and_windows(self):
        self.assertEqual(duration("120m"), duration("2h"))
        rows = [dict(elapsed=i * 10, live=100_000_000, handles=10, threads=5, p95={"ecs": 1})
                for i in range(1, 721)]
        self.assertEqual(assess(rows), [])
        for row in rows[-90:]:
            row.update(live=120_000_000, p95={"ecs": 1.21})
        self.assertEqual(len(assess(rows)), 2)
        self.assertEqual(assess(rows[:100] + rows[-1:]), ["Insufficient telemetry"])

    def test_transient_thread_growth_recovers(self):
        rows = [dict(elapsed=i * 10, live=1, handles=10, threads=5, p95={}) for i in range(1, 721)]
        for i, row in enumerate(rows[90:180]):
            row["threads"] += i // 30
        self.assertEqual(assess(rows), [])
        for i, row in enumerate(rows[-90:]):
            row["threads"] += i // 30
        self.assertTrue(assess(rows))

    def test_paired_thresholds(self):
        def entry(ns, size):
            return BenchmarkEntry("example", ns, None, None, size)

        normal = entry(100, 200)
        base = [normal] * 3
        self.assertEqual(classify(base, [normal, normal, entry(160, 300)]), "NOISY")
        self.assertEqual(classify(base, [entry(116, 200), normal, entry(120, 200)]), "REGRESSION")
        self.assertEqual(classify(base, [entry(115, 231)] * 3), "OK")
        self.assertEqual(classify(base, [entry(100, 232)] * 3), "REGRESSION")
        self.assertEqual(classify([entry(100, 0)] * 3, [entry(100, 1)] * 3), "REGRESSION")

    def test_paired_inputs_require_identical_environments_and_cases(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            sample = {"HostEnvironmentInfo": dict.fromkeys(ENVIRONMENT, "fixed"), "Benchmarks": [
                {"FullName": "A", "DisplayInfo": "A: Job-1(Count=3)", "Statistics": {"Mean": 20},
                 "Memory": {"BytesAllocatedPerOperation": 0}}]}
            for side in ("baseline", "current"):
                for i in range(1, 4):
                    folder = root / side / str(i)
                    folder.mkdir(parents=True)
                    report = folder / "A-report-full.json"
                    report.write_text(json.dumps(sample))
            self.assertEqual(compare(root), 0)
            for blank in (None, "   "):
                sample["HostEnvironmentInfo"]["ProcessorName"] = blank
                report.write_text(json.dumps(sample))
                with self.assertRaisesRegex(ValueError, "Incomplete environment"):
                    compare(root)
            sample["HostEnvironmentInfo"]["ProcessorName"] = "different"
            report.write_text(json.dumps(sample))
            with self.assertRaisesRegex(ValueError, "Different runtime"):
                compare(root)
            sample["HostEnvironmentInfo"]["ProcessorName"] = "fixed"
            sample["Benchmarks"][0]["FullName"] = "B"
            report.write_text(json.dumps(sample))
            with self.assertRaisesRegex(ValueError, "Missing cases"):
                compare(root)
            sample["Benchmarks"][0].pop("Memory")
            report.write_text(json.dumps(sample))
            with self.assertRaisesRegex(ValueError, "Missing timing or allocation"):
                compare(root)
