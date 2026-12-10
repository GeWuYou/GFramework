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
    private readonly ISettingsModel _model;
    private readonly IGodotDisplayBackend _backend;
    private bool _hasSavedWindowedGeometry;
    private Vector2I _savedFullscreenTargetSize;
    private DisplayServer.WindowMode _savedWindowedMode = DisplayServer.WindowMode.Windowed;
    private Vector2I _savedWindowedPosition;
    private Vector2I _savedWindowedSize;

    /// <summary>
    ///     使用默认的 Godot 显示后端初始化图形设置应用器。
    /// </summary>
    /// <param name="model">设置模型接口。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotGraphicsSettings(ISettingsModel model)
        : this(model, new GodotDisplayServerBackend())
    {
    }

    /// <summary>
    ///     使用可替换的显示后端初始化图形设置应用器（用于单元测试）。
    /// </summary>
    /// <param name="model">设置模型接口。</param>
    /// <param name="backend">显示后端实现。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 或 <paramref name="backend" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    internal GodotGraphicsSettings(ISettingsModel model, IGodotDisplayBackend backend)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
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

        // 无头运行环境与嵌入式编辑器窗口由宿主全权管理窗口几何，应用器不应改动窗口状态。
        if (_backend.IsHeadless() || _backend.IsEmbeddedWindow())
        {
            return Task.CompletedTask;
        }

        var settings = _model.GetData<GraphicsSettings>();
        var requestedSize = new Vector2I(settings.ResolutionWidth, settings.ResolutionHeight);
        if (settings.Fullscreen)
        {
            ApplyFullscreen(requestedSize);
        }
        else
        {
            ApplyWindowed(requestedSize);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    ///     重置图形设置
    /// </summary>
    public void Reset()
    {
        _model.GetData<GraphicsSettings>().Reset();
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
        if (!IsFullscreenMode(currentMode))
        {
            _savedWindowedMode = currentMode;
            _savedWindowedSize = _backend.GetWindowSize();
            _savedWindowedPosition = _backend.GetWindowPosition();
            _savedFullscreenTargetSize = requestedSize;
            _hasSavedWindowedGeometry = _savedWindowedSize.X > 0 && _savedWindowedSize.Y > 0;
        }

        _backend.SetWindowBorderless(borderless: false);
        if (currentMode != DisplayServer.WindowMode.Fullscreen)
        {
            _backend.SetWindowMode(DisplayServer.WindowMode.Fullscreen);
        }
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
        _backend.SetWindowSize(requestedSize);
        var screenSize = _backend.GetPrimaryScreenSize();
        var position = (screenSize - requestedSize) / 2;
        _backend.SetWindowPosition(position);
    }

    private static bool IsFullscreenMode(DisplayServer.WindowMode mode)
    {
        return mode is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
    }
}
