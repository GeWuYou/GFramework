// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     单帧只读二维缩放细节分级（Zoom-LOD）求值快照：零分配承载当前档位、等效缩放倍率、单世界单元屏幕像素与帧率压力状态。
/// </summary>
/// <param name="Tier">当前生效的缩放细节档位。</param>
/// <param name="Mode">当前生效的用户分级策略偏好。</param>
/// <param name="ActualZoom">原始相机缩放倍率。</param>
/// <param name="EffectiveZoom">按基准视口高度归一化后的等效缩放倍率。</param>
/// <param name="UnitScreenPx">单个参考世界单元在当前物理/等效视口下占据的屏幕像素宽度。</param>
/// <param name="UnderFramePressure">本次求值是否叠加了持续帧率压力偏移。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ZoomLodSnapshot(
    ZoomLodTier Tier,
    ZoomLodMode Mode,
    float ActualZoom,
    float EffectiveZoom,
    float UnitScreenPx,
    bool UnderFramePressure)
{
    /// <summary>获取默认近景全细节快照（1.0x 缩放、32px 参考单元）。</summary>
    public static ZoomLodSnapshot FullDetail
    {
        get;
    } = new(
        ZoomLodTier.Close,
        ZoomLodMode.Auto,
        ActualZoom: 1f,
        EffectiveZoom: 1f,
        UnitScreenPx: 32f,
        UnderFramePressure: false);

    /// <summary>获取便于传递至着色器 Uniform（如 <c>u_lod_tier</c>）的整数档位索引（<c>0..3</c>）。</summary>
    public int TierIndex => (int)Tier;
}
