// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Text;
using System.Text.Json.Nodes;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     承载 <see cref="VersionedDocumentStore{T}" /> 的根版本号零分配探查、兼容版本反序列化后增量迁移快路径，
///     以及基于 <see cref="SaveMigrationGraph" /> 的结构化 JSON 迁移管线。
/// </summary>
public sealed partial class VersionedDocumentStore<T>
{
    private const string DefaultVersionPropertyName = "version";
    private const string FallbackVersionPropertyName = "schemaVersion";
    private static readonly JsonDocumentOptions _migrationJsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private string _versionPropertyName = DefaultVersionPropertyName;

    /// <summary>
    ///     获取或设置可选的版本迁移有向图；配置后加载旧版本 JSON 文档时将自动规划并执行迁移管线，
    ///     返回迁移后解析出的文档对象并保留原磁盘快照指纹以支持后续受保护写回。
    /// </summary>
    public SaveMigrationGraph? MigrationGraph
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置配合 <see cref="MigrationGraph" /> 或兼容版本快路径使用的目标架构版本号；
    ///     为 <see langword="null" /> 时自动推断迁移图中声明的最高目标版本。
    /// </summary>
    public int? TargetVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否允许自动执行包含有损步骤（<see cref="SaveMigrationStep.IsLossy" />）或降级步骤的迁移路径（默认 <see langword="false" />）。
    /// </summary>
    /// <remarks>
    ///     为 <see langword="false" /> 时，若规划出的迁移路径包含有损转换或版本降级，加载将返回 <see cref="DocumentLoadStatus.IncompatibleVersion" />
    ///     并保留原盘指纹，避免调用方在未经玩家确认的情况下直接覆写旧存档。
    /// </remarks>
    public bool AllowLossyAutoMigration
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置读取 JSON 文档版本号时优先检查的根属性名（默认 <c>"version"</c>，不区分大小写，且默认兼容回退至 <c>"schemaVersion"</c>）。
    /// </summary>
    public string VersionPropertyName
    {
        get => _versionPropertyName;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _versionPropertyName = value.Trim();
        }
    }

    /// <summary>
    ///     获取或设置可选的兼容读取版本判定谓词。
    ///     当磁盘文档的根版本号满足该谓词（例如仅新增向后兼容字段的旧版本）时，跳过全量 <see cref="JsonNode" /> DOM 迁移往返，
    ///     直接反序列化并在随后触发 <see cref="PostDeserializeMigrate" /> 完成轻量内存态升级。
    /// </summary>
    public Func<int, bool>? IsCompatibleReadVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的反序列化后增量迁移钩子（接收反序列化得到的文档实例与原始磁盘版本号，返回升级后的文档实例）。
    /// </summary>
    public Func<T, int, T>? PostDeserializeMigrate
    {
        get;
        set;
    }

    private async Task<DocumentLoadResult<T>> LoadUtf8SnapshotAsync(
        StorageSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        var rawBytes = StripUtf8Bom(snapshot.ToArray());
        if (IsUtf8Whitespace(rawBytes.Span))
        {
            return CreateEmptyCorruptResult(snapshot.Fingerprint);
        }

        var resolution = await ResolvePayloadForReadAsync(rawBytes, snapshot.Fingerprint, cancellationToken)
            .ConfigureAwait(false);
        if (resolution.Failure is not null)
        {
            return resolution.Failure;
        }

        var parsed = ParseSnapshotUtf8(resolution.Payload, snapshot.Fingerprint);
        return ApplyPostDeserializeMigrationIfNeeded(parsed, resolution);
    }

    private async Task<DocumentLoadResult<T>> LoadTextSnapshotAsync(
        StorageSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        var raw = snapshot.ReadText();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return CreateEmptyCorruptResult(snapshot.Fingerprint);
        }

        var resolution = ReadPayloadResolution.Passthrough(ReadOnlyMemory<byte>.Empty);
        if (MigrationGraph is not null || IsCompatibleReadVersion is not null || PostDeserializeMigrate is not null)
        {
            var rawBytes = StripUtf8Bom(snapshot.ToArray());
            resolution = await ResolvePayloadForReadAsync(rawBytes, snapshot.Fingerprint, cancellationToken)
                .ConfigureAwait(false);
            if (resolution.Failure is not null)
            {
                return resolution.Failure;
            }

            if (resolution.Migrated)
            {
                raw = Encoding.UTF8.GetString(resolution.Payload.Span);
            }
        }

        var parsed = ParseSnapshotText(raw, snapshot.Fingerprint);
        return ApplyPostDeserializeMigrationIfNeeded(parsed, resolution);
    }

    private async Task<ReadPayloadResolution> ResolvePayloadForReadAsync(
        ReadOnlyMemory<byte> utf8Payload,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        var graph = MigrationGraph;
        var compatibleRead = IsCompatibleReadVersion;
        var postMigrate = PostDeserializeMigrate;
        if (graph is null && compatibleRead is null && postMigrate is null)
        {
            return ReadPayloadResolution.Passthrough(utf8Payload);
        }

        // 先使用零堆分配的 Utf8JsonReader 探查根版本号，当存档已是目标版本或命中兼容快路径时跳过 JsonNode 分配。
        if (!TryReadRootVersion(utf8Payload.Span, _versionPropertyName, out var sourceVersion, out var matchedPropertyName))
        {
            return ReadPayloadResolution.Passthrough(utf8Payload);
        }

        var targetVersion = TargetVersion ?? graph?.InferHighestTargetVersion();
        if (targetVersion is >= 1 && sourceVersion == targetVersion.Value)
        {
            return ReadPayloadResolution.Passthrough(utf8Payload);
        }

        if (compatibleRead is not null && compatibleRead(sourceVersion))
        {
            return new ReadPayloadResolution(
                utf8Payload,
                Migrated: false,
                ShouldPostDeserializeMigrate: postMigrate is not null,
                SourceVersion: sourceVersion,
                Failure: null);
        }

        if (graph is null)
        {
            return ResolveWithoutMigrationGraph(utf8Payload, sourceVersion, fingerprint, compatibleRead, postMigrate);
        }

        if (targetVersion is null or < 1)
        {
            return ReadPayloadResolution.Passthrough(utf8Payload);
        }

        if (sourceVersion < 1)
        {
            return ReadPayloadResolution.Fail(utf8Payload, CreateIncompatibleVersionResult(sourceVersion, fingerprint));
        }

        return await ExecuteMigrationAsync(
            graph,
            utf8Payload,
            sourceVersion,
            targetVersion.Value,
            matchedPropertyName,
            fingerprint,
            AllowLossyAutoMigration,
            cancellationToken).ConfigureAwait(false);
    }

    private static ReadPayloadResolution ResolveWithoutMigrationGraph(
        ReadOnlyMemory<byte> utf8Payload,
        int sourceVersion,
        string fingerprint,
        Func<int, bool>? compatibleRead,
        Func<T, int, T>? postMigrate)
    {
        if (compatibleRead is not null)
        {
            return ReadPayloadResolution.Fail(utf8Payload, CreateIncompatibleVersionResult(sourceVersion, fingerprint));
        }

        return new ReadPayloadResolution(
            utf8Payload,
            Migrated: false,
            ShouldPostDeserializeMigrate: postMigrate is not null,
            SourceVersion: sourceVersion,
            Failure: null);
    }

    private DocumentLoadResult<T> ApplyPostDeserializeMigrationIfNeeded(
        DocumentLoadResult<T> parsed,
        ReadPayloadResolution resolution)
    {
        if (!resolution.ShouldPostDeserializeMigrate || !parsed.IsValid || parsed.Value is null)
        {
            return parsed;
        }

        var postMigrate = PostDeserializeMigrate;
        if (postMigrate is null)
        {
            return parsed;
        }

        try
        {
            var migrated = postMigrate(parsed.Value, resolution.SourceVersion)
                ?? throw new InvalidOperationException("PostDeserializeMigrate returned null.");

            return new DocumentLoadResult<T>(DocumentLoadStatus.Valid, migrated, Fingerprint: parsed.Fingerprint);
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or JsonException)
        {
            return new DocumentLoadResult<T>(
                DocumentLoadStatus.IncompatibleVersion,
                default,
                Fingerprint: parsed.Fingerprint,
                Message: ex.Message,
                Error: ex);
        }
    }

    private static DocumentLoadResult<T> CreateIncompatibleVersionResult(int sourceVersion, string fingerprint) =>
        new(
            DocumentLoadStatus.IncompatibleVersion,
            default,
            Fingerprint: fingerprint,
            Message: string.Create(CultureInfo.InvariantCulture, $"Unsupported document schema version '{sourceVersion}'."));

    private static async Task<ReadPayloadResolution> ExecuteMigrationAsync(
        SaveMigrationGraph graph,
        ReadOnlyMemory<byte> utf8Payload,
        int sourceVersion,
        int targetVersion,
        string versionPropertyName,
        string fingerprint,
        bool allowLossyAutoMigration,
        CancellationToken cancellationToken)
    {
        if (!TryPlanMigration(graph, sourceVersion, targetVersion, fingerprint, allowLossyAutoMigration, out var path, out var planFailure))
        {
            return ReadPayloadResolution.Fail(utf8Payload, planFailure!);
        }

        if (!TryParseRootJsonObject(utf8Payload.Span, fingerprint, out var rootObject, out var parseFailure))
        {
            return ReadPayloadResolution.Fail(utf8Payload, parseFailure!);
        }

        if (rootObject is null)
        {
            return ReadPayloadResolution.Passthrough(utf8Payload);
        }

        var (migrated, convertFailure) = await TryConvertBlockAsync(
            sourceVersion,
            rootObject,
            path,
            fingerprint,
            cancellationToken).ConfigureAwait(false);
        if (convertFailure is not null || migrated is null)
        {
            return ReadPayloadResolution.Fail(utf8Payload, convertFailure!);
        }

        migrated.Data[versionPropertyName] = migrated.Version;
        return new ReadPayloadResolution(
            SerializeJsonObjectToUtf8(migrated.Data),
            Migrated: true,
            ShouldPostDeserializeMigrate: false,
            SourceVersion: sourceVersion,
            Failure: null);
    }

    private static bool TryPlanMigration(
        SaveMigrationGraph graph,
        int sourceVersion,
        int targetVersion,
        string fingerprint,
        bool allowLossyAutoMigration,
        out IReadOnlyList<SaveMigrationStep> path,
        out DocumentLoadResult<T>? failure)
    {
        if (!graph.TryPlanCore(sourceVersion, targetVersion, versionPath: null, out path, out var failureReason))
        {
            failure = new DocumentLoadResult<T>(
                DocumentLoadStatus.IncompatibleVersion,
                default,
                Fingerprint: fingerprint,
                Message: failureReason);
            return false;
        }

        if (!allowLossyAutoMigration && PathRequiresConfirmation(path))
        {
            path = [];
            failure = new DocumentLoadResult<T>(
                DocumentLoadStatus.IncompatibleVersion,
                default,
                Fingerprint: fingerprint,
                Message: string.Create(
                    CultureInfo.InvariantCulture,
                    $"Migration from version '{sourceVersion}' to '{targetVersion}' is lossy or a downgrade and requires explicit confirmation."));
            return false;
        }

        failure = null;
        return true;
    }

    private static bool PathRequiresConfirmation(IReadOnlyList<SaveMigrationStep> path)
    {
        for (var i = 0; i < path.Count; i++)
        {
            var step = path[i];
            if (step.IsLossy || step.ToVersion < step.FromVersion)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryParseRootJsonObject(
        ReadOnlySpan<byte> utf8Payload,
        string fingerprint,
        out JsonObject? rootObject,
        out DocumentLoadResult<T>? failure)
    {
        try
        {
            rootObject = JsonNode.Parse(utf8Payload, nodeOptions: null, documentOptions: _migrationJsonOptions) as JsonObject;
            failure = null;
            return true;
        }
        catch (JsonException ex)
        {
            rootObject = null;
            failure = new DocumentLoadResult<T>(
                DocumentLoadStatus.Corrupt,
                default,
                Fingerprint: fingerprint,
                Message: ex.Message,
                Error: ex);
            return false;
        }
    }

    private static async Task<(SaveDataBlock? Migrated, DocumentLoadResult<T>? Failure)> TryConvertBlockAsync(
        int sourceVersion,
        JsonObject rootObject,
        IReadOnlyList<SaveMigrationStep> path,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        try
        {
            var block = new SaveDataBlock
            {
                Version = sourceVersion,
                Data = rootObject,
            };
            // rootObject 为当前加载新解析的独占 DOM，直接交由 ConvertOwnedAsync 可使同步原地步骤零深拷贝、零 Task 分配完成迁移。
            var migrated = await SaveMigrationGraph.ConvertOwnedAsync(block, path, cancellationToken)
                .ConfigureAwait(false);
            return (migrated, null);
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or FormatException or JsonException)
        {
            return (
                null,
                new DocumentLoadResult<T>(
                    DocumentLoadStatus.IncompatibleVersion,
                    default,
                    Fingerprint: fingerprint,
                    Message: ex.Message,
                    Error: ex));
        }
    }

    private static byte[] SerializeJsonObjectToUtf8(JsonObject jsonObject)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            jsonObject.WriteTo(writer);
        }

        return buffer.WrittenSpan.ToArray();
    }

    private static bool TryReadRootVersion(
        ReadOnlySpan<byte> utf8,
        string preferredPropertyName,
        out int version,
        out string matchedPropertyName)
    {
        version = 0;
        matchedPropertyName = preferredPropertyName;
        var checkFallback = string.Equals(preferredPropertyName, DefaultVersionPropertyName, StringComparison.OrdinalIgnoreCase);

        try
        {
            var reader = new Utf8JsonReader(utf8, new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return false;
            }

            return ScanRootVersionProperties(
                ref reader,
                preferredPropertyName,
                checkFallback,
                out version,
                out matchedPropertyName);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool ScanRootVersionProperties(
        ref Utf8JsonReader reader,
        string preferredPropertyName,
        bool checkFallback,
        out int version,
        out string matchedPropertyName)
    {
        version = 0;
        matchedPropertyName = preferredPropertyName;
        var hasFallback = false;
        var fallbackVersion = 0;
        var fallbackName = FallbackVersionPropertyName;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }

            var currentName = reader.GetString() ?? string.Empty;
            var isPreferred = string.Equals(currentName, preferredPropertyName, StringComparison.OrdinalIgnoreCase);
            var isFallback = !isPreferred && checkFallback &&
                             string.Equals(currentName, FallbackVersionPropertyName, StringComparison.OrdinalIgnoreCase);

            if (!reader.Read())
            {
                break;
            }

            if (isPreferred && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out version))
            {
                matchedPropertyName = currentName;
                return true;
            }

            if (isFallback && !hasFallback && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out fallbackVersion))
            {
                hasFallback = true;
                fallbackName = currentName;
            }
            else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
            {
                reader.Skip();
            }
        }

        if (!hasFallback)
        {
            return false;
        }

        version = fallbackVersion;
        matchedPropertyName = fallbackName;
        return true;
    }

    private readonly record struct ReadPayloadResolution(
        ReadOnlyMemory<byte> Payload,
        bool Migrated,
        bool ShouldPostDeserializeMigrate,
        int SourceVersion,
        DocumentLoadResult<T>? Failure)
    {
        public static ReadPayloadResolution Passthrough(ReadOnlyMemory<byte> payload) =>
            new(payload, Migrated: false, ShouldPostDeserializeMigrate: false, SourceVersion: 0, Failure: null);

        public static ReadPayloadResolution Fail(ReadOnlyMemory<byte> payload, DocumentLoadResult<T> failure) =>
            new(payload, Migrated: false, ShouldPostDeserializeMigrate: false, SourceVersion: 0, Failure: failure);
    }
}
