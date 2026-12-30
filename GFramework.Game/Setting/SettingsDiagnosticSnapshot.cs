// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Text;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

namespace GFramework.Game.Setting;

/// <summary>
///     表示统一设置模型在某一时刻的脱离运行态脱敏诊断快照（全托管、零反射、NativeAOT 兼容），
///     便于诊断包导出或日志转储而不暴露宿主文件路径或破坏线程安全。
/// </summary>
public sealed class SettingsDiagnosticSnapshot
{
    /// <summary>
    ///     初始化设置诊断快照。
    /// </summary>
    /// <param name="isInitialized">设置模型是否已完成初始化。</param>
    /// <param name="isAcceptingChanges">设置模型当前是否仍接收写入请求。</param>
    /// <param name="isWriteProtected">设置模型是否因读取失败处于只读写保护锁存态。</param>
    /// <param name="hasSessionOnlyChanges">是否包含仅保留在内存、因写保护尚未落盘的修改。</param>
    /// <param name="hasPendingSave">是否存在尚未完成落盘的合并保存或防抖保存修订。</param>
    /// <param name="lastLoadFailureType">触发写保护锁存时的异常类型短名（无故障时为空）。</param>
    /// <param name="lastLoadFailureMessage">触发写保护锁存时的异常消息摘要（无故障时为空）。</param>
    /// <param name="sections">按设置节键名索引的脱离引用克隆数据集合。</param>
    public SettingsDiagnosticSnapshot(
        bool isInitialized,
        bool isAcceptingChanges,
        bool isWriteProtected,
        bool hasSessionOnlyChanges,
        bool hasPendingSave,
        string? lastLoadFailureType,
        string? lastLoadFailureMessage,
        IReadOnlyDictionary<string, ISettingsData> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        IsInitialized = isInitialized;
        IsAcceptingChanges = isAcceptingChanges;
        IsWriteProtected = isWriteProtected;
        HasSessionOnlyChanges = hasSessionOnlyChanges;
        HasPendingSave = hasPendingSave;
        LastLoadFailureType = lastLoadFailureType;
        LastLoadFailureMessage = lastLoadFailureMessage;
        Sections = sections;
    }

    /// <summary>获取设置模型是否已完成初始化。</summary>
    public bool IsInitialized
    {
        get;
    }

    /// <summary>获取设置模型当前是否仍接收新的变更保存请求。</summary>
    public bool IsAcceptingChanges
    {
        get;
    }

    /// <summary>获取设置模型是否处于读取失败写保护锁存态。</summary>
    public bool IsWriteProtected
    {
        get;
    }

    /// <summary>获取是否存在因写保护而仅保留于当前会话内存的修改。</summary>
    public bool HasSessionOnlyChanges
    {
        get;
    }

    /// <summary>获取是否存在尚未落盘的挂起保存或防抖请求。</summary>
    public bool HasPendingSave
    {
        get;
    }

    /// <summary>获取最近一次触发写保护的异常类型名；无故障时为 <see langword="null" />。</summary>
    public string? LastLoadFailureType
    {
        get;
    }

    /// <summary>
    ///     获取最近一次触发写保护的异常摘要消息；无故障时为 <see langword="null" />。
    ///     为避免绝对宿主路径泄露，默认不会写入 <see cref="ToSanitizedJson" /> 输出，仅在显式开启 <c>includeFailureMessage</c> 时包含。
    /// </summary>
    public string? LastLoadFailureMessage
    {
        get;
    }

    /// <summary>获取按位置键索引的脱离引用设置节快照映射。</summary>
    public IReadOnlyDictionary<string, ISettingsData> Sections
    {
        get;
    }

    /// <summary>
    ///     以零反射、NativeAOT 兼容方式将当前设置诊断快照序列化为脱敏 JSON 文本：
    ///     内置支持所有框架标准设置节，并允许通过 <paramref name="customSectionWriter" /> 扩展自定义设置节输出、
    ///     通过 <paramref name="redactedSectionKeys" /> 将指定敏感节脱敏为 <c>"[REDACTED]"</c>。
    ///     默认仅输出 <see cref="LastLoadFailureType" /> 而不输出原始 <see cref="LastLoadFailureMessage" />，防止泄露本地文件路径。
    /// </summary>
    /// <param name="customSectionWriter">可选的自定义设置节 JSON 写入回调（由调用方写入单个 JSON 值，如对象或标量）。</param>
    /// <param name="redactedSectionKeys">可选的需要脱敏屏蔽的设置节键集合（区分大小写）。</param>
    /// <param name="indented">是否格式化缩进输出（默认 <see langword="true" />）。</param>
    /// <param name="includeFailureMessage">是否在输出中包含原始 <see cref="LastLoadFailureMessage" />（默认 <see langword="false" />）。</param>
    /// <returns>脱敏后的 UTF-8 JSON 字符串。</returns>
    public string ToSanitizedJson(
        Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter = null,
        IReadOnlySet<string>? redactedSectionKeys = null,
        bool indented = true,
        bool includeFailureMessage = false)
    {
        var buffer = new ArrayBufferWriter<byte>(512);
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = indented }))
        {
            writer.WriteStartObject();
            writer.WriteBoolean("isInitialized", IsInitialized);
            writer.WriteBoolean("isAcceptingChanges", IsAcceptingChanges);
            writer.WriteBoolean("isWriteProtected", IsWriteProtected);
            writer.WriteBoolean("hasSessionOnlyChanges", HasSessionOnlyChanges);
            writer.WriteBoolean("hasPendingSave", HasPendingSave);
            if (!string.IsNullOrWhiteSpace(LastLoadFailureType))
            {
                writer.WriteString("lastLoadFailureType", LastLoadFailureType);
            }

            if (includeFailureMessage && !string.IsNullOrWhiteSpace(LastLoadFailureMessage))
            {
                writer.WriteString("lastLoadFailureMessage", LastLoadFailureMessage);
            }

            writer.WriteStartObject("sections");
            foreach (var pair in Sections.OrderBy(static item => item.Key, StringComparer.Ordinal))
            {
                writer.WritePropertyName(pair.Key);
                if (redactedSectionKeys is not null && redactedSectionKeys.Contains(pair.Key))
                {
                    writer.WriteStringValue("[REDACTED]");
                    continue;
                }

                WriteSection(pair.Key, pair.Value, writer, customSectionWriter);
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static void WriteSection(
        string key,
        ISettingsData data,
        Utf8JsonWriter writer,
        Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter)
    {
        switch (data)
        {
            case AudioSettings audio:
                WriteAudioSection(audio, writer);
                return;
            case GraphicsSettings graphics:
                WriteGraphicsSection(graphics, writer);
                return;
            case LocalizationSettings localization:
                WriteLocalizationSection(localization, writer);
                return;
            case AccessibilitySettings accessibility:
                WriteAccessibilitySection(accessibility, writer);
                return;
            case InputBindingsSettings inputBindings:
                WriteInputBindingsSection(inputBindings, writer);
                return;
            default:
                if (customSectionWriter is not null)
                {
                    customSectionWriter(key, data, writer);
                    return;
                }

                writer.WriteStartObject();
                writer.WriteString("type", data.GetType().Name);
                writer.WriteNumber("version", data.Version);
                writer.WriteEndObject();
                return;
        }
    }

    private static void WriteAudioSection(AudioSettings audio, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteNumber("masterVolume", audio.MasterVolume);
        writer.WriteNumber("bgmVolume", audio.BgmVolume);
        writer.WriteNumber("sfxVolume", audio.SfxVolume);
        writer.WriteNumber("uiVolume", audio.UiVolume);
        writer.WriteNumber("ambientVolume", audio.AmbientVolume);
        writer.WriteBoolean("masterMuted", audio.MasterMuted);
        writer.WriteBoolean("muteWhenUnfocused", audio.MuteWhenUnfocused);
        writer.WriteNumber("version", audio.Version);
        writer.WriteEndObject();
    }

    private static void WriteGraphicsSection(GraphicsSettings graphics, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteString("windowMode", graphics.WindowMode.ToString());
        writer.WriteBoolean("fullscreen", graphics.Fullscreen);
        writer.WriteNumber("resolutionWidth", graphics.ResolutionWidth);
        writer.WriteNumber("resolutionHeight", graphics.ResolutionHeight);
        if (graphics.VSync.HasValue)
        {
            writer.WriteBoolean("vSync", graphics.VSync.Value);
        }
        else
        {
            writer.WriteNull("vSync");
        }

        if (graphics.MaxFps.HasValue)
        {
            writer.WriteNumber("maxFps", graphics.MaxFps.Value);
        }
        else
        {
            writer.WriteNull("maxFps");
        }

        writer.WriteNumber("version", graphics.Version);
        writer.WriteEndObject();
    }

    private static void WriteLocalizationSection(LocalizationSettings localization, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteString("language", localization.Language);
        writer.WriteString("defaultLanguage", localization.DefaultLanguage);
        writer.WriteNumber("version", localization.Version);
        writer.WriteEndObject();
    }

    private static void WriteAccessibilitySection(AccessibilitySettings accessibility, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteBoolean("reducedMotion", accessibility.ReducedMotion);
        writer.WriteBoolean("reducedFlash", accessibility.ReducedFlash);
        writer.WriteNumber("screenShakeScale", accessibility.ScreenShakeScale);
        writer.WriteNumber("uiScale", accessibility.UiScale);
        writer.WriteBoolean("highContrast", accessibility.HighContrast);
        writer.WriteNumber("textScaleIndex", accessibility.TextScaleIndex);
        writer.WriteBoolean("showDamageNumbers", accessibility.ShowDamageNumbers);
        writer.WriteBoolean("enableTypewriterText", accessibility.EnableTypewriterText);
        writer.WriteNumber("version", accessibility.Version);
        writer.WriteEndObject();
    }

    private static void WriteInputBindingsSection(InputBindingsSettings inputBindings, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        var overrides = inputBindings.Overrides;
        writer.WriteNumber("overrideCount", overrides?.Count ?? 0);
        writer.WriteStartObject("overrides");
        if (overrides is not null)
        {
            foreach (var pair in overrides.OrderBy(static item => item.Key, StringComparer.Ordinal))
            {
                writer.WriteString(pair.Key, pair.Value?.Code ?? string.Empty);
            }
        }

        writer.WriteEndObject();
        writer.WriteNumber("version", inputBindings.Version);
        writer.WriteEndObject();
    }
}
