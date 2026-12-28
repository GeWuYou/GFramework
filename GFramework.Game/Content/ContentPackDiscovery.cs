// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Content;

namespace GFramework.Game.Content;

/// <summary>Discovers local directory packages and fingerprints enabled packages before resolution.</summary>
public sealed class ContentPackDiscovery : IContentPackSource
{
    private const int ResourcePackSampleChunkBytes = 64 * 1024;

    private static readonly ContentPackManifestJsonContext ManifestJsonContext = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 32,
    });

    private readonly HashSet<string>? _enabledPackIds;
    private readonly long _maxFullHashResourcePackBytes;
    private readonly Func<string, bool>? _entitlementPredicate;

    /// <summary>
    ///     使用默认策略创建内容包发现器（对全部已发现内容包计算指纹，并对超过默认阈值的 <c>.pck</c> 归档启用有界采样）。
    /// </summary>
    public ContentPackDiscovery()
        : this(options: null)
    {
    }

    /// <summary>
    ///     使用指定发现策略创建内容包发现器。
    /// </summary>
    /// <param name="options">可选的发现阶段哈希与权益策略配置；为空时使用默认值。</param>
    public ContentPackDiscovery(ContentPackDiscoveryOptions? options)
    {
        var resolvedOptions = options ?? new ContentPackDiscoveryOptions();
        _enabledPackIds = resolvedOptions.EnabledPackIds is null
            ? null
            : new HashSet<string>(resolvedOptions.EnabledPackIds, StringComparer.Ordinal);
        _maxFullHashResourcePackBytes = resolvedOptions.MaxFullHashResourcePackBytes;
        _entitlementPredicate = resolvedOptions.EntitlementPredicate;
    }

    /// <summary>
    ///     使用权益判定谓词创建内容包发现器（未获授权的内容包将在发现阶段被过滤并跳过文件哈希）。
    /// </summary>
    /// <param name="entitlementPredicate">可选内容包权益谓词；为空时允许全部内容包。</param>
    /// <returns>配置了权益过滤策略的内容包发现器实例。</returns>
    public static ContentPackDiscovery WithEntitlementFilter(Func<string, bool>? entitlementPredicate)
    {
        return new ContentPackDiscovery(new ContentPackDiscoveryOptions
        {
            EntitlementPredicate = entitlementPredicate,
        });
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContentPack>> DiscoverAsync(IEnumerable<string> roots,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(roots);
        var packages = new List<ContentPack>();
        var visited = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(root))
                throw new ArgumentException("Discovery roots cannot contain empty paths.", nameof(roots));
            var inspectedPath = root;
            try
            {
                if (!Directory.Exists(root))
                    continue;
                ContentPack.RejectLink(root);
                var directories = File.Exists(Path.Combine(root, "content-pack.json"))
                    ? new[] { root }
                    : [.. Directory.GetDirectories(root).Order(StringComparer.Ordinal)];
                foreach (var directory in directories)
                {
                    inspectedPath = Path.GetFullPath(directory);
                    ContentPack.RejectLink(inspectedPath);
                    if (!visited.Add(inspectedPath) || !File.Exists(Path.Combine(inspectedPath, "content-pack.json")))
                        continue;
                    var discovered = await ReadPackageAsync(inspectedPath, cancellationToken).ConfigureAwait(false);
                    if (discovered is not null)
                        packages.Add(discovered);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new ContentLoadException(new ContentLoadDiagnostic
                {
                    Code = "InvalidPackagePath",
                    FilePath = inspectedPath,
                    Detail = exception.Message,
                }, exception);
            }
        }
        return packages.AsReadOnly();
    }

    private async Task<ContentPack?> ReadPackageAsync(string root, CancellationToken cancellationToken)
    {
        var manifestPath = Path.Combine(root, "content-pack.json");
        ContentPackManifest? manifest = null;
        try
        {
            ContentPack.RejectLink(manifestPath);
            if (new FileInfo(manifestPath).Length > 1024 * 1024)
                throw new IOException("A content manifest cannot exceed 1 MiB.");
            var text = await File.ReadAllTextAsync(manifestPath, cancellationToken).ConfigureAwait(false);
            manifest = JsonSerializer.Deserialize(text, ManifestJsonContext.ContentPackManifest)
                ?? throw new InvalidOperationException("A content manifest cannot be null.");
            ValidateManifest(manifest);
            if (_entitlementPredicate is not null && !_entitlementPredicate(manifest.Id))
                return null;
            var shouldHash = _enabledPackIds is null || _enabledPackIds.Contains(manifest.Id);
            var fingerprint = shouldHash
                ? await ComputeFingerprintAsync(root, _maxFullHashResourcePackBytes, cancellationToken)
                    .ConfigureAwait(false)
                : ContentPack.DeferredFingerprint;
            var package = new ContentPack(
                root,
                manifest,
                fingerprint,
                isFingerprintComputed: shouldHash,
                maxFullHashResourcePackBytes: _maxFullHashResourcePackBytes);
            foreach (var path in manifest.ContentFiles.Concat(manifest.ResourcePacks).Concat(manifest.Code is null ? [] : new[] { manifest.Code.AssemblyPath }))
            {
                if (!File.Exists(package.GetFilePath(path)))
                    throw new FileNotFoundException("A declared content file was not found.", path);
            }
            return package;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or
            ArgumentException or InvalidOperationException)
        {
            throw new ContentLoadException(new ContentLoadDiagnostic
            {
                Code = "InvalidManifest",
                PackId = manifest?.Id,
                PackVersion = manifest?.Version,
                FilePath = manifestPath,
                Detail = $"Cannot discover package: {exception.Message}",
            }, exception);
        }
    }

    /// <summary>Validates declarations both for disk discovery and explicit host-created descriptors.</summary>
    /// <param name="manifest">Manifest to check.</param>
    internal static void ValidateManifest(ContentPackManifest manifest)
    {
        if (manifest.FormatVersion != 2 || !ContentId.IsCanonicalSegment(manifest.Id) ||
            string.IsNullOrWhiteSpace(manifest.Name) || string.IsNullOrWhiteSpace(manifest.GameId))
            throw new ArgumentException("A package needs formatVersion 2, canonical id, name and gameId.", nameof(manifest));
        _ = ContentVersionRules.Parse(manifest.Version);
        ContentVersionRules.Validate(manifest.GameVersions);
        ContentVersionRules.Validate(manifest.ContentApiVersions);
        if (manifest.SaveCompatibleVersions is not null)
            ContentVersionRules.Validate(manifest.SaveCompatibleVersions);
        ArgumentNullException.ThrowIfNull(manifest.Dependencies, nameof(manifest));
        ArgumentNullException.ThrowIfNull(manifest.IncompatiblePackages, nameof(manifest));
        ArgumentNullException.ThrowIfNull(manifest.ContentFiles, nameof(manifest));
        ArgumentNullException.ThrowIfNull(manifest.ResourcePacks, nameof(manifest));
        if (manifest.Code is { } code)
        {
            ContentPack.ValidateRelativePath(code.AssemblyPath);
            if (!code.AssemblyPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(code.EntryType) || code.EntryType.Length > 512 ||
                code.EntryType.Any(static character => !(char.IsLetterOrDigit(character) || character is '.' or '_' or '+')))
                throw new ArgumentException("Code requires a managed DLL and an exact entry type name.", nameof(manifest));
            ContentVersionRules.Validate(code.ApiVersions);
            ArgumentNullException.ThrowIfNull(code.RequiredCapabilities, nameof(manifest));
            if (code.RequiredCapabilities.Any(static name => !ContentId.IsCanonicalSegment(name)) ||
                code.RequiredCapabilities.Distinct(StringComparer.Ordinal).Take(code.RequiredCapabilities.Count + 1).Count() != code.RequiredCapabilities.Count)
                throw new ArgumentException("Code capabilities must have unique canonical names.", nameof(manifest));
        }
        var dependencyIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependency in manifest.Dependencies)
        {
            if (dependency is null || !ContentId.IsCanonicalSegment(dependency.Id) || !dependencyIds.Add(dependency.Id))
                throw new ArgumentException("Package dependencies must have unique canonical IDs.", nameof(manifest));
            ContentVersionRules.Validate(dependency.Versions);
        }
        foreach (var incompatible in manifest.IncompatiblePackages)
            if (!ContentId.IsCanonicalSegment(incompatible))
                throw new ArgumentException("Incompatible package IDs must be canonical.", nameof(manifest));
        foreach (var path in manifest.ContentFiles.Concat(manifest.ResourcePacks))
            ContentPack.ValidateRelativePath(path);
        if (manifest.ContentFiles.Distinct(StringComparer.Ordinal).Take(manifest.ContentFiles.Count + 1).Count() != manifest.ContentFiles.Count ||
            manifest.ResourcePacks.Distinct(StringComparer.Ordinal).Take(manifest.ResourcePacks.Count + 1).Count() != manifest.ResourcePacks.Count)
            throw new ArgumentException("Content entrypoint paths cannot be duplicated.", nameof(manifest));
        if (manifest.ContentFiles.Any(static path => !path.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".yml", StringComparison.OrdinalIgnoreCase)) ||
            manifest.ResourcePacks.Any(static path => !path.EndsWith(".pck", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Content files must be YAML and native resource packs must be PCK.", nameof(manifest));
    }

    /// <summary>Recomputes the installed file snapshot using the default opaque <c>.pck</c> threshold.</summary>
    /// <param name="root">Package root.</param>
    /// <param name="cancellationToken">Cancels fingerprint IO.</param>
    /// <returns>Canonical SHA-256 fingerprint.</returns>
    internal static Task<string> ComputeFingerprintAsync(string root, CancellationToken cancellationToken)
    {
        return ComputeFingerprintAsync(
            root,
            ContentPackDiscoveryOptions.DefaultMaxFullHashResourcePackBytes,
            cancellationToken);
    }

    /// <summary>
    ///     重新计算指定内容包根目录的确定性指纹；所有非 <c>.pck</c> 文件始终全量哈希，
    ///     超过 <paramref name="maxFullHashResourcePackBytes" /> 的不透明 <c>.pck</c> 归档使用有界头/中/尾采样。
    /// </summary>
    /// <param name="root">内容包物理根目录。</param>
    /// <param name="maxFullHashResourcePackBytes">不透明 <c>.pck</c> 文件全量哈希大小上限（字节）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>规范小写 SHA-256 十六进制指纹。</returns>
    internal static async Task<string> ComputeFingerprintAsync(
        string root,
        long maxFullHashResourcePackBytes,
        CancellationToken cancellationToken)
    {
        var files = CollectPackageFiles(root, cancellationToken);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[64 * 1024];
        foreach (var file in files.OrderBy(path => Path.GetRelativePath(root, path).Replace('\\', '/'), StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            hash.AppendData(Encoding.UTF8.GetBytes(relative + "\0"));
            var length = new FileInfo(file).Length;
            hash.AppendData(Encoding.UTF8.GetBytes(length.ToString(CultureInfo.InvariantCulture) + "\0"));
            if (IsOpaqueResourcePack(relative) && length > maxFullHashResourcePackBytes)
            {
                await AppendSampledFileAsync(
                        hash,
                        file,
                        length,
                        maxFullHashResourcePackBytes,
                        buffer,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                await AppendFullFileAsync(hash, file, buffer, cancellationToken).ConfigureAwait(false);
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static List<string> CollectPackageFiles(string root, CancellationToken cancellationToken)
    {
        ContentPack.RejectLink(root);
        var files = new List<string>();
        var pending = new Stack<string>();
        pending.Push(root);
        var entryCount = 0;
        while (pending.TryPop(out var directory))
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                ContentPack.RejectLink(entry);
                if (Directory.Exists(entry))
                    pending.Push(entry);
                else
                    files.Add(entry);
                if (++entryCount > 10000)
                    throw new IOException("A package cannot exceed 10000 files and directories.");
            }
        }

        return files;
    }

    private static bool IsOpaqueResourcePack(string relativePath)
    {
        return relativePath.EndsWith(".pck", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AppendFullFileAsync(
        IncrementalHash hash,
        string file,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, buffer.Length, useAsync: true);
        await using (stream.ConfigureAwait(false))
        {
            int count;
            while ((count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
            {
                hash.AppendData(buffer.AsSpan(0, count));
            }
        }
    }

    private static async Task AppendSampledFileAsync(
        IncrementalHash hash,
        string file,
        long length,
        long maxFullHashResourcePackBytes,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        // 使用固定三段（头、中、尾）有界采样，兼顾超大 .pck 发现性能与跨机器确定性指纹（不依赖易变的 mtime）。
        var chunkSize = (int)Math.Min(
            ResourcePackSampleChunkBytes,
            Math.Max(64L, maxFullHashResourcePackBytes / 4));
        if (length <= (long)chunkSize * 3)
        {
            await AppendFullFileAsync(hash, file, buffer, cancellationToken).ConfigureAwait(false);
            return;
        }

        hash.AppendData(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"pck-sampled:{chunkSize}\0")));
        long[] offsets = [0L, (length - chunkSize) / 2, length - chunkSize];
        var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, buffer.Length, useAsync: true);
        await using (stream.ConfigureAwait(false))
        {
            foreach (var offset in offsets)
            {
                stream.Seek(offset, SeekOrigin.Begin);
                await AppendChunkAsync(hash, stream, chunkSize, buffer, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static async Task AppendChunkAsync(
        IncrementalHash hash,
        Stream stream,
        int remaining,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        while (remaining > 0)
        {
            var toRead = Math.Min(remaining, buffer.Length);
            var read = await stream.ReadAsync(buffer.AsMemory(0, toRead), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            hash.AppendData(buffer.AsSpan(0, read));
            remaining -= read;
        }
    }
}
