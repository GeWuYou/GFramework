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
///     无头、可组合的音频设置分组控制器：
///     管理 <see cref="AudioSettings" /> 的草稿绑定、数值范围夹取与校验、实时试听预览、恢复默认、原子提交与取消回滚，
///     不强绑任何具体 UI 皮肤或弹窗外壳。
/// </summary>
public sealed class AudioSettingsSectionController
{
    private readonly SettingsDraftController<AudioSettings> _draft;
    private readonly Func<AudioSettings> _readSource;
    private readonly Func<AudioSettings> _createDefaults;
    private readonly Func<AudioSettings, CancellationToken, Task> _commitAsync;
    private readonly Func<AudioSettings, CancellationToken, Task>? _previewAsync;

    /// <summary>
    ///     使用 <see cref="ISettingsModel" /> 及可选应用/预览委托初始化音频设置分组控制器。
    /// </summary>
    /// <param name="model">承载 <see cref="AudioSettings" /> 的设置模型。</param>
    /// <param name="applyRuntimeAsync">可选实时应用回调（在提交与实时预览/回滚时应用音频总线）。</param>
    /// <param name="saveOnCommit">提交时是否通过 <see cref="ISettingsModel.RequestSaveAsync" /> 持久化（默认 <see langword="true" />）。</param>
    /// <param name="createDefaults">可选默认设置工厂；为空时使用 <see cref="AudioSettings" /> 默认构造。</param>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 为 <see langword="null" /> 时抛出。</exception>
    public AudioSettingsSectionController(
        ISettingsModel model,
        Func<AudioSettings, CancellationToken, Task>? applyRuntimeAsync = null,
        bool saveOnCommit = true,
        Func<AudioSettings>? createDefaults = null)
        : this(
            readSource: () => (model ?? throw new ArgumentNullException(nameof(model))).GetData<AudioSettings>(),
            commitAsync: async (snapshot, ct) =>
            {
                var target = model.GetData<AudioSettings>();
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
    ///     使用自定义读写与提交委托初始化音频设置分组控制器。
    /// </summary>
    /// <param name="readSource">读取当前已生效 <see cref="AudioSettings" /> 的委托。</param>
    /// <param name="commitAsync">提交并持久化草稿的异步委托。</param>
    /// <param name="previewAsync">可选实时试听与取消回滚委托。</param>
    /// <param name="createDefaults">可选默认设置工厂。</param>
    /// <exception cref="ArgumentNullException"><paramref name="readSource" /> 或 <paramref name="commitAsync" /> 为 <see langword="null" /> 时抛出。</exception>
    public AudioSettingsSectionController(
        Func<AudioSettings> readSource,
        Func<AudioSettings, CancellationToken, Task> commitAsync,
        Func<AudioSettings, CancellationToken, Task>? previewAsync = null,
        Func<AudioSettings>? createDefaults = null)
    {
        _readSource = readSource ?? throw new ArgumentNullException(nameof(readSource));
        _commitAsync = commitAsync ?? throw new ArgumentNullException(nameof(commitAsync));
        _previewAsync = previewAsync;
        _createDefaults = createDefaults ?? (static () => new AudioSettings());
        _draft = new SettingsDraftController<AudioSettings>(AudioSettingsComparer.Instance, CloneAudioSettings);
        _draft.StateChanged += (_, args) => StateChanged?.Invoke(this, args);
        BeginEdit();
    }

    /// <summary>当音频草稿状态、脏状态或会话生命周期发生变化时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>获取当前编辑态的音频草稿快照。</summary>
    public AudioSettings Current => _draft.Current;

    /// <summary>获取开启编辑会话时的基准音频快照。</summary>
    public AudioSettings Original => _draft.Original;

    /// <summary>获取当前是否存在未保存的音频修改或待回滚的实时预览。</summary>
    public bool IsDirty => _draft.IsDirty || _draft.HasLivePreview;

    /// <summary>从当前生效源重新载入基准快照并开始新的编辑会话。</summary>
    public void BeginEdit()
    {
        _draft.BeginEdit(_readSource());
    }

    /// <summary>更新主音量（自动夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="volume">目标线性音量。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetMasterVolume(float volume) => UpdateClamped(volume, static (draft, v) => draft.MasterVolume = v);

    /// <summary>更新背景音乐音量（自动夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="volume">目标线性音量。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetBgmVolume(float volume) => UpdateClamped(volume, static (draft, v) => draft.BgmVolume = v);

    /// <summary>更新音效音量（自动夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="volume">目标线性音量。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetSfxVolume(float volume) => UpdateClamped(volume, static (draft, v) => draft.SfxVolume = v);

    /// <summary>更新界面交互音效音量（自动夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="volume">目标线性音量。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetUiVolume(float volume) => UpdateClamped(volume, static (draft, v) => draft.UiVolume = v);

    /// <summary>更新环境底噪音轨音量（自动夹取至 <c>[0, 1]</c>）。</summary>
    /// <param name="volume">目标线性音量。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetAmbientVolume(float volume) => UpdateClamped(volume, static (draft, v) => draft.AmbientVolume = v);

    /// <summary>更新主总线手动静音开关。</summary>
    /// <param name="muted">是否静音。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetMasterMuted(bool muted) => UpdateDraft(draft => draft.MasterMuted = muted);

    /// <summary>更新窗口失焦自动静音开关。</summary>
    /// <param name="muteWhenUnfocused">失焦时是否自动静音。</param>
    /// <returns>更新后的草稿快照。</returns>
    public AudioSettings SetMuteWhenUnfocused(bool muteWhenUnfocused) => UpdateDraft(draft => draft.MuteWhenUnfocused = muteWhenUnfocused);

    /// <summary>更新音频草稿并在配置了实时预览委托时立即触发预览试听。</summary>
    /// <param name="mutator">草稿修改动作（作用于克隆后的草稿实例）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示预览完成的异步任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mutator" /> 为 <see langword="null" /> 时抛出。</exception>
    public Task PreviewAsync(Action<AudioSettings> mutator, CancellationToken cancellationToken = default)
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
                var next = CloneAudioSettings(current);
                mutator(next);
                Sanitize(next);
                return next;
            },
            _previewAsync,
            cancellationToken);
    }

    /// <summary>校验当前音频草稿各通道音量是否处于有效有限区间 <c>[0, 1]</c>。</summary>
    /// <returns>校验失败原因列表；全部合法时返回空列表。</returns>
    public IReadOnlyList<string> Validate()
    {
        var current = _draft.Current;
        var errors = new List<string>();
        ValidateVolume(current.MasterVolume, nameof(AudioSettings.MasterVolume), errors);
        ValidateVolume(current.BgmVolume, nameof(AudioSettings.BgmVolume), errors);
        ValidateVolume(current.SfxVolume, nameof(AudioSettings.SfxVolume), errors);
        ValidateVolume(current.UiVolume, nameof(AudioSettings.UiVolume), errors);
        ValidateVolume(current.AmbientVolume, nameof(AudioSettings.AmbientVolume), errors);
        return errors;
    }

    /// <summary>将当前编辑草稿恢复为默认音频配置（保留基准快照以支持脏状态与取消回滚）。</summary>
    /// <returns>恢复默认后的草稿快照。</returns>
    public AudioSettings ResetToDefaults()
    {
        var defaults = CloneAudioSettings(_createDefaults());
        Sanitize(defaults);
        return _draft.ResetDraft(defaults);
    }

    /// <summary>提交并应用当前音频草稿。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在变更并完成提交返回 <see langword="true" />；无变更时返回 <see langword="false" />。</returns>
    public Task<bool> CommitAsync(CancellationToken cancellationToken = default)
    {
        return _draft.CommitAsync(_commitAsync, cancellationToken);
    }

    /// <summary>放弃当前音频草稿并在执行过实时预览时回滚至基准快照。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public Task RevertAsync(CancellationToken cancellationToken = default)
    {
        return _draft.CancelAsync(_previewAsync, cancellationToken);
    }

    private AudioSettings UpdateClamped(float value, Action<AudioSettings, float> setter)
    {
        var safe = ClampVolume(value);
        return UpdateDraft(draft => setter(draft, safe));
    }

    private AudioSettings UpdateDraft(Action<AudioSettings> mutator)
    {
        return _draft.Update(current =>
        {
            var next = CloneAudioSettings(current);
            mutator(next);
            Sanitize(next);
            return next;
        });
    }

    private static float ClampVolume(float value) =>
        float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;

    private static void Sanitize(AudioSettings settings)
    {
        settings.MasterVolume = ClampVolume(settings.MasterVolume);
        settings.BgmVolume = ClampVolume(settings.BgmVolume);
        settings.SfxVolume = ClampVolume(settings.SfxVolume);
        settings.UiVolume = ClampVolume(settings.UiVolume);
        settings.AmbientVolume = ClampVolume(settings.AmbientVolume);
    }

    private static void ValidateVolume(float value, string name, List<string> errors)
    {
        if (!float.IsFinite(value) || value < 0f || value > 1f)
        {
            errors.Add($"{name} must be finite and within [0, 1].");
        }
    }

    private static AudioSettings CloneAudioSettings(AudioSettings source) => (AudioSettings)source.Clone();

    private sealed class AudioSettingsComparer : IEqualityComparer<AudioSettings>
    {
        /// <summary>获取全局单例比较器。</summary>
        public static readonly AudioSettingsComparer Instance = new();

        /// <inheritdoc />
        public bool Equals(AudioSettings? x, AudioSettings? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return MathF.Abs(x.MasterVolume - y.MasterVolume) < 1e-4f &&
                   MathF.Abs(x.BgmVolume - y.BgmVolume) < 1e-4f &&
                   MathF.Abs(x.SfxVolume - y.SfxVolume) < 1e-4f &&
                   MathF.Abs(x.UiVolume - y.UiVolume) < 1e-4f &&
                   MathF.Abs(x.AmbientVolume - y.AmbientVolume) < 1e-4f &&
                   x.MasterMuted == y.MasterMuted &&
                   x.MuteWhenUnfocused == y.MuteWhenUnfocused;
        }

        /// <inheritdoc />
        public int GetHashCode(AudioSettings obj)
        {
            return HashCode.Combine(
                obj.MasterVolume,
                obj.BgmVolume,
                obj.SfxVolume,
                obj.UiVolume,
                obj.AmbientVolume,
                obj.MasterMuted,
                obj.MuteWhenUnfocused);
        }
    }
}
