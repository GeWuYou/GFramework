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

    /// <summary>
    ///     验证 <see cref="GodotAudioService.ResolveSpatial2DMaxDistance" /> 正确同步 <see cref="AudioSpatialOptions.MaxDistance" />，
    ///     并在未开启超距剔除时扩展听距以避免原生 2D 播放器过早截断远距声音。
    /// </summary>
    [Test]
    public void ResolveSpatial2DMaxDistance_ShouldSyncOptionsAndAvoidPrematureCullWhenDisabled()
    {
        var culledOptions = new AudioSpatialOptions { MaxDistance = 1200f, CullBeyondMaxDistance = true };
        var nonCulledOptions = new AudioSpatialOptions { MaxDistance = 1600f, CullBeyondMaxDistance = false };

        Assert.Multiple(() =>
        {
            Assert.That(GodotAudioService.ResolveSpatial2DMaxDistance(spatialOptions: null, 2400f, 500f), Is.EqualTo(2400f));
            Assert.That(GodotAudioService.ResolveSpatial2DMaxDistance(spatialOptions: null, float.NaN, 500f), Is.EqualTo(2000f));
            Assert.That(GodotAudioService.ResolveSpatial2DMaxDistance(culledOptions, 2000f, 800f), Is.EqualTo(1200f));
            Assert.That(GodotAudioService.ResolveSpatial2DMaxDistance(nonCulledOptions, 2000f, 900f), Is.EqualTo(1600f));
            Assert.That(GodotAudioService.ResolveSpatial2DMaxDistance(nonCulledOptions, 2000f, 2500f), Is.EqualTo(2501f));
        });
    }
}
