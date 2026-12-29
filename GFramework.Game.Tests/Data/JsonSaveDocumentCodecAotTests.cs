// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证零反射 <see cref="JsonSaveDocumentCodec" /> 与 <see cref="RuntimeJsonSerializer" /> 在注入源生成
///     <see cref="JsonSerializerContext" /> / <see cref="IJsonTypeInfoResolver" /> 与显式 <c>JsonTypeInfo&lt;T&gt;</c> 时的 AOT 行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class JsonSaveDocumentCodecAotTests
{
    /// <summary>验证通过 <see cref="IJsonTypeInfoResolver" /> 与显式 <c>JsonTypeInfo&lt;T&gt;</c> 完整往返序列化载荷与信封。</summary>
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

        var explicitObj = JsonSaveDocumentCodec.SerializeData(original, AotSaveJsonContext.Default.AotSavePayload);
        var explicitRestored = JsonSaveDocumentCodec.DeserializeData(explicitObj, AotSaveJsonContext.Default.AotSavePayload);

        Assert.Multiple(() =>
        {
            Assert.That(codec.PayloadOptions.IsReadOnly, Is.True);
            Assert.That(restored.Chapter, Is.EqualTo(3));
            Assert.That(restored.PlayerName, Is.EqualTo("Ada"));
            Assert.That(restored.Score, Is.EqualTo(4200));
            Assert.That(explicitRestored.PlayerName, Is.EqualTo("Ada"));
        });
    }

    /// <summary>验证工厂方法支持带解析器的可变选项，并拒绝未配置解析器的选项。</summary>
    [Test]
    public void Codec_FactoryOverloads_ShouldSupportMutableOptionsWithResolverAndRejectReflectionOptions()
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
            Assert.Throws<ArgumentException>(() => _ = new JsonSaveDocumentCodec(new JsonSerializerOptions()));
            Assert.Throws<ArgumentException>(() => _ = JsonSaveDocumentCodec.Create(new JsonSerializerOptions()));
        });
    }

    /// <summary>验证未注册载荷类型立即失败而不回退到反射。</summary>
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

    /// <summary>验证构造函数与工厂方法对空参数抛出 <see cref="ArgumentNullException" />。</summary>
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

    /// <summary>验证 <see cref="RuntimeJsonSerializer" /> 在配置源生成上下文后对未注册类型快速失败。</summary>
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
        var genericDecoded = serializer.Deserialize<AotSavePayload>(genericJson);

        Assert.Multiple(() =>
        {
            Assert.That(options.IsReadOnly, Is.True);
            Assert.That(genericDecoded.Chapter, Is.EqualTo(2));
            Assert.That(genericDecoded.PlayerName, Is.EqualTo("Ren"));
            Assert.Throws<NotSupportedException>(() => serializer.Serialize(new UnregisteredSavePayload { Flag = true }));
            Assert.Throws<InvalidOperationException>(() =>
                serializer.Deserialize<UnregisteredSavePayload>("{\"Flag\":true}"));
        });
    }

    /// <summary>AOT 源生成序列化测试载荷。</summary>
    internal sealed class AotSavePayload : IData
    {
        /// <summary>获取或设置章节编号。</summary>
        public int Chapter
        {
            get; set;
        }

        /// <summary>获取或设置玩家名称。</summary>
        public string PlayerName { get; set; } = string.Empty;

        /// <summary>获取或设置分数。</summary>
        public int Score
        {
            get; set;
        }
    }

    /// <summary>未在源生成上下文中注册的测试载荷，用于验证快速失败语义。</summary>
    internal sealed class UnregisteredSavePayload
    {
        /// <summary>获取或设置测试标志。</summary>
        public bool Flag
        {
            get; set;
        }
    }

    /// <summary>AOT 存档编解码测试专用的源生成 JSON 上下文。</summary>
    [JsonSerializable(typeof(AotSavePayload))]
    internal sealed partial class AotSaveJsonContext : JsonSerializerContext;
}
