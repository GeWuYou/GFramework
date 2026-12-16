// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     单个分层立绘图层的完整绑定规范，涵盖纹理路径、语义类别、包围盒及所有可选运动与视觉调制组件。
/// </summary>
public sealed class PortraitLayerSpec
{
    /// <summary>
    ///     获取或设置图层在当前立绘骨架内的唯一标识。
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    ///     获取或设置可选的纹理相对文件名或资源路径（例如 <c>"02_body.png"</c>）。
    /// </summary>
    public string? TexturePath
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置图层语义与混合类别（默认 <see cref="PortraitLayerKind.Part" />）。
    /// </summary>
    public PortraitLayerKind Kind { get; set; } = PortraitLayerKind.Part;

    /// <summary>
    ///     获取或设置可选的语义角色标签（如 <c>"hair_front"</c>、<c>"torso"</c>）。
    /// </summary>
    public string? Role
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置基础不透明度（范围 <c>[0, 1]</c>，默认 <c>1f</c>）。
    /// </summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>
    ///     获取或设置图层渲染深度（值越大越靠前）。
    /// </summary>
    public float ZDepth
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置图层在画布中的归一化包围盒（默认覆盖整幅画布）。
    /// </summary>
    public PortraitBounds Bounds { get; set; } = PortraitBounds.Full;

    /// <summary>
    ///     获取或设置可选的根部锚定钉点定义。
    /// </summary>
    public PortraitPinSpec? Pin
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的柔性摆动形变参数。
    /// </summary>
    public PortraitSwaySpec? Sway
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的刚性/半刚性周期运动参数。
    /// </summary>
    public PortraitMotionSpec? Motion
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的父级枢轴联动参数。
    /// </summary>
    public PortraitParentPivotSpec? ParentPivot
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的眨眼叠层参数。
    /// </summary>
    public PortraitBlinkSpec? Blink
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的局部高斯呼吸微弹参数。
    /// </summary>
    public PortraitChestBounceSpec? ChestBounce
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的透明度脉冲参数。
    /// </summary>
    public PortraitPulseSpec? Pulse
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的扫光着色器参数。
    /// </summary>
    public PortraitGlintSpec? Glint
    {
        get; set;
    }

    /// <summary>
    ///     校验图层自身属性与全部非空子规范的完整性与数值边界。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException"><see cref="Id" /> 缺失或 <see cref="TexturePath" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">枚举值非法、透明度/深度越界或任一子规范越界时抛出。</exception>
    public void Validate(string paramName = "layer")
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            throw new ArgumentException("PortraitLayerSpec.Id cannot be null or whitespace.", paramName);
        }

        if (TexturePath is not null && string.IsNullOrWhiteSpace(TexturePath))
        {
            throw new ArgumentException("PortraitLayerSpec.TexturePath cannot be whitespace when specified.", paramName);
        }

        if (!Enum.IsDefined(Kind))
        {
            throw new ArgumentOutOfRangeException(paramName, "Unsupported PortraitLayerKind value.");
        }

        if (!float.IsFinite(Opacity) || Opacity < 0f || Opacity > 1f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitLayerSpec.Opacity must lie within [0, 1].");
        }

        if (!float.IsFinite(ZDepth))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitLayerSpec.ZDepth must be finite.");
        }

        Bounds.Validate(paramName);
        Pin?.Validate(paramName);
        Sway?.Validate(paramName);
        Motion?.Validate(paramName);
        ParentPivot?.Validate(paramName);
        Blink?.Validate(paramName);
        ChestBounce?.Validate(paramName);
        Pulse?.Validate(paramName);
        Glint?.Validate(paramName);
    }
}
