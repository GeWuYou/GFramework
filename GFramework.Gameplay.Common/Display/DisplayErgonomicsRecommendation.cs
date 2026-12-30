// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     封装首次启动显示器人机工学评估的推荐结果，供设置初始化或界面缩放协调器消费。
/// </summary>
/// <param name="TextSizePreset">推荐的文字字号档位枚举。</param>
/// <param name="TextScaleIndex">与无障碍设置对齐的文字缩放档位索引（<c>0</c>=Standard，<c>1</c>=Large，<c>2</c>=ExtraLarge）。</param>
/// <param name="RecommendedUiScale">推荐的全局界面缩放倍率（已夹取至 <c>[0.75, 1.5]</c>）。</param>
/// <param name="DiagonalInches">估算的屏幕物理对角线尺寸（英寸）；DPI 无效时为 <c>0</c>。</param>
/// <param name="IsHandheldFormFactor">是否识别为掌机形态（例如 Steam Deck 或 7 英寸级别高分小屏）。</param>
/// <param name="ReasonCode">便于诊断日志与遥测记录的稳定推荐原因码。</param>
public sealed record DisplayErgonomicsRecommendation(
    DisplayTextSizePreset TextSizePreset,
    int TextScaleIndex,
    float RecommendedUiScale,
    float DiagonalInches,
    bool IsHandheldFormFactor,
    string ReasonCode);
