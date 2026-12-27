// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Command-line entry point for extracting public and protected API metadata from compiled .NET assemblies.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Parses CLI arguments, extracts PE metadata from each input assembly, and emits UTF-8 JSON.
    /// </summary>
    /// <param name="args">Positional <c>.dll</c> paths and optional <c>--output &lt;json-path&gt;</c>.</param>
    /// <returns><c>0</c> on success; non-zero on argument or extraction errors.</returns>
    public static int Main(string[] args)
    {
        if (!TryParseArguments(args, out var dllPaths, out var outputPath, out var errorMessage))
        {
            Console.Error.WriteLine(errorMessage);
            Console.Error.WriteLine("Usage: GFramework.Tools.ApiDocExtractor [--output <json-path>] <assembly.dll> [<assembly2.dll> ...]");
            return 1;
        }

        try
        {
            var report = AssemblyMetadataExtractor.ExtractReport(dllPaths);
            WriteOutput(report, outputPath);
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BadImageFormatException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    ///     Parses positional assembly paths and the optional <c>--output</c> flag.
    /// </summary>
    private static bool TryParseArguments(
        string[] args,
        out List<string> dllPaths,
        out string? outputPath,
        out string errorMessage)
    {
        dllPaths = [];
        outputPath = null;
        errorMessage = string.Empty;

        for (var i = 0; i < args.Length; i++)
        {
            var current = args[i];
            if (string.Equals(current, "--output", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    errorMessage = "Missing value for --output.";
                    return false;
                }

                outputPath = args[++i];
                continue;
            }

            if (current.StartsWith("--output=", StringComparison.Ordinal))
            {
                var value = current["--output=".Length..];
                if (string.IsNullOrWhiteSpace(value))
                {
                    errorMessage = "Missing value for --output.";
                    return false;
                }

                outputPath = value;
                continue;
            }

            if (current.StartsWith('-'))
            {
                errorMessage = $"Unknown option: {current}";
                return false;
            }

            dllPaths.Add(current);
        }

        if (dllPaths.Count == 0)
        {
            errorMessage = "At least one assembly .dll path is required.";
            return false;
        }

        return true;
    }

    /// <summary>
    ///     Writes the serialized metadata report to the target file path or standard output.
    /// </summary>
    private static void WriteOutput(ApiMetadataReport report, string? outputPath)
    {
        if (string.IsNullOrEmpty(outputPath))
        {
            using var stdout = Console.OpenStandardOutput();
            ApiMetadataJsonWriter.Write(stdout, report);
            stdout.WriteByte((byte)'\n');
            stdout.Flush();
            return;
        }

        var fullOutputPath = Path.GetFullPath(outputPath);
        var directory = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var fileStream = new FileStream(fullOutputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        ApiMetadataJsonWriter.Write(fileStream, report);
        fileStream.WriteByte((byte)'\n');
        fileStream.Flush();
    }
}
