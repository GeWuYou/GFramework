// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using FileAccess = System.IO.FileAccess;

namespace GodotIntegration.GettingStarted;

/// <summary>Creates local diagnostic packages with an allowlisted event buffer and an optional, size-capped attachment.</summary>
[SuppressMessage(
    "GFramework.Godot",
    "GF_Godot_006",
    Justification = "Demonstrates standalone local diagnostic ZIP archive creation and atomic File.Move outside gameplay save storage.")]
internal sealed class LocalDiagnosticsExample
{
    private const int MaxEvents = 200;
    private const int MaxSaveBytes = 64 * 1024;
    private readonly Queue<DiagnosticEvent> _events = new(MaxEvents);

    /// <summary>Runs the exporter against synthetic data and leaves its three ZIP results in the sample user directory.</summary>
    internal static async Task RunAsync()
    {
        var directory = ProjectSettings.GlobalizePath($"user://diagnostics-example/{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var summaryOnly = Path.Combine(directory, "summary-only.zip");
        var withSave = Path.Combine(directory, "with-save.zip");
        var oversized = Path.Combine(directory, "oversized-save.zip");
        var sampleSave = Path.Combine(directory, "synthetic-save.json");
        var example = new LocalDiagnosticsExample();
        for (var index = 0; index < MaxEvents + 1; index++)
            example.Record(OperationCode.Save, ResultCode.WriteFailed, index);

        // The default operation receives no attachment path. The second call models explicitly approved inclusion.
        await example.ExportAsync(summaryOnly).ConfigureAwait(true);
        var saveBytes = Encoding.UTF8.GetBytes("{\"Version\":1,\"Slot\":\"synthetic\"}");
        try
        {
            await File.WriteAllBytesAsync(sampleSave, saveBytes, CancellationToken.None).ConfigureAwait(true);
            await example.ExportAsync(withSave, sampleSave).ConfigureAwait(true);

            await File.WriteAllBytesAsync(sampleSave, new byte[MaxSaveBytes + 1], CancellationToken.None).ConfigureAwait(true);
            await example.ExportAsync(oversized, sampleSave).ConfigureAwait(true);
        }
        finally
        {
            File.Delete(sampleSave);
        }

        VerifyPackage(summaryOnly, "not_requested");
        VerifyPackage(withSave, "included", saveBytes);
        VerifyPackage(oversized, "too_large");
        GD.Print($"GFRAMEWORK_LOCAL_DIAGNOSTICS_PASS user://diagnostics-example/{Path.GetFileName(directory)}");
    }

    /// <summary>Retains recent structured records with fixed fields rather than free-form messages.</summary>
    private void Record(OperationCode operation, ResultCode result, long elapsedMilliseconds)
    {
        if (_events.Count == MaxEvents)
            _events.Dequeue();
        _events.Enqueue(new DiagnosticEvent(operation, result, elapsedMilliseconds));
    }

    /// <summary>
    /// Writes to a new destination in the selected directory.
    /// The caller supplies a save path only after affirmative consent and fixes the slot being shared.
    /// </summary>
    private async Task ExportAsync(string destination, string? approvedSavePath = null)
    {
        ReadOnlyMemory<byte>? save = null;
        var attachmentStatus = "not_requested";
        if (approvedSavePath is not null)
        {
            save = await ReadBoundedSaveAsync(approvedSavePath).ConfigureAwait(false);
            attachmentStatus = save.HasValue ? "included" : "too_large";
        }

        var temporaryPath = Path.Combine(Path.GetDirectoryName(destination)!,
            $".diagnostics-{Guid.NewGuid():N}.tmp");
        var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 4096, FileOptions.Asynchronous);
        try
        {
            await using (output.ConfigureAwait(false))
            {
                var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
                await using var archiveLifetime = archive.ConfigureAwait(false);
                var summary = new
                {
                    GameVersion = "sample",
                    SaveFormatVersion = 1,
                    AttachmentStatus = attachmentStatus,
                };
                await WriteEntryAsync(archive, "summary.json", JsonSerializer.SerializeToUtf8Bytes(summary))
                    .ConfigureAwait(false);

                // The fixed event schema has only numeric values. The queue limits the total JSONL size.
                var lines = _events.Select(static entry => JsonSerializer.Serialize(entry));
                var jsonl = Encoding.UTF8.GetBytes(string.Join('\n', lines));
                await WriteEntryAsync(archive, "events.jsonl", jsonl).ConfigureAwait(false);

                if (save is { } included)
                    await WriteEntryAsync(archive, "save.json", included).ConfigureAwait(false);
            }

            // Publish only after the central directory and file handles have been closed.
            File.Move(temporaryPath, destination);
        }
        catch
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning("Could not remove the unfinished diagnostic package.");
            }

            throw;
        }
    }

    /// <summary>Looks ahead by one byte using a fixed buffer, even if the source changes while being read.</summary>
    private static async Task<ReadOnlyMemory<byte>?> ReadBoundedSaveAsync(string path)
    {
        var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
            bufferSize: 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var sourceLifetime = source.ConfigureAwait(false);
        var buffer = new byte[MaxSaveBytes + 1];
        var count = await source.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false,
            cancellationToken: CancellationToken.None).ConfigureAwait(false);
        if (count > MaxSaveBytes)
            return null;

        return new ReadOnlyMemory<byte>(buffer, 0, count);
    }

    /// <summary>Writes one fixed-name entry without exposing a local source path in the archive.</summary>
    private static async Task WriteEntryAsync(ZipArchive archive, string name, ReadOnlyMemory<byte> bytes)
    {
        var entry = await archive.CreateEntry(name).OpenAsync(CancellationToken.None).ConfigureAwait(false);
        await using var entryLifetime = entry.ConfigureAwait(false);
        await entry.WriteAsync(bytes, CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>Reads the public artifacts back to verify the opt-in boundary, bounded log and exact save bytes.</summary>
    private static void VerifyPackage(string path, string expectedStatus, byte[]? expectedSave = null)
    {
        using var archive = ZipFile.OpenRead(path);
        using var summaryStream = RequireEntry(archive, "summary.json").Open();
        using var summary = JsonDocument.Parse(summaryStream);
        if (!string.Equals(summary.RootElement.GetProperty("AttachmentStatus").GetString(), expectedStatus,
                StringComparison.Ordinal) || archive.Entries.Count != (expectedSave is null ? 2 : 3))
        {
            throw new InvalidDataException("The package has an unexpected attachment status or entry count.");
        }

        using var eventReader = new StreamReader(RequireEntry(archive, "events.jsonl").Open());
        for (var index = 1; index <= MaxEvents; index++)
        {
            var line = eventReader.ReadLine() ?? throw new InvalidDataException("A recent event was omitted.");
            using var entry = JsonDocument.Parse(line);
            if (line.Length > 128 || entry.RootElement.GetProperty("ElapsedMilliseconds").GetInt64() != index ||
                entry.RootElement.GetProperty("Operation").GetInt32() != (int)OperationCode.Save ||
                entry.RootElement.GetProperty("Result").GetInt32() != (int)ResultCode.WriteFailed)
            {
                throw new InvalidDataException("An event exceeded the bounded, allowlisted format.");
            }
        }

        if (eventReader.ReadLine() is not null)
            throw new InvalidDataException("The package included more events than the buffer limit.");

        if (expectedSave is null)
        {
            if (archive.GetEntry("save.json") is not null)
                throw new InvalidDataException("A save was included without valid attachment consent and size.");
            return;
        }

        using var attached = RequireEntry(archive, "save.json").Open();
        using var bytes = new MemoryStream();
        attached.CopyTo(bytes);
        if (!bytes.ToArray().AsSpan().SequenceEqual(expectedSave))
            throw new InvalidDataException("The approved save bytes changed.");
    }

    /// <summary>Provides a diagnostic error when a required archive entry is missing.</summary>
    private static ZipArchiveEntry RequireEntry(ZipArchive archive, string name) =>
        archive.GetEntry(name) ?? throw new InvalidDataException($"Missing diagnostic entry '{name}'.");

    private enum OperationCode
    {
        Save = 1,
    }

    private enum ResultCode
    {
        WriteFailed = 1,
    }

    private sealed record DiagnosticEvent(OperationCode Operation, ResultCode Result, long ElapsedMilliseconds);
}
