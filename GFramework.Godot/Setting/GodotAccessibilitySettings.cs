// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.UI;

namespace GFramework.Godot.Setting;

/// <summary>
///     Godot 无障碍设置应用器：将 <see cref="AccessibilitySettings" /> 中的减少动态偏好同步到
///     <see cref="GodotUiMotion.GlobalReducedMotion" />，并触发可选的宿主扩展回调（如震屏、闪光与界面缩放联动）。
/// </summary>
public sealed class GodotAccessibilitySettings : IApplyAbleSettings, IResetApplyAbleSettings
{
    private readonly ISettingsModel? _model;
    private readonly AccessibilitySettings? _directData;
    private readonly Action<AccessibilitySettings>? _onApplied;

    /// <summary>
    ///     使用设置模型初始化无障碍设置应用器。
    /// </summary>
    /// <param name="model">承载 <see cref="AccessibilitySettings" /> 的设置模型。</param>
    /// <param name="onApplied">可选的宿主扩展应用回调（在同步全局减少动态标志后调用）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotAccessibilitySettings(
        ISettingsModel model,
        Action<AccessibilitySettings>? onApplied = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _onApplied = onApplied;
    }

    private GodotAccessibilitySettings(
        AccessibilitySettings directData,
        Action<AccessibilitySettings>? onApplied)
    {
        _directData = directData;
        _onApplied = onApplied;
    }

    /// <summary>
    ///     获取当前绑定的无障碍设置数据实例。
    /// </summary>
    public AccessibilitySettings Data => _directData ?? _model!.GetData<AccessibilitySettings>();

    /// <inheritdoc />
    ISettingsData IResetApplyAbleSettings.Data => Data;

    /// <summary>
    ///     使用独立的数据对象创建应用器（适用于轻量宿主或纯单元测试场景）。
    /// </summary>
    /// <param name="data">无障碍设置数据对象。</param>
    /// <param name="onApplied">可选的宿主扩展应用回调。</param>
    /// <returns>新的无障碍设置应用器实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 为 <see langword="null" /> 时抛出。</exception>
    public static GodotAccessibilitySettings ForData(
        AccessibilitySettings data,
        Action<AccessibilitySettings>? onApplied = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new GodotAccessibilitySettings(data, onApplied);
    }

    /// <inheritdoc />
    public Type DataType => typeof(AccessibilitySettings);

    /// <inheritdoc />
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var current = Data;
        GodotUiMotion.GlobalReducedMotion = current.ReducedMotion;
        _onApplied?.Invoke(current);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Reset()
    {
        Data.Reset();
    }

    /// <summary>
    ///     重置为默认无障碍设置并立即应用。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示应用完成的任务。</returns>
    public Task ResetAndApplyAsync(CancellationToken cancellationToken = default)
    {
        Reset();
        return ApplyAsync(cancellationToken);
    }
}
