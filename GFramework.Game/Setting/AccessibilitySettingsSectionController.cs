// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

namespace GFramework.Game.Setting;

/// <summary>
///     无头、可组合的无障碍设置分组控制器：
///     管理 <see cref="AccessibilitySettings" /> 的草稿绑定、缩放与震屏倍率校验、实时预览、恢复默认、原子提交与取消回滚。
/// </summary>
public sealed class AccessibilitySettingsSectionController
{
    private readonly SettingsDraftController<AccessibilitySettings> _draft;
    private readonly Func<AccessibilitySettings> _readSource;
    private readonly Func<AccessibilitySettings> _createDefaults;
    private readonly Func<AccessibilitySettings, CancellationToken, Task> _commitAsync;
    private readonly Func<AccessibilitySettings, CancellationToken, Task>? _previewAsync;

    /// <summary>
    ///     使用 <see cref="ISettingsModel" /> 及可选应用/预览委托初始化无障碍设置分组控制器。
    /// </summary>
    /// <param name="model">承载 <see cref="AccessibilitySettings" /> 的设置模型。</param>
    /// <param name="applyRuntimeAsync">可选实时应用回调。</param>
    /// <param name="saveOnCommit">提交时是否请求保存设置模型（默认 <see langword="true" />）。</param>
    /// <param name="createDefaults">可选默认无障碍设置工厂。</param>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 为 <see langword="null" /> 时抛出。</exception>
    public AccessibilitySettingsSectionController(
        ISettingsModel model,
        Func<AccessibilitySettings, CancellationToken, Task>? applyRuntimeAsync = null,
        bool saveOnCommit = true,
        Func<AccessibilitySettings>? createDefaults = null)
        : this(
            readSource: () => (model ?? throw new ArgumentNullException(nameof(model))).GetData<AccessibilitySettings>(),
            commitAsync: async (snapshot, ct) =>
            {
                var target = model.GetData<AccessibilitySettings>();
                target.LoadFrom(snapshot);
                if (applyRuntimeAsync is not null)
                {
                    await applyRuntimeAsync(target, ct).ConfigureAwait(true);
                }

                if (saveOnCommit)
                {
                    await model.RequestSaveAsync(ct).ConfigureAwait(true);
                }
            },
            previewAsync: applyRuntimeAsync,
            createDefaults: createDefaults)
    {
    }

    /// <summary>
    ///     使用自定义读写与提交委托初始化无障碍设置分组控制器。
    /// </summary>
    /// <param name="readSource">读取当前已生效 <see cref="AccessibilitySettings" /> 的委托。</param>
    /// <param name="commitAsync">提交并持久化草稿的异步委托。</param>
    /// <param name="previewAsync">可选实时预览与取消回滚委托。</param>
    /// <param name="createDefaults">可选默认无障碍设置工厂。</param>
    /// <exception cref="ArgumentNullException"><paramref name="readSource" /> 或 <paramref name="commitAsync" /> 为 <see langword="null" /> 时抛出。</exception>
    public AccessibilitySettingsSectionController(
        Func<AccessibilitySettings> readSource,
        Func<AccessibilitySettings, CancellationToken, Task> commitAsync,
        Func<AccessibilitySettings, CancellationToken, Task>? previewAsync = null,
        Func<AccessibilitySettings>? createDefaults = null)
    {
        _readSource = readSource ?? throw new ArgumentNullException(nameof(readSource));
        _commitAsync = commitAsync ?? throw new ArgumentNullException(nameof(commitAsync));
        _previewAsync = previewAsync;
        _createDefaults = createDefaults ?? (static () => new AccessibilitySettings());
        _draft = new SettingsDraftController<AccessibilitySettings>(
            AccessibilitySettingsComparer.Instance,
            CloneAccessibilitySettings);
        _draft.StateChanged += (_, args) => StateChanged?.Invoke(this, args);
        BeginEdit();
    }

    /// <summary>当无障碍草稿或脏状态发生变化时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>获取当前编辑态的无障碍设置草稿。</summary>
    public AccessibilitySettings Current => _draft.Current;

    /// <summary>获取开启编辑会话时的基准无障碍设置。</summary>
    public AccessibilitySettings Original => _draft.Original;

    /// <summary>获取当前是否存在未保存的无障碍修改或待回滚预览。</summary>
    public bool IsDirty => _draft.IsDirty || _draft.HasLivePreview;

    /// <summary>从当前生效源重新载入基准快照并开始新的编辑会话。</summary>
    public void BeginEdit() => _draft.BeginEdit(_readSource());

    /// <summary>设置减少动态模式。</summary>
    /// <param name="enabled">是否启用减少动态。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetReducedMotion(bool enabled) => UpdateDraft(d => d.ReducedMotion = enabled);

    /// <summary>设置减少闪光模式。</summary>
    /// <param name="enabled">是否启用减少闪光。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetReducedFlash(bool enabled) => UpdateDraft(d => d.ReducedFlash = enabled);

    /// <summary>设置屏幕震动倍率（自动夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="scale">目标震屏倍率。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetScreenShakeScale(float scale) => UpdateDraft(d => d.ScreenShakeScale = scale);

    /// <summary>设置界面缩放倍率（自动夹取至 <c>[0.75, 1.5]</c>）。</summary>
    /// <param name="scale">目标界面缩放倍率。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetUiScale(float scale) => UpdateDraft(d => d.UiScale = scale);

    /// <summary>设置高对比度模式。</summary>
    /// <param name="enabled">是否启用高对比度。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetHighContrast(bool enabled) => UpdateDraft(d => d.HighContrast = enabled);

    /// <summary>设置文字缩放档位索引（非负整数）。</summary>
    /// <param name="index">目标字号档位索引。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetTextScaleIndex(int index) => UpdateDraft(d => d.TextScaleIndex = Math.Max(0, index));

    /// <summary>设置是否显示伤害/飘字数值。</summary>
    /// <param name="enabled">是否显示飘字数值。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetShowDamageNumbers(bool enabled) => UpdateDraft(d => d.ShowDamageNumbers = enabled);

    /// <summary>设置是否启用逐字打字机揭示效果。</summary>
    /// <param name="enabled">是否启用打字机效果。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AccessibilitySettings SetEnableTypewriterText(bool enabled) => UpdateDraft(d => d.EnableTypewriterText = enabled);

    /// <summary>更新草稿并触发可选实时预览回调。</summary>
    /// <param name="mutator">草稿修改动作。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示预览完成的异步任务。</returns>
    public Task PreviewAsync(Action<AccessibilitySettings> mutator, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mutator);
        if (_previewAsync is null)
        {
            _ = UpdateDraft(mutator);
            return Task.CompletedTask;
        }

        return _draft.PreviewAsync(
            current =>
            {
                var next = CloneAccessibilitySettings(current);
                mutator(next);
                return next;
            },
            _previewAsync,
            cancellationToken);
    }

    /// <summary>校验当前无障碍设置草稿字段合法性。</summary>
    /// <returns>校验失败原因列表；全部合法时返回空列表。</returns>
    public IReadOnlyList<string> Validate()
    {
        var current = _draft.Current;
        var errors = new List<string>();
        if (!float.IsFinite(current.ScreenShakeScale) || current.ScreenShakeScale < 0f || current.ScreenShakeScale > 1f)
        {
            errors.Add("ScreenShakeScale must be within [0, 1].");
        }

        if (!float.IsFinite(current.UiScale) || current.UiScale < 0.75f || current.UiScale > 1.5f)
        {
            errors.Add("UiScale must be within [0.75, 1.5].");
        }

        if (current.TextScaleIndex < 0)
        {
            errors.Add("TextScaleIndex must be non-negative.");
        }

        return errors;
    }

    /// <summary>将当前草稿重置为默认无障碍设置。</summary>
    /// <returns>重置后的草稿快照。</returns>
    public AccessibilitySettings ResetToDefaults() =>
        _draft.ResetDraft(CloneAccessibilitySettings(_createDefaults()));

    /// <summary>提交并应用当前无障碍草稿。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在变更并完成提交返回 <see langword="true" />；无变更时返回 <see langword="false" />。</returns>
    public Task<bool> CommitAsync(CancellationToken cancellationToken = default) =>
        _draft.CommitAsync(_commitAsync, cancellationToken);

    /// <summary>放弃当前无障碍草稿并在执行过预览时回滚至基准快照。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public Task RevertAsync(CancellationToken cancellationToken = default) =>
        _draft.CancelAsync(_previewAsync, cancellationToken);

    private AccessibilitySettings UpdateDraft(Action<AccessibilitySettings> mutator)
    {
        return _draft.Update(current =>
        {
            var next = CloneAccessibilitySettings(current);
            mutator(next);
            return next;
        });
    }

    private static AccessibilitySettings CloneAccessibilitySettings(AccessibilitySettings source) =>
        (AccessibilitySettings)source.Clone();

    private sealed class AccessibilitySettingsComparer : IEqualityComparer<AccessibilitySettings>
    {
        /// <summary>获取全局单例比较器。</summary>
        public static readonly AccessibilitySettingsComparer Instance = new();

        /// <inheritdoc />
        public bool Equals(AccessibilitySettings? x, AccessibilitySettings? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return x.ReducedMotion == y.ReducedMotion &&
                   x.ReducedFlash == y.ReducedFlash &&
                   MathF.Abs(x.ScreenShakeScale - y.ScreenShakeScale) < 1e-4f &&
                   MathF.Abs(x.UiScale - y.UiScale) < 1e-4f &&
                   x.HighContrast == y.HighContrast &&
                   x.TextScaleIndex == y.TextScaleIndex &&
                   x.ShowDamageNumbers == y.ShowDamageNumbers &&
                   x.EnableTypewriterText == y.EnableTypewriterText;
        }

        /// <inheritdoc />
        public int GetHashCode(AccessibilitySettings obj)
        {
            return HashCode.Combine(
                obj.ReducedMotion,
                obj.ReducedFlash,
                obj.ScreenShakeScale,
                obj.UiScale,
                obj.HighContrast,
                obj.TextScaleIndex,
                obj.ShowDamageNumbers,
                obj.EnableTypewriterText);
        }
    }
}
