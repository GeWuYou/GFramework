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
///     无头、可组合的语言/本地化设置分组控制器：
///     管理 <see cref="LocalizationSettings" /> 的草稿编辑、可选受支持语言校验、可配置默认语言重置、原子提交与取消回滚。
/// </summary>
public sealed class LocalizationSettingsSectionController
{
    private readonly SettingsDraftController<LocalizationSettings> _draft;
    private readonly Func<LocalizationSettings> _readSource;
    private readonly Func<LocalizationSettings, CancellationToken, Task> _commitAsync;
    private readonly LocalizationSettingsOptions _options;
    private readonly HashSet<string>? _supportedLanguages;

    /// <summary>
    ///     使用 <see cref="ISettingsModel" /> 及可选本地化配置初始化语言设置分组控制器。
    /// </summary>
    /// <param name="model">承载 <see cref="LocalizationSettings" /> 的设置模型。</param>
    /// <param name="options">可选的默认语言与受支持语言列表配置。</param>
    /// <param name="applyRuntimeAsync">可选运行时语言切换回调。</param>
    /// <param name="saveOnCommit">提交时是否请求保存设置模型（默认 <see langword="true" />）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 为 <see langword="null" /> 时抛出。</exception>
    public LocalizationSettingsSectionController(
        ISettingsModel model,
        LocalizationSettingsOptions? options = null,
        Func<LocalizationSettings, CancellationToken, Task>? applyRuntimeAsync = null,
        bool saveOnCommit = true)
        : this(
            readSource: () => (model ?? throw new ArgumentNullException(nameof(model))).GetData<LocalizationSettings>(),
            commitAsync: async (snapshot, ct) =>
            {
                var target = model.GetData<LocalizationSettings>();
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
            options: options)
    {
    }

    /// <summary>
    ///     使用自定义读写与提交委托初始化语言设置分组控制器。
    /// </summary>
    /// <param name="readSource">读取当前已生效 <see cref="LocalizationSettings" /> 的委托。</param>
    /// <param name="commitAsync">提交并应用语言草稿的异步委托。</param>
    /// <param name="options">可选的默认语言与受支持语言列表配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="readSource" /> 或 <paramref name="commitAsync" /> 为 <see langword="null" /> 时抛出。</exception>
    public LocalizationSettingsSectionController(
        Func<LocalizationSettings> readSource,
        Func<LocalizationSettings, CancellationToken, Task> commitAsync,
        LocalizationSettingsOptions? options = null)
    {
        _readSource = readSource ?? throw new ArgumentNullException(nameof(readSource));
        _commitAsync = commitAsync ?? throw new ArgumentNullException(nameof(commitAsync));
        _options = options ?? new LocalizationSettingsOptions();
        _supportedLanguages = BuildSupportedSet(_options.SupportedLanguages);
        _draft = new SettingsDraftController<LocalizationSettings>(
            LocalizationSettingsComparer.Instance,
            CloneLocalizationSettings);
        _draft.StateChanged += (_, args) => StateChanged?.Invoke(this, args);
        BeginEdit();
    }

    /// <summary>当语言设置草稿或脏状态发生变化时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>获取生效的本地化配置选项。</summary>
    public LocalizationSettingsOptions Options => _options;

    /// <summary>获取当前编辑态的语言设置草稿。</summary>
    public LocalizationSettings Current => _draft.Current;

    /// <summary>获取开启编辑会话时的基准语言设置。</summary>
    public LocalizationSettings Original => _draft.Original;

    /// <summary>获取当前是否存在未保存的语言修改。</summary>
    public bool IsDirty => _draft.IsDirty;

    /// <summary>从当前生效源重新载入基准快照并开始新的编辑会话。</summary>
    public void BeginEdit() => _draft.BeginEdit(_readSource());

    /// <summary>尝试在草稿中切换目标语言（若配置了受支持语言白名单，则仅接受白名单内语言）。</summary>
    /// <param name="language">目标语言显示名或 locale 代码。</param>
    /// <returns>语言有效并已更新草稿返回 <see langword="true" />；为空或不在受支持列表中返回 <see langword="false" />。</returns>
    public bool TrySetLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return false;
        }

        var trimmed = language.Trim();
        if (_supportedLanguages is not null && !_supportedLanguages.Contains(trimmed))
        {
            return false;
        }

        _ = _draft.Update(current =>
        {
            var next = CloneLocalizationSettings(current);
            next.Language = trimmed;
            return next;
        });
        return true;
    }

    /// <summary>校验当前语言草稿非空且（若配置了白名单）位于受支持语言集合中。</summary>
    /// <returns>校验失败原因列表；全部合法时返回空列表。</returns>
    public IReadOnlyList<string> Validate()
    {
        var current = _draft.Current;
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(current.Language))
        {
            errors.Add("Language cannot be empty.");
        }
        else if (_supportedLanguages is not null && !_supportedLanguages.Contains(current.Language.Trim()))
        {
            errors.Add($"Language '{current.Language}' is not in the supported languages list.");
        }

        return errors;
    }

    /// <summary>将当前草稿重置为 <see cref="Options" /> 指定的默认语言。</summary>
    /// <returns>重置后的草稿快照。</returns>
    public LocalizationSettings ResetToDefaults()
    {
        var defaults = new LocalizationSettings(_options);
        return _draft.ResetDraft(defaults);
    }

    /// <summary>校验并提交当前语言草稿。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在变更并完成提交返回 <see langword="true" />；无变更时返回 <see langword="false" />。</returns>
    /// <exception cref="InvalidOperationException">草稿校验失败时抛出。</exception>
    public Task<bool> CommitAsync(CancellationToken cancellationToken = default)
    {
        var errors = Validate();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Localization settings validation failed: {string.Join("; ", errors)}");
        }

        return _draft.CommitAsync(_commitAsync, cancellationToken);
    }

    /// <summary>放弃当前未保存语言草稿并还原至基准快照。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public Task RevertAsync(CancellationToken cancellationToken = default) =>
        _draft.CancelAsync(revertPreviewAsync: null, cancellationToken);

    private static LocalizationSettings CloneLocalizationSettings(LocalizationSettings source) =>
        (LocalizationSettings)source.Clone();

    private static HashSet<string>? BuildSupportedSet(IReadOnlyList<string>? supported)
    {
        if (supported is null || supported.Count == 0)
        {
            return null;
        }

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < supported.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(supported[i]))
            {
                set.Add(supported[i].Trim());
            }
        }

        return set.Count == 0 ? null : set;
    }

    private sealed class LocalizationSettingsComparer : IEqualityComparer<LocalizationSettings>
    {
        /// <summary>获取全局单例比较器。</summary>
        public static readonly LocalizationSettingsComparer Instance = new();

        /// <inheritdoc />
        public bool Equals(LocalizationSettings? x, LocalizationSettings? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return string.Equals(x.Language, y.Language, StringComparison.Ordinal);
        }

        /// <inheritdoc />
        public int GetHashCode(LocalizationSettings obj) =>
            StringComparer.Ordinal.GetHashCode(obj.Language ?? string.Empty);
    }
}
