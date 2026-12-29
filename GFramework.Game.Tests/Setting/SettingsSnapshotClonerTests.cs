// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Setting;

namespace GFramework.Game.Tests.Setting;

/// <summary>
///     验证零反射 NativeAOT 实现的 <see cref="SettingsSnapshotCloner" /> 在泛型、
///     <see cref="ICloneable" />、非 <see cref="ICloneable" /> 运行时类型与异常克隆实现上的快照克隆契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SettingsSnapshotClonerTests
{
    /// <summary>
    ///     验证泛型 <see cref="SettingsSnapshotCloner.Create{T}" /> 对普通设置类通过 <c>new T()</c> + <c>LoadFrom</c> 生成隔离副本。
    /// </summary>
    [Test]
    public void CreateGeneric_PlainSettingsClass_ShouldProduceDetachedCopy()
    {
        var cloner = SettingsSnapshotCloner.Create<PlainSettingsData>();
        var live = new PlainSettingsData { Volume = 0.75f };

        var snapshot = (PlainSettingsData)cloner(live);
        live.Volume = 0.1f;

        Assert.Multiple(() =>
        {
            Assert.That(snapshot, Is.Not.SameAs(live));
            Assert.That(snapshot.Volume, Is.EqualTo(0.75f));
        });
    }

    /// <summary>
    ///     验证运行时类型入口对实现 <see cref="ICloneable" /> 的类型直接调用 <see cref="ICloneable.Clone" />。
    /// </summary>
    [Test]
    public void CreateByType_CloneableSettingsClass_ShouldUseICloneable()
    {
        var cloner = SettingsSnapshotCloner.Create(typeof(CloneableSettingsData));
        var live = new CloneableSettingsData("en-US");

        var snapshot = (CloneableSettingsData)cloner(live);
        live.Locale = "zh-CN";

        Assert.Multiple(() =>
        {
            Assert.That(snapshot, Is.Not.SameAs(live));
            Assert.That(snapshot.Locale, Is.EqualTo("en-US"));
            Assert.That(snapshot.ClonedViaInterface, Is.True);
        });
    }

    /// <summary>
    ///     验证运行时类型入口不走反射构造：未实现 <see cref="ICloneable" /> 的类与值类型在克隆时抛出 <see cref="NotSupportedException" />。
    /// </summary>
    [Test]
    public void CreateByType_NonCloneableTypes_ShouldThrowNotSupportedException()
    {
        Type plainType = typeof(UncachedPlainSettingsData);
        var plainCloner = SettingsSnapshotCloner.Create(plainType);
        var valueCloner = SettingsSnapshotCloner.Create(typeof(ValueSettingsData));
        var noDefaultCloner = SettingsSnapshotCloner.Create(typeof(NoDefaultCtorSettingsData));

        Assert.Multiple(() =>
        {
            Assert.Throws<NotSupportedException>(() => _ = plainCloner(new UncachedPlainSettingsData { Volume = 0.42f }));
            Assert.Throws<NotSupportedException>(() => _ = valueCloner(new ValueSettingsData { Brightness = 80 }));
            Assert.Throws<NotSupportedException>(() => _ = noDefaultCloner(new NoDefaultCtorSettingsData("custom")));
        });
    }

    /// <summary>
    ///     验证有缺陷的 <see cref="ICloneable.Clone" />（返回 <see langword="null" />、返回自身或返回不兼容类型）会被严格拒绝。
    /// </summary>
    [Test]
    public void CreateByType_InvalidICloneableImplementations_ShouldThrowInvalidOperationException()
    {
        var nullCloner = SettingsSnapshotCloner.Create(typeof(BrokenCloneableSettingsData));

        Assert.Multiple(() =>
        {
            Assert.Throws<InvalidOperationException>(() => _ = nullCloner(new BrokenCloneableSettingsData(BrokenCloneMode.ReturnNull)));
            Assert.Throws<InvalidOperationException>(() => _ = nullCloner(new BrokenCloneableSettingsData(BrokenCloneMode.ReturnSelf)));
            Assert.Throws<InvalidOperationException>(() => _ = nullCloner(new BrokenCloneableSettingsData(BrokenCloneMode.ReturnWrongType)));
        });
    }

    private sealed class UncachedPlainSettingsData : ISettingsData
    {
        /// <summary>Gets or sets the configured volume.</summary>
        public float Volume { get; set; } = 1.0f;

        /// <inheritdoc />
        public int Version => 1;

        /// <inheritdoc />
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset() => Volume = 1.0f;

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is UncachedPlainSettingsData other)
            {
                Volume = other.Volume;
            }
        }
    }

    private sealed class PlainSettingsData : ISettingsData
    {
        /// <summary>Gets or sets the configured volume.</summary>
        public float Volume { get; set; } = 1.0f;

        /// <inheritdoc />
        public int Version => 1;

        /// <inheritdoc />
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset() => Volume = 1.0f;

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is PlainSettingsData other)
            {
                Volume = other.Volume;
            }
        }
    }

    private sealed class CloneableSettingsData(string locale, bool clonedViaInterface = false) : ISettingsData, ICloneable
    {
        /// <summary>Gets or sets the active locale.</summary>
        public string Locale { get; set; } = locale;

        /// <summary>Gets whether this instance was produced via <see cref="ICloneable.Clone" />.</summary>
        public bool ClonedViaInterface { get; } = clonedViaInterface;

        /// <inheritdoc />
        public int Version => 1;

        /// <inheritdoc />
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset() => Locale = "en-US";

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is CloneableSettingsData other)
            {
                Locale = other.Locale;
            }
        }

        /// <inheritdoc />
        public object Clone() => new CloneableSettingsData(Locale, clonedViaInterface: true);
    }

    private struct ValueSettingsData : ISettingsData
    {
        /// <summary>Gets or sets the display brightness.</summary>
        public int Brightness
        {
            get; set;
        }

        /// <inheritdoc />
        public readonly int Version => 1;

        /// <inheritdoc />
        public DateTime LastModified
        {
            get; set;
        }

        /// <inheritdoc />
        public void Reset() => Brightness = 50;

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is ValueSettingsData other)
            {
                Brightness = other.Brightness;
            }
        }
    }

    private sealed class NoDefaultCtorSettingsData(string tag) : ISettingsData
    {
        /// <summary>Gets the immutable tag.</summary>
        public string Tag { get; } = tag;

        /// <inheritdoc />
        public int Version => 1;

        /// <inheritdoc />
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            _ = source;
        }
    }

    private enum BrokenCloneMode
    {
        /// <summary>Return <see langword="null" /> from <see cref="ICloneable.Clone" />.</summary>
        ReturnNull,

        /// <summary>Return <see langword="this" /> from <see cref="ICloneable.Clone" />.</summary>
        ReturnSelf,

        /// <summary>Return an incompatible settings instance from <see cref="ICloneable.Clone" />.</summary>
        ReturnWrongType,
    }

    private sealed class BrokenCloneableSettingsData(BrokenCloneMode mode) : ISettingsData, ICloneable
    {
        /// <inheritdoc />
        public int Version => 1;

        /// <inheritdoc />
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            _ = source;
        }

        /// <inheritdoc />
        public object Clone() => mode switch
        {
            BrokenCloneMode.ReturnNull => null!,
            BrokenCloneMode.ReturnSelf => this,
            _ => new PlainSettingsData(),
        };
    }
}
