// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DodgeTheCreeps.Advanced.Gameplay;
using DodgeTheCreeps.Advanced.Progress;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Data;
using Godot;

namespace DodgeTheCreeps.Advanced;

/// <summary>Checks exact board persistence and future RNG continuation in native and freshly restarted processes.</summary>
public partial class GameApplication
{
    /// <summary>Uses the existing isolated smoke namespace; no normal player save or settings are touched.</summary>
    private async Task RunPersistenceSmokeAsync(bool continuation)
    {
        using var paused = _pause.PauseScope("Complete-board persistence acceptance");
        foreach (var action in new[] { "dodge_left", "dodge_right", "dodge_up", "dodge_down" })
            Input.ActionRelease(action);
        if (continuation)
        {
            var expected = await _storage.ReadAsync<DodgeProgress>(_dataRoot + "/persistence-expected.json", _lifetime.Token).ConfigureAwait(true);
            await StartGameAsync(restore: true).ConfigureAwait(true);
            Require(CurrentWorld is { IsRunning: true }, "Fresh-process continue did not create a live board.");
            RequireSameProgress(expected, CurrentWorld!.CaptureProgress(), "Fresh-process board");
            CheckFutureSpawnContinuation(expected);
        }
        else
        {
            await StartGameAsync(restore: false).ConfigureAwait(true);
            var expected = CreatePersistenceFixture(CurrentWorld!.CaptureProgress());
            CurrentWorld.RestoreProgress(expected);
            Require(CurrentWorld.EnemyCount >= 2, "The persistence fixture must contain a nonempty enemy board.");
            RequireSameProgress(expected, CurrentWorld.CaptureProgress(), "Prepared board");
            await SaveGameAsync().ConfigureAwait(true);
            var saved = await Saves.LoadAsync(1, _lifetime.Token).ConfigureAwait(true);
            RequireSameProgress(expected, saved, "Persisted file");
            CurrentWorld.StartRun(seed: 77);
            Require(CurrentWorld.EnemyCount == 0, "A new run did not clear the old board.");
            CurrentWorld.RestoreProgress(saved);
            RequireSameProgress(expected, CurrentWorld.CaptureProgress(), "Restored board");
            CheckInvalidSnapshotsLeaveBoardIntact(expected);
            CheckFutureSpawnContinuation(expected);
            await CheckDocumentMigrationsAsync().ConfigureAwait(true);
            await CheckMissingEnemyRecoveryAsync(expected).ConfigureAwait(true);
            CurrentWorld.RestoreProgress(expected);
            await SaveGameAsync().ConfigureAwait(true);
            await _storage.WriteAsync(_dataRoot + "/persistence-expected.json", expected, _lifetime.Token).ConfigureAwait(true);
            GD.Print("DODGE_PERSISTENCE_NEXT " + _smokeId);
        }
        GD.Print("DODGE_PERSISTENCE_RESULT PASS " + (continuation ? "continue" : "seed"));
        FinishSmoke(passed: true);
    }

    /// <summary>Produces a deterministic nonempty board with fractional timing and already-consumed random draws.</summary>
    private static DodgeProgress CreatePersistenceFixture(DodgeProgress template)
    {
        using var random = new RandomNumberGenerator { Seed = 0x5A9ED };
        _ = random.Randi();
        _ = random.Randf();
        template.Score = 37;
        template.X = 140;
        template.Y = 500;
        template.PlayerFacing = 7;
        template.ScoreElapsed = 0.375;
        template.SpawnRemaining = 0.1;
        template.GraceRemaining = 0.75;
        template.RandomSeed = random.Seed;
        template.RandomState = random.State;
        template.Enemies =
        [
            new EnemySnapshot
            {
                EnemyId = "base:walker", X = 60, Y = 130, VelocityX = 80, VelocityY = 45,
                Appearance = 0, AnimationFrame = 1, AnimationProgress = 0.25f,
            },
            new EnemySnapshot
            {
                EnemyId = "base:swimmer", X = 400, Y = 210, VelocityX = -95, VelocityY = 30,
                Appearance = 1, AnimationFrame = 0, AnimationProgress = 0.75f,
            },
        ];
        return template;
    }

    /// <summary>The next spawn after restoring consumes exactly the same random sequence and timers.</summary>
    private void CheckFutureSpawnContinuation(DodgeProgress snapshot)
    {
        CurrentWorld!.RestoreProgress(snapshot);
        CurrentWorld._PhysicsProcess(0.125);
        var expected = CurrentWorld.CaptureProgress();
        Require(expected.Enemies.Count == snapshot.Enemies.Count + 1, "The RNG regression did not cross a spawn boundary.");
        CurrentWorld.RestoreProgress(snapshot);
        CurrentWorld._PhysicsProcess(0.125);
        RequireSameProgress(expected, CurrentWorld.CaptureProgress(), "Future spawn continuation");
        CurrentWorld.RestoreProgress(snapshot);
    }

    /// <summary>Rejects malformed DTOs and unresolved definitions before replacing any current native enemy.</summary>
    private void CheckInvalidSnapshotsLeaveBoardIntact(DodgeProgress snapshot)
    {
        foreach (var mutate in new Action<DodgeProgress>[]
        {
            static value => value.Score = -1,
            static value => value.PlayerFacing = 8,
            static value => value.RandomState = null,
            static value => value.Enemies[0].X = float.NaN,
            static value => value.Enemies[1].EnemyId = "base:missing-enemy",
            static value => value.Enemies = [.. Enumerable.Repeat(value.Enemies[0], DodgeProgress.MaxSavedEnemies + 1)],
        })
        {
            var invalid = CloneProgress(snapshot);
            mutate(invalid);
            var rejected = false;
            try
            {
                CurrentWorld!.RestoreProgress(invalid);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or System.Collections.Generic.KeyNotFoundException)
            {
                rejected = true;
            }
            Require(rejected, "Invalid complete-board state was accepted.");
            RequireSameProgress(snapshot, CurrentWorld!.CaptureProgress(), "Board after rejected restore");
        }
    }

    /// <summary>Proves schema conversion precedes current DTO creation and that downgrade remains an explicit byte-backed commit.</summary>
    private async Task CheckDocumentMigrationsAsync()
    {
        const int slot = 88;
        var key = _dataRoot + "/saves/slot_88/save.json";
        var codec = DodgeAdvancedJsonContext.CreateCodec();
        var sparse = new SaveDocument
        {
            GameId = "dodge-the-creeps-advanced",
            Content = ActiveContent.Catalog.Snapshot,
            Game = new SaveDataBlock
            {
                Version = 1,
                Data = new System.Text.Json.Nodes.JsonObject
                {
                    ["Score"] = 21,
                    ["X"] = 140,
                    ["Y"] = 500,
                    [nameof(DodgeProgress.ArenaId)] = "base:yard",
                },
            },
        };
        await _storage.WriteSnapshotAsync(key, codec.Encode(sparse), _lifetime.Token).ConfigureAwait(true);
        var original = await _storage.ReadSnapshotAsync(key, _lifetime.Token).ConfigureAwait(true);
        var prepared = await Saves.PrepareLoadAsync(slot, _lifetime.Token).ConfigureAwait(true);
        Require(prepared.RequiresCommit && prepared.Data.Enemies.Count == 0 && prepared.Data.Score == 21 &&
            prepared.Data.RandomState is not null, "Sparse document did not migrate before DTO validation.");
        Require(string.Equals((await _storage.ReadSnapshotAsync(key, cancellationToken: global::System.Threading.CancellationToken.None).ConfigureAwait(true)).Fingerprint, original.Fingerprint, StringComparison.Ordinal),
            "Preparing an upgrade rewrote the source.");
        var committed = await Saves.CommitPreparedAsync(slot, prepared, _lifetime.Token).ConfigureAwait(true);
        var backup = await _storage.ReadSnapshotAsync(_dataRoot + "/saves/slot_88/" + committed.BackupKey, cancellationToken: global::System.Threading.CancellationToken.None).ConfigureAwait(true);
        Require(string.Equals(backup.Fingerprint, original.Fingerprint, StringComparison.Ordinal), "Upgrade backup changed original bytes.");

        var future = prepared.Document;
        future.Game.Version = 3;
        future.Game.Data["Position"] = new System.Text.Json.Nodes.JsonObject { ["X"] = 140, ["Y"] = 500 };
        future.Game.Data["X"] = "incompatible with the current float DTO";
        future.Game.Data.Remove("Y");
        future.Game.Data["FutureMode"] = true;
        await _storage.WriteSnapshotAsync(key, codec.Encode(future), _lifetime.Token).ConfigureAwait(true);
        var newer = await _storage.ReadSnapshotAsync(key, cancellationToken: global::System.Threading.CancellationToken.None).ConfigureAwait(true);
        var downgrade = await Saves.PrepareLoadAsync(slot, _lifetime.Token).ConfigureAwait(true);
        Require(downgrade.RequiresConfirmation && downgrade.Data.X == 140 && downgrade.Data.Y == 500,
            "A future document could not be downgraded before current DTO deserialization.");
        Require(string.Equals((await _storage.ReadSnapshotAsync(key, cancellationToken: global::System.Threading.CancellationToken.None).ConfigureAwait(true)).Fingerprint, newer.Fingerprint, StringComparison.Ordinal),
            "Preparing or cancelling a downgrade changed the source.");
        await Saves.CommitPreparedAsync(slot, downgrade, _lifetime.Token).ConfigureAwait(true);
        Require((await Saves.LoadAsync(slot, cancellationToken: global::System.Threading.CancellationToken.None).ConfigureAwait(true)).Score == 21, "Committed downgrade was not ordinarily loadable.");
    }

    /// <summary>Game-owned recovery removes only unavailable enemy definitions and retains valid board values.</summary>
    private async Task CheckMissingEnemyRecoveryAsync(DodgeProgress expected)
    {
        const int slot = 89;
        var missing = CloneProgress(expected);
        missing.Enemies.Add(new EnemySnapshot
        {
            EnemyId = "removed:creep",
            X = 100,
            Y = 110,
            VelocityX = 25,
            VelocityY = 10,
            Appearance = 0,
        });
        var key = _dataRoot + "/saves/slot_89/save.json";
        var codec = DodgeAdvancedJsonContext.CreateCodec();
        var document = new SaveDocument
        {
            GameId = "dodge-the-creeps-advanced",
            Game = new SaveDataBlock { Version = 2, Data = JsonSaveDocumentCodec.SerializeData(missing, DodgeAdvancedJsonContext.Default.DodgeProgress) },
            Content = new ContentSnapshot([.. ActiveContent.Catalog.Snapshot.Packs, new ContentPackStamp("removed", "1.0.0", "previously-installed-mod")]),
        };
        await _storage.WriteSnapshotAsync(key, codec.Encode(document), _lifetime.Token).ConfigureAwait(true);
        var original = await _storage.ReadSnapshotAsync(key, _lifetime.Token).ConfigureAwait(true);
        var prepared = await Saves.PrepareLoadAsync(slot, _lifetime.Token).ConfigureAwait(true);
        Require(prepared.RequiresConfirmation && prepared.Issues.Any(static issue => issue.Kind == DodgeSaveStore.ContentSaveIssueKind.MissingContent),
            "A removed enemy mod did not require explicit confirmation.");
        CheckRecoveryLocalization(prepared);
        var repaired = await Saves.CommitPreparedAsync(slot, prepared, _lifetime.Token).ConfigureAwait(true);
        RequireSameProgress(expected, repaired.Data, "Missing-enemy recovery");
        var backup = await _storage.ReadSnapshotAsync(_dataRoot + "/saves/slot_89/" + repaired.BackupKey, _lifetime.Token).ConfigureAwait(true);
        Require(string.Equals(original.Fingerprint, backup.Fingerprint, StringComparison.Ordinal), "Enemy recovery backup changed original bytes.");
    }

    /// <summary>Exercises the real recovery formatter rather than separately constructing translated test text.</summary>
    private void CheckRecoveryLocalization(DodgeSaveStore.PreparedSave prepared)
    {
        var previous = Text.CurrentLanguage;
        try
        {
            Text.SetLanguage("zh-CN");
            var expected = Text.Get("issue_missing_pack", ("id", "removed"), ("version", "1.0.0"));
            Require(_saveService.FormatPreparedSave(prepared).Contains(expected, StringComparison.Ordinal),
                "The actual recovery formatter lost localized package/version diagnostics.");
        }
        finally { Text.SetLanguage(previous); }
    }

    /// <summary>Clones only serialized values so invalid-state checks never modify the expected snapshot.</summary>
    private static DodgeProgress CloneProgress(DodgeProgress progress)
    {
        var serializer = DodgeAdvancedJsonContext.CreateSerializer();
        return serializer.Deserialize<DodgeProgress>(serializer.Serialize(progress));
    }

    /// <summary>Compares all gameplay-affecting fields and enemy presentation, excluding only wall-clock metadata.</summary>
    private static void RequireSameProgress(DodgeProgress expected, DodgeProgress actual, string subject)
    {
        Require(expected.Score == actual.Score && expected.X == actual.X && expected.Y == actual.Y &&
            string.Equals(expected.ArenaId, actual.ArenaId, StringComparison.Ordinal) && expected.PlayerFacing == actual.PlayerFacing &&
            expected.ScoreElapsed == actual.ScoreElapsed && expected.SpawnRemaining == actual.SpawnRemaining &&
            expected.GraceRemaining == actual.GraceRemaining && expected.RandomSeed == actual.RandomSeed &&
            expected.RandomState == actual.RandomState && expected.Enemies.Count == actual.Enemies.Count,
            subject + " did not preserve score, pose, timers, RNG and enemy count.");
        for (var index = 0; index < expected.Enemies.Count; index++)
        {
            var left = expected.Enemies[index];
            var right = actual.Enemies[index];
            Require(string.Equals(left.EnemyId, right.EnemyId, StringComparison.Ordinal) && left.X == right.X && left.Y == right.Y &&
                left.VelocityX == right.VelocityX && left.VelocityY == right.VelocityY && left.Appearance == right.Appearance &&
                left.AnimationFrame == right.AnimationFrame && Math.Abs(left.AnimationProgress - right.AnimationProgress) < 0.00001f,
                subject + " changed enemy " + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
        }
    }
}
