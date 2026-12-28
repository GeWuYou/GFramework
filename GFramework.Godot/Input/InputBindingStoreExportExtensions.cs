// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Text.Json;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     为 <see cref="IInputBindingStore" />（包含 <see cref="GodotInputBindingStore" />）与
///     <see cref="InputBindingSnapshot" /> 提供确定性、脱敏与零反射（NativeAOT 兼容）的 JSON 导出扩展。
/// </summary>
public static class InputBindingStoreExportExtensions
{
    private const int DefaultMaxActions = 512;
    private const int DefaultMaxBindingsPerAction = 16;
    private const int MaxSanitizedFieldLength = 128;

    /// <summary>
    ///     从输入绑定存储导出经过排序、长度截断与控制字符净化的确定性 JSON 文本，适合诊断包与支持工单附带。
    /// </summary>
    /// <param name="store">输入绑定存储实例。</param>
    /// <param name="indented">是否输出缩进格式化的 JSON（默认 <see langword="true" />）。</param>
    /// <param name="allowedActions">可选允许导出的动作白名单；为空时导出全部非空动作。</param>
    /// <returns>脱敏后的 UTF-8 JSON 字符串。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="store" /> 为 <see langword="null" /> 时抛出。</exception>
    public static string ExportSanitizedJson(
        this IInputBindingStore store,
        bool indented = true,
        IReadOnlySet<string>? allowedActions = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.ExportSnapshot().ExportSanitizedJson(indented, allowedActions);
    }

    /// <summary>
    ///     将输入绑定快照序列化为经过排序、控制字符净化与上限裁剪的确定性 JSON 文本（零反射，兼容 NativeAOT）。
    /// </summary>
    /// <param name="snapshot">输入绑定快照。</param>
    /// <param name="indented">是否输出缩进格式化的 JSON（默认 <see langword="true" />）。</param>
    /// <param name="allowedActions">可选允许导出的动作白名单；为空时导出全部非空动作。</param>
    /// <returns>脱敏后的 JSON 字符串。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot" /> 为 <see langword="null" /> 时抛出。</exception>
    public static string ExportSanitizedJson(
        this InputBindingSnapshot snapshot,
        bool indented = true,
        IReadOnlySet<string>? allowedActions = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var filteredActions = snapshot.Actions
            .Where(action => action is not null &&
                             !string.IsNullOrWhiteSpace(action.ActionName) &&
                             (allowedActions is null || allowedActions.Contains(action.ActionName)))
            .OrderBy(static action => action.ActionName, StringComparer.Ordinal)
            .Take(DefaultMaxActions)
            .ToArray();

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = indented }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", 1);
            writer.WriteNumber("actionCount", filteredActions.Length);
            writer.WritePropertyName("actions");
            writer.WriteStartArray();

            foreach (var action in filteredActions)
            {
                WriteSanitizedAction(writer, action);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteSanitizedAction(Utf8JsonWriter writer, InputActionBinding action)
    {
        writer.WriteStartObject();
        writer.WriteString("action", SanitizeToken(action.ActionName));
        writer.WritePropertyName("bindings");
        writer.WriteStartArray();

        var count = 0;
        foreach (var binding in action.Bindings)
        {
            if (binding is null || count >= DefaultMaxBindingsPerAction)
            {
                continue;
            }

            writer.WriteStartObject();
            writer.WriteString("device", binding.DeviceKind.ToString());
            writer.WriteString("kind", binding.BindingKind.ToString());
            writer.WriteString("code", SanitizeToken(binding.Code));
            writer.WriteString("label", SanitizeToken(binding.DisplayName));
            if (binding.AxisDirection is { } axisDirection && float.IsFinite(axisDirection))
            {
                writer.WriteNumber("axisDirection", axisDirection);
            }

            writer.WriteEndObject();
            count++;
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static string SanitizeToken(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var trimmed = raw.Trim();
        var length = Math.Min(trimmed.Length, MaxSanitizedFieldLength);
        var builder = new StringBuilder(length);
        for (var i = 0; i < length; i++)
        {
            var ch = trimmed[i];
            if (!char.IsControl(ch))
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}
