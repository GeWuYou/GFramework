// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     表示一条世界空间飘字的零分配只读值类型快照，用于热路径遍历与渲染避免逐帧堆分配。
/// </summary>
/// <param name="Id">单调递增唯一标识。</param>
/// <param name="TargetId">可选目标实体标识。</param>
/// <param name="Category">飘字语义分类。</param>
/// <param name="Amount">当前累计数值。</param>
/// <param name="DisplayText">最终渲染文本。</param>
/// <param name="WorldPosition">当前世界坐标。</param>
/// <param name="Color">文字颜色。</param>
/// <param name="Scale">文字缩放倍率。</param>
/// <param name="AgeSeconds">已存活时长（秒）。</param>
/// <param name="LifetimeSeconds">总存活时长（秒）。</param>
/// <param name="StyleOverride">可选单条目弹性过冲与描边覆写参数。</param>
public readonly record struct FloatingTextSnapshot(
    long Id,
    long TargetId,
    string Category,
    double Amount,
    string DisplayText,
    Vector2 WorldPosition,
    Color Color,
    float Scale,
    double AgeSeconds,
    double LifetimeSeconds,
    FloatingTextStyleOverride StyleOverride = default)
{
    /// <summary>获取归一化生命周期进度（<c>[0, 1]</c>）。</summary>
    public float NormalizedAge => LifetimeSeconds <= 0.0
        ? 1f
        : Math.Clamp((float)(AgeSeconds / LifetimeSeconds), 0f, 1f);

    /// <summary>获取当前建议不透明度（尾部 30% 线性淡出）。</summary>
    public float Alpha
    {
        get
        {
            var t = NormalizedAge;
            return t <= 0.7f ? 1f : Math.Clamp((1f - t) / 0.3f, 0f, 1f);
        }
    }

    /// <summary>转换为兼容既有只读列表契约的 <see cref="FloatingTextEntry" /> 实例。</summary>
    /// <returns>对应的 <see cref="FloatingTextEntry" />。</returns>
    public FloatingTextEntry ToEntry()
    {
        var entry = new FloatingTextEntry(
            Id,
            TargetId,
            Category,
            Amount,
            DisplayText,
            WorldPosition,
            Color,
            Scale,
            AgeSeconds,
            LifetimeSeconds);
        return StyleOverride.Equals(default) ? entry : entry.WithStyleOverride(StyleOverride);
    }
}
