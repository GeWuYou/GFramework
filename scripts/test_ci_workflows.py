#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Check release routing and package-set contracts without publishing anything."""
import fnmatch
import os
from pathlib import Path
import re
import subprocess
import tempfile
import textwrap
import unittest

from ci_impact import ROOT, Snapshot
from ci_release_tag import version


class ReleaseTests(unittest.TestCase):
    def test_framework_tag_versions(self):
        for tag, expected in (("v1.2.3", "1.2.3"), ("V1.2.3", "1.2.3"), ("1.2.3", "1.2.3"),
                              ("v0.1.0-beta.1", "0.1.0-beta.1"), ("v1.2.3+build-x.1", "1.2.3+build-x.1")):
            with self.subTest(tag=tag):
                self.assertEqual(version(tag), expected)
        for tag in ("gframework-config-tool-v1.2.3", "example", "vnext", "v1.2", "v01.2.3",
                    "v1.2.3-beta.01", "v1.2.3-", "v1.2.3\n", "v1.2.3;echo bad"):
            with self.subTest(tag=tag):
                self.assertIsNone(version(tag))

    def test_actual_tag_filters_isolate_workflow_domains(self):
        expected = {
            "v1.2.3": {"publish", "license-compliance", "publish-docs"},
            "V1.2.3": {"publish", "license-compliance"},
            "1.2.3": {"publish", "license-compliance"},
            # Docs workflow may enter its cheap version gate, but does not deploy a prerelease.
            "v1.2.3-beta.1": {"publish", "license-compliance", "publish-docs"},
            "gframework-config-tool-v1.2.3": {"publish-vscode-extension"},
            "unrelated": set(),
        }
        filters = {}
        for name in ("publish", "license-compliance", "publish-docs", "publish-vscode-extension"):
            text = (ROOT / f".github/workflows/{name}.yml").read_text()
            block = re.search(r"(?m)^    tags:\n((?:      - [^\n]+\n)+)", text)[1]
            filters[name] = re.findall(r"- '([^']+)'", block)
        for tag, workflows in expected.items():
            with self.subTest(tag=tag):
                actual = {name for name, patterns in filters.items() if any(fnmatch.fnmatchcase(tag, p) for p in patterns)}
                self.assertEqual(actual, workflows)

    def test_docs_deploy_gate_only_accepts_stable_lowercase_v_tags(self):
        for tag, expected in (("v1.2.3", "true"), ("v1.2.3+build-x", "true"),
                              ("v1.2.3-beta.1", "false"), ("V1.2.3", "false"),
                              ("1.2.3", "false"), ("gframework-config-tool-v1.2.3", "false")):
            with self.subTest(tag=tag), tempfile.TemporaryDirectory() as folder:
                output = Path(folder) / "outputs"
                subprocess.run(["python3", "scripts/ci_release_tag.py", tag], cwd=ROOT,
                               env={**os.environ, "GITHUB_OUTPUT": str(output)}, check=True, capture_output=True)
                self.assertIn("docs=" + expected + "\n", output.read_text())

    def test_full_and_partial_package_sets_keep_exact_inventory_checks(self):
        packages = sorted(p["package_id"] for p in Snapshot(ROOT, "HEAD").projects.values() if p["pack"])
        with tempfile.TemporaryDirectory() as folder:
            directory = Path(folder) / "packages"
            directory.mkdir()

            def validate(*extra):
                return subprocess.run(["bash", "scripts/validate-packed-modules.sh", str(directory), *extra],
                                      cwd=ROOT, capture_output=True).returncode

            (directory / f"{packages[0]}.1.2.3.nupkg").touch()
            expected = Path(folder) / "expected"
            expected.write_text(packages[0] + "\n")
            self.assertEqual(validate("--expected-packages", str(expected)), 0)
            self.assertNotEqual(validate(), 0)
            (directory / "Unexpected.1.2.3.nupkg").touch()
            self.assertNotEqual(validate("--expected-packages", str(expected)), 0)
            (directory / "Unexpected.1.2.3.nupkg").unlink()
            for package in packages:
                (directory / f"{package}.1.2.3.nupkg").touch()
            self.assertEqual(validate(), 0)
            expected.write_text("")
            self.assertNotEqual(validate("--expected-packages", str(expected)), 0)

    def test_reports_are_guarded_and_summary_cannot_be_skipped(self):
        text = (ROOT / ".github/workflows/ci.yml").read_text()
        self.assertIn("name: CI Result\n    if: always()", text)
        self.assertIn("needs: [impact, governance, megalinter, build-and-test, config-tool, docs, codeql]", text)
        self.assertEqual(text.count("if: always() && steps.tests.outputs.ran_tests == 'true'"), 3)
        codeql = (ROOT / ".github/workflows/codeql.yml").read_text()
        self.assertIn("  workflow_call:", codeql)
        self.assertIn("  schedule:", codeql)
        self.assertNotIn("  pull_request:", codeql)

    def test_docs_use_the_shared_pinned_bun_toolchain(self):
        workflow = (ROOT / ".github/workflows/ci.yml").read_text()
        docs = workflow.split("\n  docs:\n", 1)[1].split("\n  codeql:\n", 1)[0]
        tool = workflow.split("\n  config-tool:\n", 1)[1].split("\n  docs:\n", 1)[0]
        self.assertIn("npm install --global bun@1.4.4", docs)
        self.assertNotIn("uses: oven-sh/setup-bun@", docs)
        self.assertIn("npm install --global bun@1.4.4", tool)
        self.assertNotIn("uses: oven-sh/setup-bun@", tool)
        self.assertNotIn("bun-version: latest", docs)

    def test_lint_errors_cannot_be_reported_as_success(self):
        scan = (ROOT / ".github/workflows/megalinter.yml").read_text()
        config = (ROOT / ".mega-linter.yml").read_text(encoding="utf-8-sig")
        self.assertNotIn("continue-on-error: true", scan)
        self.assertIn("FAIL_ON_ERROR: true", scan)
        self.assertIn("FAIL_ON_ERROR: true", config)
        self.assertNotIn("DISABLE_ERRORS: true", config)
        self.assertIn("CSHARP_DOTNET_FORMAT_DISABLE_ERRORS: false", config)
        # Drop the upstream single-depth shell glob so nested source participates in the solution scan.
        self.assertIn('CSHARP_DOTNET_FORMAT_COMMAND_REMOVE_ARGUMENTS:\n  - "--include **/*.cs"', config)
        self.assertIn('  - "--severity"\n  - "info"', config)

    def test_megalinter_reports_on_main_and_reuses_the_pr_scanner(self):
        ci = (ROOT / ".github/workflows/ci.yml").read_text()
        scan = (ROOT / ".github/workflows/megalinter.yml").read_text()
        config = (ROOT / ".mega-linter.yml").read_text(encoding="utf-8-sig")
        self.assertIn("uses: ./.github/workflows/megalinter.yml", ci)
        self.assertIn("  workflow_call:\n", scan)
        self.assertIn("  push:\n    branches: [main]\n", scan)
        self.assertIn("VALIDATE_ALL_CODEBASE: ${{ github.event_name != 'pull_request' }}", scan)
        self.assertIn("  - REPOSITORY_BETTERLEAKS\n", config)
        self.assertNotIn("REPOSITORY_GITLEAKS", config)
        # PR secret scanning already runs TruffleHog OSS in the governance job.
        self.assertNotIn("REPOSITORY_TRUFFLEHOG", config)
        governance = ci.split("\n  governance:\n", 1)[1].split("\n  megalinter:\n", 1)[0]
        self.assertIn(
            "      - name: TruffleHog OSS\n"
            "        if: github.event_name == 'pull_request'\n"
            "        uses: trufflesecurity/trufflehog@",
            governance,
        )
        self.assertIn("python3 scripts/validate-test-categories.py", governance)
        self.assertIn("'**/*.targets'", ci)

        # The v10 aggregate file must be uploaded even after lint findings; a missing report is an error.
        upload = scan.split("      - name: Upload SARIF\n", 1)[1]
        self.assertIn("if: ${{ !cancelled() }}", upload)
        self.assertNotIn("hashFiles", upload)
        self.assertIn("sarif_file: megalinter-reports/megalinter-report.sarif", upload)
        self.assertIn("category: megalinter", upload)

    def test_benchmark_workflow_covers_all_suites_and_renders_summary(self):
        bench = (ROOT / ".github/workflows/benchmark.yml").read_text()
        self.assertIn("  workflow_dispatch:\n", bench)
        self.assertIn("  schedule:\n", bench)
        self.assertIn("GFramework.Benchmarks/GFramework.Benchmarks.csproj", bench)
        self.assertIn("GFramework.Cqrs.Benchmarks/GFramework.Cqrs.Benchmarks.csproj", bench)
        self.assertIn("GFramework.SourceGenerators.Benchmarks/GFramework.SourceGenerators.Benchmarks.csproj", bench)
        self.assertIn("python3 scripts/benchmark_compare.py benchmark-artifacts", bench)
        self.assertIn('>> "$GITHUB_STEP_SUMMARY"', bench)
        self.assertIn("BENCHMARK_FILTER: ${{ steps.plan.outputs.benchmark_filter }}", bench)
        self.assertIn("CATEGORY_FILTER: ${{ steps.plan.outputs.category_filter }}", bench)
        self.assertIn('bdn_args+=("--filter" "*")', bench)
        self.assertIn('exit "$status"', bench)

        match = re.search(
            r"(?ms)^      - name: Resolve benchmark invocation\n.*?^        run: \|\n((?:          [^\n]*\n|\n)+)",
            bench,
        )
        self.assertIsNotNone(match, "Resolve benchmark invocation run block not found")
        resolve_script = textwrap.dedent(match.group(1))

        cases = (
            (
                "dispatch_default_no_filters",
                {"EVENT_NAME": "workflow_dispatch"},
                {
                    "suite": "all",
                    "job_mode": "build-only",
                    "benchmark_filter": "",
                    "category_filter": "",
                    "should_run": "false",
                },
            ),
            (
                "dispatch_benchmark_filter_keeps_build_only",
                {"EVENT_NAME": "workflow_dispatch", "INPUT_BENCHMARK_FILTER": "*StatEvaluator*"},
                {
                    "suite": "all",
                    "job_mode": "build-only",
                    "benchmark_filter": "*StatEvaluator*",
                    "category_filter": "",
                    "should_run": "false",
                },
            ),
            (
                "dispatch_category_filter_keeps_build_only",
                {"EVENT_NAME": "workflow_dispatch", "INPUT_CATEGORY_FILTER": "Micro"},
                {
                    "suite": "all",
                    "job_mode": "build-only",
                    "benchmark_filter": "",
                    "category_filter": "Micro",
                    "should_run": "false",
                },
            ),
            (
                "dispatch_explicit_short_with_filter_runs",
                {
                    "EVENT_NAME": "workflow_dispatch",
                    "INPUT_SUITE": "runtime",
                    "INPUT_JOB_MODE": "short",
                    "INPUT_BENCHMARK_FILTER": "*StatEvaluator*",
                },
                {
                    "suite": "runtime",
                    "job_mode": "short",
                    "benchmark_filter": "*StatEvaluator*",
                    "category_filter": "",
                    "should_run": "true",
                },
            ),
            (
                "schedule_runs_short_micro_and_generator",
                {"EVENT_NAME": "schedule"},
                {
                    "suite": "all",
                    "job_mode": "short",
                    "benchmark_filter": "",
                    "category_filter": "Micro,Generator",
                    "should_run": "true",
                },
            ),
        )
        for case_name, overrides, expected in cases:
            with self.subTest(case=case_name), tempfile.TemporaryDirectory() as folder:
                output = Path(folder) / "github_output"
                env = {
                    key: value
                    for key, value in os.environ.items()
                    if key
                    not in {
                        "EVENT_NAME",
                        "INPUT_SUITE",
                        "INPUT_JOB_MODE",
                        "INPUT_BENCHMARK_FILTER",
                        "INPUT_CATEGORY_FILTER",
                    }
                }
                env["GITHUB_OUTPUT"] = str(output)
                env.update(overrides)
                subprocess.run(
                    ["bash", "-c", resolve_script],
                    cwd=ROOT,
                    env=env,
                    check=True,
                    capture_output=True,
                    text=True,
                )
                actual = dict(
                    line.split("=", 1)
                    for line in output.read_text(encoding="utf-8").splitlines()
                    if "=" in line
                )
                self.assertEqual(actual, expected)


if __name__ == "__main__":
    unittest.main()
