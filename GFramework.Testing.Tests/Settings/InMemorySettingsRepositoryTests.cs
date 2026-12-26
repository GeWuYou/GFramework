// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Testing.Settings;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Settings;

/// <summary>
///     Unit tests verifying <see cref="InMemorySettingsRepository" /> CRUD, type registry, fault hooks, and batch atomicity.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InMemorySettingsRepositoryTests
{
    /// <summary>
    ///     Verifies load, save, exists, delete, default creation on missing key, and operation counters.
    /// </summary>
    [Test]
    public async Task LoadSaveExistsDelete_Should_RoundTripAndTrackCounts()
    {
        var repository = new InMemorySettingsRepository();
        var location = new DataLocation("audio");

        var missingExists = await repository.ExistsAsync(location).ConfigureAwait(false);
        var defaultData = await repository.LoadAsync<AudioData>(location).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(missingExists, Is.False);
            Assert.That(defaultData.Volume, Is.EqualTo(1.0f));
            Assert.That(repository.LoadCount, Is.EqualTo(1));
            Assert.That(repository.Count, Is.Zero);
        });

        var saved = new AudioData { Volume = 0.4f };
        await repository.SaveAsync(location, saved).ConfigureAwait(false);

        var loaded = await repository.LoadAsync<AudioData>(location).ConfigureAwait(false);
        var exists = await repository.ExistsAsync(location).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.True);
            Assert.That(loaded, Is.SameAs(saved));
            Assert.That(repository.Count, Is.EqualTo(1));
            Assert.That(repository.SaveCount, Is.EqualTo(1));
            Assert.That(repository.LoadCount, Is.EqualTo(2));
        });

        await repository.DeleteAsync(location).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(repository.Count, Is.Zero);
            Assert.That(repository.DeleteCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     Verifies batch save and <see cref="InMemorySettingsRepository.LoadAllAsync" /> with and without registered-type filtering.
    /// </summary>
    [Test]
    public async Task SaveAllAndLoadAll_Should_RespectTypeRegistrationFilterOption()
    {
        var repository = new InMemorySettingsRepository();
        var audioLoc = new DataLocation("audio");
        var videoLoc = new DataLocation("video");
        var audio = new AudioData { Volume = 0.8f };
        var video = new VideoData { Fullscreen = true };

        repository.RegisterDataType(audioLoc, typeof(AudioData));

        await repository.SaveAllAsync([(audioLoc, (IData)audio), (videoLoc, (IData)video)]).ConfigureAwait(false);

        var allUnfiltered = await repository.LoadAllAsync().ConfigureAwait(false);
        repository.RequireRegisteredTypesOnLoadAll = true;
        var allFiltered = await repository.LoadAllAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(repository.RegisteredTypes.ContainsKey("audio"), Is.True);
            Assert.That(repository.RegisteredTypes["audio"], Is.EqualTo(typeof(AudioData)));
            Assert.That(allUnfiltered, Has.Count.EqualTo(2));
            Assert.That(allFiltered, Has.Count.EqualTo(1));
            Assert.That(allFiltered["audio"], Is.SameAs(audio));
        });
    }

    /// <summary>
    ///     Verifies <see cref="InMemorySettingsRepository.SaveAllAsync" /> applies faults before mutating any stored key.
    /// </summary>
    [Test]
    public async Task SaveAll_WhenOneItemFaults_Should_NotPartiallyMutateRepository()
    {
        var repository = new InMemorySettingsRepository
        {
            FaultOnSave = key => string.Equals(key, "video", StringComparison.Ordinal)
                ? new IOException("video-save-failed")
                : null,
        };

        var audioLoc = new DataLocation("audio");
        var videoLoc = new DataLocation("video");

        var ex = await Assert.ThrowsAsync<IOException>(async () =>
            await repository.SaveAllAsync([(audioLoc, new AudioData()), (videoLoc, new VideoData())]).ConfigureAwait(false))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ex?.Message, Is.EqualTo("video-save-failed"));
            Assert.That(repository.Count, Is.Zero);
        });
    }

    /// <summary>
    ///     Verifies load, save, and delete fault hooks abort their respective operations.
    /// </summary>
    [Test]
    public async Task FaultHooks_Should_ThrowOnLoadSaveAndDelete()
    {
        var repository = new InMemorySettingsRepository
        {
            FaultOnLoad = key => new IOException($"load:{key}"),
            FaultOnSave = key => new IOException($"save:{key}"),
            FaultOnDelete = key => new IOException($"delete:{key}"),
        };
        var location = new DataLocation("audio");

        await Assert.ThrowsAsync<IOException>(async () =>
            await repository.LoadAsync<AudioData>(location).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(async () =>
            await repository.LoadAllAsync().ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(async () =>
            await repository.SaveAsync(location, new AudioData()).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(async () =>
            await repository.DeleteAsync(location).ConfigureAwait(false)).ConfigureAwait(false);
    }

    /// <summary>
    ///     Verifies <see cref="InMemorySettingsRepository.Seed" />, <see cref="InMemorySettingsRepository.TryGet{T}" />,
    ///     <see cref="InMemorySettingsRepository.Clear" />, and <see cref="InMemorySettingsRepository.Reset" />.
    /// </summary>
    [Test]
    public void SeedTryGetClearAndReset_Should_ManageStateWithoutCountingOperations()
    {
        var repository = new InMemorySettingsRepository();
        var location = new DataLocation("audio");
        var data = new AudioData { Volume = 0.2f };

        repository.RegisterDataType(location, typeof(AudioData));
        repository.Seed(location, data);

        Assert.Multiple(() =>
        {
            Assert.That(repository.SaveCount, Is.Zero);
            Assert.That(repository.LoadCount, Is.Zero);
            Assert.That(repository.TryGet<AudioData>(location, out var fetched), Is.True);
            Assert.That(fetched, Is.SameAs(data));
            Assert.That(repository.TryGet<VideoData>(location, out _), Is.False);
        });

        repository.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(repository.Count, Is.Zero);
            Assert.That(repository.RegisteredTypes, Has.Count.EqualTo(1));
        });

        repository.FaultOnSave = _ => new IOException("fault");
        repository.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(repository.RegisteredTypes, Is.Empty);
            Assert.That(repository.FaultOnSave, Is.Null);
            Assert.That(repository.LoadCount, Is.Zero);
            Assert.That(repository.SaveCount, Is.Zero);
            Assert.That(repository.DeleteCount, Is.Zero);
        });
    }

    /// <summary>
    ///     Verifies requesting an incompatible type for an existing key throws <see cref="InvalidCastException" />.
    /// </summary>
    [Test]
    public async Task LoadAsync_WhenStoredTypeDiffers_Should_ThrowInvalidCastException()
    {
        var repository = new InMemorySettingsRepository();
        var location = new DataLocation("shared");
        repository.Seed(location, new AudioData());

        await Assert.ThrowsAsync<InvalidCastException>(async () =>
            await repository.LoadAsync<VideoData>(location).ConfigureAwait(false)).ConfigureAwait(false);
    }

    /// <summary>
    ///     Verifies cancelled tokens and null inputs throw expected exceptions.
    /// </summary>
    [Test]
    public async Task CancellationAndInvalidArguments_Should_ThrowExpectedExceptions()
    {
        var repository = new InMemorySettingsRepository();
        var location = new DataLocation("audio");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.LoadAsync<AudioData>(location, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.SaveAsync(location, new AudioData(), cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.ExistsAsync(location, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.DeleteAsync(location, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.LoadAllAsync(cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.SaveAllAsync([], cts.Token).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => repository.Seed(null!, new AudioData()));
            Assert.Throws<ArgumentNullException>(() => repository.Seed(location, null!));
            Assert.Throws<ArgumentNullException>(() => repository.RegisterDataType(location, null!));
        });
    }

    /// <summary>
    ///     Sample audio settings DTO for repository tests.
    /// </summary>
    private sealed class AudioData : IData
    {
        /// <summary>
        ///     Gets or sets the master volume.
        /// </summary>
        public float Volume { get; set; } = 1.0f;
    }

    /// <summary>
    ///     Sample video settings DTO for repository tests.
    /// </summary>
    private sealed class VideoData : IData
    {
        /// <summary>
        ///     Gets or sets a value indicating whether fullscreen is enabled.
        /// </summary>
        public bool Fullscreen
        {
            get; set;
        }
    }
}
