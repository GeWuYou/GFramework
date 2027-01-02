// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     基于本地目录的零 Steam 依赖 <see cref="ISteamUgcClient" /> 测试与离线模拟实现。
/// </summary>
/// <remarks>
///     每个工坊条目映射到 <c>&lt;RootDirectory&gt;/&lt;PublishedFileId&gt;/</c> 子目录，支持通过
///     <see cref="SeedItem" /> 预置内容或在磁盘上直接准备条目文件夹，并在全部路径枚举与文件读取操作中严格校验路径穿越与符号链接越界。
/// </remarks>
public sealed class LoopbackDirectoryUgcClient : ISteamUgcClient
{
    private const string MetadataFileName = ".gframework-ugc-item.json";
    private const string UnavailableError = "Loopback Steam UGC client is unavailable.";

    private readonly string _rootDirectory;
    private readonly Func<bool> _availabilityProbe;
    private readonly ulong _defaultOwnerSteamId;
    private readonly Lock _sync = new();

    /// <summary>
    ///     使用指定根目录创建本地目录回环 UGC 客户端实例。
    /// </summary>
    /// <param name="rootDirectory">存放模拟工坊条目的本地根目录路径。</param>
    /// <param name="availabilityProbe">可选可用性判定委托；为 <see langword="null" /> 时默认始终可用。</param>
    /// <param name="defaultOwnerSteamId">未显式指定作者时使用的默认模拟 64 位 SteamID。</param>
    /// <exception cref="ArgumentException"><paramref name="rootDirectory" /> 为空或仅包含空白字符时抛出。</exception>
    public LoopbackDirectoryUgcClient(
        string rootDirectory,
        Func<bool>? availabilityProbe = null,
        ulong defaultOwnerSteamId = 76561199000000001UL)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new ArgumentException("Root directory must not be empty.", nameof(rootDirectory));
        }

        _rootDirectory = Path.GetFullPath(rootDirectory);
        _availabilityProbe = availabilityProbe ?? (static () => true);
        _defaultOwnerSteamId = defaultOwnerSteamId;
    }

    /// <summary>获取本地回环 UGC 根目录的绝对路径。</summary>
    public string RootDirectory => _rootDirectory;

    /// <inheritdoc />
    public bool IsAvailable => _availabilityProbe();

    /// <summary>
    ///     在本地目录中预置或更新一个模拟工坊条目及其内容文件，供自动化测试或离线开发使用。
    /// </summary>
    /// <param name="publishedFileId">非零 64 位工坊条目 ID。</param>
    /// <param name="title">条目标题。</param>
    /// <param name="description">条目描述。</param>
    /// <param name="files">可选的条目内相对路径到字节内容映射（所有路径必须严格受限于条目目录内部）。</param>
    /// <param name="tags">可选的条目标签列表。</param>
    /// <param name="subscribed">是否初始标记为已订阅（默认 <see langword="true" />）。</param>
    /// <param name="installed">是否初始标记为已安装（默认 <see langword="true" />）。</param>
    /// <param name="disabledLocally">是否初始标记为本地禁用（默认 <see langword="false" />）。</param>
    /// <param name="ownerSteamId">可选作者 64 位 SteamID；为 <see langword="null" /> 时使用默认模拟作者。</param>
    /// <returns>预置条目的本地目录绝对路径。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="publishedFileId" /> 为 0 时抛出。</exception>
    /// <exception cref="ArgumentException">任一预置文件路径非法或试图穿越条目目录时抛出。</exception>
    public string SeedItem(
        ulong publishedFileId,
        string title,
        string description = "",
        IReadOnlyDictionary<string, byte[]>? files = null,
        IReadOnlyList<string>? tags = null,
        bool subscribed = true,
        bool installed = true,
        bool disabledLocally = false,
        ulong? ownerSteamId = null)
    {
        if (publishedFileId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(publishedFileId), publishedFileId, "PublishedFileId must be non-zero.");
        }

        lock (_sync)
        {
            var itemDir = GetItemDirectoryPath(publishedFileId);
            Directory.CreateDirectory(itemDir);

            if (files is not null)
            {
                WriteSeedFiles(itemDir, files);
            }

            var now = DateTimeOffset.UtcNow;
            var metadata = new LoopbackUgcItemMetadata(
                publishedFileId,
                title ?? string.Empty,
                description ?? string.Empty,
                ownerSteamId ?? _defaultOwnerSteamId,
                tags is not null ? [.. tags] : [],
                now,
                now,
                subscribed,
                disabledLocally,
                installed);
            if (!TryWriteMetadata(itemDir, metadata))
            {
                throw new IOException("UGC metadata file path is invalid or escapes the item directory.");
            }

            return itemDir;
        }
    }

    /// <summary>
    ///     设置指定本地回环条目的本地禁用状态（用于测试 <see cref="GetSubscribedItemIds" /> 的过滤行为）。
    /// </summary>
    /// <param name="publishedFileId">目标条目 ID。</param>
    /// <param name="disabled">是否标记为本地禁用。</param>
    /// <returns>条目存在并更新成功返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool SetItemLocallyDisabled(ulong publishedFileId, bool disabled)
    {
        if (publishedFileId == 0)
        {
            return false;
        }

        lock (_sync)
        {
            if (!TryLoadOrSynthesizeMetadata(publishedFileId, out var itemDir, out var metadata))
            {
                return false;
            }

            return TryWriteMetadata(itemDir, metadata with
            {
                DisabledLocally = disabled,
                UpdatedAtUtc = DateTimeOffset.UtcNow,
            });
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled = false)
    {
        if (!IsAvailable)
        {
            return [];
        }

        lock (_sync)
        {
            if (!Directory.Exists(_rootDirectory))
            {
                return [];
            }

            var ids = new List<ulong>();
            foreach (var directory in Directory.EnumerateDirectories(_rootDirectory))
            {
                var folderName = Path.GetFileName(directory);
                if (!ulong.TryParse(folderName, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id == 0)
                {
                    continue;
                }

                if (!TryLoadOrSynthesizeMetadata(id, out _, out var metadata) || !metadata.Subscribed)
                {
                    continue;
                }

                if (!includeLocallyDisabled && metadata.DisabledLocally)
                {
                    continue;
                }

                ids.Add(id);
            }

            ids.Sort();
            return ids;
        }
    }

    /// <inheritdoc />
    public SteamUgcItemState GetItemState(ulong publishedFileId)
    {
        if (!IsAvailable || publishedFileId == 0)
        {
            return SteamUgcItemState.None;
        }

        lock (_sync)
        {
            return TryLoadOrSynthesizeMetadata(publishedFileId, out _, out var metadata)
                ? ComputeState(metadata)
                : SteamUgcItemState.None;
        }
    }

    /// <inheritdoc />
    public bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)
    {
        if (!IsAvailable || publishedFileId == 0)
        {
            installInfo = default;
            return false;
        }

        lock (_sync)
        {
            if (!TryLoadOrSynthesizeMetadata(publishedFileId, out var itemDir, out var metadata) || !metadata.Installed)
            {
                installInfo = default;
                return false;
            }

            var sizeBytes = ComputeDirectoryContentSizeBytes(itemDir);
            installInfo = new SteamUgcItemInstallInfo(
                publishedFileId,
                IsInstalled: true,
                itemDir,
                sizeBytes,
                metadata.UpdatedAtUtc ?? new DateTimeOffset(Directory.GetLastWriteTimeUtc(itemDir), TimeSpan.Zero),
                ComputeState(metadata));
            return true;
        }
    }

    /// <inheritdoc />
    public Task<SteamUgcQueryResult> QueryItemsAsync(
        IReadOnlyList<ulong> publishedFileIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(publishedFileIds);

        if (!IsAvailable)
        {
            return Task.FromResult(new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Unavailable, UnavailableError));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Cancelled, "Loopback UGC query was cancelled."));
        }

        if (publishedFileIds.Count == 0)
        {
            return Task.FromResult(new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.InvalidRequest, "PublishedFileIds must not be empty."));
        }

        lock (_sync)
        {
            return Task.FromResult(QueryItemsLocked(publishedFileIds));
        }
    }

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> SubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default)
    {
        return UpdateItemStateFlagAsync(
            publishedFileId,
            static metadata => metadata with
            {
                Subscribed = true,
                UpdatedAtUtc = DateTimeOffset.UtcNow,
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> UnsubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default)
    {
        return UpdateItemStateFlagAsync(
            publishedFileId,
            static metadata => metadata with
            {
                Subscribed = false,
                UpdatedAtUtc = DateTimeOffset.UtcNow,
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> DownloadItemAsync(
        ulong publishedFileId,
        bool highPriority = true,
        CancellationToken cancellationToken = default)
    {
        return UpdateItemStateFlagAsync(
            publishedFileId,
            static metadata => metadata with
            {
                Installed = true,
                UpdatedAtUtc = DateTimeOffset.UtcNow,
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory = null)
    {
        if (!TryGetItemInstallInfo(publishedFileId, out var installInfo) || !installInfo.IsInstalled)
        {
            return [];
        }

        var files = SteamUgcPathValidator.ListContainedFiles(installInfo.InstallDirectory, relativeSubdirectory);
        if (files.Count == 0)
        {
            return files;
        }

        var filtered = new List<string>(files.Count);
        for (var i = 0; i < files.Count; i++)
        {
            if (!string.Equals(files[i], MetadataFileName, StringComparison.Ordinal))
            {
                filtered.Add(files[i]);
            }
        }

        return filtered;
    }

    /// <inheritdoc />
    public SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)
    {
        if (!IsAvailable)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.Unavailable,
                UnavailableError);
        }

        if (publishedFileId == 0)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.InvalidRequest,
                "PublishedFileId must be non-zero.");
        }

        if (!TryGetItemInstallInfo(publishedFileId, out var installInfo) || !installInfo.IsInstalled)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.NotInstalled,
                "Loopback UGC item is not installed.");
        }

        var result = SteamUgcPathValidator.ReadContainedFile(publishedFileId, installInfo.InstallDirectory, relativePath);
        if (result.Success && string.Equals(result.RelativePath, MetadataFileName, StringComparison.Ordinal))
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                result.RelativePath,
                Content: null,
                SteamUgcFailureKind.NotFound,
                "Internal loopback metadata file is not exposed as UGC content.");
        }

        return result;
    }

    private SteamUgcQueryResult QueryItemsLocked(IReadOnlyList<ulong> publishedFileIds)
    {
        var items = new List<SteamUgcItemDetails>(publishedFileIds.Count);
        var seen = new HashSet<ulong>();
        for (var i = 0; i < publishedFileIds.Count; i++)
        {
            var id = publishedFileIds[i];
            if (id == 0)
            {
                return new SteamUgcQueryResult(
                    Success: false,
                    [],
                    SteamUgcFailureKind.InvalidRequest,
                    "PublishedFileIds must not contain zero.");
            }

            if (!seen.Add(id) || !TryLoadOrSynthesizeMetadata(id, out var itemDir, out var metadata))
            {
                continue;
            }

            items.Add(new SteamUgcItemDetails(
                id,
                metadata.Title,
                metadata.Description,
                metadata.OwnerSteamId,
                metadata.Tags ?? [],
                metadata.CreatedAtUtc,
                metadata.UpdatedAtUtc,
                ComputeDirectoryContentSizeBytes(itemDir),
                ComputeState(metadata),
                metadata.Installed ? itemDir : null));
        }

        return new SteamUgcQueryResult(Success: true, items, SteamUgcFailureKind.None, ErrorMessage: null);
    }

    private Task<SteamUgcOperationResult> UpdateItemStateFlagAsync(
        ulong publishedFileId,
        Func<LoopbackUgcItemMetadata, LoopbackUgcItemMetadata> updater,
        CancellationToken cancellationToken)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unavailable, UnavailableError));
        }

        if (publishedFileId == 0)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.InvalidRequest, "PublishedFileId must be non-zero."));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Cancelled, "Loopback UGC operation was cancelled."));
        }

        lock (_sync)
        {
            if (!TryLoadOrSynthesizeMetadata(publishedFileId, out var itemDir, out var metadata))
            {
                return Task.FromResult(SteamUgcOperationResult.Failed(
                    publishedFileId,
                    SteamUgcFailureKind.NotFound,
                    $"Loopback UGC item {publishedFileId} was not found."));
            }

            if (!TryWriteMetadata(itemDir, updater(metadata)))
            {
                return Task.FromResult(SteamUgcOperationResult.Failed(
                    publishedFileId,
                    SteamUgcFailureKind.InvalidRequest,
                    "UGC metadata file path is invalid or escapes the item directory."));
            }

            return Task.FromResult(SteamUgcOperationResult.Succeeded(publishedFileId));
        }
    }

    private string GetItemDirectoryPath(ulong publishedFileId) =>
        Path.Combine(_rootDirectory, publishedFileId.ToString(CultureInfo.InvariantCulture));

    private bool TryLoadOrSynthesizeMetadata(
        ulong publishedFileId,
        out string itemDir,
        out LoopbackUgcItemMetadata metadata)
    {
        itemDir = GetItemDirectoryPath(publishedFileId);
        if (!Directory.Exists(itemDir))
        {
            metadata = null!;
            return false;
        }

        if (SteamUgcPathValidator.TryResolveContainedPath(itemDir, MetadataFileName, out _, out var metadataPath) &&
            File.Exists(metadataPath))
        {
            try
            {
                var json = File.ReadAllText(metadataPath);
                var loaded = JsonSerializer.Deserialize(json, SteamUgcJsonContext.Default.LoopbackUgcItemMetadata);
                if (loaded is not null)
                {
                    metadata = loaded;
                    return true;
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException)
            {
                // 回退到基于磁盘目录合成默认元数据，保证手动放置的离线目录无需清单文件也能工作。
            }
        }

        var timestamp = new DateTimeOffset(Directory.GetLastWriteTimeUtc(itemDir), TimeSpan.Zero);
        metadata = new LoopbackUgcItemMetadata(
            publishedFileId,
            $"Item_{publishedFileId}",
            string.Empty,
            _defaultOwnerSteamId,
            [],
            timestamp,
            timestamp,
            Subscribed: true,
            DisabledLocally: false,
            Installed: true);
        return true;
    }

    private static void WriteSeedFiles(string itemDir, IReadOnlyDictionary<string, byte[]> files)
    {
        foreach (var pair in files)
        {
            if (string.Equals(pair.Key, MetadataFileName, StringComparison.Ordinal) ||
                !SteamUgcPathValidator.TryResolveContainedPath(itemDir, pair.Key, out _, out var fullPath))
            {
                throw new ArgumentException(
                    $"Seed file path '{pair.Key}' is invalid or escapes the UGC item directory.",
                    nameof(files));
            }

            var parentDir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            File.WriteAllBytes(fullPath, pair.Value ?? []);
        }
    }

    private static bool TryWriteMetadata(string itemDir, LoopbackUgcItemMetadata metadata)
    {
        if (!SteamUgcPathValidator.TryResolveContainedPath(itemDir, MetadataFileName, out _, out var metadataPath))
        {
            return false;
        }

        // 若元数据路径本身为符号链接（含悬空符号链接或指向目录内），均拒绝覆盖以防篡改外部或内容文件。
        var info = new FileInfo(metadataPath);
        if (info.LinkTarget is not null ||
            (info.Attributes != (FileAttributes)(-1) && info.Attributes.HasFlag(FileAttributes.ReparsePoint)))
        {
            return false;
        }

        var json = JsonSerializer.Serialize(metadata, SteamUgcJsonContext.Default.LoopbackUgcItemMetadata);
        File.WriteAllText(metadataPath, json);
        return true;
    }

    private static SteamUgcItemState ComputeState(LoopbackUgcItemMetadata metadata)
    {
        var state = SteamUgcItemState.None;
        if (metadata.Subscribed)
        {
            state |= SteamUgcItemState.Subscribed;
        }

        if (metadata.Installed)
        {
            state |= SteamUgcItemState.Installed;
        }

        if (metadata.DisabledLocally)
        {
            state |= SteamUgcItemState.DisabledLocally;
        }

        return state;
    }

    private static ulong ComputeDirectoryContentSizeBytes(string itemDir)
    {
        ulong total = 0;
        foreach (var relativePath in SteamUgcPathValidator.ListContainedFiles(itemDir, relativeSubdirectory: null))
        {
            if (string.Equals(relativePath, MetadataFileName, StringComparison.Ordinal))
            {
                continue;
            }

            var fullPath = Path.Combine(itemDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
            var info = new FileInfo(fullPath);
            if (info.Exists && info.Length > 0)
            {
                total += (ulong)info.Length;
            }
        }

        return total;
    }
}
