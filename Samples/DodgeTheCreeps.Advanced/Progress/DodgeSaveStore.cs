// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;
using GFramework.Game.Data;

namespace DodgeTheCreeps.Advanced.Progress;

/// <summary>
///     示例本地多槽存档协调器：直接构建于全异步 <see cref="IStorage" />、零反射
///     <see cref="JsonSaveDocumentCodec" /> 与 <see cref="SaveMigrationGraph" /> 之上。
/// </summary>
internal sealed class DodgeSaveStore(IStorage storage, string saveRoot, DodgeSaveStore.SaveOptions options)
{
    private readonly JsonSaveDocumentCodec _codec = DodgeAdvancedJsonContext.CreateCodec();

    /// <summary>示例本地内容存档差异类型。</summary>
    internal enum ContentSaveIssueKind
    {
        MissingPack,
        IncompatiblePack,
        MissingContent,
        AdditionalPack,
        LoadOrderChanged,
        MissingMetadata,
    }

    /// <summary>示例本地内容存档差异诊断项。</summary>
    internal sealed record ContentSaveIssue(
        ContentSaveIssueKind Kind,
        string Detail,
        string? PackId = null,
        ContentReference? Reference = null);

    /// <summary>示例本地单局 Mod 状态容器，在禁用 Mod 时保留其不透明存档块。</summary>
    internal sealed class ModSaveSession
    {
        private readonly Dictionary<string, SaveDataBlock> _blocks;

        internal ModSaveSession(IDictionary<string, SaveDataBlock>? blocks = null)
        {
            _blocks = new Dictionary<string, SaveDataBlock>(StringComparer.Ordinal);
            if (blocks is null)
            {
                return;
            }

            foreach (var pair in blocks)
            {
                _blocks[pair.Key] = pair.Value.Clone();
            }
        }

        internal ModSaveScope ForMod(string modId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(modId);
            return new ModSaveScope(this, modId);
        }

        internal JsonObject? ReadBlock(string modId) =>
            _blocks.TryGetValue(modId, out var block) ? (JsonObject?)block.Data.DeepClone() : null;

        internal void WriteBlock(string modId, JsonObject data)
        {
            _blocks[modId] = new SaveDataBlock
            {
                Version = 1,
                Data = (JsonObject)data.DeepClone(),
            };
        }

        internal Dictionary<string, SaveDataBlock> ExportBlocks()
        {
            var copy = new Dictionary<string, SaveDataBlock>(_blocks.Count, StringComparer.Ordinal);
            foreach (var pair in _blocks)
            {
                copy[pair.Key] = pair.Value.Clone();
            }

            return copy;
        }
    }

    /// <summary>绑定到单个 Mod 标识的示例存档视图。</summary>
    internal sealed class ModSaveScope(ModSaveSession session, string modId)
    {
        internal JsonObject? ReadObject() => session.ReadBlock(modId);

        internal void Write(JsonObject data) => session.WriteBlock(modId, data);
    }

    /// <summary>示例存档准备结果：在未触碰磁盘原文件前完成迁移与内容恢复预演。</summary>
    internal sealed class PreparedSave
    {
        internal required DodgeProgress Data
        {
            get; init;
        }
        internal required SaveDocument Document
        {
            get; init;
        }
        internal required ModSaveSession ModState
        {
            get; init;
        }
        internal required ContentSnapshot? SavedContent
        {
            get; init;
        }
        internal required StorageSnapshot OriginalSnapshot
        {
            get; init;
        }
        internal required IReadOnlyList<SaveMigrationStep> MigrationPath
        {
            get; init;
        }
        internal required IReadOnlyList<ContentSaveIssue> Issues
        {
            get; init;
        }
        internal required bool RequiresCommit
        {
            get; init;
        }
        internal required bool RequiresConfirmation
        {
            get; init;
        }
    }

    /// <summary>示例存档提交结果。</summary>
    internal sealed record SaveCommitResult(DodgeProgress Data, string BackupKey);

    /// <summary>示例存档策略选项。</summary>
    internal sealed class SaveOptions
    {
        internal required string GameId
        {
            get; init;
        }
        internal required int CurrentVersion
        {
            get; init;
        }
        internal required SaveMigrationGraph Migrations
        {
            get; init;
        }
        internal required Action<DodgeProgress> Validate
        {
            get; init;
        }
        internal required Func<ContentCatalog> CurrentCatalog
        {
            get; init;
        }
        internal required Func<SaveDocument, IEnumerable<ContentReference>> EnumerateReferences
        {
            get; init;
        }
        internal required Func<SaveDocument, IReadOnlyList<ContentSaveIssue>, CancellationToken, Task<SaveDocument>> RecoverAsync
        {
            get; init;
        }
    }

    internal static ModSaveSession CreateModState() => new();

    internal Task<bool> ExistsAsync(int slot, CancellationToken cancellationToken = default) =>
        storage.ExistsAsync(SlotKey(slot), cancellationToken);

    internal Task DeleteAsync(int slot, CancellationToken cancellationToken = default) =>
        storage.DeleteAsync(SlotKey(slot), cancellationToken);

    internal async Task SaveDocumentAsync(
        int slot,
        DodgeProgress data,
        ModSaveSession modState,
        CancellationToken cancellationToken = default)
    {
        options.Validate(data);
        var document = new SaveDocument
        {
            GameId = options.GameId,
            Content = options.CurrentCatalog().Snapshot,
            Game = new SaveDataBlock
            {
                Version = options.CurrentVersion,
                Data = JsonSaveDocumentCodec.SerializeData(data, DodgeAdvancedJsonContext.Default.DodgeProgress),
            },
            Mods = modState.ExportBlocks(),
        };
        await storage.WriteSnapshotAsync(SlotKey(slot), _codec.Encode(document), cancellationToken).ConfigureAwait(false);
    }

    internal async Task<DodgeProgress> LoadAsync(int slot, CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareLoadAsync(slot, cancellationToken).ConfigureAwait(false);
        if (prepared.RequiresConfirmation)
        {
            throw new InvalidOperationException("Save slot requires explicit recovery confirmation before loading.");
        }

        if (prepared.RequiresCommit)
        {
            _ = await CommitPreparedAsync(slot, prepared, cancellationToken).ConfigureAwait(false);
        }

        return prepared.Data;
    }

    internal async Task<PreparedSave> PrepareLoadAsync(int slot, CancellationToken cancellationToken = default)
    {
        var original = await storage.ReadSnapshotAsync(SlotKey(slot), cancellationToken).ConfigureAwait(false);
        var document = _codec.Decode(original);
        if (!string.Equals(document.GameId, options.GameId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Save game id '{document.GameId}' does not match '{options.GameId}'.");
        }

        var savedContent = document.Content;
        IReadOnlyList<SaveMigrationStep> migrationPath = [];
        var requiresCommit = false;
        var requiresConfirmation = false;

        if (document.Game.Version != options.CurrentVersion)
        {
            migrationPath = options.Migrations.Plan(document.Game.Version, options.CurrentVersion);
            document.Game = await SaveMigrationGraph
                .ConvertAsync(document.Game, migrationPath, cancellationToken)
                .ConfigureAwait(false);
            requiresCommit = true;
            if (migrationPath.Any(static step => step.IsLossy || step.ToVersion < step.FromVersion))
            {
                requiresConfirmation = true;
            }
        }

        var issues = InspectContentIssues(document);
        if (issues.Count > 0)
        {
            document = await options.RecoverAsync(document, issues, cancellationToken).ConfigureAwait(false);
            requiresCommit = true;
            if (issues.Exists(static issue => issue.Kind is ContentSaveIssueKind.MissingPack
                or ContentSaveIssueKind.IncompatiblePack
                or ContentSaveIssueKind.MissingContent
                or ContentSaveIssueKind.MissingMetadata))
            {
                requiresConfirmation = true;
            }
        }

        var data = JsonSaveDocumentCodec.DeserializeData(document.Game.Data, DodgeAdvancedJsonContext.Default.DodgeProgress);
        options.Validate(data);

        return new PreparedSave
        {
            Data = data,
            Document = document,
            ModState = new ModSaveSession(document.Mods),
            SavedContent = savedContent,
            OriginalSnapshot = original,
            MigrationPath = migrationPath,
            Issues = issues,
            RequiresCommit = requiresCommit,
            RequiresConfirmation = requiresConfirmation,
        };
    }

    internal async Task<SaveCommitResult> CommitPreparedAsync(
        int slot,
        PreparedSave prepared,
        CancellationToken cancellationToken = default)
    {
        var key = SlotKey(slot);
        var current = await storage.ReadSnapshotAsync(key, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(current.Fingerprint, prepared.OriginalSnapshot.Fingerprint, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The save slot changed while preparing recovery.");
        }

        var backupRelative = "backups/recovery-" + Guid.NewGuid().ToString("N") + ".json";
        await storage.WriteSnapshotAsync(SlotDir(slot) + "/" + backupRelative, prepared.OriginalSnapshot, cancellationToken)
            .ConfigureAwait(false);

        prepared.Document.Content = options.CurrentCatalog().Snapshot;
        await storage.WriteSnapshotAsync(key, _codec.Encode(prepared.Document), cancellationToken).ConfigureAwait(false);
        return new SaveCommitResult(prepared.Data, backupRelative);
    }

    internal async Task<string?> RestoreBackupAsync(
        int slot,
        string backupRelativeKey,
        CancellationToken cancellationToken = default)
    {
        var slotKey = SlotKey(slot);
        var backupBytes = await storage.ReadSnapshotAsync(SlotDir(slot) + "/" + backupRelativeKey, cancellationToken)
            .ConfigureAwait(false);
        string? preRestoreRelative = null;
        if (await storage.ExistsAsync(slotKey, cancellationToken).ConfigureAwait(false))
        {
            var existing = await storage.ReadSnapshotAsync(slotKey, cancellationToken).ConfigureAwait(false);
            preRestoreRelative = "backups/pre-restore-" + Guid.NewGuid().ToString("N") + ".json";
            await storage.WriteSnapshotAsync(SlotDir(slot) + "/" + preRestoreRelative, existing, cancellationToken)
                .ConfigureAwait(false);
        }

        await storage.WriteSnapshotAsync(slotKey, backupBytes, cancellationToken).ConfigureAwait(false);
        return preRestoreRelative;
    }

    private List<ContentSaveIssue> InspectContentIssues(SaveDocument document)
    {
        var issues = new List<ContentSaveIssue>();
        var catalog = options.CurrentCatalog();
        if (document.Content is null)
        {
            issues.Add(new ContentSaveIssue(ContentSaveIssueKind.MissingMetadata, "Save lacks content metadata."));
        }
        else
        {
            InspectPackDifferences(document.Content, catalog.Snapshot, issues);
        }

        foreach (var reference in options.EnumerateReferences(document))
        {
            if (!catalog.Contains(reference))
            {
                issues.Add(new ContentSaveIssue(
                    ContentSaveIssueKind.MissingContent,
                    $"Missing content '{reference.TableName}/{reference.Id}'.",
                    Reference: reference));
            }
        }

        return issues;
    }

    private static void InspectPackDifferences(
        ContentSnapshot savedContent,
        ContentSnapshot activeSnapshot,
        List<ContentSaveIssue> issues)
    {
        var currentById = activeSnapshot.Packs.ToDictionary(static p => p.Id, StringComparer.Ordinal);
        var savedById = savedContent.Packs.ToDictionary(static p => p.Id, StringComparer.Ordinal);

        foreach (var savedPack in savedContent.Packs)
        {
            if (!currentById.TryGetValue(savedPack.Id, out var activePack))
            {
                issues.Add(new ContentSaveIssue(ContentSaveIssueKind.MissingPack, $"Missing pack '{savedPack.Id}'.", PackId: savedPack.Id));
            }
            else if (!string.Equals(activePack.Version, savedPack.Version, StringComparison.Ordinal))
            {
                issues.Add(new ContentSaveIssue(
                    ContentSaveIssueKind.IncompatiblePack,
                    $"Pack '{savedPack.Id}' version changed from '{savedPack.Version}' to '{activePack.Version}'.",
                    PackId: savedPack.Id));
            }
        }

        foreach (var activePack in activeSnapshot.Packs)
        {
            if (!savedById.ContainsKey(activePack.Id))
            {
                issues.Add(new ContentSaveIssue(ContentSaveIssueKind.AdditionalPack, $"Added pack '{activePack.Id}'.", PackId: activePack.Id));
            }
        }

        var savedCommon = savedContent.Packs.Where(p => currentById.ContainsKey(p.Id)).Select(static p => p.Id).ToArray();
        var activeCommon = activeSnapshot.Packs.Where(p => savedById.ContainsKey(p.Id)).Select(static p => p.Id).ToArray();
        if (!savedCommon.SequenceEqual(activeCommon, StringComparer.Ordinal))
        {
            issues.Add(new ContentSaveIssue(ContentSaveIssueKind.LoadOrderChanged, "Content load order changed."));
        }
    }

    private string SlotDir(int slot) =>
        string.Create(CultureInfo.InvariantCulture, $"{saveRoot}/slot_{slot}");

    private string SlotKey(int slot) => SlotDir(slot) + "/save.json";
}
