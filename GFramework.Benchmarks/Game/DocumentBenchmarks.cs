// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Benchmarks.Game;

/// <summary>Measure fingerprinting and round trips independently of disk cache and serializer speed.</summary>
[BenchmarkCategory("Macro", "Allocation")]
public class DocumentBenchmarks
{
    private VersionedDocumentStore<string> _store = null!;
    private string _value = string.Empty;

    /// <summary>ASCII document size in KiB.</summary>
    [Params(1, 100, 1024)]
    public int SizeKiB
    {
        get; set;
    }

    /// <summary>Create an isolated store per case.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _value = new string('x', SizeKiB * 1024);
        _store = new VersionedDocumentStore<string>(new InMemoryStorage(), "profile",
            static value => value, static raw => DocumentParseResult.Valid(raw));
    }

    /// <summary>Reject failed or incomplete reads rather than measuring the fast failure path.</summary>
    [Benchmark]
    public async Task RoundTrip()
    {
        var result = await _store.SaveAsync(_value).ConfigureAwait(false);
        var read = await _store.LoadAsync().ConfigureAwait(false);
        if (result.Status != DocumentSaveStatus.Saved || !string.Equals(read.Value, _value, StringComparison.Ordinal))
            throw new InvalidOperationException("Document round trip failed.");
    }

    /// <summary>Release synchronization state.</summary>
    [GlobalCleanup]
    public void Cleanup() => _store.Dispose();
}
