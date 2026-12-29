// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Testing.Storage;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Storage;

/// <summary>
///     Unit tests verifying <see cref="InMemoryStorage" /> async storage semantics, fault injection, raw seeding, and telemetry.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class InMemoryStorageTests
{
    [JsonSerializable(typeof(int))]
    [JsonSerializable(typeof(string))]
    private sealed partial class StorageTestJsonContext : JsonSerializerContext;

    private static JsonSerializer CreateSerializer() => new(StorageTestJsonContext.Default);

    /// <summary>
    ///     Verifies async read, write, exists, delete, and virtual directory operations round-trip and record telemetry.
    /// </summary>
    [Test]
    public async Task ReadWriteDeleteAndDirectories_Should_RoundTripAndRecordOperations()
    {
        var storage = new InMemoryStorage(CreateSerializer());

        Assert.That(await storage.ExistsAsync("saves/slot1").ConfigureAwait(false), Is.False);

        await storage.CreateDirectoryAsync("saves/empty").ConfigureAwait(false);
        await storage.WriteAsync("saves/slot1", 42).ConfigureAwait(false);
        await storage.WriteAsync("saves/slot2", 99).ConfigureAwait(false);

        var exists = await storage.ExistsAsync("saves/slot1").ConfigureAwait(false);
        var slot1 = await storage.ReadAsync<int>("saves/slot1").ConfigureAwait(false);
        var slot2 = await storage.ReadAsync<int>("saves/slot2").ConfigureAwait(false);
        var dirs = await storage.ListDirectoriesAsync("saves").ConfigureAwait(false);
        var files = await storage.ListFilesAsync("saves").ConfigureAwait(false);
        var dirExists = await storage.DirectoryExistsAsync("saves/empty").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.True);
            Assert.That(slot1, Is.EqualTo(42));
            Assert.That(slot2, Is.EqualTo(99));
            Assert.That(dirs, Is.EqualTo((string[])["empty"]));
            Assert.That(files, Is.EqualTo((string[])["slot1", "slot2"]));
            Assert.That(dirExists, Is.True);
            Assert.That(storage.Count, Is.EqualTo(2));
            Assert.That(storage.GetOperationCount(StorageOperation.Write), Is.EqualTo(2));
            Assert.That(storage.GetOperationCount(StorageOperation.Read), Is.EqualTo(2));
        });

        await storage.DeleteAsync("saves/slot1").ConfigureAwait(false);
        await storage.DeleteAsync("saves/slot2").ConfigureAwait(false);
        Assert.That(storage.Count, Is.Zero);
    }

    /// <summary>
    ///     Verifies snapshot backup and atomic exclusive creation semantics.
    /// </summary>
    [Test]
    public async Task SnapshotsAndExclusiveCreate_Should_PreserveBytesAndEnforceAtomicity()
    {
        var serializer = CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var first = new StorageSnapshot(Encoding.UTF8.GetBytes("123"));
        var second = new StorageSnapshot(Encoding.UTF8.GetBytes("456"));

        var createdFirst = await storage.TryCreateSnapshotAsync("user://slot.json", first).ConfigureAwait(false);
        var createdSecond = await storage.TryCreateSnapshotAsync("user://slot.json", second).ConfigureAwait(false);
        var loaded = await storage.ReadSnapshotAsync("user://slot.json").ConfigureAwait(false);
        var parsed = serializer.Deserialize<int>(loaded.ReadText());

        Assert.Multiple(() =>
        {
            Assert.That(createdFirst, Is.True);
            Assert.That(createdSecond, Is.False);
            Assert.That(loaded.Fingerprint, Is.EqualTo(first.Fingerprint));
            Assert.That(parsed, Is.EqualTo(123));
        });

        await storage.WriteSnapshotAsync("user://slot.json", second).ConfigureAwait(false);
        var overwritten = await storage.ReadSnapshotAsync("user://slot.json").ConfigureAwait(false);
        Assert.That(overwritten.Fingerprint, Is.EqualTo(second.Fingerprint));
    }

    /// <summary>
    ///     Verifies <see cref="InMemoryStorage.FailNext" /> injects a single fault matching the operation and optional key filter.
    /// </summary>
    [Test]
    public async Task FailNext_Should_InjectOneShotFaultMatchingOperationAndKey()
    {
        var storage = new InMemoryStorage(CreateSerializer());
        storage.FailNext(StorageOperation.Write, new IOException("disk-full"), keyFilter: "save.json");

        await storage.WriteAsync("other.json", "ok").ConfigureAwait(false);
        Assert.That(await storage.ExistsAsync("other.json").ConfigureAwait(false), Is.True);

        var ex = await Assert.ThrowsAsync<IOException>(async () =>
            await storage.WriteAsync("save.json", "boom").ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(ex?.Message, Is.EqualTo("disk-full"));
        Assert.That(await storage.ExistsAsync("save.json").ConfigureAwait(false), Is.False);

        await storage.WriteAsync("save.json", "recovered").ConfigureAwait(false);
        Assert.That(await storage.ReadAsync<string>("save.json").ConfigureAwait(false), Is.EqualTo("recovered"));

        var operations = storage.Operations;
        Assert.That(operations, Has.Some.Matches<StorageOperationRecord>(r =>
            r.Operation == StorageOperation.Write
            && string.Equals(r.Key, "save.json", StringComparison.Ordinal)
            && r.Faulted));
    }

    /// <summary>
    ///     Verifies <see cref="InMemoryStorage.FailAll(StorageOperation, Exception, string?)" /> persists until cleared.
    /// </summary>
    [Test]
    public async Task FailAllAndClearFaults_Should_ApplyUntilCleared()
    {
        var storage = new InMemoryStorage();
        var snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("{}"));
        storage.FailAll(StorageOperation.WriteSnapshot, new UnauthorizedAccessException("readonly"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await storage.WriteSnapshotAsync("a.json", snapshot).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await storage.WriteSnapshotAsync("b.json", snapshot).ConfigureAwait(false)).ConfigureAwait(false);

        storage.ClearFaults();

        await storage.WriteSnapshotAsync("a.json", snapshot).ConfigureAwait(false);
        Assert.That(storage.Count, Is.EqualTo(1));
    }

    /// <summary>
    ///     Verifies custom <see cref="InMemoryStorage.FaultInjector" /> predicates can inspect <see cref="StorageFaultContext" />.
    /// </summary>
    [Test]
    public async Task FaultInjector_Should_AllowCustomConditionalFailure()
    {
        var storage = new InMemoryStorage(CreateSerializer())
        {
            FaultInjector = context => context is { Operation: StorageOperation.Read, IsAsync: true }
                ? new InvalidOperationException($"blocked:{context.Key}")
                : null,
        };

        storage.SeedText("k", "42");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.ReadAsync<int>("k")).ConfigureAwait(false);
        Assert.That(ex?.Message, Is.EqualTo("blocked:k"));
    }

    /// <summary>
    ///     Verifies raw byte/text seeding and inspection bypass fault rules and do not pollute operation telemetry.
    /// </summary>
    [Test]
    public void SeedAndInspectRawBytes_Should_BypassFaultsAndOperationLog()
    {
        var storage = new InMemoryStorage();
        storage.FailAll(StorageOperation.WriteSnapshot, new IOException("blocked"));
        storage.FailAll(StorageOperation.ReadSnapshot, new IOException("blocked"));

        storage.SeedText("corrupt.json", "{broken");

        Assert.Multiple(() =>
        {
            Assert.That(storage.TryGetText("corrupt.json"), Is.EqualTo("{broken"));
            Assert.That(storage.TryGetRawBytes("corrupt.json"), Is.EqualTo(Encoding.UTF8.GetBytes("{broken")));
            Assert.That(storage.TryGetText("missing.json"), Is.Null);
            Assert.That(storage.TryGetRawBytes("missing.json"), Is.Null);
            Assert.That(storage.Operations, Is.Empty);
        });
    }

    /// <summary>
    ///     Verifies <see cref="InMemoryStorage.Clear" />, <see cref="InMemoryStorage.ClearOperations" />, and
    ///     <see cref="InMemoryStorage.Reset" /> have distinct, predictable scopes.
    /// </summary>
    [Test]
    public async Task Reset_Should_ClearEntriesOperationsAndFaults()
    {
        var storage = new InMemoryStorage();
        storage.SeedText("a", "1");
        _ = await storage.ExistsAsync("a").ConfigureAwait(false);
        storage.FailAll(StorageOperation.Exists, new IOException("fail"));

        storage.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(storage.Count, Is.Zero);
            Assert.That(storage.Operations, Has.Count.EqualTo(1));
        });

        storage.ClearOperations();
        Assert.That(storage.Operations, Is.Empty);
        await Assert.ThrowsAsync<IOException>(() => storage.ExistsAsync("a")).ConfigureAwait(false);

        storage.Reset();
        var existsAfterReset = await storage.ExistsAsync("a").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(existsAfterReset, Is.False);
            Assert.That(storage.Operations, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    ///     Verifies cancelled tokens abort storage operations with <see cref="OperationCanceledException" />.
    /// </summary>
    [Test]
    public async Task CancelledToken_Should_ThrowOperationCanceledExceptionBeforeStorageWork()
    {
        var storage = new InMemoryStorage();
        var snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("{}"));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await storage.ReadSnapshotAsync("a", cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await storage.WriteSnapshotAsync("a", snapshot, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await storage.TryCreateSnapshotAsync("a", snapshot, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.That(storage.Operations, Is.Empty);
    }
}
