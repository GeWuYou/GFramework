// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Determinism;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Determinism;

/// <summary>
///     Verifies opt-in <see cref="DeterminismAnalyzer" /> (<c>GF_Det_001</c>).
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class DeterminismAnalyzerTests
{
    /// <summary>Verifies GF_Det_001 is disabled by default and flags non-deterministic APIs when opted in.</summary>
    [Test]
    public async Task DeterminismAnalyzer_IsDisabledByDefaultAndFlagsViolationsWhenEnabled()
    {
        const string source = """
            using System;
            using System.Diagnostics;

            namespace SampleSim
            {
                public sealed class SimulationStep
                {
                    public long Advance(long deterministicTick)
                    {
                        var rng = new Random(1);
                        var now = DateTime.UtcNow;
                        var id = Guid.NewGuid();
                        var ticks = Environment.TickCount64;
                        var stamp = Stopwatch.GetTimestamp();
                        return deterministicTick + rng.Next() + now.Ticks + id.GetHashCode() + ticks + stamp;
                    }

                    public int PureMath(int a, int b) => a + b;
                }
            }
            """;

        var defaultDiags = await AnalyzerTestRunner.AnalyzeAsync<DeterminismAnalyzer>(
            [("SimulationStep.cs", source)]);

        const string editorConfig = """
            root = true

            [*.cs]
            dotnet_diagnostic.GF_Det_001.severity = warning
            """;

        var enabledDiags = await AnalyzerTestRunner.AnalyzeAsync<DeterminismAnalyzer>(
            [("SimulationStep.cs", source)],
            editorConfig);

        Assert.Multiple(() =>
        {
            Assert.That(defaultDiags, Is.Empty);
            Assert.That(enabledDiags, Has.Length.EqualTo(5));
            Assert.That(enabledDiags.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.NonDeterministicApiUsage));
        });
    }
}
