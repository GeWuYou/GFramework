// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Data.Events;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Tests.Data;

/// <summary>Checks observation isolation for <see cref="UnifiedSettingsDataRepository" /> without hiding durable-write failures.</summary>
[TestFixture]
[Category("Contract")]
public sealed class RepositoryNotificationBoundaryTests
{
    /// <summary>Completed writes and reads survive observer failures and deliver later direct notifications.</summary>
    [Test]
    public async Task CompletedWritesAndReadsSurvivePublisherFailures()
    {
        var root = Path.Combine(Path.GetTempPath(), "gframework-notification-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var serializer = GameTestsJsonContext.CreateSerializer();
            using var storage = new FileStorage(root, serializer, ".json");
            var events = new List<object>();
            Action<object> publisher = _ => throw new InvalidOperationException("observer");
            publisher += events.Add;
            var options = new DataRepositoryOptions { AutoBackup = true };
            using var repository = new UnifiedSettingsDataRepository(
                storage,
                serializer,
                options,
                publishEvent: publisher,
                observerLogger: NullLogger.Instance);
            var first = Mock.Of<IDataLocation>(location => location.Key == "number");
            var second = Mock.Of<IDataLocation>(location => location.Key == "text");
            await repository.SaveAsync(first, new NumberData { Value = 1 }).ConfigureAwait(false);
            await repository.SaveAllAsync([(first, new NumberData { Value = 2 }), (second, new TextData { Value = "two" })]).ConfigureAwait(false);
            Assert.That((await repository.LoadAsync<NumberData>(first).ConfigureAwait(false)).Value, Is.EqualTo(2));
            Assert.That((await repository.LoadAsync<TextData>(second).ConfigureAwait(false)).Value, Is.EqualTo("two"));
            await repository.DeleteAsync(second).ConfigureAwait(false);
            Assert.That(await repository.ExistsAsync(second).ConfigureAwait(false), Is.False);
            Assert.That(events.OfType<DataSavedEvent<NumberData>>().Count(), Is.EqualTo(1));
            Assert.That(events.OfType<DataBatchSavedEvent>().Count(), Is.EqualTo(1));
            Assert.That(events.OfType<DataDeletedEvent>().Count(), Is.EqualTo(1));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A concrete numeric persistence type.</summary>
    public sealed class NumberData : IData
    {
        /// <summary>The serialized value.</summary>
        public int Value
        {
            get; set;
        }
    }

    /// <summary>A distinct concrete text persistence type.</summary>
    public sealed class TextData : IData
    {
        /// <summary>The serialized value.</summary>
        public string Value { get; set; } = string.Empty;
    }
}
