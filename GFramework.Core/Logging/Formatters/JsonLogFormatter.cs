// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GFramework.Core.Abstractions.Logging;

namespace GFramework.Core.Logging.Formatters;

/// <summary>
///     JSON 格式化器，使用 <see cref="Utf8JsonWriter" /> 将日志条目前向写入为紧凑 JSON，
///     全程不依赖反射序列化以兼容 NativeAOT 与 IL 裁剪。
/// </summary>
public sealed class JsonLogFormatter : ILogFormatter
{
    private const int InitialBufferCapacity = 256;
    private const int MaxPropertyDepth = 8;

    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Indented = false,
    };

    /// <summary>
    ///     将日志条目格式化为紧凑 JSON 字符串。
    /// </summary>
    /// <param name="entry">日志条目。</param>
    /// <returns>JSON 格式的日志字符串。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="entry" /> 为 <see langword="null" /> 时抛出。</exception>
    public string Format(LogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var buffer = new ArrayBufferWriter<byte>(InitialBufferCapacity);
        using (var writer = new Utf8JsonWriter(buffer, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("timestamp", entry.Timestamp.ToString("O", CultureInfo.InvariantCulture));
            writer.WriteString("level", entry.Level.ToString().ToUpperInvariant());
            writer.WriteString("logger", entry.LoggerName);
            writer.WriteString("message", entry.Message);

            WriteProperties(writer, entry.GetAllProperties());
            WriteException(writer, entry.Exception);

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static void WriteProperties(Utf8JsonWriter writer, IReadOnlyDictionary<string, object?> properties)
    {
        if (properties.Count == 0)
        {
            return;
        }

        writer.WritePropertyName("properties");
        writer.WriteStartObject();
        foreach (var pair in properties)
        {
            writer.WritePropertyName(pair.Key);
            WriteValue(writer, pair.Value, depth: 0);
        }

        writer.WriteEndObject();
    }

    private static void WriteException(Utf8JsonWriter writer, Exception? exception)
    {
        if (exception is null)
        {
            return;
        }

        writer.WritePropertyName("exception");
        writer.WriteStartObject();
        writer.WriteString("type", exception.GetType().FullName);
        writer.WriteString("message", exception.Message);
        writer.WriteString("stackTrace", exception.StackTrace);
        writer.WriteEndObject();
    }

    private static void WriteValue(Utf8JsonWriter writer, object? value, int depth)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        if (TryWritePrimitiveValue(writer, value))
        {
            return;
        }

        if (TryWriteJsonOrStructuredValue(writer, value, depth))
        {
            return;
        }

        WriteFallbackString(writer, value);
    }

    private static bool TryWritePrimitiveValue(Utf8JsonWriter writer, object value)
    {
        switch (value)
        {
            case string text:
                writer.WriteStringValue(text);
                return true;
            case bool flag:
                writer.WriteBooleanValue(flag);
                return true;
            case int intValue:
                writer.WriteNumberValue(intValue);
                return true;
            case long longValue:
                writer.WriteNumberValue(longValue);
                return true;
            case double doubleValue:
                WriteDoubleValue(writer, doubleValue);
                return true;
            case float floatValue:
                WriteFloatValue(writer, floatValue);
                return true;
            case decimal decimalValue:
                writer.WriteNumberValue(decimalValue);
                return true;
            default:
                return TryWriteAdditionalScalarValue(writer, value);
        }
    }

    private static bool TryWriteAdditionalScalarValue(Utf8JsonWriter writer, object value)
    {
        switch (value)
        {
            case byte byteValue:
                writer.WriteNumberValue(byteValue);
                return true;
            case sbyte sbyteValue:
                writer.WriteNumberValue(sbyteValue);
                return true;
            case short shortValue:
                writer.WriteNumberValue(shortValue);
                return true;
            case ushort ushortValue:
                writer.WriteNumberValue(ushortValue);
                return true;
            case uint uintValue:
                writer.WriteNumberValue(uintValue);
                return true;
            case ulong ulongValue:
                writer.WriteNumberValue(ulongValue);
                return true;
            case char charValue:
                writer.WriteStringValue(charValue.ToString());
                return true;
            case DateTime dateTime:
                writer.WriteStringValue(dateTime.ToString("O", CultureInfo.InvariantCulture));
                return true;
            case DateTimeOffset dateTimeOffset:
                writer.WriteStringValue(dateTimeOffset.ToString("O", CultureInfo.InvariantCulture));
                return true;
            case Guid guid:
                writer.WriteStringValue(guid);
                return true;
            case TimeSpan timeSpan:
                writer.WriteStringValue(timeSpan.ToString("c", CultureInfo.InvariantCulture));
                return true;
            case Enum enumValue:
                writer.WriteStringValue(enumValue.ToString());
                return true;
            default:
                return false;
        }
    }

    private static bool TryWriteJsonOrStructuredValue(Utf8JsonWriter writer, object value, int depth)
    {
        switch (value)
        {
            case JsonElement jsonElement:
                jsonElement.WriteTo(writer);
                return true;
            case JsonNode jsonNode:
                jsonNode.WriteTo(writer);
                return true;
            case IReadOnlyDictionary<string, object?> readOnlyDictionary when depth < MaxPropertyDepth:
                writer.WriteStartObject();
                foreach (var pair in readOnlyDictionary)
                {
                    writer.WritePropertyName(pair.Key);
                    WriteValue(writer, pair.Value, depth + 1);
                }

                writer.WriteEndObject();
                return true;
            case IDictionary dictionary when depth < MaxPropertyDepth:
                WriteNonGenericDictionary(writer, dictionary, depth);
                return true;
            case IEnumerable enumerable when depth < MaxPropertyDepth:
                writer.WriteStartArray();
                foreach (var item in enumerable)
                {
                    WriteValue(writer, item, depth + 1);
                }

                writer.WriteEndArray();
                return true;
            default:
                return false;
        }
    }

    private static void WriteNonGenericDictionary(Utf8JsonWriter writer, IDictionary dictionary, int depth)
    {
        writer.WriteStartObject();
        foreach (DictionaryEntry entry in dictionary)
        {
            var key = Convert.ToString(entry.Key, CultureInfo.InvariantCulture) ?? string.Empty;
            writer.WritePropertyName(key);
            WriteValue(writer, entry.Value, depth + 1);
        }

        writer.WriteEndObject();
    }

    private static void WriteDoubleValue(Utf8JsonWriter writer, double value)
    {
        if (double.IsFinite(value))
        {
            writer.WriteNumberValue(value);
            return;
        }

        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }

    private static void WriteFloatValue(Utf8JsonWriter writer, float value)
    {
        if (float.IsFinite(value))
        {
            writer.WriteNumberValue(value);
            return;
        }

        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }

    private static void WriteFallbackString(Utf8JsonWriter writer, object value)
    {
        var formatted = value is IFormattable formattable
            ? formattable.ToString(format: null, CultureInfo.InvariantCulture)
            : value.ToString();
        writer.WriteStringValue(formatted);
    }
}
