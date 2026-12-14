// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace GFramework.Godot.Testing;

/// <summary>
///     在 Godot 运行时宿主线程上执行非交互式开发探测脚本：串联帧等待、视口截图、UI 可读性审计、
///     宿主状态导出与自定义调试命令，并输出结构化 JSON 报告。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Executes scripted steps against live Godot SceneTree, Viewport, and RenderingServer.")]
public static class GodotDevScriptRunner
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    ///     按序执行脚本中的所有命令并返回结构化报告。
    /// </summary>
    /// <param name="host">在场景树中的宿主节点。</param>
    /// <param name="viewport">用于截图与 UI 审计的渲染视口。</param>
    /// <param name="script">分号或换行分隔的开发探测脚本。</param>
    /// <param name="options">可选宿主回调、超时与报告输出配置。</param>
    /// <param name="cancellationToken">整体脚本执行取消令牌。</param>
    /// <returns>包含所有步骤状态与产出物路径的执行报告。</returns>
    public static async Task<GodotDevScriptReport> RunAsync(
        Node host,
        Viewport viewport,
        string script,
        GodotDevScriptOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(viewport);
        ArgumentNullException.ThrowIfNull(script);

        var effectiveOptions = options ?? new GodotDevScriptOptions();
        var commands = GodotDevScriptParser.Parse(script);
        var stepResults = new List<GodotDevScriptStepResult>(commands.Count);
        var totalWatch = Stopwatch.StartNew();

        foreach (var command in commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (stepResult, shouldQuit) = await ExecuteStepAsync(
                host,
                viewport,
                command,
                effectiveOptions,
                cancellationToken).ConfigureAwait(true);

            stepResults.Add(stepResult);
            if (shouldQuit || (!stepResult.Succeeded && effectiveOptions.StopOnError))
            {
                break;
            }
        }

        totalWatch.Stop();
        var report = BuildReport(stepResults, totalWatch.Elapsed.TotalMilliseconds);
        WriteReportIfRequested(effectiveOptions.ReportOutputPath, report);
        return report;
    }

    private static async Task<(GodotDevScriptStepResult Result, bool ShouldQuit)> ExecuteStepAsync(
        Node host,
        Viewport viewport,
        GodotDevScriptCommand command,
        GodotDevScriptOptions options,
        CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        using var stepCts = CreateStepCancellationSource(options.StepTimeout, cancellationToken);
        try
        {
            var (outcome, shouldQuit) = await DispatchCommandAsync(
                host,
                viewport,
                command,
                options,
                stepCts.Token).WaitAsync(stepCts.Token).ConfigureAwait(true);
            watch.Stop();
            var result = new GodotDevScriptStepResult(
                command.Index,
                command.RawLine,
                outcome.Succeeded,
                Math.Round(watch.Elapsed.TotalMilliseconds, 2, MidpointRounding.ToEven),
                outcome.Message,
                outcome.ArtifactPath);
            return (result, shouldQuit);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            watch.Stop();
            var timeoutResult = new GodotDevScriptStepResult(
                command.Index,
                command.RawLine,
                Succeeded: false,
                Math.Round(watch.Elapsed.TotalMilliseconds, 2, MidpointRounding.ToEven),
                Message: string.Create(CultureInfo.InvariantCulture,
                    $"Step timed out after {options.StepTimeout.TotalSeconds:F1}s."));
            // 超时后底层宿主回调可能仍在运行，必须中止后续步骤以防与未取消的回调竞争状态或磁盘写入。
            return (timeoutResult, true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            watch.Stop();
            var errorResult = new GodotDevScriptStepResult(
                command.Index,
                command.RawLine,
                Succeeded: false,
                Math.Round(watch.Elapsed.TotalMilliseconds, 2, MidpointRounding.ToEven),
                Message: $"{ex.GetType().Name}: {ex.Message}");
            return (errorResult, false);
        }
    }

    private static async Task<(GodotDevCommandResult Outcome, bool ShouldQuit)> DispatchCommandAsync(
        Node host,
        Viewport viewport,
        GodotDevScriptCommand command,
        GodotDevScriptOptions options,
        CancellationToken cancellationToken)
    {
        var verb = command.Verb.ToLowerInvariant();
        return verb switch
        {
            "wait" => (await ExecuteWaitAsync(host, command.Arguments, cancellationToken).ConfigureAwait(true), false),
            "capture" => (await ExecuteCaptureAsync(viewport, command.Arguments, cancellationToken).ConfigureAwait(true), false),
            "ui-audit" => (await ExecuteUiAuditAsync(host, viewport, command, options, cancellationToken).ConfigureAwait(true), false),
            "dump-state" => (await ExecuteDumpStateAsync(command.Arguments, options, cancellationToken).ConfigureAwait(true), false),
            "quit" => (GodotDevCommandResult.Ok("Requested script exit."), true),
            _ => (await ExecuteCustomCommandAsync(command, options, cancellationToken).ConfigureAwait(true), false),
        };
    }

    private static async Task<GodotDevCommandResult> ExecuteWaitAsync(
        Node host,
        IReadOnlyList<string> args,
        CancellationToken cancellationToken)
    {
        if (args.Count != 1 || !GodotDevScriptParser.TryParseWaitDuration(args[0], out var frames, out var ms))
        {
            return GodotDevCommandResult.Fail("Usage: wait <N>f|<N>ms|<N>");
        }

        if (ms > 0)
        {
            await Task.Delay(ms, cancellationToken).ConfigureAwait(true);
            return GodotDevCommandResult.Ok(string.Create(CultureInfo.InvariantCulture, $"Waited {ms}ms."));
        }

        await GodotAcceptance.WaitFramesAsync(host, frames, cancellationToken).ConfigureAwait(true);
        return GodotDevCommandResult.Ok(string.Create(CultureInfo.InvariantCulture, $"Waited {frames} frames."));
    }

    private static async Task<GodotDevCommandResult> ExecuteCaptureAsync(
        Viewport viewport,
        IReadOnlyList<string> args,
        CancellationToken cancellationToken)
    {
        if (args.Count != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            return GodotDevCommandResult.Fail("Usage: capture <pngPath>");
        }

        var fullPath = Path.GetFullPath(args[0]);
        await GodotAcceptance.CaptureAsync(viewport, fullPath, cancellationToken).ConfigureAwait(true);
        return GodotDevCommandResult.Ok("Captured viewport PNG.", fullPath);
    }

    private static async Task<GodotDevCommandResult> ExecuteUiAuditAsync(
        Node host,
        Viewport viewport,
        GodotDevScriptCommand command,
        GodotDevScriptOptions options,
        CancellationToken cancellationToken)
    {
        var positional = command.Arguments.Where(static a => !string.Equals(a, "--strict", StringComparison.OrdinalIgnoreCase)).ToArray();
        var strict = command.Arguments.Any(static a => string.Equals(a, "--strict", StringComparison.OrdinalIgnoreCase));
        if (positional.Length is < 1 or > 2 || string.IsNullOrWhiteSpace(positional[0]))
        {
            return GodotDevCommandResult.Fail("Usage: ui-audit <jsonPath> [pngPath] [--strict]");
        }

        var jsonPath = Path.GetFullPath(positional[0]);
        var imagePath = positional.Length == 2
            ? Path.GetFullPath(positional[1])
            : string.Create(CultureInfo.InvariantCulture, $"step_{command.Index:D2}_viewport.png");
        if (positional.Length == 2)
        {
            await GodotAcceptance.CaptureAsync(viewport, imagePath, cancellationToken).ConfigureAwait(true);
        }

        var auditRoot = options.ResolveAuditRoot?.Invoke() ?? host;
        var uiOptions = options.ResolveUiReadabilityOptions?.Invoke();
        var screenId = string.Create(CultureInfo.InvariantCulture, $"step_{command.Index:D2}");
        var entry = GodotUiReadabilityProbe.InspectScreen(auditRoot, viewport, screenId, imagePath, uiOptions);
        var json = JsonSerializer.Serialize(entry, GodotDevScriptJsonContext.Default.UiAuditScreenEntry);
        cancellationToken.ThrowIfCancellationRequested();
        WriteUtf8File(jsonPath, json);

        var errors = entry.Issues.Count(static i => string.Equals(i.Severity, "error", StringComparison.OrdinalIgnoreCase));
        var warnings = entry.Issues.Count - errors;
        var summary = string.Create(CultureInfo.InvariantCulture, $"UI audit saved (errors={errors}, warnings={warnings}).");
        return strict && errors > 0
            ? new GodotDevCommandResult(Succeeded: false, summary, jsonPath)
            : GodotDevCommandResult.Ok(summary, jsonPath);
    }

    private static async Task<GodotDevCommandResult> ExecuteDumpStateAsync(
        IReadOnlyList<string> args,
        GodotDevScriptOptions options,
        CancellationToken cancellationToken)
    {
        if (args.Count != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            return GodotDevCommandResult.Fail("Usage: dump-state <jsonPath>");
        }

        if (options.DumpStateJsonAsync is null)
        {
            return GodotDevCommandResult.Fail("Host did not configure DumpStateJsonAsync for dump-state.");
        }

        var json = await options.DumpStateJsonAsync(cancellationToken).ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = Path.GetFullPath(args[0]);
        WriteUtf8File(fullPath, json);
        return GodotDevCommandResult.Ok("State JSON dumped.", fullPath);
    }

    private static async Task<GodotDevCommandResult> ExecuteCustomCommandAsync(
        GodotDevScriptCommand command,
        GodotDevScriptOptions options,
        CancellationToken cancellationToken)
    {
        if (options.ExecuteCommandAsync is null)
        {
            return GodotDevCommandResult.Fail($"Unknown command '{command.Verb}' and no host ExecuteCommandAsync handler is configured.");
        }

        return await options.ExecuteCommandAsync(command.Verb, command.Arguments, cancellationToken).ConfigureAwait(true);
    }

    private static GodotDevScriptReport BuildReport(List<GodotDevScriptStepResult> steps, double totalDurationMs)
    {
        var passed = steps.Count(static s => s.Succeeded);
        var failed = steps.Count - passed;
        return new GodotDevScriptReport(
            SchemaVersion: 1,
            Ok: failed == 0,
            GeneratedAtUtc: DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            TotalDurationMs: Math.Round(totalDurationMs, 2, MidpointRounding.ToEven),
            PassedSteps: passed,
            FailedSteps: failed,
            Steps: Array.AsReadOnly(steps.ToArray()));
    }

    private static void WriteReportIfRequested(string? reportPath, GodotDevScriptReport report)
    {
        if (string.IsNullOrWhiteSpace(reportPath))
        {
            return;
        }

        WriteUtf8File(Path.GetFullPath(reportPath), report.ToJson());
    }

    private static void WriteUtf8File(string fullPath, string content)
    {
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullPath, content, Utf8NoBom);
    }

    private static CancellationTokenSource CreateStepCancellationSource(TimeSpan timeout, CancellationToken parent)
    {
        var linked = CancellationTokenSource.CreateLinkedTokenSource(parent);
        if (timeout != Timeout.InfiniteTimeSpan && timeout > TimeSpan.Zero)
        {
            linked.CancelAfter(timeout);
        }

        return linked;
    }
}
