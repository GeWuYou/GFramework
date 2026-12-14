// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;

namespace GFramework.Godot.Tests.Audio;

/// <summary>
///     验证 <see cref="AudioSpatialCalculator" /> 的 2D 距离衰减、立体声声像与超距剔除逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AudioSpatialCalculatorTests
{
    /// <summary>
    ///     验证参考半径内零衰减、中距平滑衰减、声像夹取以及启用剔除后的超距标记。
    /// </summary>
    [Test]
    public void Compute_Should_CalculateDistanceAttenuationPanAndCulling()
    {
        var options = new AudioSpatialOptions
        {
            ReferenceDistance = 100f,
            MaxDistance = 500f,
            MaxAttenuationDb = 12f,
            PanHalfWidth = 400f,
            CullBeyondMaxDistance = true,
        };

        var near = AudioSpatialCalculator.Compute(150f, 0f, 100f, 0f, options);
        var midLeft = AudioSpatialCalculator.Compute(-100f, 0f, 100f, 0f, options);
        var far = AudioSpatialCalculator.Compute(900f, 0f, 100f, 0f, options);

        Assert.Multiple(() =>
        {
            Assert.That(near.IsCulled, Is.False);
            Assert.That(near.GainDbOffset, Is.EqualTo(0f));
            Assert.That(near.Pan, Is.EqualTo(0.125f).Within(1e-4f));

            Assert.That(midLeft.IsCulled, Is.False);
            Assert.That(midLeft.GainDbOffset, Is.LessThan(0f));
            Assert.That(midLeft.GainDbOffset, Is.GreaterThan(-12f));
            Assert.That(midLeft.Pan, Is.EqualTo(-0.5f).Within(1e-4f));

            Assert.That(far.IsCulled, Is.True);
            Assert.That(far.GainDbOffset, Is.EqualTo(-12f));
            Assert.That(far.Pan, Is.EqualTo(1f));
        });
    }

    /// <summary>
    ///     验证小于一个世界单位的有限正数衰减区间与声像半宽不会被错误抬升为 1。
    /// </summary>
    [Test]
    public void Compute_Should_PreserveSubUnitDistancesAndPanHalfWidth()
    {
        var options = new AudioSpatialOptions
        {
            ReferenceDistance = 0f,
            MaxDistance = 0.5f,
            MaxAttenuationDb = 12f,
            PanHalfWidth = 0.5f,
            CullBeyondMaxDistance = true,
        };

        var atEdge = AudioSpatialCalculator.Compute(0.5f, 0f, 0f, 0f, options);
        var beyond = AudioSpatialCalculator.Compute(0.75f, 0f, 0f, 0f, options);

        Assert.Multiple(() =>
        {
            Assert.That(atEdge.IsCulled, Is.False);
            Assert.That(atEdge.GainDbOffset, Is.EqualTo(-12f).Within(1e-4f));
            Assert.That(atEdge.Pan, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(beyond.IsCulled, Is.True);
        });
    }
}
