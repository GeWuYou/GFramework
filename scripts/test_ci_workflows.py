#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Check release routing and package-set contracts without publishing anything."""
import fnmatch
import http.server
import json
import os
from pathlib import Path
import re
import socket
import subprocess
import tempfile
import textwrap
import threading
import unittest

from ci_impact import ROOT, Snapshot
from ci_release_tag import version


def _start_mock_actions_server(state: dict):
    """Serve deterministic GitHub Actions API fixtures on a loopback port for workflow script tests."""

    class _Handler(http.server.BaseHTTPRequestHandler):
        def do_GET(self):
            if self.path == "/repos/GeWuYou/GFramework/actions/workflows/auto-tag.yml/runs?branch=main&status=waiting&per_page=100":
                status = state["list_status"]
                payload = state["list_body"]
                self.send_response(status)
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(payload)))
                self.end_headers()
                self.wfile.write(payload)
            else:
                self.send_response(404)
                self.end_headers()

        def do_POST(self):
            state["cancelled_paths"].append(self.path)
            action = state["post_actions"].get(self.path, 500)
            if action == "drop":
                self.close_connection = True
                return
            self.send_response(action)
            self.end_headers()

        def log_message(self, format, *args):
            return

    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), _Handler)
    thread = threading.Thread(target=server.serve_forever, daemon=True)
    thread.start()
    return server, thread, f"http://127.0.0.1:{server.server_address[1]}"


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

    def test_auto_tag_workflow_isolates_approval_concurrency_and_guards_stale_release(self):
        workflow = (ROOT / ".github/workflows/auto-tag.yml").read_text(encoding="utf-8")

        header, jobs_body = workflow.split("\njobs:\n", 1)
        self.assertNotIn("concurrency:", header)

        preview_block = jobs_body.split("\n  approve:\n", 1)[0]
        approve_block, release_block = jobs_body.split("\n  approve:\n", 1)[1].split("\n  release:\n", 1)

        self.assertIn("group: semantic-release-main-preview", preview_block)
        self.assertIn("cancel-in-progress: true", preview_block)
        self.assertIn("actions: write", preview_block)
        self.assertLess(
            preview_block.index("- name: Checkout code"),
            preview_block.index("- name: Cancel superseded waiting runs"),
        )

        self.assertIn("environment:\n      name: release-approval", approve_block)
        self.assertIn("permissions: {}", approve_block)
        self.assertIn("needs:\n      - preview", approve_block)
        self.assertNotIn("concurrency:", approve_block)

        self.assertIn("needs:\n      - preview\n      - approve", release_block)
        self.assertIn("needs.approve.result == 'success'", release_block)
        self.assertIn("group: semantic-release-main-publish", release_block)
        self.assertIn("cancel-in-progress: false", release_block)
        self.assertNotIn("environment:", release_block)
        self.assertNotIn("commits added to \\`main\\` after the preview started are excluded", workflow)

        def extract_step_script(step_name: str) -> str:
            match = re.search(
                rf"(?ms)^      - name: {re.escape(step_name)}\n.*?^        run: \|\n((?:          [^\n]*\n|\n)+)",
                workflow,
            )
            self.assertIsNotNone(match, f"{step_name} run block not found")
            return textwrap.dedent(match.group(1))

        cancel_script = extract_step_script("Cancel superseded waiting runs")
        verify_target_script = extract_step_script("Verify release target is current")
        verify_published_script = extract_step_script("Verify release published")

        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            remote = root / "remote.git"
            work = root / "work"
            no_origin = root / "no-origin"
            git_env = {
                **os.environ,
                "GIT_AUTHOR_NAME": "Test",
                "GIT_AUTHOR_EMAIL": "test@example.com",
                "GIT_COMMITTER_NAME": "Test",
                "GIT_COMMITTER_EMAIL": "test@example.com",
            }
            subprocess.run(["git", "init", "--bare", str(remote)], check=True, capture_output=True)
            subprocess.run(["git", "init", "-b", "main", str(work)], check=True, capture_output=True)
            subprocess.run(["git", "init", "-b", "main", str(no_origin)], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work), "remote", "add", "origin", str(remote)], check=True, capture_output=True)

            (work / "file.txt").write_text("v1\n", encoding="utf-8")
            subprocess.run(["git", "-C", str(work), "add", "file.txt"], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work), "commit", "-m", "feat: initial"], env=git_env, check=True, capture_output=True)
            sha_a = subprocess.check_output(["git", "-C", str(work), "rev-parse", "HEAD"], text=True).strip()
            subprocess.run(["git", "-C", str(work), "tag", "v1.3.0"], check=True, capture_output=True)

            (work / "file.txt").write_text("v2\n", encoding="utf-8")
            subprocess.run(["git", "-C", str(work), "add", "file.txt"], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work), "commit", "-m", "fix: second"], env=git_env, check=True, capture_output=True)
            sha_b = subprocess.check_output(["git", "-C", str(work), "rev-parse", "HEAD"], text=True).strip()
            subprocess.run(["git", "-C", str(work), "push", "origin", "main", "--tags"], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work), "fetch", "origin", "--tags"], check=True, capture_output=True)

            # 1. Behavioral test for Cancel superseded waiting runs
            mock_state = {
                "list_status": 200,
                "list_body": json.dumps(
                    {
                        "workflow_runs": [
                            {"id": 400, "head_sha": sha_a},
                            {"id": 420, "head_sha": sha_a},
                            {"id": 450, "head_sha": sha_a},
                            {"id": 460, "head_sha": sha_b},
                            {"id": 470},
                            {"id": 500, "head_sha": sha_a},
                            {"id": 510, "head_sha": sha_a},
                        ]
                    }
                ).encode("utf-8"),
                "post_actions": {
                    "/repos/GeWuYou/GFramework/actions/runs/400/cancel": 202,
                    "/repos/GeWuYou/GFramework/actions/runs/420/cancel": "drop",
                    "/repos/GeWuYou/GFramework/actions/runs/450/cancel": 409,
                },
                "cancelled_paths": [],
            }
            server, thread, base_url = _start_mock_actions_server(mock_state)
            try:
                cancel_env = {
                    **os.environ,
                    "GITHUB_API_URL": base_url,
                    "GITHUB_REPOSITORY": "GeWuYou/GFramework",
                    "GITHUB_TOKEN": "test-token",
                    "CURRENT_RUN_ID": "500",
                    "WORKFLOW_FILE": "auto-tag.yml",
                }
                res = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res.returncode, 0, res.stdout + res.stderr)
                self.assertEqual(
                    mock_state["cancelled_paths"],
                    [
                        "/repos/GeWuYou/GFramework/actions/runs/400/cancel",
                        "/repos/GeWuYou/GFramework/actions/runs/420/cancel",
                        "/repos/GeWuYou/GFramework/actions/runs/450/cancel",
                    ],
                )
                self.assertIn(f"Cancelled superseded waiting run 400 (stale head_sha={sha_a}).", res.stdout)
                self.assertIn("::warning::Failed to cancel superseded waiting run 420 (curl_exit=", res.stdout)
                self.assertIn("HTTP 409", res.stdout)
                self.assertIn(f"Skipping waiting run 460 (head_sha={sha_b})", res.stdout)
                self.assertIn("Skipping waiting run 470 (head_sha=<missing>)", res.stdout)

                # HTTP 503 on list request is best-effort
                mock_state["cancelled_paths"].clear()
                mock_state["list_status"] = 503
                mock_state["list_body"] = b'{"message":"service unavailable"}'
                res_err = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_err.returncode, 0, res_err.stderr)
                self.assertEqual(mock_state["cancelled_paths"], [])
                self.assertIn("::warning::Failed to list waiting runs for auto-tag.yml (curl_exit=0, HTTP 503)", res_err.stdout)

                # Malformed JSON body on HTTP 200 list response is best-effort
                mock_state["list_status"] = 200
                mock_state["list_body"] = b"not-json"
                res_bad_json = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_bad_json.returncode, 0, res_bad_json.stderr)
                self.assertEqual(mock_state["cancelled_paths"], [])
                self.assertIn("::warning::Failed to parse waiting runs response for auto-tag.yml", res_bad_json.stdout)
            finally:
                server.shutdown()
                server.server_close()
                thread.join(timeout=5)

            # Connection failure on list request (closed loopback port) is best-effort
            with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as probe:
                probe.bind(("127.0.0.1", 0))
                closed_port = probe.getsockname()[1]
            conn_err_env = {
                **os.environ,
                "GITHUB_API_URL": f"http://127.0.0.1:{closed_port}",
                "GITHUB_REPOSITORY": "GeWuYou/GFramework",
                "GITHUB_TOKEN": "test-token",
                "CURRENT_RUN_ID": "500",
                "WORKFLOW_FILE": "auto-tag.yml",
            }
            res_conn = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=conn_err_env, capture_output=True, text=True)
            self.assertEqual(res_conn.returncode, 0, res_conn.stdout + res_conn.stderr)
            self.assertIn("::warning::Failed to list waiting runs for auto-tag.yml (curl_exit=", res_conn.stdout)

            # Missing refs/remotes/origin/main is best-effort
            res_no_origin = subprocess.run(["bash", "-c", cancel_script], cwd=no_origin, env=conn_err_env, capture_output=True, text=True)
            self.assertEqual(res_no_origin.returncode, 0, res_no_origin.stdout + res_no_origin.stderr)
            self.assertIn("::warning::Failed to resolve refs/remotes/origin/main", res_no_origin.stdout)

            # 2. Behavioral test for Verify release target is current
            def run_verify_target(dispatch_sha: str, next_tag: str) -> tuple[subprocess.CompletedProcess[str], str]:
                summary = root / f"summary-{dispatch_sha[:7]}-{next_tag or 'empty'}.md"
                summary.write_text("", encoding="utf-8")
                env = {
                    **os.environ,
                    "DISPATCH_SHA": dispatch_sha,
                    "PREVIEW_NEXT_TAG": next_tag,
                    "GITHUB_STEP_SUMMARY": str(summary),
                }
                proc = subprocess.run(["bash", "-c", verify_target_script], cwd=work, env=env, capture_output=True, text=True)
                return proc, summary.read_text(encoding="utf-8")

            # Valid current HEAD
            proc_ok, _ = run_verify_target(sha_b, "v1.3.1")
            self.assertEqual(proc_ok.returncode, 0, proc_ok.stdout + proc_ok.stderr)

            # Empty target tag rejected
            proc_empty, _ = run_verify_target(sha_b, "")
            self.assertNotEqual(proc_empty.returncode, 0)

            # Mismatched DISPATCH_SHA rejected
            proc_mismatch, _ = run_verify_target(sha_a, "v1.3.1")
            self.assertNotEqual(proc_mismatch.returncode, 0)

            # Detached stale commit behind origin/main (reproduces #48361548219)
            subprocess.run(["git", "-C", str(work), "checkout", "--detach", sha_a], check=True, capture_output=True)
            proc_stale, stale_summary = run_verify_target(sha_a, "v1.3.1")
            self.assertNotEqual(proc_stale.returncode, 0)
            self.assertIn("Release Aborted (Stale Dispatch SHA)", stale_summary)

            # Tag already exists on origin
            subprocess.run(["git", "-C", str(work), "checkout", "--detach", sha_b], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work), "tag", "v1.3.1", sha_b], check=True, capture_output=True)
            proc_dup, dup_summary = run_verify_target(sha_b, "v1.3.1")
            self.assertNotEqual(proc_dup.returncode, 0)
            self.assertIn("Release Aborted (Tag Already Exists)", dup_summary)

        # 3. Behavioral test for Verify release published
        for case_name, published, actual_tag, preview_tag, expect_ok in (
            ("published_matches_preview", "true", "v1.3.1", "v1.3.1", True),
            ("silent_noop_rejected", "false", "", "v1.3.1", False),
            ("tag_drift_rejected", "true", "v1.4.0", "v1.3.1", False),
        ):
            with self.subTest(case=case_name):
                env = {
                    **os.environ,
                    "DISPATCH_SHA": "67af2d0e8f9e2f9e13195b529b49f7a82b785e39",
                    "PREVIEW_NEXT_TAG": preview_tag,
                    "ACTUAL_PUBLISHED": published,
                    "ACTUAL_NEXT_TAG": actual_tag,
                }
                proc = subprocess.run(["bash", "-c", verify_published_script], env=env, capture_output=True, text=True)
                if expect_ok:
                    self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
                else:
                    self.assertNotEqual(proc.returncode, 0)


if __name__ == "__main__":
    unittest.main()
