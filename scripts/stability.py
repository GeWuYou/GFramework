# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Run repeatable .NET workloads and isolated Godot/Mod children. No player data is used."""

import argparse
import asyncio
import json
import math
import os
import platform
import re
import shutil
import statistics
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "GFramework.Stability.Tests"
DLL = PROJECT / "bin/Release/net10.0/GFramework.Stability.Tests.dll"
SAMPLE = ROOT / "Samples/DodgeTheCreeps.Advanced"
SCENARIOS = ("core", "cqrs", "ecs", "cache", "save", "generators", "mod", "godot")


def duration(text):
    match = re.fullmatch(r"([1-9][0-9]*)([smh])", text)
    if not match:
        raise argparse.ArgumentTypeError("Use a positive duration such as 180s or 120m")
    return int(match[1]) * {"s": 1, "m": 60, "h": 3600}[match[2]]


def save(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def assess(rows):
    """Compare fixed windows of retained memory and per-workload P95, excluding warmup."""
    if not rows or rows[-1]["elapsed"] < 2700:
        return []
    stable = [r for r in rows if r["elapsed"] > 900]
    if any(b["elapsed"] - a["elapsed"] > 20 for a, b in zip(rows, rows[1:])):
        return ["Insufficient telemetry"]
    first = [r for r in stable if r["elapsed"] <= 1800]
    last = [r for r in stable if r["elapsed"] > rows[-1]["elapsed"] - 900]
    if min(len(first), len(last)) < 85:
        return ["Insufficient telemetry"]
    alerts = []
    start, end = (statistics.median(r["live"] for r in window) for window in (first, last))
    if end > start * 1.1 and end - start > 16 * 1024**2:
        alerts.append("Retained heap grew by over 10% and 16 MiB")
    for scenario in first[0]["p95"]:
        a, b = (statistics.median(r["p95"][scenario] for r in window) for window in (first, last))
        if b > 1.2 * a:
            alerts.append(f"{scenario} P95 requires retest ({a:.4f} -> {b:.4f} ms)")
    # Only count sustained growth across complete five-minute windows which never recovers.
    for key in ("threads", "handles"):
        values = [statistics.median(r[key] for r in stable[i:i + 30])
                  for i in range(0, len(stable) - 29, 30)]
        if any(a < b < c and min(values[i + 2:]) > b
               for i, (a, b, c) in enumerate(zip(values, values[1:], values[2:]))):
            alerts.append(f"Persistent growth in {key}")
    return alerts


async def child(argv, *, env=None, timeout=60):
    proc = await asyncio.create_subprocess_exec(*argv, cwd=ROOT, env=env,
                                                stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.STDOUT)
    try:
        output, _ = await asyncio.wait_for(proc.communicate(), timeout)
    finally:
        if proc.returncode is None:
            proc.kill()
            await proc.wait()
    text = output.decode(errors="replace")
    if proc.returncode or "ERROR:" in text:
        raise RuntimeError(f"{Path(argv[0]).name} exited {proc.returncode}: {text[:3000]}")
    return text


async def native_round(binary, project, output, iteration):
    with tempfile.TemporaryDirectory() as user:
        env = dict(os.environ, XDG_DATA_HOME=user, APPDATA=user, XDG_CONFIG_HOME=user, XDG_CACHE_HOME=user)
        args = [binary, "--headless", "--audio-driver", "Dummy", "--path", str(project), "--"]
        flag = "--modding-smoke"
        for stage in range(5):
            text = await child([*args, flag if stage < 4 else "--smoke"], env=env)
            if "DODGE_SMOKE_RESULT PASS" not in text or (
                    stage < 4 and f"DODGE_MODDING_RESULT PASS {stage}" not in text):
                raise RuntimeError(text[:3000])
            if stage < 3:
                match = re.search(r"DODGE_MODDING_NEXT ([0-9a-fA-F]{32})\b", text)
                if not match:
                    raise RuntimeError("Missing isolated continuation identity")
                flag = "--modding-smoke-continue=" + match[1]
            checkpoints = {}
            for line in text.splitlines():
                if line.startswith("DODGE_COUNTERS "):
                    _, phase, nodes, orphans, tweens, resources = line.split()
                    checkpoints[phase] = dict(nodes=int(nodes), orphans=int(orphans),
                                              tweens=int(tweens), resources=int(resources))
            record = dict(iteration=iteration, stage=stage, before=checkpoints["BEFORE"],
                          drained=checkpoints["DRAINED"])
            with (output / "native.jsonl").open("a", encoding="utf-8") as log:
                print(json.dumps(record), file=log)
            if record["drained"]["orphans"]:
                raise RuntimeError(f"Godot orphan nodes after native drain: {record}")


async def isolated(args, project, stop, totals):
    """Each Mod load gets a fresh OS process because code assemblies are non-collectible."""
    iteration = 0
    while True:
        if args.scenario in ("all", "mod"):
            count = ("1", "10", "50")[iteration % 3]
            with tempfile.TemporaryDirectory() as installation:
                text = await child(["dotnet", str(DLL), "mod", count],
                                   env=dict(os.environ, GFRAMEWORK_MOD_BENCHMARK_ROOT=installation))
            if "MOD_CLEANUP_PASS" not in text:
                raise RuntimeError("Mod lifecycle incomplete")
            totals["mod"] = iteration + 1
        if args.godot and args.scenario in ("all", "godot"):
            await native_round(args.godot, project, args.output, iteration)
            totals["godot"] = iteration + 1
        iteration += 1
        if args.scenario in ("mod", "godot"):
            return
        try:
            await asyncio.wait_for(stop.wait(), 300)
            return
        except asyncio.TimeoutError:
            pass


def complete(rows, completed, duration_seconds):
    """A last sample can precede completion by a partial interval, including the final pacing delay."""
    return bool(rows) and math.isfinite(completed) and completed >= duration_seconds and (
        0 <= completed - rows[-1]["elapsed"] <= 10.5)


async def managed(args, rows, totals, stop):
    if args.scenario in ("mod", "godot"):
        return
    proc = await asyncio.create_subprocess_exec("dotnet", str(DLL), str(args.seed), str(args.duration),
                                                args.scenario, cwd=ROOT, stdout=asyncio.subprocess.PIPE,
                                                stderr=asyncio.subprocess.STDOUT)
    recent = []
    completed = 0.0
    try:
        with (args.output / "metrics.jsonl").open("w", encoding="utf-8") as log:
            while line := await asyncio.wait_for(proc.stdout.readline(), 60):
                text = line.decode(errors="replace").strip()
                recent = [*recent[-24:], text]
                if text.startswith("COMPLETE "):
                    completed = float(text.split()[1])
                    break
                if not text.startswith("{"):
                    continue
                row = json.loads(text)
                previous = rows[-1] if rows else dict(elapsed=0, cycle=0, allocated=0)
                seconds = row["elapsed"] - previous["elapsed"]
                row["cyclesPerSecond"] = (row["cycle"] - previous["cycle"]) / seconds
                row["bytesPerSecond"] = (row["allocated"] - previous["allocated"]) / seconds
                rows.append(row)
                print(json.dumps(row), file=log, flush=True)
                totals.update(dict.fromkeys(row["p95"], row["cycle"]))
                if row["elapsed"] // 300 > previous["elapsed"] // 300:
                    summary = f'{row["elapsed"]:.0f}s cycles={row["cycle"]} live={row["live"]} p95={row["p95"]}'
                    print(summary, flush=True)
                    with (args.output / "progress.log").open("a", encoding="utf-8") as progress:
                        print(summary, file=progress)
        if await asyncio.wait_for(proc.wait(), 60) or not complete(rows, completed, args.duration):
            raise RuntimeError("Incomplete run")
        save(args.output / "completion.json", {"elapsed": completed})
    except (Exception, asyncio.CancelledError):
        save(args.output / "failures/last-progress.json", recent)
        raise
    finally:
        stop.set()
        if proc.returncode is None:
            proc.kill()
            await proc.wait()


async def run(args, rows, totals):
    stop = asyncio.Event()
    with tempfile.TemporaryDirectory() as scratch:
        project = Path(scratch) / "sample"
        if args.godot and args.scenario in ("all", "godot"):
            subprocess.run(["dotnet", "build", str(SAMPLE), "-c", "Debug"], cwd=ROOT, check=True)
            # Import only in a disposable copy. Source checkout and player profile remain untouched.
            shutil.copytree(SAMPLE, project, ignore=shutil.ignore_patterns(".godot", "obj", "bin"))
            # Stage fresh mod-owned artifacts, never stale editor exports or host libraries.
            for suffix, package in (("BonusMod", "code-bonus"), ("HarmonyMod", "code-double")):
                name = "DodgeTheCreeps." + suffix
                source = ROOT / "Samples" / name
                subprocess.run(["dotnet", "build", str(source), "-c", "Release"], cwd=ROOT, check=True)
                for ext in (".dll", ".deps.json"):
                    shutil.copyfile(source / "bin/Release/net10.0" / (name + ext),
                                    project / "content_sources" / package / (name + ext + ".source"))
            binaries = Path(".godot/mono/temp/bin/Debug")
            shutil.copytree(SAMPLE / binaries, project / binaries)
            await child([args.godot, "--headless", "--audio-driver", "Dummy", "--path", str(project), "--import"],
                        env=dict(os.environ, XDG_DATA_HOME=scratch, APPDATA=scratch), timeout=120)
        tasks = [asyncio.create_task(managed(args, rows, totals, stop)),
                 asyncio.create_task(isolated(args, project, stop, totals))]
        try:
            await asyncio.gather(*tasks)
        finally:
            for task in tasks:
                task.cancel()
            await asyncio.gather(*tasks, return_exceptions=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--profile", choices=("smoke", "soak"), default="smoke")
    parser.add_argument("--scenario", choices=("all", *SCENARIOS), default="all")
    parser.add_argument("--seed", type=int, default=20261212)
    parser.add_argument("--duration", type=duration)
    parser.add_argument("--output", type=Path, default=ROOT / "artifacts/stability")
    parser.add_argument("--godot", default=os.environ.get("GODOT_BIN"))
    parser.add_argument("--no-build", action="store_true",
                        help="Reuse existing Release build when present instead of rebuilding")
    args = parser.parse_args()
    soak = args.profile == "soak"
    args.duration = args.duration or (7200 if soak else 180)
    if soak and args.scenario != "all":
        parser.error("Soak requires all scenarios")
    if (soak or args.scenario == "godot") and not args.godot:
        parser.error("Provide --godot or GODOT_BIN for native acceptance")
    args.output.mkdir(parents=True, exist_ok=True)
    if any(args.output.iterdir()):
        parser.error("Use a fresh output directory to preserve previous evidence")
    (args.output / "failures").mkdir()
    rows, totals, alerts = [], {}, []
    native = bool(args.godot and args.scenario in ("all", "godot"))
    if native:
        args.godot = shutil.which(args.godot)
        if not args.godot:
            parser.error("Godot executable not found")
    save(args.output / "environment.json", dict(platform=platform.platform(), seed=args.seed, duration=args.duration,
        scenario=args.scenario, profile=args.profile, native=native,
        commit=subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip(),
        sdk=subprocess.check_output(["dotnet", "--version"], cwd=ROOT, text=True).strip()))
    try:
        if args.no_build and DLL.is_file():
            print(f"Reusing pre-built stability runner: {DLL}", flush=True)
        else:
            if args.no_build:
                print(f"Pre-built stability runner not found at {DLL}; building {PROJECT}.", flush=True)
            subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release"], cwd=ROOT, check=True)
        asyncio.run(run(args, rows, totals))
        alerts.extend(assess(rows))
        required = set(SCENARIOS) if args.scenario == "all" else {args.scenario}
        if not native:
            required.discard("godot")
        if required.difference(totals):
            alerts.append(f"Missing workload results: {sorted(required.difference(totals))}")
    except (Exception, KeyboardInterrupt) as error:
        alerts.append(f"{type(error).__name__}: {error}")
        save(args.output / "failures/error.json", alerts)
    save(args.output / "scenarios.json", totals)
    result = "INVESTIGATE" if alerts else "PASS"
    completion = args.output / "completion.json"
    elapsed = json.loads(completion.read_text(encoding="utf-8"))["elapsed"] if completion.exists() else (
        rows[-1]["elapsed"] if rows else 0)
    report = [f"# Stability {result}", "", f"Managed duration {elapsed:.1f}s", "",
              *(f"- {name} × {count}" for name, count in totals.items()), *alerts]
    if rows and rows[-1]["elapsed"] < 2700:
        report.append("Trend comparison omitted: warmup and two complete observation windows require 45 minutes.")
    if args.scenario == "all" and not args.godot:
        report.append("Native Godot checks omitted in managed smoke.")
    (args.output / "summary.md").write_text("\n".join(report) + "\n", encoding="utf-8")
    print("\n".join(report))
    return int(bool(alerts))


if __name__ == "__main__":
    sys.exit(main())
