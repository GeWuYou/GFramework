// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     纯托管分层立绘骨架规范，定义画布尺寸、无缝循环时长、网格细分密度以及全部有序图层声明。
/// </summary>
public sealed class PortraitRigSpec
{
    /// <summary>
    ///     当前支持的分层立绘骨架清单 schema 版本号。
    /// </summary>
    public const int SupportedSchemaVersion = 1;

    /// <summary>
    ///     允许的最小网格细分列/行数。
    /// </summary>
    public const int MinGridSubdivisions = 2;

    /// <summary>
    ///     允许的最大网格细分列/行数。
    /// </summary>
    public const int MaxGridSubdivisions = 32;

    /// <summary>
    ///     获取或设置清单 schema 版本号（固定为 <see cref="SupportedSchemaVersion" />）。
    /// </summary>
    public int SchemaVersion { get; set; } = SupportedSchemaVersion;

    /// <summary>
    ///     获取或设置逻辑画布宽度（像素，必须为正数，默认 <c>1024</c>）。
    /// </summary>
    public int CanvasWidth { get; set; } = 1024;

    /// <summary>
    ///     获取或设置逻辑画布高度（像素，必须为正数，默认 <c>1024</c>）。
    /// </summary>
    public int CanvasHeight { get; set; } = 1024;

    /// <summary>
    ///     获取或设置主动画无缝循环周期（秒，必须为正有限数，默认 <c>4.0</c>）。
    /// </summary>
    public double LoopDurationSeconds { get; set; } = 4.0d;

    /// <summary>
    ///     获取或设置图层变形网格列数（范围 <c>[2, 32]</c>，默认 <c>12</c>）。
    /// </summary>
    public int GridCols { get; set; } = 12;

    /// <summary>
    ///     获取或设置图层变形网格行数（范围 <c>[2, 32]</c>，默认 <c>12</c>）。
    /// </summary>
    public int GridRows { get; set; } = 12;

    /// <summary>
    ///     获取或设置立绘包含的全部图层规范列表。
    /// </summary>
    public IReadOnlyList<PortraitLayerSpec> Layers { get; set; } = [];

    /// <summary>
    ///     校验骨架规范与全部图层定义的完整性、唯一性与边界合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException">版本不支持、图层为空或存在重复图层标识时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">画布尺寸、循环时长、网格细分数或图层参数越界时抛出。</exception>
    public void Validate(string paramName = "spec")
    {
        if (SchemaVersion != SupportedSchemaVersion)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Unsupported portrait rig schemaVersion: {SchemaVersion}."),
                paramName);
        }

        if (CanvasWidth <= 0 || CanvasHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitRigSpec requires CanvasWidth > 0 and CanvasHeight > 0.");
        }

        if (!double.IsFinite(LoopDurationSeconds) || LoopDurationSeconds <= 0.0d)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitRigSpec.LoopDurationSeconds must be finite and > 0.");
        }

        if (GridCols < MinGridSubdivisions || GridCols > MaxGridSubdivisions ||
            GridRows < MinGridSubdivisions || GridRows > MaxGridSubdivisions)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"PortraitRigSpec GridCols and GridRows must lie within [{MinGridSubdivisions}, {MaxGridSubdivisions}]."));
        }

        if (Layers is null || Layers.Count == 0)
        {
            throw new ArgumentException("PortraitRigSpec must declare at least one layer.", paramName);
        }

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < Layers.Count; i++)
        {
            var layer = Layers[i];
            if (layer is null)
            {
                throw new ArgumentException("PortraitRigSpec.Layers cannot contain null entries.", paramName);
            }

            layer.Validate(paramName);
            if (!seenIds.Add(layer.Id))
            {
                throw new ArgumentException($"Duplicate portrait layer id: '{layer.Id}'.", paramName);
            }
        }
    }
}
