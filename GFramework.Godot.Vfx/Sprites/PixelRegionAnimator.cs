// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Sprites;

/// <summary>
///     纯托管像素图集区域动画状态机与脏标记 <see cref="ImageTexture.Update" /> 辅助工具：
///     按帧率推进矩形区域索引（支持循环、单次与往返模式），并仅在帧变化时置位脏标记以规避冗余 GPU 纹理上传。
/// </summary>
public sealed class PixelRegionAnimator
{
    private readonly List<Rect2> _frames = [];
    private double _frameDurationSeconds;
    private double _accumulator;
    private int _direction = 1;

    /// <summary>初始化像素区域动画器。</summary>
    /// <param name="frames">非空的图集区域帧列表。</param>
    /// <param name="fps">播放帧率（默认 <c>10.0</c> FPS）。</param>
    /// <param name="loop">是否循环播放（默认 <see langword="true" />）。</param>
    /// <param name="pingPong">是否采用往返循环模式（仅在 <paramref name="loop" /> 为 <see langword="true" /> 时生效）。</param>
    public PixelRegionAnimator(IEnumerable<Rect2> frames, double fps = 10.0, bool loop = true, bool pingPong = false)
    {
        ArgumentNullException.ThrowIfNull(frames);
        foreach (var frame in frames)
        {
            _frames.Add(frame);
        }

        if (_frames.Count == 0)
        {
            throw new ArgumentException("At least one frame region is required.", nameof(frames));
        }

        SetFps(fps);
        Loop = loop;
        PingPong = pingPong;
        IsDirty = true;
    }

    /// <summary>获取总帧数。</summary>
    public int FrameCount => _frames.Count;

    /// <summary>获取当前帧索引。</summary>
    public int CurrentFrameIndex
    {
        get; private set;
    }

    /// <summary>获取当前激活的图集区域矩形。</summary>
    public Rect2 CurrentRegion => _frames[CurrentFrameIndex];

    /// <summary>获取或设置是否循环播放。</summary>
    public bool Loop
    {
        get;
        set;
    }

    /// <summary>获取或设置是否采用往返播放。</summary>
    public bool PingPong
    {
        get;
        set;
    }

    /// <summary>获取单次播放动画是否已到达尾帧。</summary>
    public bool IsFinished
    {
        get; private set;
    }

    /// <summary>获取自上次消费以来帧区域是否发生变化。</summary>
    public bool IsDirty
    {
        get; private set;
    }

    /// <summary>更新播放帧率。</summary>
    /// <param name="fps">目标帧率（必须为有限正数）。</param>
    public void SetFps(double fps)
    {
        if (!double.IsFinite(fps) || fps <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(fps), fps, "FPS must be a finite positive number.");
        }

        _frameDurationSeconds = 1.0 / fps;
    }

    /// <summary>重置动画回到第 0 帧并置位脏标记。</summary>
    public void Reset()
    {
        CurrentFrameIndex = 0;
        _accumulator = 0.0;
        _direction = 1;
        IsFinished = false;
        IsDirty = true;
    }

    /// <summary>消费并清除当前脏标记。</summary>
    /// <returns>调用前为脏返回 <see langword="true" />。</returns>
    public bool ConsumeDirty()
    {
        if (!IsDirty)
        {
            return false;
        }

        IsDirty = false;
        return true;
    }

    /// <summary>按帧增量推进动画并在帧索引变化时置位 <see cref="IsDirty" />。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧发生了帧索引切换时返回 <see langword="true" />。</returns>
    public bool Update(double deltaSeconds)
    {
        if (IsFinished || !double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return false;
        }

        if (_frames.Count == 1)
        {
            if (Loop)
            {
                return false;
            }

            _accumulator += deltaSeconds;
            if (_accumulator >= _frameDurationSeconds)
            {
                _accumulator = 0.0;
                IsFinished = true;
            }

            return false;
        }

        _accumulator += deltaSeconds;
        var changed = false;
        while (_accumulator >= _frameDurationSeconds)
        {
            _accumulator -= _frameDurationSeconds;
            if (!StepSingleFrame())
            {
                break;
            }

            changed = true;
        }

        if (changed)
        {
            IsDirty = true;
        }

        return changed;
    }

    /// <summary>仅当脏标记为真时将更新后的 <see cref="Image" /> 像素数据上传到已有 <see cref="ImageTexture" />（尺寸一致时零重新分配）。</summary>
    /// <param name="texture">目标 GPU 纹理引用（尺寸不匹配或为空时重建）。</param>
    /// <param name="source">最新 CPU 像素缓冲图像。</param>
    /// <param name="dirty">外部脏标记；成功上传后自动清零。</param>
    /// <returns>实际执行了纹理上传或创建时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Calls live Godot ImageTexture.Update GPU upload APIs.")]
    public static bool ApplyDirtyImageUpdate(ref ImageTexture? texture, Image source, ref bool dirty)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!dirty)
        {
            return false;
        }

        dirty = false;
        if (texture is null ||
            !GodotObject.IsInstanceValid(texture) ||
            texture.GetWidth() != source.GetWidth() ||
            texture.GetHeight() != source.GetHeight() ||
            texture.GetFormat() != source.GetFormat())
        {
            texture = ImageTexture.CreateFromImage(source);
            return true;
        }

        texture.Update(source);
        return true;
    }

    private bool StepSingleFrame()
    {
        var next = CurrentFrameIndex + _direction;
        if (next >= 0 && next < _frames.Count)
        {
            CurrentFrameIndex = next;
            return true;
        }

        if (!Loop)
        {
            CurrentFrameIndex = _frames.Count - 1;
            IsFinished = true;
            return false;
        }

        if (PingPong)
        {
            _direction = -_direction;
            CurrentFrameIndex = Math.Clamp(CurrentFrameIndex + _direction, 0, _frames.Count - 1);
            return true;
        }

        CurrentFrameIndex = 0;
        return true;
    }
}
