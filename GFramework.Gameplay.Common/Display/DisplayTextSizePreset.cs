// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     表示基于显示器人机工学规则推荐的文字缩放档位。
/// </summary>
public enum DisplayTextSizePreset
{
    /// <summary>标准桌面可读字号（档位索引 <c>0</c>）。</summary>
    Standard = 0,

    /// <summary>大字号模式，适合小尺寸高分屏或近距掌机设备（档位索引 <c>1</c>）。</summary>
    Large = 1,

    /// <summary>超大字号模式，适合超紧凑掌机或远距客厅显示场景（档位索引 <c>2</c>）。</summary>
    ExtraLarge = 2,
}
