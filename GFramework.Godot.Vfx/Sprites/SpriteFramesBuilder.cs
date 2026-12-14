// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using Godot;

namespace GFramework.Godot.Vfx.Sprites;

/// <summary>
///     薄 Godot 适配器：依据 <see cref="SpriteSheetSpec" /> 与已加载的 <see cref="Texture2D" /> 图集，
///     以零像素拷贝的 <see cref="AtlasTexture" /> 区域切片构建 <see cref="SpriteFrames" />。
/// </summary>
public static class SpriteFramesBuilder
{
    /// <summary>
    ///     按图集规范与纹理实例构建完整的 <see cref="SpriteFrames" /> 资源。
    /// </summary>
    /// <param name="spec">已校验或待校验的精灵图集规范。</param>
    /// <param name="atlas">已加载的图集纹理资源。</param>
    /// <returns>包含全部动画切片与帧率/循环配置的 <see cref="SpriteFrames" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="spec" /> 或 <paramref name="atlas" /> 为 <see langword="null" /> 时抛出。</exception>
    public static SpriteFrames Build(SpriteSheetSpec spec, Texture2D atlas)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(atlas);
        spec.Validate(nameof(spec));

        var frames = new SpriteFrames();
        if (frames.HasAnimation("default"))
        {
            frames.RemoveAnimation("default");
        }

        foreach (var animation in spec.Animations)
        {
            var animName = new StringName(animation.Name);
            frames.AddAnimation(animName);
            frames.SetAnimationSpeed(animName, animation.Fps);
            frames.SetAnimationLoopMode(
                animName,
                animation.Loop ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);

            for (var i = 0; i < animation.FrameCount; i++)
            {
                var col = animation.StartColumn + i;
                var slice = new AtlasTexture
                {
                    Atlas = atlas,
                    Region = new Rect2(
                        col * spec.FrameWidth,
                        animation.Row * spec.FrameHeight,
                        spec.FrameWidth,
                        spec.FrameHeight),
                    FilterClip = true,
                };
                frames.AddFrame(animName, slice);
            }
        }

        return frames;
    }
}
