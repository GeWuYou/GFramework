// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="JsonSaveDocumentCodec" /> 与 <see cref="RuntimeJsonSerializer" /> 在注入源生成
///     <see cref="JsonSerializerContext" /> / <see cref="IJsonTypeInfoResolver" /> 时的零反射 AOT 行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class JsonSaveDocumentCodecAotTests
{
    /// <summary>
    ///     验证通过 <see cref="IJsonTypeInfoResolver" /> 构造的 <see cref="JsonSaveDocumentCodec" />
    ///     能够完整往返序列化与反序列化受支持的存档 DTO 与文档信封。
    /// </summary>
    [Test]
    public void Codec_WithTypeInfoResolver_ShouldRoundTripPayloadAndEnvelope()
    {
        var codec = new JsonSaveDocumentCodec(AotSaveJsonContext.Default);
        var original = new AotSavePayload { Chapter = 3, PlayerName = "Ada", Score = 4200 };

        var jsonObject = codec.SerializeData(original);
        var encoded = codec.Encode(new SaveDocument
        {
            GameId = "sample-game",
            Game = new SaveDataBlock { Version = 1, Data = jsonObject },
        });
        var decoded = codec.Decode(encoded);
        var restored = codec.DeserializeData<AotSavePayload>(decoded.Game.Data);

        Assert.Multiple(() =>
        {
            Assert.That(codec.PayloadOptions.IsReadOnly, Is.True);
            Assert.That(restored.Chapter, Is.EqualTo(3));
            Assert.That(restored.PlayerName, Is.EqualTo("Ada"));
            Assert.That(restored.Score, Is.EqualTo(4200));
        });
    }

    /// <summary>
    ///     验证 <see cref="JsonSaveDocumentCodec.Create(IJsonTypeInfoResolver)" /> 与
    ///     <see cref="JsonSaveDocumentCodec.Create(JsonSerializerOptions)" /> 工厂方法支持自定义选项并自动冻结可变选项。
    /// </summary>
    [Test]
    public void Codec_FactoryOverloads_ShouldSupportMutableOptionsWithResolver()
    {
        var mutableOptions = new JsonSerializerOptions
        {
            TypeInfoResolver = AotSaveJsonContext.Default,
        };
        var fromOptions = JsonSaveDocumentCodec.Create(mutableOptions);
        var fromResolver = JsonSaveDocumentCodec.Create((IJsonTypeInfoResolver)AotSaveJsonContext.Default);

        var serialized = fromOptions.SerializeData(new AotSavePayload { Chapter = 5, PlayerName = "Lin", Score = 900 });
        var deserialized = fromResolver.DeserializeData<AotSavePayload>(serialized);

        Assert.Multiple(() =>
        {
            Assert.That(mutableOptions.IsReadOnly, Is.True);
            Assert.That(deserialized.Chapter, Is.EqualTo(5));
            Assert.That(deserialized.PlayerName, Is.EqualTo("Lin"));
            Assert.That(deserialized.Score, Is.EqualTo(900));
        });
    }

    /// <summary>
    ///     验证使用显式 <see cref="JsonSerializerContext" /> 时，未注册的载荷类型会立即失败而不静默回退到反射。
    /// </summary>
    [Test]
    public void Codec_WithTypeInfoResolver_WhenPayloadTypeNotRegistered_ShouldFailFast()
    {
        var codec = new JsonSaveDocumentCodec(AotSaveJsonContext.Default);

        Assert.Multiple(() =>
        {
            Assert.Throws<InvalidOperationException>(() => codec.SerializeData(new UnregisteredSavePayload { Flag = true }));
            Assert.Throws<InvalidOperationException>(() =>
                codec.DeserializeData<UnregisteredSavePayload>(new System.Text.Json.Nodes.JsonObject { ["Flag"] = true }));
        });
    }

    /// <summary>
    ///     验证构造函数与工厂方法对空参数抛出 <see cref="ArgumentNullException" />。
    /// </summary>
    [Test]
    public void Codec_WithNullArguments_ShouldThrowArgumentNullException()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new JsonSaveDocumentCodec((IJsonTypeInfoResolver)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new JsonSaveDocumentCodec((JsonSerializerOptions)null!));
            Assert.Throws<ArgumentNullException>(() => _ = JsonSaveDocumentCodec.Create((IJsonTypeInfoResolver)null!));
            Assert.Throws<ArgumentNullException>(() => _ = JsonSaveDocumentCodec.Create((JsonSerializerOptions)null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="SaveRepository{TSaveData}" /> 可直接使用注入 <see cref="JsonSerializerContext" /> 的
    ///     <see cref="JsonSaveDocumentCodec" /> 完成保存与读取。
    /// </summary>
    [Test]
    public async Task SaveRepository_WithAotCodec_ShouldSaveAndLoadSlot()
    {
        var storage = new InMemoryStorage();
        var repository = new SaveRepository<AotSavePayload>(
            storage,
            new SaveConfiguration { SaveRoot = "saves", SaveFileName = "save" },
            new SaveRepositoryOptions<AotSavePayload>
            {
                GameId = "sample-game",
                CurrentVersion = 1,
                Codec = JsonSaveDocumentCodec.Create(AotSaveJsonContext.Default),
            });

        await repository.SaveAsync(1, new AotSavePayload { Chapter = 9, PlayerName = "Kai", Score = 12345 })
            .ConfigureAwait(false);
        var loaded = await repository.LoadAsync(1).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Chapter, Is.EqualTo(9));
            Assert.That(loaded.PlayerName, Is.EqualTo("Kai"));
            Assert.That(loaded.Score, Is.EqualTo(12345));
        });
    }

    /// <summary>
    ///     验证 <see cref="RuntimeJsonSerializer" /> 在配置源生成 <see cref="JsonSerializerContext" /> 后，
    ///     泛型与运行时 <see cref="Type" /> 重载均通过 <see cref="JsonTypeInfo" /> 路径执行并对未注册类型快速失败。
    /// </summary>
    [Test]
    public void RuntimeJsonSerializer_WithSourceGeneratedContext_ShouldUseTypeInfoPath()
    {
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = AotSaveJsonContext.Default,
        };
        var serializer = new RuntimeJsonSerializer(options);
        var source = new AotSavePayload { Chapter = 2, PlayerName = "Ren", Score = 77 };

        var genericJson = serializer.Serialize(source);
        var runtimeJson = serializer.Serialize(source);
        var genericDecoded = serializer.Deserialize<AotSavePayload>(genericJson);
        var runtimeDecoded = serializer.Deserialize<AotSavePayload>(runtimeJson);

        Assert.Multiple(() =>
        {
            Assert.That(options.IsReadOnly, Is.True);
            Assert.That(genericDecoded.Chapter, Is.EqualTo(2));
            Assert.That(runtimeDecoded.PlayerName, Is.EqualTo("Ren"));
            Assert.Throws<NotSupportedException>(() => serializer.Serialize(new UnregisteredSavePayload { Flag = true }));
            Assert.Throws<InvalidOperationException>(() =>
                serializer.Deserialize<UnregisteredSavePayload>("{\"Flag\":true}"));
        });
    }

    /// <summary>
    ///     在源生成 <see cref="AotSaveJsonContext" /> 中注册的测试存档载荷 DTO。
    /// </summary>
    internal sealed class AotSavePayload : IData
    {
        /// <summary>Gets or sets the chapter number.</summary>
        public int Chapter
        {
            get; set;
        }

        /// <summary>Gets or sets the player display name.</summary>
        public string PlayerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the accumulated score.</summary>
        public int Score
        {
            get; set;
        }
    }

    /// <summary>
    ///     故意未注册到 <see cref="AotSaveJsonContext" /> 的载荷类型，用于验证严格解析器快速失败行为。
    /// </summary>
    internal sealed class UnregisteredSavePayload
    {
        /// <summary>Gets or sets a sample boolean flag.</summary>
        public bool Flag
        {
            get; set;
        }
    }

    /// <summary>
    ///     测试用源生成 JSON 上下文。
    /// </summary>
    [JsonSerializable(typeof(AotSavePayload))]
    internal sealed partial class AotSaveJsonContext : JsonSerializerContext;
}
