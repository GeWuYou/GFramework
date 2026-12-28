// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     记录单次模糊测试执行的完整种子、动作轨迹、不变量违例与未处理异常，
///     支持生成确定性的纯文本与零反射 JSON 复现日志以便在 CI 中精确回放缺陷。
/// </summary>
/// <typeparam name="TAction">模糊测试驱动的动作类型。</typeparam>
public sealed class FuzzReproLog<TAction>
{
    /// <summary>
    ///     初始化一条模糊测试复现日志。
    /// </summary>
    /// <param name="seed">本次运行的 64 位确定性种子。</param>
    /// <param name="steps">已执行的动作轨迹。</param>
    /// <param name="violations">检测到的不变量违例列表。</param>
    /// <param name="unhandledException">执行过程中抛出的未处理异常（如有）。</param>
    /// <param name="startedAtUtc">运行起始 UTC 时间。</param>
    /// <param name="elapsed">总耗时。</param>
    public FuzzReproLog(
        ulong seed,
        IReadOnlyList<FuzzStepRecord<TAction>> steps,
        IReadOnlyList<InvariantViolation> violations,
        Exception? unhandledException,
        DateTimeOffset startedAtUtc,
        TimeSpan elapsed)
    {
        Seed = seed;
        Steps = steps ?? throw new ArgumentNullException(nameof(steps));
        Violations = violations ?? throw new ArgumentNullException(nameof(violations));
        UnhandledException = unhandledException;
        StartedAtUtc = startedAtUtc;
        Elapsed = elapsed;
    }

    /// <summary>获取本次运行的 64 位种子。</summary>
    public ulong Seed
    {
        get;
    }

    /// <summary>获取按执行顺序排列的动作轨迹列表。</summary>
    public IReadOnlyList<FuzzStepRecord<TAction>> Steps
    {
        get;
    }

    /// <summary>获取捕获到的全部不变量违例。</summary>
    public IReadOnlyList<InvariantViolation> Violations
    {
        get;
    }

    /// <summary>获取执行过程中捕获的未处理异常；无异常时为 <see langword="null" />。</summary>
    public Exception? UnhandledException
    {
        get;
    }

    /// <summary>获取运行起始 UTC 时间戳。</summary>
    public DateTimeOffset StartedAtUtc
    {
        get;
    }

    /// <summary>获取运行总耗时。</summary>
    public TimeSpan Elapsed
    {
        get;
    }

    /// <summary>获取本次模糊测试是否通过（无不变量违例且无未处理异常）。</summary>
    public bool Passed => Violations.Count == 0 && UnhandledException is null;

    /// <summary>生成简洁的人类可读复现摘要（包含种子、失败点与尾部动作回放窗口）。</summary>
    /// <param name="tailSteps">摘要中最多展示的最近步数（默认 20）。</param>
    /// <returns>多行纯文本摘要。</returns>
    public string ToSummaryString(int tailSteps = 20)
    {
        var clampedTail = Math.Max(0, tailSteps);
        var sb = new StringBuilder(512);
        sb.Append("FuzzReproLog seed=")
            .Append(Seed.ToString(CultureInfo.InvariantCulture))
            .Append(" steps=")
            .Append(Steps.Count.ToString(CultureInfo.InvariantCulture))
            .Append(" status=")
            .Append(Passed ? "PASS" : "FAIL")
            .Append(" elapsedMs=")
            .Append(Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture))
            .AppendLine();

        if (UnhandledException is not null)
        {
            sb.Append("Exception: ")
                .Append(UnhandledException.GetType().FullName)
                .Append(": ")
                .AppendLine(UnhandledException.Message);
        }

        foreach (var violation in Violations)
        {
            sb.Append("Violation [step ")
                .Append(violation.StepIndex.ToString(CultureInfo.InvariantCulture))
                .Append("] ")
                .Append(violation.OracleName)
                .Append(": ")
                .AppendLine(violation.Message);
        }

        if (Steps.Count > 0 && clampedTail > 0)
        {
            var start = Math.Max(0, Steps.Count - clampedTail);
            sb.AppendLine("Recent actions:");
            for (var i = start; i < Steps.Count; i++)
            {
                var step = Steps[i];
                sb.Append("  #")
                    .Append(step.StepIndex.ToString(CultureInfo.InvariantCulture))
                    .Append(": ")
                    .AppendLine(step.Description);
            }
        }

        return sb.ToString();
    }

    /// <summary>将复现日志序列化为确定性、零反射（NativeAOT 兼容）的 JSON 字符串。</summary>
    /// <param name="indented">是否启用缩进输出（默认 <see langword="true" />）。</param>
    /// <returns>JSON 字符串。</returns>
    public string ToJson(bool indented = true)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = indented }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", 1);
            writer.WriteNumber("seed", Seed);
            writer.WriteBoolean("passed", Passed);
            writer.WriteNumber("stepCount", Steps.Count);
            writer.WriteString("startedAtUtc", StartedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            writer.WriteNumber("elapsedMs", Math.Round(Elapsed.TotalMilliseconds, 3));

            if (UnhandledException is not null)
            {
                writer.WritePropertyName("exception");
                writer.WriteStartObject();
                writer.WriteString("type", UnhandledException.GetType().FullName);
                writer.WriteString("message", UnhandledException.Message);
                writer.WriteEndObject();
            }

            WriteViolations(writer);
            WriteSteps(writer);

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private void WriteViolations(Utf8JsonWriter writer)
    {
        writer.WritePropertyName("violations");
        writer.WriteStartArray();
        foreach (var violation in Violations)
        {
            writer.WriteStartObject();
            writer.WriteString("oracle", violation.OracleName);
            writer.WriteNumber("stepIndex", violation.StepIndex);
            writer.WriteString("message", violation.Message);
            if (!string.IsNullOrEmpty(violation.Detail))
            {
                writer.WriteString("detail", violation.Detail);
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private void WriteSteps(Utf8JsonWriter writer)
    {
        writer.WritePropertyName("steps");
        writer.WriteStartArray();
        foreach (var step in Steps)
        {
            writer.WriteStartObject();
            writer.WriteNumber("stepIndex", step.StepIndex);
            writer.WriteString("action", step.Description);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }
}
