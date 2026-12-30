// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.Scene;

/// <summary>
///     通用中立的技术栈启动开屏画布（纯 <see cref="Control" />，零二进制资产依赖）：
///     居中绘制主题驱动的 <c>POWERED BY</c> 微标与单行 <c>GODOT × GFramework</c> 锁排（可选传入引擎/框架纹理图标），
///     可直接配合 <see cref="GodotSplashOverlay" /> 与 <see cref="GodotSplashSlide" /> 使用。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Renders via live Godot Control._Draw and Font metrics.")]
public partial class TechStackSplashCanvas : Control
{
    /// <summary>默认上方微标文案。</summary>
    public const string DefaultPoweredByText = "POWERED BY";

    /// <summary>默认引擎名称文案。</summary>
    public const string DefaultEngineText = "GODOT";

    /// <summary>默认框架名称文案。</summary>
    public const string DefaultFrameworkText = "GFramework";

    private readonly Texture2D? _engineIcon;
    private readonly Texture2D? _frameworkIcon;
    private readonly string _poweredByText;
    private readonly string _engineText;
    private readonly string _frameworkText;
    private readonly TechStackSplashOptions _options;
    private SplashSlideProgress _progress;

    /// <summary>使用默认 <c>POWERED BY GODOT × GFramework</c> 文案与零图标初始化技术栈开屏画布。</summary>
    public TechStackSplashCanvas()
        : this(engineIcon: null, frameworkIcon: null)
    {
    }

    /// <summary>使用可选图标、自定义文案与外观配置初始化技术栈开屏画布。</summary>
    /// <param name="engineIcon">可选引擎图标纹理；为空时仅绘制纯排版文字。</param>
    /// <param name="frameworkIcon">可选框架图标纹理；为空时仅绘制纯排版文字。</param>
    /// <param name="poweredByText">上方微标文案（默认 <see cref="DefaultPoweredByText" />）。</param>
    /// <param name="engineText">左侧引擎名称文案（默认 <see cref="DefaultEngineText" />）。</param>
    /// <param name="frameworkText">右侧框架名称文案（默认 <see cref="DefaultFrameworkText" />）。</param>
    /// <param name="options">可选主题配色与分隔符样式配置。</param>
    public TechStackSplashCanvas(
        Texture2D? engineIcon,
        Texture2D? frameworkIcon,
        string poweredByText = DefaultPoweredByText,
        string engineText = DefaultEngineText,
        string frameworkText = DefaultFrameworkText,
        TechStackSplashOptions? options = null)
    {
        Name = "TechStackSplashCanvas";
        _engineIcon = engineIcon;
        _frameworkIcon = frameworkIcon;
        _poweredByText = poweredByText ?? string.Empty;
        _engineText = engineText ?? string.Empty;
        _frameworkText = frameworkText ?? string.Empty;
        _options = options ?? new TechStackSplashOptions();
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>获取上方微标文案。</summary>
    public string PoweredByText => _poweredByText;

    /// <summary>获取左侧引擎名称文案。</summary>
    public string EngineText => _engineText;

    /// <summary>获取右侧框架名称文案。</summary>
    public string FrameworkText => _frameworkText;

    /// <summary>获取当前生效的外观选项。</summary>
    public TechStackSplashOptions Options => _options;

    /// <summary>
    ///     基于 1280×720 基准分辨率计算钳制在 <c>[0.75, 1.65]</c> 范围内的响应式缩放系数（纯托管数学函数）。
    /// </summary>
    /// <param name="canvasSize">画布逻辑尺寸（像素）。</param>
    /// <returns>响应式布局缩放系数。</returns>
    public static float ComputeLayoutScale(Vector2 canvasSize)
    {
        if (!float.IsFinite(canvasSize.X) || !float.IsFinite(canvasSize.Y) || canvasSize.X <= 1f || canvasSize.Y <= 1f)
        {
            return 1f;
        }

        return Math.Clamp(MathF.Min(canvasSize.X / 1280f, canvasSize.Y / 720f), 0.75f, 1.65f);
    }

    /// <summary>
    ///     计算淡入阶段的轻微三次缓出纵向入场位移（无障碍减少动效或非淡入阶段返回 <c>0f</c>，纯托管数学函数）。
    /// </summary>
    /// <param name="progress">当前幻灯片播放进度快照。</param>
    /// <param name="scale">当前布局缩放系数。</param>
    /// <returns>垂直偏移像素值。</returns>
    public static float ComputeEntranceOffsetY(SplashSlideProgress progress, float scale)
    {
        if (progress.ReducedMotion || progress.Phase != SplashSlidePhase.FadeIn || !float.IsFinite(scale) || scale <= 0f)
        {
            return 0f;
        }

        var inv = 1f - Math.Clamp(progress.PhaseProgress, 0f, 1f);
        return inv * inv * inv * 4.5f * scale;
    }

    /// <summary>
    ///     构造可直接传入 <see cref="GodotSplashOverlay.PlayAsync" /> 的标准技术栈联名开屏幻灯片描述。
    /// </summary>
    /// <param name="timing">可选时长配置；为空时使用 <see cref="SplashSlideTiming.Quick" />。</param>
    /// <param name="allowSkip">是否允许跳过（默认 <see langword="true" />）。</param>
    /// <param name="engineIcon">可选引擎图标纹理。</param>
    /// <param name="frameworkIcon">可选框架图标纹理。</param>
    /// <param name="poweredByText">上方微标文案。</param>
    /// <param name="engineText">左侧引擎名称文案。</param>
    /// <param name="frameworkText">右侧框架名称文案。</param>
    /// <param name="options">可选主题配色与分隔符样式配置。</param>
    /// <returns>绑定了 <see cref="ApplyProgress" /> 回调的 <see cref="GodotSplashSlide" />。</returns>
    public static GodotSplashSlide CreateSlide(
        SplashSlideTiming? timing = null,
        bool allowSkip = true,
        Texture2D? engineIcon = null,
        Texture2D? frameworkIcon = null,
        string poweredByText = DefaultPoweredByText,
        string engineText = DefaultEngineText,
        string frameworkText = DefaultFrameworkText,
        TechStackSplashOptions? options = null)
    {
        return new GodotSplashSlide
        {
            Timing = timing ?? SplashSlideTiming.Quick,
            AllowSkip = allowSkip,
            CreateContent = () => new TechStackSplashCanvas(
                engineIcon,
                frameworkIcon,
                poweredByText,
                engineText,
                frameworkText,
                options),
            OnUpdate = static (control, progress) =>
            {
                if (control is TechStackSplashCanvas canvas)
                {
                    canvas.ApplyProgress(progress);
                }
            },
        };
    }

    /// <summary>同步最新开屏进度快照并触发重绘。</summary>
    /// <param name="progress">幻灯片当前阶段与归一化进度。</param>
    public void ApplyProgress(SplashSlideProgress progress)
    {
        _progress = progress;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var size = Size;
        if (size.X <= 1f || size.Y <= 1f)
        {
            return;
        }

        var font = _options.FontOverride ?? GetThemeDefaultFont();
        if (font is null)
        {
            return;
        }

        var scale = ComputeLayoutScale(size);
        var settleOffset = ComputeEntranceOffsetY(_progress, scale);
        var center = new Vector2(size.X * 0.5f, (size.Y * 0.50f) + settleOffset);

        if (!string.IsNullOrEmpty(_poweredByText))
        {
            DrawMicroLabel(font, center, scale);
        }

        DrawLockupRow(font, center, scale);
    }

    private void DrawMicroLabel(Font font, Vector2 center, float scale)
    {
        var fontSize = Math.Max(10, (int)MathF.Round(12f * scale, MidpointRounding.AwayFromZero));
        var tracking = 4.6f * scale;
        var totalWidth = MeasureTrackedWidth(font, _poweredByText, fontSize, tracking);
        var baselineY = center.Y - (36f * scale);
        DrawTrackedString(
            font,
            new Vector2(center.X - (totalWidth * 0.5f), baselineY),
            _poweredByText,
            fontSize,
            tracking,
            _options.SubtitleTextColor);
    }

    private void DrawLockupRow(Font font, Vector2 center, float scale)
    {
        var iconSize = 42f * scale;
        var iconGap = 13f * scale;
        var separatorPad = 24f * scale;
        var dividerHeight = 34f * scale;
        var labelFontSize = Math.Max(14, (int)MathF.Round(24f * scale, MidpointRounding.AwayFromZero));
        var engineTracking = 2.4f * scale;
        var frameworkTracking = 0.8f * scale;

        var engineWidth = MeasureTrackedWidth(font, _engineText, labelFontSize, engineTracking);
        var frameworkWidth = MeasureTrackedWidth(font, _frameworkText, labelFontSize, frameworkTracking);
        var leftWidth = (_engineIcon is not null ? iconSize + iconGap : 0f) + engineWidth;
        var rightWidth = (_frameworkIcon is not null ? iconSize + iconGap : 0f) + frameworkWidth;

        var hasSeparatorGlyph = !string.IsNullOrWhiteSpace(_options.SeparatorText);
        var separatorWidth = hasSeparatorGlyph
            ? font.GetStringSize(_options.SeparatorText!, HorizontalAlignment.Left, -1f, labelFontSize).X
            : 0f;
        var totalWidth = leftWidth + (separatorPad * 2f) + separatorWidth + rightWidth;

        var rowY = center.Y + (12f * scale);
        var baselineY = rowY + ((font.GetAscent(labelFontSize) - font.GetDescent(labelFontSize)) * 0.5f);
        var startX = center.X - (totalWidth * 0.5f);

        var cursorX = DrawBrandPair(
            font,
            startX,
            rowY,
            baselineY,
            iconSize,
            iconGap,
            _engineIcon,
            _engineText,
            labelFontSize,
            engineTracking);

        var separatorX = cursorX + separatorPad;
        DrawSeparator(font, separatorX, rowY, baselineY, dividerHeight, labelFontSize, scale, hasSeparatorGlyph);

        _ = DrawBrandPair(
            font,
            separatorX + separatorWidth + separatorPad,
            rowY,
            baselineY,
            iconSize,
            iconGap,
            _frameworkIcon,
            _frameworkText,
            labelFontSize,
            frameworkTracking);
    }

    private void DrawSeparator(
        Font font,
        float separatorX,
        float rowY,
        float baselineY,
        float dividerHeight,
        int labelFontSize,
        float scale,
        bool hasSeparatorGlyph)
    {
        if (hasSeparatorGlyph)
        {
            DrawString(
                font,
                new Vector2(separatorX, baselineY),
                _options.SeparatorText!,
                HorizontalAlignment.Left,
                -1f,
                labelFontSize,
                _options.DividerColor);
            return;
        }

        DrawLine(
            new Vector2(separatorX, rowY - (dividerHeight * 0.5f)),
            new Vector2(separatorX, rowY + (dividerHeight * 0.5f)),
            _options.DividerColor,
            1.5f * scale,
            antialiased: true);
    }

    private float DrawBrandPair(
        Font font,
        float startX,
        float rowY,
        float baselineY,
        float iconSize,
        float iconGap,
        Texture2D? icon,
        string label,
        int fontSize,
        float tracking)
    {
        var x = startX;
        if (icon is not null)
        {
            DrawTextureRect(
                icon,
                new Rect2(x, rowY - (iconSize * 0.5f), iconSize, iconSize),
                tile: false,
                modulate: _options.IconModulate);
            x += iconSize + iconGap;
        }

        if (!string.IsNullOrEmpty(label))
        {
            DrawTrackedString(font, new Vector2(x, baselineY), label, fontSize, tracking, _options.PrimaryTextColor);
            x += MeasureTrackedWidth(font, label, fontSize, tracking);
        }

        return x;
    }

    /// <summary>
    ///     使用 <see cref="StringInfo.GetTextElementEnumerator(string)" /> 按完整字素簇（grapheme clusters）拆分文本（纯托管可测试辅助），
    ///     确保代理项对（如 Emoji）与组合附加符号绝不被拆成半个 UTF-16 码元。
    /// </summary>
    /// <param name="text">输入文本。</param>
    /// <returns>完整字素簇序列。</returns>
    internal static List<string> SplitTextElements(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var elements = new List<string>(text.Length);
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            elements.Add(enumerator.GetTextElement());
        }

        return elements;
    }

    /// <summary>
    ///     计算带字距的文本测量总宽度（纯托管可测试辅助）：
    ///     字距不大于 0 时整段单次测量以保留完整连字与复杂文字整形；正字距时按完整字素簇逐段累加并叠加字距。
    /// </summary>
    /// <param name="text">输入文本。</param>
    /// <param name="tracking">字素间额外字距（像素）。</param>
    /// <param name="measureSegment">测量单个文本段宽度的回调。</param>
    /// <returns>累计总宽度（像素）。</returns>
    internal static float ComputeTrackedWidth(string text, float tracking, Func<string, float> measureSegment)
    {
        ArgumentNullException.ThrowIfNull(measureSegment);
        if (string.IsNullOrEmpty(text))
        {
            return 0f;
        }

        if (!float.IsFinite(tracking) || tracking <= 0f)
        {
            return measureSegment(text);
        }

        var width = 0f;
        var count = 0;
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            width += measureSegment(enumerator.GetTextElement());
            count++;
        }

        return width + (Math.Max(0, count - 1) * tracking);
    }

    private void DrawTrackedString(Font font, Vector2 origin, string text, int fontSize, float tracking, Color color)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (!float.IsFinite(tracking) || tracking <= 0f)
        {
            DrawString(font, origin, text, HorizontalAlignment.Left, -1f, fontSize, color);
            return;
        }

        var x = origin.X;
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            DrawString(font, new Vector2(x, origin.Y), element, HorizontalAlignment.Left, -1f, fontSize, color);
            x += font.GetStringSize(element, HorizontalAlignment.Left, -1f, fontSize).X + tracking;
        }
    }

    private static float MeasureTrackedWidth(Font font, string text, int fontSize, float tracking) =>
        ComputeTrackedWidth(
            text,
            tracking,
            segment => font.GetStringSize(segment, HorizontalAlignment.Left, -1f, fontSize).X);
}
