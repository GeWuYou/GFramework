// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     可复用、自动按 2 的幂扩容的 2D <see cref="MultiMesh" /> 批量绘制缓冲区：
///     通过每帧 <see cref="BeginFrame" /> -&gt; <see cref="Push" /> -&gt; <see cref="Flush" /> 流程，
///     以单一 Draw Call 高效渲染成百上千个弹幕、血条、粒子片元或地面标记，避免每帧增删节点。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Mutates live Godot MultiMesh native GPU buffers.")]
public sealed class GodotMultiMesh2DBuffer
{
    private readonly MultiMesh _multiMesh;
    private readonly bool _useColors;
    private readonly bool _useCustomData;
    private Transform2D[] _transforms;
    private Color[] _colors;
    private Color[] _customData;
    private int _count;

    /// <summary>初始化 2D 批量实例缓冲区并配置关联的 <see cref="MultiMesh" />。</summary>
    /// <param name="multiMesh">目标 <see cref="MultiMesh" /> 资源。</param>
    /// <param name="initialCapacity">初始实例容量（默认 <c>64</c>）。</param>
    /// <param name="useColors">是否启用每实例颜色缓冲。</param>
    /// <param name="useCustomData">是否启用每实例自定义 4 通道着色器数据缓冲。</param>
    public GodotMultiMesh2DBuffer(
        MultiMesh multiMesh,
        int initialCapacity = 64,
        bool useColors = true,
        bool useCustomData = false)
    {
        ArgumentNullException.ThrowIfNull(multiMesh);
        ArgumentOutOfRangeException.ThrowIfLessThan(initialCapacity, 1);

        _multiMesh = multiMesh;
        _useColors = useColors;
        _useCustomData = useCustomData;
        _transforms = new Transform2D[initialCapacity];
        _colors = useColors ? new Color[initialCapacity] : [];
        _customData = useCustomData ? new Color[initialCapacity] : [];

        _multiMesh.TransformFormat = MultiMesh.TransformFormatEnum.Transform2D;
        _multiMesh.UseColors = useColors;
        _multiMesh.UseCustomData = useCustomData;
        _multiMesh.InstanceCount = initialCapacity;
        _multiMesh.VisibleInstanceCount = 0;
    }

    /// <summary>获取当前帧已压入的实例数量。</summary>
    public int Count => _count;

    /// <summary>获取当前缓冲区容量。</summary>
    public int Capacity => _transforms.Length;

    /// <summary>重置当前帧写入游标，准备写入新一帧实例数据。</summary>
    public void BeginFrame() => _count = 0;

    /// <summary>向当前帧缓冲区追加一个 2D 实例变换与可选颜色及自定义数据。</summary>
    /// <param name="transform">2D 局部变换矩阵。</param>
    /// <param name="color">可选实例调制颜色（仅在启用 <c>useColors</c> 时写入）。</param>
    /// <param name="customData">可选实例自定义着色器数据（仅在启用 <c>useCustomData</c> 时写入）。</param>
    public void Push(Transform2D transform, Color? color = null, Color? customData = null)
    {
        if (_count >= _transforms.Length)
        {
            GrowCapacity(_transforms.Length * 2);
        }

        var idx = _count++;
        _transforms[idx] = transform;
        if (_useColors)
        {
            _colors[idx] = color ?? Colors.White;
        }

        if (_useCustomData)
        {
            _customData[idx] = customData ?? Colors.Transparent;
        }
    }

    /// <summary>将本帧压入的全部实例提交到 <see cref="MultiMesh" /> 并更新 <see cref="MultiMesh.VisibleInstanceCount" />。</summary>
    public void Flush()
    {
        if (!GodotObject.IsInstanceValid(_multiMesh))
        {
            return;
        }

        if (_multiMesh.InstanceCount < _transforms.Length)
        {
            _multiMesh.InstanceCount = _transforms.Length;
        }

        for (var i = 0; i < _count; i++)
        {
            _multiMesh.SetInstanceTransform2D(i, _transforms[i]);
            if (_useColors)
            {
                _multiMesh.SetInstanceColor(i, _colors[i]);
            }

            if (_useCustomData)
            {
                _multiMesh.SetInstanceCustomData(i, _customData[i]);
            }
        }

        _multiMesh.VisibleInstanceCount = _count;
    }

    /// <summary>计算按 2 的幂向上增长的目标容量（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="currentCapacity">当前容量。</param>
    /// <param name="requiredCount">所需最小容量。</param>
    /// <returns>不小于 <paramref name="requiredCount" /> 的目标容量。</returns>
    public static int ComputeNextCapacity(int currentCapacity, int requiredCount)
    {
        var capacity = Math.Max(1, currentCapacity);
        while (capacity < requiredCount)
        {
            capacity = capacity > (int.MaxValue / 2) ? int.MaxValue : capacity * 2;
        }

        return capacity;
    }

    private void GrowCapacity(int minCapacity)
    {
        var next = ComputeNextCapacity(_transforms.Length, minCapacity);
        Array.Resize(ref _transforms, next);
        if (_useColors)
        {
            Array.Resize(ref _colors, next);
        }

        if (_useCustomData)
        {
            Array.Resize(ref _customData, next);
        }
    }
}
