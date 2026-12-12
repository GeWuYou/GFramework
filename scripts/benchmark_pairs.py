# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Compare three same-host pairs of BenchmarkDotNet Full JSON reports."""

import argparse
import json
import statistics
import sys
from pathlib import Path

from benchmark_compare import discover_reports, load_entries

ENVIRONMENT = ("BenchmarkDotNetVersion", "OsVersion", "ProcessorName", "PhysicalCoreCount",
               "LogicalCoreCount", "RuntimeVersion", "Architecture", "Configuration", "DotNetCliVersion")


def load(directory):
    reports = discover_reports([directory])
    entries = load_entries(reports)
    if not entries:
        raise ValueError(f"No measurements in {directory}")
    hosts = set()
    jobs = {}
    for path in reports:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
        host = data["HostEnvironmentInfo"]
        fields = tuple(host[key] for key in ENVIRONMENT)
        if any(value is None or not str(value).strip() for value in fields):
            raise ValueError(f"Incomplete environment in {path}")
        hosts.add(fields)
        for item in data["Benchmarks"]:
            # The generated job ID varies between launches, but its settings must not.
            jobs[item["FullName"]] = item["DisplayInfo"].partition("(")[2]
    if len(hosts) != 1:
        raise ValueError(f"Mixed environments in {directory}")
    for name, entry in entries.items():
        if not entry.mean_ns or entry.mean_ns < 0 or entry.allocated_bytes is None or entry.allocated_bytes < 0:
            raise ValueError(f"Missing timing or allocation for {name}")
    return entries, hosts.pop(), jobs


def classify(base, current):
    ratios = [c.mean_ns / b.mean_ns for b, c in zip(base, current)]
    changes = [c.allocated_bytes - b.allocated_bytes for b, c in zip(base, current)]
    times = [ratio > 1.15 or 1 / ratio < 0.85 for ratio in ratios]
    allocations = [delta > 0 if b.allocated_bytes == 0 else
                   delta >= 32 and delta > b.allocated_bytes * 0.10 for b, delta in zip(base, changes)]
    median = statistics.median(ratios)
    # Compare the pairwise margin above both thresholds, not independently sorted observations.
    if sum(times) >= 2 and (median > 1.15 or 1 / median < 0.85):
        return "REGRESSION"
    if sum(allocations) >= 2 and statistics.median(changes) > 0:
        return "REGRESSION"
    return "NOISY" if any(times + allocations) else "OK"


def compare(root):
    loaded = [load(root / side / str(i)) for side in ("baseline", "current") for i in range(1, 4)]
    first, host, jobs = loaded[0]
    for entries, environment, settings in loaded:
        if environment != host:
            raise ValueError("Different runtime, hardware or SDK")
        if entries.keys() != first.keys() or settings != jobs:
            raise ValueError("Missing cases or different job parameters")
    lines = ["# Paired measurements", "", " / ".join(map(str, host)), "",
             "| Scenario | Baseline ns | Current ns | Mean Δ | Throughput Δ | B/op Δ | Status |",
             "|---|---:|---:|---:|---:|---:|---|"]
    failed = 0
    for name in sorted(first):
        items = [entries[name] for entries, _, _ in loaded]
        base, current = items[:3], items[3:]
        ratio = statistics.median(c.mean_ns / b.mean_ns for b, c in zip(base, current))
        allocation = statistics.median(c.allocated_bytes - b.allocated_bytes for b, c in zip(base, current))
        status = classify(base, current)
        failed += status == "REGRESSION"
        lines.append(f"| `{name}` | {statistics.median(b.mean_ns for b in base):.2f} | "
                     f"{statistics.median(c.mean_ns for c in current):.2f} | {ratio - 1:+.2%} | "
                     f"{1 / ratio - 1:+.2%} | {allocation:+d} | {status} |")
    lines.extend(["", f"{len(first)} cases, {failed} regressions."])
    (root / "comparison.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(lines[-1])
    return int(failed > 0)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    try:
        sys.exit(compare(parser.parse_args().root))
    except (KeyError, OSError, ValueError) as exc:
        sys.exit(str(exc))
