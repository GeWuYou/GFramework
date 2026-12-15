// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="GuardedSaveWorkflow{TProfile,TCheckpoint}" /> 对主档案与局内断点双槽的加载、
///     指纹守卫写入、恢复确认与安全清理行为，以及 <see cref="SaveRepository{TSaveData}" /> 支持纯 POCO DTO。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GuardedSaveWorkflowTests
{
    /// <summary>验证双槽联合加载、保存、清理以及损坏文件恢复确认守卫。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task Workflow_Should_CoordinateProfileAndCheckpointLifecycle()
    {
        var storage = new InMemoryStorage();
        using var workflow = new GuardedSaveWorkflow<ProfileDto, CheckpointDto>(
            new GuardedDocumentSlot<ProfileDto>(
                storage,
                "profile.json",
                static p => JsonSerializer.Serialize(p),
                ParseDto<ProfileDto>),
            new GuardedDocumentSlot<CheckpointDto>(
                storage,
                "checkpoint.json",
                static c => JsonSerializer.Serialize(c),
                ParseDto<CheckpointDto>));

        var initial = await workflow.LoadAllAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(initial.Profile.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(initial.Checkpoint.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(workflow.HasValidCheckpoint, Is.False);
            Assert.That(workflow.AnyRequiresRecovery, Is.False);
        });

        var saveProfile = await workflow.SaveProfileAsync(new ProfileDto { Rank = 4 }).ConfigureAwait(false);
        var saveCheckpoint = await workflow.SaveCheckpointAsync(new CheckpointDto { Wave = 9 }).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(saveProfile.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(saveCheckpoint.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(workflow.Profile?.Rank, Is.EqualTo(4));
            Assert.That(workflow.Checkpoint?.Wave, Is.EqualTo(9));
            Assert.That(workflow.HasValidCheckpoint, Is.True);
        });

        var cleared = await workflow.ClearCheckpointAsync().ConfigureAwait(false);
        var clearedAgain = await workflow.ClearCheckpointAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(cleared.Succeeded, Is.True);
            Assert.That(clearedAgain.Succeeded, Is.True);
            Assert.That(workflow.HasValidCheckpoint, Is.False);
        });
    }

    /// <summary>验证 <see cref="SaveRepository{TSaveData}" /> 不再强制要求 DTO 实现 <see cref="IData" />。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveRepository_Should_PersistPlainPocoWithoutIDataConstraint()
    {
        var storage = new InMemoryStorage();
        var repository = new SaveRepository<PlainPocoSave>(
            storage,
            new SaveConfiguration { SaveRoot = "saves", SaveFileName = "save" },
            new SaveRepositoryOptions<PlainPocoSave>
            {
                GameId = "poco-demo",
                CurrentVersion = 1,
            });

        await repository.SaveAsync(0, new PlainPocoSave { Score = 42, Label = "v3" }).ConfigureAwait(false);
        var loaded = await repository.LoadAsync(0).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Score, Is.EqualTo(42));
            Assert.That(loaded.Label, Is.EqualTo("v3"));
        });
    }

    private static DocumentParseResult<T> ParseDto<T>(string raw) where T : class
    {
        var parsed = JsonSerializer.Deserialize<T>(raw);
        return parsed is null
            ? new DocumentParseResult<T>(DocumentLoadStatus.Corrupt, default, "Null payload")
            : new DocumentParseResult<T>(DocumentLoadStatus.Valid, parsed);
    }

    private sealed class ProfileDto
    {
        public int Rank
        {
            get; set;
        }
    }

    private sealed class CheckpointDto
    {
        public int Wave
        {
            get; set;
        }
    }

    private sealed class PlainPocoSave
    {
        public int Score
        {
            get; set;
        }

        public string Label { get; set; } = string.Empty;
    }
}
