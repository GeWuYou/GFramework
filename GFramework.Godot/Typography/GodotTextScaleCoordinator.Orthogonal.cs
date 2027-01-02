// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Typography;

/// <summary>
///     支持正交“字号阶梯（<typeparamref name="TSizeTier" />）× 字体家族角色（<typeparamref name="TFontRole" />）”的 UI 文字缩放协调器：
///     无需将两个独立维度位打包进单一合成枚举，即可直接以 <see cref="Apply(Control, TSizeTier, TFontRole)" /> 绑定控件，
///     并复用 <see cref="GodotTextScaleCoordinator{TRole, TPreset}" /> 的全部主题同步、窗口标题同步与场景树自动追踪能力。
/// </summary>
/// <typeparam name="TSizeTier">语义字号阶梯枚举（例如 Micro / Caption / Body / Title）。</typeparam>
/// <typeparam name="TFontRole">字体家族角色枚举（例如 Body / Bold / Display / Tabular）。</typeparam>
/// <typeparam name="TPreset">全局文字缩放档位枚举（例如 Compact / Standard / Large）。</typeparam>
/// <param name="initialPreset">初始全局文字缩放档位。</param>
/// <param name="defaultBodyTier">用作 <see cref="Theme.DefaultFontSize" /> 的默认正文字号阶梯。</param>
/// <param name="sizeResolver">按字号阶梯与缩放档位解析像素字号的委托。</param>
/// <param name="fontRoleResolver">可选按字体角色解析 <see cref="Font" /> 的委托。</param>
/// <param name="presetNormalizer">可选档位归一化委托。</param>
/// <param name="defaultFontResolver">可选默认正文字体解析委托。</param>
/// <param name="regularFontThemeTypes">需要同步应用默认字体的主题控件类型集合。</param>
/// <param name="scaledThemeTypes">需要同步应用语义字号的主题控件类型与阶梯映射集合。</param>
public sealed class GodotTextScaleCoordinator<TSizeTier, TFontRole, TPreset>(
    TPreset initialPreset,
    TSizeTier defaultBodyTier,
    Func<TSizeTier, TPreset, int> sizeResolver,
    Func<TFontRole, Font?>? fontRoleResolver = null,
    Func<TPreset, TPreset>? presetNormalizer = null,
    Func<Font?>? defaultFontResolver = null,
    IReadOnlyList<StringName>? regularFontThemeTypes = null,
    IReadOnlyList<(StringName ThemeType, TSizeTier Tier)>? scaledThemeTypes = null) : IDisposable
    where TSizeTier : struct, Enum
    where TFontRole : struct, Enum
    where TPreset : struct, Enum
{
    private readonly GodotTextScaleCoordinator<TSizeTier, TPreset> _inner = new(
        initialPreset,
        defaultBodyTier,
        sizeResolver,
        presetNormalizer,
        roleFontResolver: null,
        defaultFontResolver,
        regularFontThemeTypes,
        scaledThemeTypes);

    private readonly Func<TFontRole, Font?>? _fontRoleResolver = fontRoleResolver;

    /// <summary>获取当前生效的全局文字字号档位。</summary>
    public TPreset CurrentPreset => _inner.CurrentPreset;

    /// <summary>获取当前档位相对于初始基准档位的正文缩放倍率。</summary>
    public float CurrentScaleFactor => _inner.CurrentScaleFactor;

    /// <summary>获取当前已追踪的控件数量。</summary>
    public int TrackedControlCount => _inner.TrackedControlCount;

    /// <summary>获取底层按字号阶梯工作的协调器（用于高级主题钩子、窗口同步或字体栈绑定）。</summary>
    public GodotTextScaleCoordinator<TSizeTier, TPreset> Inner => _inner;

    /// <summary>当全局文字档位发生实际变更后触发。</summary>
    public event EventHandler? TextSizeChanged
    {
        add => _inner.TextSizeChanged += value;
        remove => _inner.TextSizeChanged -= value;
    }

    /// <summary>解析当前档位下指定字号阶梯的像素字号。</summary>
    /// <param name="sizeTier">语义字号阶梯。</param>
    /// <returns>像素字号。</returns>
    public int ResolveSize(TSizeTier sizeTier) => _inner.ResolveSize(sizeTier);

    /// <summary>解析指定档位下目标字号阶梯的像素字号。</summary>
    /// <param name="sizeTier">语义字号阶梯。</param>
    /// <param name="preset">目标文字缩放档位。</param>
    /// <returns>像素字号。</returns>
    public int ResolveSize(TSizeTier sizeTier, TPreset preset) => _inner.ResolveSize(sizeTier, preset);

    /// <summary>解析指定字体角色对应的 <see cref="Font" />（若未提供字体角色解析器则返回 <see langword="null" />）。</summary>
    /// <param name="fontRole">目标字体家族角色。</param>
    /// <returns>解析得到的字体或 <see langword="null" />。</returns>
    public Font? ResolveFont(TFontRole fontRole) => _fontRoleResolver?.Invoke(fontRole);

    /// <summary>切换全局文字缩放档位并同步刷新活跃主题与全部已追踪控件。</summary>
    /// <param name="preset">目标字号档位。</param>
    /// <param name="applyToSceneTree">是否立即同步刷新场景树与控件（单元测试可传 <see langword="false" />）。</param>
    public void SetPreset(TPreset preset, bool applyToSceneTree = true) =>
        _inner.SetPreset(preset, applyToSceneTree);

    /// <summary>
    ///     为单个控件应用正交的 <paramref name="sizeTier" /> 字号阶梯与 <paramref name="fontRole" /> 字体角色，
    ///     并登记可卸载的场景树生命周期追踪以便后续档位切换或语言字体更新时自动重算。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="sizeTier">语义字号阶梯。</param>
    /// <param name="fontRole">字体家族角色。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void Apply(Control control, TSizeTier sizeTier, TFontRole fontRole)
    {
        ArgumentNullException.ThrowIfNull(control);
        _inner.ApplyWithFontProvider(control, sizeTier, fontProvider: () => _fontRoleResolver?.Invoke(fontRole));
    }

    /// <summary>
    ///     为单个控件应用任意基准像素字号与正交 <paramref name="fontRole" /> 字体角色。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号。</param>
    /// <param name="fontRole">字体家族角色。</param>
    /// <param name="minSize">最小字号下限。</param>
    /// <param name="maxSize">最大字号上限。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void Apply(
        Control control,
        int baseFontSize,
        TFontRole fontRole,
        int minSize = 10,
        int maxSize = 96)
    {
        ArgumentNullException.ThrowIfNull(control);
        _inner.ApplyWithFontProvider(control, baseFontSize, fontProvider: () => _fontRoleResolver?.Invoke(fontRole), minSize, maxSize);
    }

    /// <summary>为单个控件记录 1.0x 基准像素字号并随全局缩放系数自动同步（弱引用追踪，不泄漏已释放控件）。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void ApplyBaseSize(
        Control control,
        int baseFontSize,
        int minSize = 10,
        int maxSize = 96) =>
        _inner.ApplyBaseSize(control, baseFontSize, minSize, maxSize);

    /// <summary>为单个控件记录 1.0x 基准像素字号与正交字体角色，并随全局缩放系数自动同步。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于 0）。</param>
    /// <param name="fontRole">字体家族角色。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides and SceneTree signals.")]
    public void ApplyBaseSize(
        Control control,
        int baseFontSize,
        TFontRole fontRole,
        int minSize = 10,
        int maxSize = 96) =>
        Apply(control, baseFontSize, fontRole, minSize, maxSize);

    /// <summary>尝试查询本协调器为指定控件记录的自定义 1.0x 基准像素字号。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">查找到的基准像素字号。</param>
    /// <returns>若该控件已登记自定义基准像素字号则返回 <see langword="true" />。</returns>
    public bool TryGetBaseSize(Control control, out int baseFontSize) =>
        _inner.TryGetBaseSize(control, out baseFontSize);

    /// <summary>
    ///     注册活跃 <see cref="Theme" /> 上指定主题类型的特殊字号属性与字号阶梯同步。
    /// </summary>
    /// <param name="themeType">主题类型名称。</param>
    /// <param name="fontSizeProperty">字号属性名。</param>
    /// <param name="sizeTier">目标字号阶梯。</param>
    public void RegisterThemeFontSizeProperty(string themeType, string fontSizeProperty, TSizeTier sizeTier) =>
        _inner.RegisterThemeFontSizeProperty(themeType, fontSizeProperty, sizeTier);

    /// <summary>
    ///     注册活跃 <see cref="Theme" /> 上指定主题类型的特殊字体属性与正交字体角色同步。
    /// </summary>
    /// <param name="themeType">主题类型名称。</param>
    /// <param name="fontRole">目标字体家族角色。</param>
    /// <param name="fontProperty">主题字体属性名（默认 <c>"font"</c>）。</param>
    /// <returns>释放时移除该同步钩子的 <see cref="IDisposable" /> 句柄。</returns>
    public IDisposable RegisterThemeFontRole(string themeType, TFontRole fontRole, string fontProperty = "font")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(themeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(fontProperty);
        var typeKey = themeType.Trim();
        var propKey = fontProperty.Trim();
        return _inner.RegisterThemeSyncHook((theme, _) =>
        {
            var font = _fontRoleResolver?.Invoke(fontRole);
            if (font is not null)
            {
                theme.SetFont(new StringName(propKey), new StringName(typeKey), font);
            }
        });
    }

    /// <summary>显式注销单个控件的文字缩放追踪。</summary>
    /// <param name="control">已注册的目标控件。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Detaches live Godot Control signals.")]
    public bool Unregister(Control control) => _inner.Unregister(control);

    /// <summary>将内部协调器与 <see cref="GodotLocaleFontStack" /> 双向联动。</summary>
    /// <param name="fontStack">语言感知字体栈。</param>
    /// <param name="applyToSceneTree">是否立即同步刷新场景树。</param>
    public void BindFontStack(GodotLocaleFontStack fontStack, bool applyToSceneTree = true) =>
        _inner.BindFontStack(fontStack, applyToSceneTree);

    /// <inheritdoc />
    public void Dispose() => _inner.Dispose();
}
