// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Serializes <see cref="ApiMetadataReport" /> instances into deterministic UTF-8 JSON using
///     <see cref="Utf8JsonWriter" /> without reflection-based serialization.
/// </summary>
public static class ApiMetadataJsonWriter
{
    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Indented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NewLine = "\n",
    };

    /// <summary>
    ///     Writes the JSON representation of <paramref name="report" /> directly to <paramref name="destination" />.
    /// </summary>
    /// <param name="destination">Writable UTF-8 output stream.</param>
    /// <param name="report">API metadata report to serialize.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="destination" /> or <paramref name="report" /> is null.</exception>
    public static void Write(Stream destination, ApiMetadataReport report)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(report);

        using var writer = new Utf8JsonWriter(destination, WriterOptions);
        writer.WriteStartObject();
        writer.WriteStartArray("assemblies");

        foreach (var assembly in report.Assemblies)
        {
            WriteAssembly(writer, assembly);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.Flush();
    }

    /// <summary>
    ///     Serializes <paramref name="report" /> to a UTF-8 JSON string.
    /// </summary>
    /// <param name="report">API metadata report to serialize.</param>
    /// <returns>Formatted JSON text.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="report" /> is null.</exception>
    public static string Serialize(ApiMetadataReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        using var buffer = new MemoryStream();
        Write(buffer, report);
        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    /// <summary>
    ///     Writes a single <see cref="AssemblyApiMetadata" /> JSON object.
    /// </summary>
    private static void WriteAssembly(Utf8JsonWriter writer, AssemblyApiMetadata assembly)
    {
        writer.WriteStartObject();
        writer.WriteString("assemblyName", assembly.AssemblyName);
        writer.WriteString("dllPath", assembly.DllPath);
        writer.WriteStartArray("types");

        foreach (var type in assembly.Types)
        {
            WriteType(writer, type);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>
    ///     Writes a single <see cref="TypeApiMetadata" /> JSON object.
    /// </summary>
    private static void WriteType(Utf8JsonWriter writer, TypeApiMetadata type)
    {
        writer.WriteStartObject();
        writer.WriteString("docId", type.DocId);
        writer.WriteString("namespace", type.Namespace);
        writer.WriteString("displayName", type.DisplayName);

        writer.WriteStartArray("typeParams");
        foreach (var typeParam in type.TypeParams)
        {
            writer.WriteStringValue(typeParam);
        }

        writer.WriteEndArray();

        writer.WriteString("kind", type.Kind);
        writer.WriteString("declaration", type.Declaration);

        writer.WriteStartArray("members");
        foreach (var member in type.Members)
        {
            WriteMember(writer, member);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>
    ///     Writes a single <see cref="MemberApiMetadata" /> JSON object.
    /// </summary>
    private static void WriteMember(Utf8JsonWriter writer, MemberApiMetadata member)
    {
        writer.WriteStartObject();
        writer.WriteString("docId", member.DocId);
        writer.WriteString("kind", member.Kind);
        writer.WriteString("signature", member.Signature);
        writer.WriteEndObject();
    }
}
