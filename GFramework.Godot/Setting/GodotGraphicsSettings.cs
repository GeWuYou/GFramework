// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using Godot;

namespace GFramework.Godot.Setting;

/// <summary>
///     Godot图形设置应用器
/// </summary>
/// <remarks>
///     在 headless 或编辑器嵌入式窗口环境下跳过原生窗口几何修改；
///     从窗口模式切换至全屏时保存当前窗口尺寸、位置与模式，切回窗口模式且未修改目标分辨率时予以恢复。
/// </remarks>
public class GodotGraphicsSettings : IResetApplyAbleSettings
{
    private readonly ISettingsModel? _model;
    private readonly IGodotDisplayBackend _backend;

    private readonly GodotGraphicsSettingsOptions? _options;
    private bool _hasSavedWindowedGeometry;
    private Vector2I _savedFullscreenTargetSize;
    private DisplayServer.WindowMode _savedWindowedMode = DisplayServer.WindowMode.Windowed;
    private Vector2I _savedWindowedPosition;
    private Vector2I _savedWindowedSize;

    /// <summary>对已有显示配置使用同一窗口策略，不改变其文档格式。每个窗口应复用一个应用器。</summary>
    /// <param name="data">由宿主持有和持久化的可变设置。</param>
    /// <param name="options">缩放与通知选项。</param>
    /// <returns>在 Godot 主线程应用的图形设置。</returns>
    /// <exception cref="ArgumentNullException">配置为空。</exception>
    public static GodotGraphicsSettings ForData(GraphicsSettings data, GodotGraphicsSettingsOptions? options = null)
        => new(data, options);

    private GodotGraphicsSettings(GraphicsSettings data, GodotGraphicsSettingsOptions? options)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
        _backend = new GodotDisplayServerBackend();
        _options = options;
    }


    /// <summary>
    ///     使用默认的 Godot 显示后端初始化图形设置应用器。
    /// </summary>
    /// <param name="model">设置模型接口。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotGraphicsSettings(ISettingsModel model)
        : this(model, new GodotDisplayServerBackend(), options: null)
    {
    }

    /// <summary>
    ///     使用默认的 Godot 显示后端与可选缩放钩子配置初始化图形设置应用器。
    /// </summary>
    /// <param name="model">设置模型接口。</param>
    /// <param name="options">可选的 UI 内容缩放钩子与应用后通知配置。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotGraphicsSettings(ISettingsModel model, GodotGraphicsSettingsOptions? options)
        : this(model, new GodotDisplayServerBackend(), options)
    {
    }

    /// <summary>
    ///     使用可替换的显示后端初始化图形设置应用器（用于单元测试）。
    /// </summary>
    /// <param name="model">设置模型接口。</param>
    /// <param name="backend">显示后端实现。</param>
    /// <param name="options">可选的 UI 内容缩放钩子与应用后通知配置。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 或 <paramref name="backend" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    internal GodotGraphicsSettings(
        ISettingsModel model,
        IGodotDisplayBackend backend,
        GodotGraphicsSettingsOptions? options = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _options = options;
        Data = _model.GetData<GraphicsSettings>();
    }

    /// <summary>
    ///     将当前图形设置同步应用到 Godot 引擎。
    /// </summary>
    /// <param name="cancellationToken">Cancels before applying native changes.</param>
    /// <returns>已完成的任务；该实现只执行同步引擎调用，不会启动后台异步工作。</returns>
    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ApplyWindowSettings();
        return Task.CompletedTask;
    }

    /// <summary>在 Godot 主线程同步应用本次窗口配置，保留切换全屏前的几何快照。</summary>
    public void Apply() => ApplyWindowSettings();

    private void ApplyWindowSettings()
    {
        var settings = _model?.GetData<GraphicsSettings>() ?? (GraphicsSettings)Data;
        var requestedSize = new Vector2I(settings.ResolutionWidth, settings.ResolutionHeight);

        // 无头运行环境与嵌入式编辑器窗口由宿主全权管理窗口几何，应用器不应改动窗口状态。
        if (_backend.IsHeadless() || _backend.IsEmbeddedWindow())
        {
            if (_options?.ApplyScaleInEmbeddedWindow == true && _backend.IsEmbeddedWindow())
            {
                ApplyUiScaleAndNotify(settings, requestedSize);
            }

            return;
        }

        if (settings.Fullscreen)
        {
            ApplyFullscreen(requestedSize);
        }
        else
        {
            ApplyWindowed(requestedSize);
        }

        ApplyUiScaleAndNotify(settings, requestedSize);
    }

    /// <summary>
    ///     重置图形设置
    /// </summary>
    public void Reset()
    {
        (_model?.GetData<GraphicsSettings>() ?? (GraphicsSettings)Data).Reset();
    }

    /// <summary>
    ///     获取图形设置的数据对象。
    ///     该属性提供对图形设置数据的只读访问。
    /// </summary>
    public ISettingsData Data
    {
        get;
    }

    /// <summary>
    ///     获取图形设置数据的类型。
    ///     该属性返回图形设置数据的具体类型信息。
    /// </summary>
    public Type DataType { get; } = typeof(GraphicsSettings);

    private void ApplyFullscreen(Vector2I requestedSize)
    {
        var currentMode = _backend.GetWindowMode();
        if (IsFullscreenMode(currentMode))
        {
            return;
        }

        _savedWindowedMode = currentMode;
        _savedWindowedSize = _backend.GetWindowSize();
        _savedWindowedPosition = _backend.GetWindowPosition();
        _savedFullscreenTargetSize = requestedSize;
        _hasSavedWindowedGeometry = _savedWindowedSize.X > 0 && _savedWindowedSize.Y > 0;

        _backend.SetWindowBorderless(borderless: false);
        _backend.SetWindowMode(DisplayServer.WindowMode.Fullscreen);
    }

    private void ApplyWindowed(Vector2I requestedSize)
    {
        var currentMode = _backend.GetWindowMode();
        var leavingFullscreen = IsFullscreenMode(currentMode);

        _backend.SetWindowBorderless(borderless: false);
        _backend.SetWindowMode(DisplayServer.WindowMode.Windowed);

        if (leavingFullscreen && _hasSavedWindowedGeometry && requestedSize == _savedFullscreenTargetSize)
        {
            _backend.SetWindowSize(_savedWindowedSize);
            _backend.SetWindowPosition(_savedWindowedPosition);
            if (_savedWindowedMode != DisplayServer.WindowMode.Windowed)
            {
                _backend.SetWindowMode(_savedWindowedMode);
            }

            // 窗口几何快照仅生效一次，避免外部代码绕过应用器切全屏后再回放过期位置和尺寸。
            _hasSavedWindowedGeometry = false;
            return;
        }

        _hasSavedWindowedGeometry = false;
        if (requestedSize.X <= 0 || requestedSize.Y <= 0)
        {
            return;
        }

        _backend.SetWindowSize(requestedSize);
        var screenSize = _backend.GetPrimaryScreenSize();
        var centeredX = Math.Max(0, (screenSize.X - requestedSize.X) / 2);
        var centeredY = Math.Max(0, (screenSize.Y - requestedSize.Y) / 2);
        _backend.SetWindowPosition(new Vector2I(centeredX, centeredY));
    }

    private void ApplyUiScaleAndNotify(GraphicsSettings settings, Vector2I requestedSize)
    {
        if (_options is null)
        {
            return;
        }

        var currentSize = _backend.GetWindowSize();
        var effectiveSize = currentSize.X > 0 && currentSize.Y > 0 ? currentSize : requestedSize;

        if (_options.ResolveContentScaleFactor is { } resolver)
        {
            var resolved = resolver(effectiveSize, settings);
            if (resolved is { } factor && float.IsFinite(factor) && factor > 0f &&
                !Mathf.IsEqualApprox(_backend.GetContentScaleFactor(), factor))
            {
                _backend.SetContentScaleFactor(factor);
            }
        }

        _options.OnApplied?.Invoke(effectiveSize, settings);
    }

    private static bool IsFullscreenMode(DisplayServer.WindowMode mode)
    {
        return mode is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
    }
}
