// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Threading;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;

namespace GFramework.Game.Tests.Data;

/// <summary>Checks standalone settings repository cancellation without abandoning accepted persistence work.</summary>
[TestFixture]
[Category("Unit")]
public sealed class StandaloneRepositoryCancellationTests
{
    /// <summary>A canceled settings mutation waiting behind a write cannot become the committed cache.</summary>
    [Test]
    public async Task UnifiedSettings_WhenCanceledWaitingForCommit_DoesNotMutateCache()
    {
        var entered = NewCompletion();
        var release = NewCompletion();
        var storage = new Mock<IStorage>(MockBehavior.Strict);
        storage.Setup(value => value.ReadSnapshotAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException());
        storage.Setup(value => value.WriteSnapshotAsync(It.IsAny<string>(), It.IsAny<StorageSnapshot>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                entered.TrySetResult();
                return release.Task;
            });

        using var repository = new UnifiedSettingsDataRepository(
            storage.Object,
            GameTestsJsonContext.CreateSerializer(),
            new DataRepositoryOptions { AutoBackup = false, EnableEvents = false });

        var location = new TestDataLocation("audio");
        var first = repository.SaveAsync(location, new TestSimpleData { Value = 7 });
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        using var cancellation = new CancellationTokenSource();
        var second = repository.SaveAsync(location, new TestSimpleData { Value = 9 }, cancellation.Token);
        await cancellation.CancelAsync().ConfigureAwait(false);
        await Assert.CatchAsync<OperationCanceledException>(() => second).ConfigureAwait(false);

        release.TrySetResult();
        await first.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);

        var loaded = await repository.LoadAsync<TestSimpleData>(location, CancellationToken.None).ConfigureAwait(false);
        Assert.That(loaded.Value, Is.EqualTo(7));
        storage.Verify(
            value => value.WriteSnapshotAsync(It.IsAny<string>(), It.IsAny<StorageSnapshot>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>Null dependencies fail during composition rather than on an unrelated later operation.</summary>
    [Test]
    public void Constructors_RejectMissingDependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new UnifiedSettingsDataRepository(null!, GameTestsJsonContext.CreateSerializer()));
        Assert.Throws<ArgumentNullException>(() => new UnifiedSettingsDataRepository(Mock.Of<IStorage>(), (IRuntimeTypeSerializer)null!));
    }

    private static TaskCompletionSource NewCompletion() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
