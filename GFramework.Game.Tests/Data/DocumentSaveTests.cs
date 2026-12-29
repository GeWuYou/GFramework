// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Data;

namespace GFramework.Game.Tests.Data;

/// <summary>验证文档优先的 <see cref="JsonSaveDocumentCodec" /> 编解码校验与 <see cref="SaveMigrationGraph" /> 有向架构迁移。</summary>
[TestFixture]
[Category("Unit")]
public sealed partial class DocumentSaveTests
{
    private readonly JsonSaveDocumentCodec _codec = new(DocumentSaveTestsJsonContext.Default);

    /// <summary>验证旧版载荷在转换为当前 DTO 前可经由 <see cref="SaveMigrationGraph" /> 迁移，并保留未知扩展字段。</summary>
    [Test]
    public async Task MigrationGraph_MigratesIncompatibleShapeBeforeDto_AndPreservesUnknownFields()
    {
        var source = new SaveDocument
        {
            GameId = "test-game",
            Game = new SaveDataBlock
            {
                Version = 1,
                Data = JsonNode.Parse("""{"Position":"12,34","Unknown":{"keep":true}}""")!.AsObject(),
            },
        };

        var encoded = _codec.Encode(source);
        var decoded = _codec.Decode(encoded);
        Assert.Throws<JsonException>(() => _codec.DeserializeData<CurrentSave>(decoded.Game.Data));

        var graph = new SaveMigrationGraph([PositionUpgrade()]);
        var path = graph.Plan(fromVersion: 1, toVersion: 2);
        var migrated = await SaveMigrationGraph.ConvertAsync(decoded.Game, path).ConfigureAwait(false);
        var dto = _codec.DeserializeData<CurrentSave>(migrated.Data);

        Assert.Multiple(() =>
        {
            Assert.That(migrated.Version, Is.EqualTo(2));
            Assert.That(dto.Position.X, Is.EqualTo(12));
            Assert.That(dto.Position.Y, Is.EqualTo(34));
            Assert.That(migrated.Data["Unknown"]!["keep"]!.GetValue<bool>(), Is.True);
        });
    }

    /// <summary>验证有向迁移图不自动推导反向路径，并拒绝歧义等长路径直到提供显式路径。</summary>
    [Test]
    public async Task MigrationGraph_EnforcesDirectionalityAndResolvesAmbiguityExplicitly()
    {
        var oneWay = new SaveMigrationGraph([Edge(2, 3)]);
        Assert.Throws<InvalidOperationException>(() => oneWay.Plan(3, 2));

        var diamond = new SaveMigrationGraph([Edge(1, 2), Edge(2, 4), Edge(1, 3), Edge(3, 4)]);
        Assert.Throws<InvalidOperationException>(() => diamond.Plan(1, 4));

        var explicitPath = diamond.Plan(1, 4, versionPath: [1, 3, 4]);
        var converted = await SaveMigrationGraph.ConvertAsync(new SaveDataBlock { Version = 1, Data = [] }, explicitPath)
            .ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(explicitPath, Has.Count.EqualTo(2));
            Assert.That(converted.Version, Is.EqualTo(4));
        });
    }

    /// <summary>验证编解码器拒绝重复属性名、尾随文档及缺失信封元数据。</summary>
    [Test]
    public void Codec_RejectsDuplicatePropertiesTrailingTokensAndIncompleteEnvelopes()
    {
        var duplicateProp = new StorageSnapshot(Encoding.UTF8.GetBytes(
            """{"FormatVersion":1,"GameId":"g","GameId":"g","Game":{"Version":1,"Data":{}},"Content":null,"Mods":{}}"""));
        var trailingToken = new StorageSnapshot(Encoding.UTF8.GetBytes(
            """{"FormatVersion":1,"GameId":"g","Game":{"Version":1,"Data":{}},"Content":null,"Mods":{}} {}"""));
        var missingContent = new StorageSnapshot(Encoding.UTF8.GetBytes(
            """{"FormatVersion":1,"GameId":"g","Game":{"Version":1,"Data":{}},"Mods":{}}"""));

        Assert.Multiple(() =>
        {
            Assert.Throws<JsonException>(() => _codec.Decode(duplicateProp));
            Assert.Throws<InvalidOperationException>(() => _codec.Decode(trailingToken));
            Assert.Throws<InvalidOperationException>(() => _codec.Decode(missingContent));
        });
    }

    private static SaveMigrationStep PositionUpgrade() => new(
        1,
        2,
        "Split packed position string",
        static (block, _) =>
        {
            var parts = block.Data["Position"]!.GetValue<string>().Split(',');
            block.Data["Position"] = new JsonObject
            {
                ["X"] = int.Parse(parts[0], CultureInfo.InvariantCulture),
                ["Y"] = int.Parse(parts[1], CultureInfo.InvariantCulture),
            };
            block.Version = 2;
            return Task.FromResult(block);
        });

    private static SaveMigrationStep Edge(int from, int to) => new(
        from,
        to,
        string.Create(CultureInfo.InvariantCulture, $"v{from}->v{to}"),
        (block, _) =>
        {
            block.Version = to;
            return Task.FromResult(block);
        });

    /// <summary>当前版本存档测试 DTO。</summary>
    internal sealed class CurrentSave
    {
        /// <summary>获取或设置迁移后的坐标信息。</summary>
        public PositionDto Position { get; set; } = new();
    }

    /// <summary>存档测试用的二维整数坐标 DTO。</summary>
    internal sealed class PositionDto
    {
        /// <summary>获取或设置横坐标。</summary>
        public int X
        {
            get; set;
        }

        /// <summary>获取或设置纵坐标。</summary>
        public int Y
        {
            get; set;
        }
    }

    /// <summary>文档迁移测试专用的源生成 JSON 上下文。</summary>
    [JsonSerializable(typeof(CurrentSave))]
    internal sealed partial class DocumentSaveTestsJsonContext : JsonSerializerContext;
}
