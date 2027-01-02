// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     分辨率归一化的四档二维缩放细节层级（从近景全细节到极远景战略清晰模式）。
/// </summary>
public enum ZoomLodTier
{
    /// <summary>近景全细节档：保留完整材质细节、微装饰、完整光照与逐帧动效。</summary>
    Close = 0,

    /// <summary>中景运行档：裁剪次级微装饰并对低频地表/环境层适度降频。</summary>
    Medium = 1,

    /// <summary>远景战区档：关闭高开销阴影、天气与细碎摆件，降低着色器采样与更新频率。</summary>
    Far = 2,

    /// <summary>极远景战略档：切入低开销宏观底图与等屏尺寸战略图标，旁路高开销离屏光照与体积特效。</summary>
    Strategic = 3,
}
