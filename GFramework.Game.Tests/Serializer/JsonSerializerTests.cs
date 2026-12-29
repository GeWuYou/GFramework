// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Game.Tests.Serializer;

/// <summary>验证零反射 <see cref="GameJsonSerializer" /> 在源生成上下文、显式 <c>JsonTypeInfo&lt;T&gt;</c>、自定义转换器及缺失解析器拒绝上的契约。</summary>
[TestFixture]
[Category("Unit")]
public sealed partial class JsonSerializerTests
{
    private static GameJsonSerializer CreateSerializer() => new(SerializerTestsJsonContext.Default);

    /// <summary>验证未配置 <see cref="System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver" /> 的选项被构造期严格拒绝。</summary>
    [Test]
    public void Constructor_WithoutTypeInfoResolver_Should_ThrowArgumentException()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new GameJsonSerializer((System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new GameJsonSerializer((JsonSerializerOptions)null!));
            Assert.Throws<ArgumentException>(() => _ = new GameJsonSerializer(new JsonSerializerOptions()));
        });
    }

    /// <summary>验证常规对象序列化与反序列化往返（含显式 JsonTypeInfo 重载）。</summary>
    [Test]
    public void Serialize_And_Deserialize_Should_RoundTrip_Object()
    {
        var serializer = CreateSerializer();
        var original = new PlayerStateStub
        {
            Name = "Player1",
            Level = 7,
        };

        var json = serializer.Serialize(original);
        var restored = serializer.Deserialize<PlayerStateStub>(json);
        var explicitJson = GameJsonSerializer.Serialize(original, SerializerTestsJsonContext.Default.PlayerStateStub);
        var explicitRestored = GameJsonSerializer.Deserialize(explicitJson, SerializerTestsJsonContext.Default.PlayerStateStub);

        Assert.Multiple(() =>
        {
            Assert.That(restored.Name, Is.EqualTo("Player1"));
            Assert.That(restored.Level, Is.EqualTo(7));
            Assert.That(explicitRestored.Name, Is.EqualTo("Player1"));
            Assert.That(explicitRestored.Level, Is.EqualTo(7));
        });
    }

    /// <summary>验证注入的 <see cref="JsonSerializerOptions" /> 被正确遵循。</summary>
    [Test]
    public void Serialize_Should_Honor_Injected_Options()
    {
        var serializer = new GameJsonSerializer(new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = SerializerTestsJsonContext.Default,
        });

        var json = serializer.Serialize(new OptionalStateStub
        {
            Name = "Configured",
            Description = null,
        });

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain(Environment.NewLine));
            Assert.That(json, Does.Contain("\"Name\": \"Configured\""));
            Assert.That(json, Does.Not.Contain("Description"));
        });
    }

    /// <summary>验证 <see cref="GameJsonSerializer.Options" /> 与 <see cref="GameJsonSerializer.Converters" /> 暴露活动配置实例。</summary>
    [Test]
    public void Options_And_Converters_Should_Expose_Live_Configuration_Instance()
    {
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = SerializerTestsJsonContext.Default,
        };
        var serializer = new GameJsonSerializer(options);

        Assert.Multiple(() =>
        {
            Assert.That(serializer.Options, Is.SameAs(options));
            Assert.That(serializer.Converters, Is.SameAs(options.Converters));
        });
    }

    /// <summary>验证自定义 <see cref="JsonConverter{T}" /> 生效于序列化与反序列化。</summary>
    [Test]
    public void Converters_Should_Be_Used_For_Serialization_And_Deserialization()
    {
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = SerializerTestsJsonContext.Default,
        };
        options.Converters.Add(new CoordinateStubConverter());
        var serializer = new GameJsonSerializer(options);

        var json = serializer.Serialize(new CoordinateStub { X = 3, Y = 9 });
        var restored = serializer.Deserialize<CoordinateStub>(json);

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo("\"3:9\""));
            Assert.That(restored.X, Is.EqualTo(3));
            Assert.That(restored.Y, Is.EqualTo(9));
        });
    }

    /// <summary>验证非法 JSON 反序列化时抛出包含目标类型上下文的 <see cref="InvalidOperationException" />。</summary>
    [Test]
    public void Deserialize_Should_Throw_With_Target_Type_Context_When_Json_Is_Invalid()
    {
        var serializer = CreateSerializer();

        var exception =
            Assert.Throws<InvalidOperationException>(() => serializer.Deserialize<PlayerStateStub>("{invalid json}"));

        Assert.Multiple(() =>
        {
            Assert.That(exception, Is.Not.Null);
            Assert.That(exception!.Message, Does.Contain(typeof(PlayerStateStub).FullName));
            Assert.That(exception.InnerException, Is.Not.Null);
        });
    }

    /// <summary>验证运行时类型反序列化在非法 JSON 时抛出含类型信息的异常。</summary>
    [Test]
    public void Deserialize_With_Runtime_Type_Should_Throw_With_Target_Type_Context_When_Json_Is_Invalid()
    {
        var serializer = CreateSerializer();

        var targetType = typeof(PlayerStateStub);
        var exception =
            Assert.Throws<InvalidOperationException>(() =>
                serializer.Deserialize("{invalid json}", targetType));

        Assert.Multiple(() =>
        {
            Assert.That(exception, Is.Not.Null);
            Assert.That(exception!.Message, Does.Contain(typeof(PlayerStateStub).FullName));
            Assert.That(exception.InnerException, Is.Not.Null);
        });
    }

    /// <summary>验证运行时类型反序列化返回准确目标类型实例。</summary>
    [Test]
    public void Deserialize_With_Runtime_Type_Should_Return_Target_Runtime_Type()
    {
        var serializer = CreateSerializer();

        var targetType = typeof(PlayerStateStub);
        var restored = serializer.Deserialize("{\"Name\":\"Runtime\",\"Level\":11}", targetType);

        Assert.That(restored, Is.TypeOf<PlayerStateStub>());
        Assert.That(((PlayerStateStub)restored).Level, Is.EqualTo(11));
    }

    /// <summary>验证运行时类型序列化支持 null 输入。</summary>
    [Test]
    public void Serialize_With_Runtime_Type_Should_Allow_Null_Object()
    {
        var serializer = CreateSerializer();

        var json = serializer.Serialize(null!, typeof(PlayerStateStub));

        Assert.That(json, Is.EqualTo("null"));
    }

    /// <summary>验证空白输入保留 <see cref="ArgumentException" /> 契约。</summary>
    [Test]
    public void Deserialize_Should_Preserve_ArgumentException_For_Invalid_Input_Arguments()
    {
        var serializer = CreateSerializer();

        var exception = Assert.Throws<ArgumentException>(() => serializer.Deserialize<PlayerStateStub>(string.Empty));

        Assert.That(exception, Is.Not.Null);
    }

    /// <summary>用于序列化测试的玩家状态桩模型。</summary>
    internal sealed class PlayerStateStub
    {
        /// <summary>获取或设置玩家名称。</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>获取或设置玩家等级。</summary>
        public int Level
        {
            get; set;
        }
    }

    /// <summary>用于可空字段序列化测试的桩模型。</summary>
    internal sealed class OptionalStateStub
    {
        /// <summary>获取或设置名称。</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>获取或设置可选描述。</summary>
        public string? Description
        {
            get; set;
        }
    }

    /// <summary>用于自定义转换器序列化测试的二维坐标桩模型。</summary>
    internal sealed class CoordinateStub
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

    private sealed class CoordinateStubConverter : JsonConverter<CoordinateStub>
    {
        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, CoordinateStub value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(string.Create(CultureInfo.InvariantCulture, $"{value.X}:{value.Y}"));
        }

        /// <inheritdoc />
        public override CoordinateStub Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            var raw = reader.GetString() ?? throw new JsonException("Coordinate value cannot be null.");
            var parts = raw.Split(':');
            return new CoordinateStub
            {
                X = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Y = int.Parse(parts[1], CultureInfo.InvariantCulture),
            };
        }
    }

    /// <summary>序列化单元测试专用的源生成 JSON 上下文。</summary>
    [JsonSerializable(typeof(PlayerStateStub))]
    [JsonSerializable(typeof(OptionalStateStub))]
    [JsonSerializable(typeof(CoordinateStub))]
    internal sealed partial class SerializerTestsJsonContext : JsonSerializerContext;
}
