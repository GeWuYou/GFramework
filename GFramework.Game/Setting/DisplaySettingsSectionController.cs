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
///     无头、可组合的显示/图形设置分组控制器：
///     管理 <see cref="GraphicsSettings" /> 的草稿编辑、分辨率/帧率校验、恢复默认、原子提交与取消回滚，
///     并区分本次提交是否仅变更非几何参数（如垂直同步与帧率上限）。
/// </summary>
public sealed class DisplaySettingsSectionController
{
    private readonly SettingsDraftController<GraphicsSettings> _draft;
    private readonly Func<GraphicsSettings> _readSource;
    private readonly Func<GraphicsSettings> _createDefaults;
    private readonly Func<GraphicsSettings, CancellationToken, Task> _commitAsync;

    /// <summary>
    ///     使用 <see cref="ISettingsModel" /> 及可选应用委托初始化显示设置分组控制器。
    /// </summary>
    /// <param name="model">承载 <see cref="GraphicsSettings" /> 的设置模型。</param>
    /// <param name="applyRuntimeAsync">可选运行时显示设置应用回调。</param>
    /// <param name="saveOnCommit">提交时是否请求保存设置模型（默认 <see langword="true" />）。</param>
    /// <param name="createDefaults">可选默认图形设置工厂。</param>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> 为 <see langword="null" /> 时抛出。</exception>
    public DisplaySettingsSectionController(
        ISettingsModel model,
        Func<GraphicsSettings, CancellationToken, Task>? applyRuntimeAsync = null,
        bool saveOnCommit = true,
        Func<GraphicsSettings>? createDefaults = null)
        : this(
            readSource: () => (model ?? throw new ArgumentNullException(nameof(model))).GetData<GraphicsSettings>(),
            commitAsync: async (snapshot, ct) =>
            {
                var target = model.GetData<GraphicsSettings>();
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
            createDefaults: createDefaults)
    {
    }

    /// <summary>
    ///     使用自定义读写与提交委托初始化显示设置分组控制器。
    /// </summary>
    /// <param name="readSource">读取当前已生效 <see cref="GraphicsSettings" /> 的委托。</param>
    /// <param name="commitAsync">提交并应用草稿的异步委托。</param>
    /// <param name="createDefaults">可选默认图形设置工厂。</param>
    /// <exception cref="ArgumentNullException"><paramref name="readSource" /> 或 <paramref name="commitAsync" /> 为 <see langword="null" /> 时抛出。</exception>
    public DisplaySettingsSectionController(
        Func<GraphicsSettings> readSource,
        Func<GraphicsSettings, CancellationToken, Task> commitAsync,
        Func<GraphicsSettings>? createDefaults = null)
    {
        _readSource = readSource ?? throw new ArgumentNullException(nameof(readSource));
        _commitAsync = commitAsync ?? throw new ArgumentNullException(nameof(commitAsync));
        _createDefaults = createDefaults ?? (static () => new GraphicsSettings());
        _draft = new SettingsDraftController<GraphicsSettings>(GraphicsSettingsComparer.Instance, CloneGraphicsSettings);
        _draft.StateChanged += (_, args) => StateChanged?.Invoke(this, args);
        BeginEdit();
    }

    /// <summary>当显示草稿或脏状态发生变化时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>获取当前编辑态的图形设置草稿。</summary>
    public GraphicsSettings Current => _draft.Current;

    /// <summary>获取开启编辑会话时的基准图形设置。</summary>
    public GraphicsSettings Original => _draft.Original;

    /// <summary>获取当前是否存在未保存的显示设置修改。</summary>
    public bool IsDirty => _draft.IsDirty;

    /// <summary>获取当前草稿相对基准快照是否涉及窗口模式或分辨率等几何变更。</summary>
    public bool HasGeometryChanges
    {
        get
        {
            var original = _draft.Original;
            var current = _draft.Current;
            return original.WindowMode != current.WindowMode ||
                   original.ResolutionWidth != current.ResolutionWidth ||
                   original.ResolutionHeight != current.ResolutionHeight;
        }
    }

    /// <summary>从当前生效源重新载入基准快照并开始新的编辑会话。</summary>
    public void BeginEdit()
    {
        _draft.BeginEdit(_readSource());
    }

    /// <summary>更新窗口显示模式。</summary>
    /// <param name="mode">目标窗口显示模式。</param>
    /// <returns>更新后的草稿快照。</returns>
    public GraphicsSettings SetWindowMode(WindowDisplayMode mode) =>
        UpdateDraft(draft => draft.WindowMode = mode);

    /// <summary>更新全屏开关（保留独占全屏兼容语义）。</summary>
    /// <param name="fullscreen">是否开启全屏。</param>
    /// <returns>更新后的草稿快照。</returns>
    public GraphicsSettings SetFullscreen(bool fullscreen) =>
        UpdateDraft(draft => draft.Fullscreen = fullscreen);

    /// <summary>更新目标分辨率（宽高均须为正整数）。</summary>
    /// <param name="width">水平分辨率像素数。</param>
    /// <param name="height">垂直分辨率像素数。</param>
    /// <returns>更新后的草稿快照。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width" /> 或 <paramref name="height" /> 小于等于 <c>0</c> 时抛出。</exception>
    public GraphicsSettings SetResolution(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return UpdateDraft(draft =>
        {
            draft.ResolutionWidth = width;
            draft.ResolutionHeight = height;
        });
    }

    /// <summary>更新垂直同步开关。</summary>
    /// <param name="vsync">垂直同步状态（<see langword="null" /> 表示保持引擎默认）。</param>
    /// <returns>更新后的草稿快照。</returns>
    public GraphicsSettings SetVSync(bool? vsync) =>
        UpdateDraft(draft => draft.VSync = vsync);

    /// <summary>更新最大帧率上限（<c>0</c> 表示不限制，<see langword="null" /> 表示不修改）。</summary>
    /// <param name="maxFps">最大帧率上限。</param>
    /// <returns>更新后的草稿快照。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxFps" /> 为负数时抛出。</exception>
    public GraphicsSettings SetMaxFps(int? maxFps)
    {
        if (maxFps is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFps), maxFps, "MaxFps must be non-negative.");
        }

        return UpdateDraft(draft => draft.MaxFps = maxFps);
    }

    /// <summary>校验当前显示设置草稿的分辨率与帧率约束。</summary>
    /// <returns>校验失败原因列表；全部合法时返回空列表。</returns>
    public IReadOnlyList<string> Validate()
    {
        var current = _draft.Current;
        var errors = new List<string>();
        if (current.ResolutionWidth <= 0)
        {
            errors.Add("ResolutionWidth must be positive.");
        }

        if (current.ResolutionHeight <= 0)
        {
            errors.Add("ResolutionHeight must be positive.");
        }

        if (current.MaxFps is < 0)
        {
            errors.Add("MaxFps must be non-negative.");
        }

        return errors;
    }

    /// <summary>将当前显示草稿恢复为默认图形设置。</summary>
    /// <returns>恢复默认后的草稿快照。</returns>
    public GraphicsSettings ResetToDefaults()
    {
        return _draft.ResetDraft(CloneGraphicsSettings(_createDefaults()));
    }

    /// <summary>校验并提交当前显示草稿。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在变更并完成提交返回 <see langword="true" />；无变更时返回 <see langword="false" />。</returns>
    /// <exception cref="InvalidOperationException">草稿存在校验错误时抛出。</exception>
    public Task<bool> CommitAsync(CancellationToken cancellationToken = default)
    {
        var errors = Validate();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Display settings validation failed: {string.Join("; ", errors)}");
        }

        return _draft.CommitAsync(_commitAsync, cancellationToken);
    }

    /// <summary>放弃未保存的显示草稿并还原至基准快照。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public Task RevertAsync(CancellationToken cancellationToken = default)
    {
        return _draft.CancelAsync(revertPreviewAsync: null, cancellationToken);
    }

    private GraphicsSettings UpdateDraft(Action<GraphicsSettings> mutator)
    {
        return _draft.Update(current =>
        {
            var next = CloneGraphicsSettings(current);
            mutator(next);
            return next;
        });
    }

    private static GraphicsSettings CloneGraphicsSettings(GraphicsSettings source) => (GraphicsSettings)source.Clone();

    private sealed class GraphicsSettingsComparer : IEqualityComparer<GraphicsSettings>
    {
        /// <summary>获取全局单例比较器。</summary>
        public static readonly GraphicsSettingsComparer Instance = new();

        /// <inheritdoc />
        public bool Equals(GraphicsSettings? x, GraphicsSettings? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return x.WindowMode == y.WindowMode &&
                   x.ResolutionWidth == y.ResolutionWidth &&
                   x.ResolutionHeight == y.ResolutionHeight &&
                   x.VSync == y.VSync &&
                   x.MaxFps == y.MaxFps;
        }

        /// <inheritdoc />
        public int GetHashCode(GraphicsSettings obj)
        {
            return HashCode.Combine(
                obj.WindowMode,
                obj.ResolutionWidth,
                obj.ResolutionHeight,
                obj.VSync,
                obj.MaxFps);
        }
    }
}
