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
            state["requests"].append(("GET", self.path))
            if self.path == "/repos/GeWuYou/GFramework/git/ref/heads/main":
                ref_status = state["ref_status"]
                if ref_status == "drop":
                    self.close_connection = True
                    return
                payload = state["ref_body"]
                self.send_response(ref_status)
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(payload)))
                self.end_headers()
                self.wfile.write(payload)
                return

            page = state["list_pages"].get(self.path)
            if page is None:
                self.send_response(404)
                self.end_headers()
                return
            if page == "drop":
                self.close_connection = True
                return

            status, payload, extra_headers = page
            on_list = state.get("on_list")
            if callable(on_list):
                on_list(self.path)
            self.send_response(status)
            self.send_header("Content-Type", "application/json")
            for header_name, header_value in extra_headers.items():
                self.send_header(header_name, header_value)
            self.send_header("Content-Length", str(len(payload)))
            self.end_headers()
            self.wfile.write(payload)

        def do_POST(self):
            state["requests"].append(("POST", self.path))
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
        for tag in ("custom-tool-v1.2.3", "example", "vnext", "v1.2", "v01.2.3",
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
            "custom-tool-v1.2.3": set(),
            "unrelated": set(),
        }
        filters = {}
        for name in ("publish", "license-compliance", "publish-docs"):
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
                              ("1.2.3", "false"), ("custom-tool-v1.2.3", "false")):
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
        self.assertIn("needs: [impact, governance, megalinter, build-and-test, docs, codeql]", text)
        self.assertEqual(text.count("if: always() && steps.tests.outputs.ran_tests == 'true'"), 3)
        codeql = (ROOT / ".github/workflows/codeql.yml").read_text()
        self.assertIn("  workflow_call:", codeql)
        self.assertIn("  schedule:", codeql)
        self.assertNotIn("  pull_request:", codeql)

    @staticmethod
    def _parse_workflow_step_with(workflow_text: str, uses_prefix: str) -> dict[str, object]:
        """Find the unique workflow step matching `uses_prefix` and parse its `with:` mapping."""
        lines = workflow_text.splitlines()
        matches: list[dict[str, object]] = []
        index = 0
        while index < len(lines):
            raw = lines[index]
            stripped = raw.strip()
            if not stripped or stripped.startswith("#"):
                index += 1
                continue
            step_match = re.match(r"^(\s+)-\s+(.*)$", raw)
            if not step_match:
                index += 1
                continue
            step_indent = len(step_match.group(1))
            step_lines = [(" " * (step_indent + 2)) + step_match.group(2)]
            index += 1
            while index < len(lines):
                nxt = lines[index]
                nxt_stripped = nxt.strip()
                if nxt_stripped and not nxt_stripped.startswith("#"):
                    nxt_indent = len(nxt) - len(nxt.lstrip(" "))
                    if nxt_indent <= step_indent:
                        break
                step_lines.append(nxt)
                index += 1

            uses_value: str | None = None
            with_indent: int | None = None
            with_map: dict[str, object] = {}
            for line in step_lines:
                line_stripped = line.strip()
                if not line_stripped or line_stripped.startswith("#"):
                    continue
                indent = len(line) - len(line.lstrip(" "))
                if with_indent is not None:
                    if indent <= with_indent:
                        with_indent = None
                    else:
                        kv_match = re.match(r"^([A-Za-z0-9_.-]+):\s*(.*)$", line_stripped)
                        if kv_match:
                            key = kv_match.group(1)
                            val_raw = kv_match.group(2).strip()
                            if (
                                len(val_raw) >= 2
                                and val_raw[0] == val_raw[-1]
                                and val_raw[0] in ("'", '"')
                            ):
                                with_map[key] = val_raw[1:-1]
                            elif val_raw == "true":
                                with_map[key] = True
                            elif val_raw == "false":
                                with_map[key] = False
                            else:
                                with_map[key] = val_raw
                        continue
                if line_stripped == "with:":
                    with_indent = indent
                    continue
                uses_match = re.match(r"^uses:\s*([^\s#]+)", line_stripped)
                if uses_match:
                    uses_value = uses_match.group(1)

            if uses_value is not None and uses_value.startswith(uses_prefix):
                matches.append(with_map)

        if len(matches) != 1:
            raise AssertionError(
                f"Expected exactly 1 workflow step with uses starting with {uses_prefix!r}, found {len(matches)}"
            )
        return matches[0]

    def test_codeql_category_and_ctrf_comment_overwrite_are_configured(self):
        codeql = (ROOT / ".github/workflows/codeql.yml").read_text(encoding="utf-8")
        analyze_with = self._parse_workflow_step_with(codeql, "github/codeql-action/analyze@")
        self.assertEqual(analyze_with.get("category"), "/language:csharp")

        ci = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        ctrf_with = self._parse_workflow_step_with(ci, "ctrf-io/github-test-reporter@")
        self.assertIs(ctrf_with.get("overwrite-comment"), True)
        self.assertEqual(ctrf_with.get("comment-tag"), "ci-test-report")

    def test_docs_use_the_shared_pinned_bun_toolchain(self):
        workflow = (ROOT / ".github/workflows/ci.yml").read_text()
        docs = workflow.split("\n  docs:\n", 1)[1].split("\n  codeql:\n", 1)[0]
        self.assertIn("npm install --global bun@1.4.4", docs)
        self.assertNotIn("uses: oven-sh/setup-bun@", docs)
        self.assertNotIn("bun-version: latest", docs)

    def test_ci_verifies_api_docs_unconditionally_and_runs_docs_tests(self):
        workflow = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        build_and_test = workflow.split("\n  build-and-test:\n", 1)[1].split("\n  docs:\n", 1)[0]
        docs = workflow.split("\n  docs:\n", 1)[1].split("\n  codeql:\n", 1)[0]

        expected_step = (
            "      - name: Verify API reference documentation\n"
            "        run: python3 scripts/generate-api-docs.py --check --impact-file .local/ci/impact.json"
        )
        self.assertIn(expected_step, build_and_test)
        self.assertLess(
            build_and_test.index("- name: Build affected projects"),
            build_and_test.index("- name: Verify API reference documentation"),
        )
        # Ensure API doc check is no longer gated behind `if jq -e '.full'`
        full_gate = build_and_test.split("if jq -e '.full'", 1)[1].split("fi", 1)[0]
        self.assertNotIn("generate-api-docs.py", full_gate)

        # Ensure docs job executes validator unit tests before building the VitePress site
        self.assertIn("bun run test", docs)
        self.assertLess(docs.index("bun run test"), docs.index("bun run build"))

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

    def test_stability_runs_serially_on_immutable_head(self):
        ci = (ROOT / ".github/workflows/ci.yml").read_text()
        self.assertNotIn("uses: ./.github/workflows/stability.yml", ci)
        self.assertIn("scripts/stability.py --profile smoke", ci)
        self.assertNotIn("--profile soak", ci)
        text = (ROOT / ".github/workflows/stability.yml").read_text()
        for event in ("workflow_call", "workflow_dispatch", "schedule"):
            self.assertIn(f"  {event}:", text)
        self.assertIn("persist-credentials: false", text)
        self.assertIn("ref: ${{ env.TARGET_SHA }}", text)
        self.assertIn("DOTNET_INSTALL_DIR: ${{ runner.temp }}/stability-dotnet", text)
        self.assertIn('[[ "$latest" == 10.* ]]', text)
        self.assertLess(text.index("--scenario godot"), text.index("scripts/benchmark_matrix.py"))
        self.assertLess(text.index("scripts/benchmark_matrix.py"), text.index("--profile soak"))
        self.assertIn('--profile soak --duration "$OBSERVATION"', text)
        self.assertIn("inputs.duration || '120m'", text)
        self.assertNotIn("  pull_request:", text)
        self.assertIn("retention-days: 30", text)
        self.assertIn("if: always()", text)
        self.assertIn("artifacts/stability/", text)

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
                "schedule_runs_short_micro_and_generator_with_macro",
                {"EVENT_NAME": "schedule", "BENCHMARK_WEEK": "09"},
                {
                    "suite": "all",
                    "job_mode": "short",
                    "benchmark_filter": "",
                    "category_filter": "Micro,Generator,Macro",
                    "should_run": "true",
                },
            ),
            (
                "schedule_rotates_startup",
                {"EVENT_NAME": "schedule", "BENCHMARK_WEEK": "08"},
                {"suite": "all", "job_mode": "short", "benchmark_filter": "",
                 "category_filter": "Micro,Generator,Startup", "should_run": "true"},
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
        self.assertIn("permissions:\n      contents: read", approve_block)
        self.assertNotIn("PAT_TOKEN", approve_block)
        self.assertIn("needs:\n      - preview", approve_block)
        self.assertNotIn("concurrency:", approve_block)

        self.assertIn("needs:\n      - preview\n      - approve", release_block)
        self.assertIn("needs.approve.result == 'success'", release_block)
        self.assertIn("group: semantic-release-main-publish", release_block)
        self.assertIn("cancel-in-progress: false", release_block)
        self.assertNotIn("environment:", release_block)
        self.assertNotIn("commits added to \\`main\\` after the preview started are excluded", workflow)
        self.assertIn(
            "verified that \\`origin/main\\` matched dispatch SHA \\`${DISPATCH_SHA}\\` before publishing",
            release_block,
        )

        def extract_step_script(step_name: str) -> str:
            match = re.search(
                rf"(?ms)^      - name: {re.escape(step_name)}\n.*?^        run: \|\n((?:          [^\n]*\n|\n)+)",
                workflow,
            )
            self.assertIsNotNone(match, f"{step_name} run block not found")
            return textwrap.dedent(match.group(1))

        cancel_script = extract_step_script("Cancel superseded waiting runs")
        approve_script = extract_step_script("Confirm release approval")
        verify_target_script = extract_step_script("Verify release target is current")
        write_summary_script = extract_step_script("Write release summary")
        verify_published_script = extract_step_script("Verify release published")

        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            remote = root / "remote.git"
            work = root / "work"
            work_dup = root / "work-dup"
            git_env = {
                **os.environ,
                "GIT_AUTHOR_NAME": "Test",
                "GIT_AUTHOR_EMAIL": "test@example.com",
                "GIT_COMMITTER_NAME": "Test",
                "GIT_COMMITTER_EMAIL": "test@example.com",
            }
            subprocess.run(["git", "init", "--bare", str(remote)], check=True, capture_output=True)
            subprocess.run(["git", "init", "-b", "main", str(work)], check=True, capture_output=True)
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

            # 1. Behavioral tests for Cancel superseded waiting runs & Confirm release approval
            page1_path = "/repos/GeWuYou/GFramework/actions/workflows/auto-tag.yml/runs?branch=main&status=waiting&per_page=100"
            page2_path = f"{page1_path}&page=2"
            ref_path = "/repos/GeWuYou/GFramework/git/ref/heads/main"
            mock_state = {
                "list_pages": {},
                "ref_status": 200,
                "ref_body": json.dumps({"object": {"sha": sha_b}}).encode("utf-8"),
                "post_actions": {
                    "/repos/GeWuYou/GFramework/actions/runs/400/cancel": 202,
                    "/repos/GeWuYou/GFramework/actions/runs/420/cancel": "drop",
                    "/repos/GeWuYou/GFramework/actions/runs/450/cancel": 409,
                    "/repos/GeWuYou/GFramework/actions/runs/390/cancel": 202,
                },
                "cancelled_paths": [],
                "requests": [],
            }
            server, thread, base_url = _start_mock_actions_server(mock_state)
            try:
                loopback_env = {
                    **os.environ,
                    "no_proxy": "127.0.0.1,localhost",
                    "NO_PROXY": "127.0.0.1,localhost",
                    "GITHUB_API_URL": base_url,
                    "GITHUB_REPOSITORY": "GeWuYou/GFramework",
                    "GITHUB_TOKEN": "test-token",
                }
                cancel_env = {
                    **loopback_env,
                    "CURRENT_RUN_ID": "500",
                    "WORKFLOW_FILE": "auto-tag.yml",
                }

                # Paginated list + deduplication + all GETs before any POST + post-list main refresh
                mock_state["list_pages"] = {
                    page1_path: (
                        200,
                        json.dumps(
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
                        {"Link": f'<{base_url}{page2_path}>; rel="next", <{base_url}{page2_path}>; rel="last"'},
                    ),
                    page2_path: (
                        200,
                        json.dumps(
                            {
                                "workflow_runs": [
                                    {"id": 450, "head_sha": sha_a},
                                    {"id": 390, "head_sha": sha_a},
                                ]
                            }
                        ).encode("utf-8"),
                        {},
                    ),
                }
                res = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res.returncode, 0, res.stdout + res.stderr)
                self.assertEqual(
                    mock_state["cancelled_paths"],
                    [
                        "/repos/GeWuYou/GFramework/actions/runs/400/cancel",
                        "/repos/GeWuYou/GFramework/actions/runs/420/cancel",
                        "/repos/GeWuYou/GFramework/actions/runs/450/cancel",
                        "/repos/GeWuYou/GFramework/actions/runs/390/cancel",
                    ],
                )
                self.assertEqual(
                    mock_state["requests"][:3],
                    [("GET", ref_path), ("GET", page1_path), ("GET", page2_path)],
                )
                self.assertTrue(all(method == "POST" for method, _ in mock_state["requests"][3:]))
                self.assertIn(f"Cancelled superseded waiting run 400 (stale head_sha={sha_a}).", res.stdout)
                self.assertIn(f"Cancelled superseded waiting run 390 (stale head_sha={sha_a}).", res.stdout)
                self.assertRegex(
                    res.stdout,
                    r"::warning::Failed to cancel superseded waiting run 420 \(curl_exit=[1-9]\d*\)",
                )
                self.assertIn("HTTP 409", res.stdout)
                self.assertIn(f"Skipping waiting run 460 (head_sha={sha_b})", res.stdout)
                self.assertIn("Skipping waiting run 470 (head_sha=<missing>)", res.stdout)

                # Linearizability safety: if main was sha_a at ref-check time and advances to sha_b during list,
                # run 400 (sha_a) must NOT be cancelled because it could already have passed approval at sha_a.
                mock_state["cancelled_paths"].clear()
                mock_state["requests"].clear()
                mock_state["ref_status"] = 200
                mock_state["ref_body"] = json.dumps({"object": {"sha": sha_a}}).encode("utf-8")

                def advance_main_during_list(_path: str) -> None:
                    mock_state["ref_body"] = json.dumps({"object": {"sha": sha_b}}).encode("utf-8")

                mock_state["on_list"] = advance_main_during_list
                mock_state["list_pages"] = {
                    page1_path: (200, json.dumps({"workflow_runs": [{"id": 400, "head_sha": sha_a}]}).encode("utf-8"), {}),
                }
                res_during_advance = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_during_advance.returncode, 0, res_during_advance.stdout + res_during_advance.stderr)
                self.assertEqual(mock_state["cancelled_paths"], [])
                self.assertIn(f"Skipping waiting run 400 (head_sha={sha_a})", res_during_advance.stdout)

                # Once main is already at sha_b before list (even if local checkout is at sha_a),
                # run 400 observed as waiting at sha_a is provably stale and safely cancelled.
                mock_state["on_list"] = None
                mock_state["cancelled_paths"].clear()
                mock_state["requests"].clear()
                mock_state["ref_body"] = json.dumps({"object": {"sha": sha_b}}).encode("utf-8")
                res_already_advanced = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_already_advanced.returncode, 0, res_already_advanced.stdout + res_already_advanced.stderr)
                self.assertEqual(mock_state["cancelled_paths"], ["/repos/GeWuYou/GFramework/actions/runs/400/cancel"])

                # Valid empty workflow_runs array exits cleanly without warning or cancellations
                mock_state["cancelled_paths"].clear()
                mock_state["requests"].clear()
                mock_state["ref_status"] = 200
                mock_state["ref_body"] = json.dumps({"object": {"sha": sha_b}}).encode("utf-8")
                mock_state["list_pages"] = {page1_path: (200, b'{"workflow_runs":[]}', {})}
                res_empty_runs = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_empty_runs.returncode, 0, res_empty_runs.stdout + res_empty_runs.stderr)
                self.assertNotIn("::warning::", res_empty_runs.stdout)
                self.assertEqual(mock_state["requests"], [("GET", ref_path), ("GET", page1_path)])

                # Empty body, missing workflow_runs key, and malformed JSON all emit warnings on HTTP 200
                for bad_label, bad_body in (
                    ("empty_body", b""),
                    ("missing_workflow_runs", b"{}"),
                    ("malformed_json", b"not-json"),
                ):
                    with self.subTest(bad_list_response=bad_label):
                        mock_state["cancelled_paths"].clear()
                        mock_state["list_pages"] = {page1_path: (200, bad_body, {})}
                        res_bad = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                        self.assertEqual(res_bad.returncode, 0, res_bad.stdout + res_bad.stderr)
                        self.assertEqual(mock_state["cancelled_paths"], [])
                        self.assertIn("::warning::Failed to parse waiting runs response for auto-tag.yml", res_bad.stdout)

                # HTTP 503 on list request is best-effort with curl_exit=0
                mock_state["cancelled_paths"].clear()
                mock_state["list_pages"] = {page1_path: (503, b'{"message":"service unavailable"}', {})}
                res_err = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_err.returncode, 0, res_err.stderr)
                self.assertEqual(mock_state["cancelled_paths"], [])
                self.assertIn("::warning::Failed to list waiting runs for auto-tag.yml (curl_exit=0, HTTP 503)", res_err.stdout)

                # Transport failure on list request (active server drop) is best-effort with non-zero curl_exit
                mock_state["cancelled_paths"].clear()
                mock_state["list_pages"] = {page1_path: "drop"}
                res_conn = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                self.assertEqual(res_conn.returncode, 0, res_conn.stdout + res_conn.stderr)
                self.assertEqual(mock_state["cancelled_paths"], [])
                self.assertNotIn("curl_exit=0", res_conn.stdout)
                self.assertRegex(
                    res_conn.stdout,
                    r"::warning::Failed to list waiting runs for auto-tag\.yml \(curl_exit=[1-9]\d*, HTTP 000\)",
                )

                # Ref refresh failure (HTTP 503 / invalid JSON) warns and skips cancellation
                mock_state["list_pages"] = {
                    page1_path: (200, json.dumps({"workflow_runs": [{"id": 400, "head_sha": sha_a}]}).encode("utf-8"), {}),
                }
                for ref_case, ref_status, ref_body, expected_warn in (
                    ("ref_http_503", 503, b'{"message":"unavailable"}', "::warning::Failed to refresh refs/heads/main"),
                    ("ref_drop", "drop", b"", "::warning::Failed to refresh refs/heads/main"),
                    ("ref_missing_sha", 200, b"{}", "::warning::Failed to parse refs/heads/main response"),
                ):
                    with self.subTest(ref_case=ref_case):
                        mock_state["cancelled_paths"].clear()
                        mock_state["requests"].clear()
                        mock_state["ref_status"] = ref_status
                        mock_state["ref_body"] = ref_body
                        res_ref_fail = subprocess.run(["bash", "-c", cancel_script], cwd=work, env=cancel_env, capture_output=True, text=True)
                        self.assertEqual(res_ref_fail.returncode, 0, res_ref_fail.stdout + res_ref_fail.stderr)
                        self.assertEqual(mock_state["requests"], [("GET", ref_path)])
                        self.assertEqual(mock_state["cancelled_paths"], [])
                        self.assertIn(expected_warn, res_ref_fail.stdout)

                # 2. Behavioral tests for Confirm release approval stale-SHA pre-check
                def run_approve(dispatch_sha: str, next_tag: str) -> tuple[subprocess.CompletedProcess[str], str]:
                    summary = root / f"approve-{dispatch_sha[:7]}-{len(mock_state['requests'])}.md"
                    summary.write_text("", encoding="utf-8")
                    env = {
                        **loopback_env,
                        "DISPATCH_SHA": dispatch_sha,
                        "PREVIEW_NEXT_TAG": next_tag,
                        "GITHUB_STEP_SUMMARY": str(summary),
                    }
                    proc = subprocess.run(["bash", "-c", approve_script], cwd=work, env=env, capture_output=True, text=True)
                    return proc, summary.read_text(encoding="utf-8")

                mock_state["ref_status"] = 200
                mock_state["ref_body"] = json.dumps({"object": {"sha": sha_b}}).encode("utf-8")

                proc_approve_ok, _ = run_approve(sha_b, "v1.3.1")
                self.assertEqual(proc_approve_ok.returncode, 0, proc_approve_ok.stdout + proc_approve_ok.stderr)
                self.assertIn(f"Approved release candidate v1.3.1 for commit {sha_b}.", proc_approve_ok.stdout)

                proc_approve_stale, approve_stale_summary = run_approve(sha_a, "v1.3.1")
                self.assertNotEqual(proc_approve_stale.returncode, 0)
                self.assertIn("Aborting in approve job before entering release concurrency group", proc_approve_stale.stdout)
                self.assertIn("Release Aborted (Stale Dispatch SHA)", approve_stale_summary)

                mock_state["ref_status"] = 503
                proc_approve_warn, _ = run_approve(sha_b, "v1.3.1")
                self.assertEqual(proc_approve_warn.returncode, 0, proc_approve_warn.stdout + proc_approve_warn.stderr)
                self.assertIn("::warning::Failed to pre-check refs/heads/main during approval", proc_approve_warn.stdout)
            finally:
                server.shutdown()
                server.server_close()
                thread.join(timeout=5)

            # 3. Behavioral test for Verify release target is current
            def run_verify_target(
                dispatch_sha: str,
                next_tag: str,
                cwd: Path = work,
            ) -> tuple[subprocess.CompletedProcess[str], str]:
                summary = root / f"summary-{cwd.name}-{dispatch_sha[:7]}-{next_tag or 'empty'}.md"
                summary.write_text("", encoding="utf-8")
                env = {
                    **os.environ,
                    "DISPATCH_SHA": dispatch_sha,
                    "PREVIEW_NEXT_TAG": next_tag,
                    "GITHUB_STEP_SUMMARY": str(summary),
                }
                proc = subprocess.run(["bash", "-c", verify_target_script], cwd=cwd, env=env, capture_output=True, text=True)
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

            # Tag already exists on origin (pushed to remote and fetched into a fresh checkout)
            subprocess.run(["git", "-C", str(work), "tag", "v1.3.1", sha_b], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work), "push", "origin", "refs/tags/v1.3.1"], check=True, capture_output=True)
            subprocess.run(["git", "init", "-b", "main", str(work_dup)], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work_dup), "remote", "add", "origin", str(remote)], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work_dup), "fetch", "origin", "--tags"], check=True, capture_output=True)
            subprocess.run(["git", "-C", str(work_dup), "checkout", "--detach", sha_b], check=True, capture_output=True)
            proc_dup, dup_summary = run_verify_target(sha_b, "v1.3.1", cwd=work_dup)
            self.assertNotEqual(proc_dup.returncode, 0)
            self.assertIn("Release Aborted (Tag Already Exists)", dup_summary)

        # 4. Behavioral test for Write release summary (never claim success on skip or tag drift)
        for case_name, published, actual_tag, preview_tag, notes, expect_published_claim in (
            ("summary_matches_approved_tag", "true", "v1.3.1", "v1.3.1", "- fix: sample", True),
            ("summary_skipped_publication", "false", "", "v1.3.1", "", False),
            ("summary_tag_drift", "true", "v1.4.0", "v1.3.1", "- feat: drifted", False),
        ):
            with self.subTest(summary_case=case_name), tempfile.TemporaryDirectory() as summary_dir:
                summary_path = Path(summary_dir) / "release-summary.md"
                summary_path.write_text("", encoding="utf-8")
                env = {
                    **os.environ,
                    "DISPATCH_SHA": "67af2d0e8f9e2f9e13195b529b49f7a82b785e39",
                    "PREVIEW_LAST_TAG": "v1.3.0",
                    "PREVIEW_NEXT_VERSION": "1.3.1",
                    "PREVIEW_NEXT_TAG": preview_tag,
                    "RELEASE_PUBLISHED": published,
                    "ACTUAL_LAST_TAG": "v1.3.0",
                    "ACTUAL_NEXT_VERSION": actual_tag.lstrip("v"),
                    "ACTUAL_NEXT_TAG": actual_tag,
                    "CLIFF_RELEASE_NOTES": notes,
                    "GITHUB_STEP_SUMMARY": str(summary_path),
                }
                proc = subprocess.run(["bash", "-c", write_summary_script], env=env, capture_output=True, text=True)
                self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
                rendered = summary_path.read_text(encoding="utf-8")
                if expect_published_claim:
                    self.assertIn(f"published the approved tag `{preview_tag}`", rendered)
                    self.assertIn("### 已发布说明", rendered)
                    self.assertNotIn("did not produce approved tag", rendered)
                else:
                    self.assertIn(f"did not produce approved tag `{preview_tag}`", rendered)
                    self.assertNotIn("published the approved tag", rendered)
                    self.assertNotIn("### 已发布说明", rendered)

        # 5. Behavioral test for Verify release published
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

    def test_publish_docs_workflow_splits_build_and_deploy_and_waits_for_artifact(self):
        workflow = (ROOT / ".github/workflows/publish-docs.yml").read_text(encoding="utf-8")

        header, jobs_body = workflow.split("\njobs:\n", 1)
        self.assertIn("permissions:\n  contents: read", header)
        self.assertNotIn("pages: write", header)
        self.assertNotIn("id-token: write", header)
        self.assertNotIn("\n  build-and-deploy:\n", jobs_body)

        self.assertIn("\n  build:\n", jobs_body)
        self.assertIn("\n  deploy:\n", jobs_body)
        build_block, deploy_block = jobs_body.split("\n  build:\n", 1)[1].split("\n  deploy:\n", 1)

        self.assertIn("needs: version", build_block)
        self.assertIn("if: needs.version.outputs.docs == 'true' || github.event_name == 'workflow_dispatch'", build_block)
        self.assertIn("pages: read", build_block)
        self.assertIn("artifact_id: ${{ steps.upload.outputs.artifact_id }}", build_block)
        self.assertIn("id: upload", build_block)
        self.assertIn("uses: actions/upload-pages-artifact@v5", build_block)
        self.assertNotIn("demodrive-ai/llms-txt-action", build_block)
        self.assertIn("bun run check", build_block)
        self.assertNotIn("actions/deploy-pages@", build_block)
        self.assertNotIn("environment:", build_block)

        self.assertIn("needs: build", deploy_block)
        self.assertIn("actions: read", deploy_block)
        self.assertIn("pages: write", deploy_block)
        self.assertIn("id-token: write", deploy_block)
        self.assertIn("environment:\n      name: github-pages", deploy_block)
        self.assertNotIn("actions/upload-pages-artifact@", deploy_block)
        self.assertLess(
            deploy_block.index("- name: Wait for Pages artifact metadata"),
            deploy_block.index("uses: actions/deploy-pages@v5"),
        )

        match = re.search(
            r"(?ms)^      - name: Wait for Pages artifact metadata\n.*?^        run: \|\n((?:          [^\n]*\n|\n)+)",
            workflow,
        )
        self.assertIsNotNone(match, "Wait for Pages artifact metadata run block not found")
        wait_script = textwrap.dedent(match.group(1))

        artifacts_path = "/repos/GeWuYou/GFramework/actions/runs/48854285291/artifacts?name=github-pages&per_page=100"
        mock_state = {
            "list_pages": {},
            "ref_status": 200,
            "ref_body": b"{}",
            "post_actions": {},
            "cancelled_paths": [],
            "requests": [],
            "on_list": None,
        }
        server, thread, base_url = _start_mock_actions_server(mock_state)
        try:
            def run_wait(responses: list, expected_id: str = "16559688752") -> subprocess.CompletedProcess[str]:
                mock_state["requests"].clear()
                queue = list(responses)
                mock_state["list_pages"] = {artifacts_path: queue.pop(0)}

                def advance(_path: str) -> None:
                    if queue:
                        mock_state["list_pages"][artifacts_path] = queue.pop(0)

                mock_state["on_list"] = advance
                env = {
                    **os.environ,
                    "no_proxy": "127.0.0.1,localhost",
                    "NO_PROXY": "127.0.0.1,localhost",
                    "GITHUB_API_URL": base_url,
                    "GITHUB_REPOSITORY": "GeWuYou/GFramework",
                    "GITHUB_TOKEN": "test-token",
                    "GITHUB_RUN_ID": "48854285291",
                    "ARTIFACT_NAME": "github-pages",
                    "EXPECTED_ARTIFACT_ID": expected_id,
                    "ARTIFACT_WAIT_DELAYS": "0 0",
                }
                return subprocess.run(["bash", "-c", wait_script], env=env, capture_output=True, text=True)

            active_artifact = (
                200,
                json.dumps(
                    {
                        "total_count": 1,
                        "artifacts": [{"id": 16559688752, "name": "github-pages", "expired": False}],
                    }
                ).encode("utf-8"),
                {},
            )
            empty_artifacts = (200, json.dumps({"total_count": 0, "artifacts": []}).encode("utf-8"), {})
            expired_artifact = (
                200,
                json.dumps(
                    {
                        "total_count": 1,
                        "artifacts": [{"id": 111, "name": "github-pages", "expired": True}],
                    }
                ).encode("utf-8"),
                {},
            )

            # 1. Immediate visibility matching expected artifact ID
            res_ok = run_wait([active_artifact])
            self.assertEqual(res_ok.returncode, 0, res_ok.stdout + res_ok.stderr)
            self.assertEqual(mock_state["requests"], [("GET", artifacts_path)])
            self.assertIn("Verified Pages artifact github-pages (id=16559688752) is visible", res_ok.stdout)
            self.assertNotIn("::warning::", res_ok.stdout)

            # 2. Delayed visibility across empty + expired responses before active artifact appears
            res_delayed = run_wait([empty_artifacts, expired_artifact, active_artifact])
            self.assertEqual(res_delayed.returncode, 0, res_delayed.stdout + res_delayed.stderr)
            self.assertEqual(len(mock_state["requests"]), 3)
            self.assertIn("on attempt 3/3.", res_delayed.stdout)
            self.assertNotIn("::warning::", res_delayed.stdout)

            # 3. Empty EXPECTED_ARTIFACT_ID accepts single active artifact
            res_no_id = run_wait([active_artifact], expected_id="")
            self.assertEqual(res_no_id.returncode, 0, res_no_id.stdout + res_no_id.stderr)
            self.assertEqual(len(mock_state["requests"]), 1)
            self.assertIn("Verified Pages artifact github-pages (id=16559688752)", res_no_id.stdout)

            # 4. Duplicate active artifacts stop immediately and delegate validation to deploy-pages
            dup_artifacts = (
                200,
                json.dumps(
                    {
                        "total_count": 2,
                        "artifacts": [
                            {"id": 16559688752, "name": "github-pages", "expired": False},
                            {"id": 16559688753, "name": "github-pages", "expired": False},
                        ],
                    }
                ).encode("utf-8"),
                {},
            )
            res_dup = run_wait([dup_artifacts])
            self.assertEqual(res_dup.returncode, 0, res_dup.stdout + res_dup.stderr)
            self.assertEqual(len(mock_state["requests"]), 1)
            self.assertIn("::warning::Found 2 active github-pages artifacts", res_dup.stdout)

            # 5. Mismatched artifact ID retries all attempts then warns without blocking deploy-pages
            wrong_id_artifact = (
                200,
                json.dumps(
                    {
                        "total_count": 1,
                        "artifacts": [{"id": 99999, "name": "github-pages", "expired": False}],
                    }
                ).encode("utf-8"),
                {},
            )
            res_mismatch = run_wait([wrong_id_artifact, wrong_id_artifact, wrong_id_artifact])
            self.assertEqual(res_mismatch.returncode, 0, res_mismatch.stdout + res_mismatch.stderr)
            self.assertEqual(len(mock_state["requests"]), 3)
            self.assertIn("::warning::Artifact github-pages was not confirmed", res_mismatch.stdout)

            # 6. Non-retryable HTTP 403 exits early with warning without blocking deploy-pages
            res_403 = run_wait([(403, b'{"message":"forbidden"}', {})])
            self.assertEqual(res_403.returncode, 0, res_403.stdout + res_403.stderr)
            self.assertEqual(len(mock_state["requests"]), 1)
            self.assertIn("::warning::Artifact readiness check returned HTTP 403", res_403.stdout)

            # 7. Transient HTTP 503 retries and succeeds on attempt 2
            res_503 = run_wait([(503, b'{"message":"unavailable"}', {}), active_artifact])
            self.assertEqual(res_503.returncode, 0, res_503.stdout + res_503.stderr)
            self.assertEqual(len(mock_state["requests"]), 2)
            self.assertIn("on attempt 2/3.", res_503.stdout)

            # 8. Transport drop and malformed JSON warn and proceed to deploy-pages
            res_drop = run_wait(["drop"])
            self.assertEqual(res_drop.returncode, 0, res_drop.stdout + res_drop.stderr)
            self.assertEqual(len(mock_state["requests"]), 3)
            self.assertRegex(res_drop.stdout, r"::warning::Failed to query artifact metadata.*curl_exit=[1-9]\d*")

            res_bad_json = run_wait([(200, b"not-json", {})])
            self.assertEqual(res_bad_json.returncode, 0, res_bad_json.stdout + res_bad_json.stderr)
            self.assertEqual(len(mock_state["requests"]), 1)
            self.assertIn("::warning::Failed to parse artifact metadata response", res_bad_json.stdout)
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)

    def test_pipeline_optimizations_preserve_security_and_release_contracts(self):
        codeql = (ROOT / ".github/workflows/codeql.yml").read_text(encoding="utf-8")
        self.assertIn("build-mode: manual", codeql)
        self.assertIn("python3 scripts/ci_run.py codeql-build", codeql)
        self.assertIn("actions/cache@v6", codeql)

        compliance = (ROOT / ".github/workflows/license-compliance.yml").read_text(encoding="utf-8")
        self.assertIn("GITHUB_TOKEN: ${{ github.token }}", compliance)
        self.assertIn("feluda-v${version}-x86_64.deb", compliance)
        self.assertIn("sha256sum -c -", compliance)
        self.assertNotIn("anistark/feluda@", compliance)

        megalinter = (ROOT / ".github/workflows/megalinter.yml").read_text(encoding="utf-8")
        self.assertIn("oxsecurity/megalinter/flavors/dotnet@v10.2.0", megalinter)
        self.assertIn("NUGET_PACKAGES:", megalinter)

        publish = (ROOT / ".github/workflows/publish.yml").read_text(encoding="utf-8")
        self.assertIn("ThreadPoolExecutor(max_workers=6)", publish)
        self.assertIn("release-notes:", publish)
        self.assertIn("restore-keys:", publish)
        self.assertNotIn("retention-days: 1", publish)
        self.assertIn("Regenerate release notes when artifact is unavailable", publish)
        self.assertIn("Verify package artifacts exist", publish)
        create_release_block = publish.split("\n  create-release:\n", 1)[1]
        self.assertLess(
            create_release_block.index("- name: Regenerate release notes when artifact is unavailable"),
            create_release_block.index("- name: Download package artifacts"),
        )

        mega_config = (ROOT / ".mega-linter.yml").read_text(encoding="utf-8")
        match = re.search(
            r"(?ms)^PRE_COMMANDS:\n  - command: \|\n((?:      [^\n]*\n|\n)+)",
            mega_config,
        )
        self.assertIsNotNone(match, ".mega-linter.yml PRE_COMMANDS block scalar not found")
        pre_cmd = textwrap.dedent(match.group(1))
        res = subprocess.run(["bash", "-n", "-c", pre_cmd], capture_output=True, text=True)
        self.assertEqual(res.returncode, 0, res.stderr)


if __name__ == "__main__":
    unittest.main()
