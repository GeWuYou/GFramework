// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     眨眼叠层时间窗口与眼部区域规范。
/// </summary>
public sealed class PortraitBlinkSpec
{
    /// <summary>
    ///     获取或设置关联的头部图层标识（可选）。
    /// </summary>
    public string? HeadLayerId
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置眨眼覆盖的眼部椭圆集合。
    /// </summary>
    public IReadOnlyList<PortraitEyeEllipse> EyeEllipses { get; set; } = [];

    /// <summary>
    ///     获取或设置单次完整眨眼持续时长（秒，必须为正数，默认 <c>0.16f</c>）。
    /// </summary>
    public float BlinkDurationSec { get; set; } = 0.16f;

    /// <summary>
    ///     获取或设置眨眼闭眼峰值在主循环内的归一化相位（范围 <c>[0, 1]</c>，默认 <c>0.5f</c>）。
    /// </summary>
    public float BlinkPhase { get; set; } = 0.5f;

    /// <summary>
    ///     校验眨眼时长、峰值相位与全部眼部椭圆参数的合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException"><see cref="HeadLayerId" /> 为空白字符串或 <see cref="EyeEllipses" /> 为空引用时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">时长、相位或椭圆参数越界时抛出。</exception>
    public void Validate(string paramName = "blink")
    {
        if (HeadLayerId is not null && string.IsNullOrWhiteSpace(HeadLayerId))
        {
            throw new ArgumentException("PortraitBlinkSpec.HeadLayerId cannot be whitespace when specified.", paramName);
        }

        if (EyeEllipses is null)
        {
            throw new ArgumentException("PortraitBlinkSpec.EyeEllipses cannot be null.", paramName);
        }

        for (var i = 0; i < EyeEllipses.Count; i++)
        {
            EyeEllipses[i].Validate(paramName);
        }

        if (!float.IsFinite(BlinkDurationSec) || BlinkDurationSec <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitBlinkSpec.BlinkDurationSec must be finite and > 0.");
        }

        if (!float.IsFinite(BlinkPhase) || BlinkPhase < 0f || BlinkPhase > 1f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitBlinkSpec.BlinkPhase must lie within [0, 1].");
        }
    }
}
