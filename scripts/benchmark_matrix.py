# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Run the same trusted benchmark sources against two local revisions, sequentially."""

import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

from benchmark_compare import discover_reports, load_entries
from benchmark_pairs import compare

ROOT = Path(__file__).resolve().parents[1]
SUITES = {
    "run": ("GFramework.Benchmarks", 29, [
        "*TimingBenchmarks*", "*PoolCapacityBenchmarks*", "*ArchRuntimeBenchmarks*", "*DocumentBenchmarks*",
        "*EventDispatchBenchmarks.EventBus_Publish_All*", "*CoroutineSchedulerBenchmarks.Update_Waiting*"]),
    "cqrs": ("GFramework.Cqrs.Benchmarks", 12, [
        "*RequestDepthBenchmarks*", "*DispatchScaleBenchmarks*", "*StreamCancellationBenchmarks*",
        "*StreamingBenchmarks.Stream_GFrameworkCqrs*", "*RequestStartupBenchmarks.ColdStart_GFrameworkCqrs*",
        "*RequestStartupBenchmarks.ConcurrentFirstDispatch*"]),
    "gen": ("GFramework.SourceGenerators.Benchmarks", 18, [
        "*CoreSourceGeneratorBenchmarks*", "*GameSourceGeneratorBenchmarks.IncrementalUnrelatedEdit*",
        "*GodotSourceGeneratorBenchmarks.IncrementalUnrelatedEdit*",
        "*CqrsSourceGeneratorBenchmarks.IncrementalUnrelatedEdit*"]),
    "mod": ("GFramework.Benchmarks", 3, ["*ModLifecycleBenchmarks*"]),
}


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT, text=True).strip()


def measure(checkout, destination, suite, *, extended=False):
    project, expected, filters = SUITES[suite]
    options = (["--unrollFactor", "1"] if suite == "mod" else
               ["--warmupCount", "3", "--iterationCount", "5", "--iterationTime", "100", "--launchCount", "1"])
    if extended and suite != "mod":
        options = ["--warmupCount", "8", "--iterationCount", "12", "--iterationTime", "350", "--launchCount", "1"]
    destination.mkdir(parents=True, exist_ok=True)
    print(destination, suite, flush=True)
    with (destination / (suite + ".log")).open("x", encoding="utf-8") as log:
        subprocess.run(["dotnet", "run", "-c", "Release", "--", "--filter", *filters, *options,
                        "--artifacts", str(destination / suite)], cwd=checkout / project,
                       stdout=log, stderr=subprocess.STDOUT, check=True)
    entries = load_entries(discover_reports([destination / suite]))
    if len(entries) != expected or any(not item.mean_ns or item.allocated_bytes is None for item in entries.values()):
        raise ValueError(f"Incomplete {suite} results in {destination}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report-only", action="store_true",
                        help="Report timing variance on shared workers. Incomplete measurements still fail.")
    parser.add_argument("--extended", action="store_true", help="Longer warmup and measurement for noisy comparisons")
    parser.add_argument("--suite", choices=tuple(SUITES), help="Limit repeated measurements to one suite")
    parser.add_argument("--baseline", default="v2.2.0", help="Trusted local commit or tag")
    parser.add_argument("--output", type=Path, default=ROOT / "artifacts/benchmarks")
    args = parser.parse_args()
    output = args.output.resolve()
    if output.exists() and any(output.iterdir()):
        parser.error("Choose an empty output directory")
    if git("status", "--porcelain"):
        parser.error("Commit changes first so both inputs can be reproduced")
    base = git("rev-parse", "--verify", "--end-of-options", args.baseline + "^{commit}")
    head = git("rev-parse", "HEAD")
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        # Extract committed inputs without changing refs, the working copy or benchmarked runtime code.
        baseline = Path(temp) / "baseline"
        archive = Path(temp) / "baseline.zip"
        subprocess.run(["git", "archive", "--format=zip", "-o", str(archive), base], cwd=ROOT, check=True)
        shutil.unpack_archive(archive, baseline)
        digest = hashlib.sha256()
        for project in sorted({item[0] for item in SUITES.values()}):
            for name in git("ls-files", "-z", "--", project).split("\0"):
                if name:
                    (baseline / name).parent.mkdir(parents=True, exist_ok=True)
                    shutil.copyfile(ROOT / name, baseline / name)
                    digest.update(name.encode())
                    digest.update((ROOT / name).read_bytes())
        metadata = dict(baseline=base, current=head, workload=digest.hexdigest())
        (output / "inputs.json").write_text(json.dumps(metadata, indent=2), encoding="utf-8")
        for round_id in (1, 2, 3):
            for side in (("current", "baseline") if round_id == 2 else ("baseline", "current")):
                for suite in ([args.suite] if args.suite else SUITES):
                    measure(ROOT if side == "current" else baseline, output / side / str(round_id), suite,
                            extended=args.extended)
        if git("rev-parse", "HEAD") != head or git("status", "--porcelain", "--untracked-files=no"):
            raise ValueError("Candidate changed during measurement")
    result = compare(output)
    if result and args.report_only:
        print("::warning::Paired benchmarks require investigation. See comparison.md before merging.")
        return 0
    return result


if __name__ == "__main__":
    sys.exit(main())
