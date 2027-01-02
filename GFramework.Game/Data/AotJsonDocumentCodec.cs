// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization.Metadata;
using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     提供面向 NativeAOT 与 IL 裁剪的零反射 UTF-8 JSON 版本化文档编解码辅助方法，
///     将根版本号预检、源生成反序列化与语义校验收敛为可直接接入 <see cref="VersionedDocumentStore{T}" />、
///     <see cref="GuardedDocumentSlot{T}" /> 与 <see cref="CoalescedCheckpointSlot{T}" /> 的委托对。
/// </summary>
public static class AotJsonDocumentCodec
{
    /// <summary>
    ///     使用源生成 <see cref="JsonTypeInfo{T}" /> 创建零反射 UTF-8 序列化与带根版本预检/语义校验的反序列化委托元组。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="typeInfo">源生成的 <see cref="JsonTypeInfo{T}" /> 元数据。</param>
    /// <param name="getVersion">从已反序列化文档中提取架构版本号的委托。</param>
    /// <param name="currentVersion">当前文档架构版本号（必须大于等于 <c>1</c>）。</param>
    /// <param name="isCompatibleVersion">
    ///     可选的兼容读取版本谓词；为 <see langword="null" /> 时仅接受与 <paramref name="currentVersion" /> 精确相等的版本。
    /// </param>
    /// <param name="validate">
    ///     可选的反序列化后语义校验回调；若抛出 <see cref="InvalidDataException" />、<see cref="FormatException" />、
    ///     <see cref="ArgumentException" />、<see cref="InvalidOperationException" /> 或 <see cref="JsonException" />，
    ///     将自动转换为 <see cref="DocumentLoadStatus.Corrupt" /> 结果。
    /// </param>
    /// <param name="versionProperty">
    ///     用于全量反序列化前零分配预检的 JSON 根版本号属性名（默认 <c>"schemaVersion"</c>，不区分大小写匹配）。
    /// </param>
    /// <returns>可直接传入版本化文档存储与守卫槽的 <c>(SerializeUtf8, ParseUtf8)</c> 委托元组。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfo" /> 或 <paramref name="getVersion" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="currentVersion" /> 小于 <c>1</c> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="versionProperty" /> 为空或空白时抛出。</exception>
    public static (
        Func<T, ReadOnlyMemory<byte>> SerializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> ParseUtf8)
        CreateVersionedUtf8<T>(
            JsonTypeInfo<T> typeInfo,
            Func<T, int> getVersion,
            int currentVersion,
            Func<int, bool>? isCompatibleVersion = null,
            Action<T>? validate = null,
            string versionProperty = "schemaVersion")
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        ArgumentNullException.ThrowIfNull(getVersion);
        ArgumentOutOfRangeException.ThrowIfLessThan(currentVersion, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(versionProperty);

        var trimmedVersionProperty = versionProperty.Trim();
        var versionPropertyUtf8 = Encoding.UTF8.GetBytes(trimmedVersionProperty);
        var isAsciiVersionProperty = Ascii.IsValid(trimmedVersionProperty);
        var versionCheck = isCompatibleVersion ?? (version => version == currentVersion);
        var readerOptions = new JsonReaderOptions
        {
            AllowTrailingCommas = typeInfo.Options.AllowTrailingCommas,
            CommentHandling = typeInfo.Options.ReadCommentHandling,
            MaxDepth = typeInfo.Options.MaxDepth,
        };

        ReadOnlyMemory<byte> SerializeUtf8(T document)
        {
            if (document is null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            return System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(document, typeInfo);
        }

        DocumentParseResult<T> ParseUtf8(ReadOnlyMemory<byte> utf8Bytes) =>
            ParseUtf8Core(
                utf8Bytes.Span,
                typeInfo,
                readerOptions,
                trimmedVersionProperty,
                versionPropertyUtf8,
                isAsciiVersionProperty,
                currentVersion,
                versionCheck,
                getVersion,
                validate);

        return (SerializeUtf8, ParseUtf8);
    }

    /// <summary>
    ///     基于已有 <see cref="JsonSerializerOptions" /> 创建启用
    ///     <see cref="JavaScriptEncoder.UnsafeRelaxedJsonEscaping" /> 的可变副本，
    ///     避免非 ASCII 字符（如中文文本）在 UTF-8 持久化中被转义为 <c>\uXXXX</c> 造成体积膨胀。
    /// </summary>
    /// <param name="source">源序列化选项（不会被原地修改）。</param>
    /// <returns>保留源配置并启用宽松 UTF-8 转义的新 <see cref="JsonSerializerOptions" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> 为 <see langword="null" /> 时抛出。</exception>
    public static JsonSerializerOptions WithRelaxedUtf8Escaping(JsonSerializerOptions source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new JsonSerializerOptions(source)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
    }

    private static DocumentParseResult<T> ParseUtf8Core<T>(
        ReadOnlySpan<byte> rawBytes,
        JsonTypeInfo<T> typeInfo,
        JsonReaderOptions readerOptions,
        string versionProperty,
        ReadOnlySpan<byte> versionPropertyUtf8,
        bool isAsciiVersionProperty,
        int currentVersion,
        Func<int, bool> isCompatibleVersion,
        Func<T, int> getVersion,
        Action<T>? validate)
    {
        var span = StripUtf8Bom(rawBytes);
        if (IsUtf8Whitespace(span))
        {
            return DocumentParseResult.Corrupt<T>("Document content is empty.");
        }

        var precheckFailure = PrecheckRootVersion<T>(
            span,
            readerOptions,
            versionProperty,
            versionPropertyUtf8,
            isAsciiVersionProperty,
            currentVersion,
            isCompatibleVersion);
        if (precheckFailure is not null)
        {
            return precheckFailure;
        }

        T? document;
        try
        {
            document = System.Text.Json.JsonSerializer.Deserialize(span, typeInfo);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<T>(ex.Message, ex);
        }

        if (document is null)
        {
            return DocumentParseResult.Corrupt<T>("Document deserialized to null.");
        }

        var resolvedVersion = getVersion(document);
        if (!isCompatibleVersion(resolvedVersion))
        {
            return CreateIncompatibleVersionResult<T>(resolvedVersion, currentVersion);
        }

        return ValidateParsedDocument(document, validate);
    }

    private static DocumentParseResult<T>? PrecheckRootVersion<T>(
        ReadOnlySpan<byte> utf8,
        JsonReaderOptions readerOptions,
        string versionProperty,
        ReadOnlySpan<byte> versionPropertyUtf8,
        bool isAsciiVersionProperty,
        int currentVersion,
        Func<int, bool> isCompatibleVersion)
    {
        try
        {
            var reader = new Utf8JsonReader(utf8, readerOptions);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return DocumentParseResult.Corrupt<T>("Document root must be a JSON object.");
            }

            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    continue;
                }

                var isVersionProperty = MatchesPropertyName(
                    ref reader,
                    versionProperty,
                    versionPropertyUtf8,
                    isAsciiVersionProperty);
                if (!reader.Read())
                {
                    break;
                }

                if (isVersionProperty)
                {
                    if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var rootVersion))
                    {
                        return DocumentParseResult.Corrupt<T>(
                            $"Document version property '{versionProperty}' must be a 32-bit integer.");
                    }

                    return isCompatibleVersion(rootVersion)
                        ? null
                        : CreateIncompatibleVersionResult<T>(rootVersion, currentVersion);
                }

                if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                {
                    reader.Skip();
                }
            }

            return null;
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<T>(ex.Message, ex);
        }
    }

    private static bool MatchesPropertyName(
        ref Utf8JsonReader reader,
        string expected,
        ReadOnlySpan<byte> expectedUtf8,
        bool isAsciiExpected)
    {
        if (isAsciiExpected && !reader.ValueIsEscaped && !reader.HasValueSequence)
        {
            return Ascii.EqualsIgnoreCase(reader.ValueSpan, expectedUtf8);
        }

        var rawByteLength = reader.HasValueSequence
            ? (int)Math.Min(reader.ValueSequence.Length, int.MaxValue)
            : reader.ValueSpan.Length;
        if (rawByteLength <= 256)
        {
            Span<char> charBuffer = stackalloc char[256];
            var written = reader.CopyString(charBuffer);
            return charBuffer[..written].Equals(expected.AsSpan(), StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(reader.GetString(), expected, StringComparison.OrdinalIgnoreCase);
    }

    private static DocumentParseResult<T> ValidateParsedDocument<T>(T document, Action<T>? validate)
    {
        if (validate is null)
        {
            return DocumentParseResult.Valid(document);
        }

        try
        {
            validate(document);
            return DocumentParseResult.Valid(document);
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or ArgumentException or InvalidOperationException or JsonException)
        {
            return DocumentParseResult.Corrupt<T>(ex.Message, ex);
        }
    }

    private static DocumentParseResult<T> CreateIncompatibleVersionResult<T>(int version, int currentVersion) =>
        DocumentParseResult.IncompatibleVersion<T>(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Unsupported document schema version '{version}' (current: {currentVersion})."));

    private static ReadOnlySpan<byte> StripUtf8Bom(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return bytes[3..];
        }

        return bytes;
    }

    private static bool IsUtf8Whitespace(ReadOnlySpan<byte> bytes)
    {
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] is not (0x20 or 0x09 or 0x0A or 0x0D))
            {
                return false;
            }
        }

        return true;
    }
}
