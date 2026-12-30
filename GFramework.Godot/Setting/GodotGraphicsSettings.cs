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
///     在 headless、编辑器嵌入式窗口或 <see cref="GodotGraphicsSettingsOptions.SkipWindowGeometry" /> 模式下跳过原生窗口几何修改；
///     在可用屏幕数为 0 时跳过窗口模式与定位操作以避免平台显示服务越界；
///     支持窗口化、无边框全屏（原生 <see cref="DisplayServer.WindowMode.Fullscreen" />）与独占全屏三态切换，
///     从窗口模式切入全屏时保存当前窗口尺寸、位置与模式，切回窗口模式且未修改目标分辨率时予以恢复。
/// </remarks>
public class GodotGraphicsSettings : IResetApplyAbleSettings
{
    private readonly ISettingsModel? _model;
    private readonly Func<GraphicsSettings>? _dataProvider;
    private readonly Action? _resetAction;
    private readonly IGodotDisplayBackend _backend;

    private readonly GodotGraphicsSettingsOptions? _options;
    private bool _hasAppliedWindowGeometry;
    private bool _hasPendingRestoredWindowedGeometry;
    private bool _hasSavedWindowedGeometry;
    private WindowDisplayMode _lastAppliedMode;
    private Vector2I _lastAppliedResolution;
    private Vector2I _savedFullscreenTargetSize;
    private DisplayServer.WindowMode _savedWindowedMode = DisplayServer.WindowMode.Windowed;
    private Vector2I _savedWindowedPosition;
    private Vector2I _savedWindowedSize;

    /// <summary>
    ///     获取已实际提交原生窗口模式或窗口几何变更的累计次数（便于诊断与测试断言幂等性）。
    /// </summary>
    public int GeometryApplyCount
    {
        get;
        private set;
    }

    /// <summary>对已有显示配置使用同一窗口策略，不改变其文档格式。每个窗口应复用一个应用器。</summary>
    /// <param name="data">由宿主持有和持久化的可变设置。</param>
    /// <param name="options">缩放、窗口守卫与通知选项。</param>
    /// <returns>在 Godot 主线程应用的图形设置。</returns>
    /// <exception cref="ArgumentNullException">配置为空。</exception>
    public static GodotGraphicsSettings ForData(GraphicsSettings data, GodotGraphicsSettingsOptions? options = null)
        => new(data, new GodotDisplayServerBackend(options?.TargetWindow), options);

    /// <summary>
    ///     使用自定义适配委托创建图形设置应用器，允许宿主将自有显示设置 DTO 直接投影为 <see cref="GraphicsSettings" /> 而无需维护影子副本。
    /// </summary>
    /// <param name="dataProvider">每次应用时读取最新显示配置的委托。</param>
    /// <param name="resetAction">可选重置回调；调用 <see cref="Reset" /> 时执行。</param>
    /// <param name="options">可选的缩放、窗口守卫与通知选项。</param>
    /// <returns>图形设置应用器实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dataProvider" /> 为空时抛出。</exception>
    public static GodotGraphicsSettings ForAdapter(
        Func<GraphicsSettings> dataProvider,
        Action? resetAction = null,
        GodotGraphicsSettingsOptions? options = null)
        => new(dataProvider, resetAction, new GodotDisplayServerBackend(options?.TargetWindow), options);

    /// <summary>
    ///     使用可替换的显示后端创建自定义适配图形设置应用器（用于单元测试）。
    /// </summary>
    internal static GodotGraphicsSettings ForAdapter(
        Func<GraphicsSettings> dataProvider,
        IGodotDisplayBackend backend,
        Action? resetAction = null,
        GodotGraphicsSettingsOptions? options = null)
        => new(dataProvider, resetAction, backend, options);

    /// <summary>
    ///     使用可替换的显示后端创建独立图形设置应用器（用于单元测试）。
    /// </summary>
    /// <param name="data">由宿主持有的可变设置。</param>
    /// <param name="backend">显示后端实现。</param>
    /// <param name="options">可选的缩放、窗口守卫与通知选项。</param>
    /// <returns>图形设置应用器实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 或 <paramref name="backend" /> 为空。</exception>
    internal static GodotGraphicsSettings ForData(
        GraphicsSettings data,
        IGodotDisplayBackend backend,
        GodotGraphicsSettingsOptions? options = null)
        => new(data, backend, options);

    private GodotGraphicsSettings(
        GraphicsSettings data,
        IGodotDisplayBackend backend,
        GodotGraphicsSettingsOptions? options)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _options = options;
    }

    private GodotGraphicsSettings(
        Func<GraphicsSettings> dataProvider,
        Action? resetAction,
        IGodotDisplayBackend backend,
        GodotGraphicsSettingsOptions? options)
    {
        _dataProvider = dataProvider ?? throw new ArgumentNullException(nameof(dataProvider));
        _resetAction = resetAction;
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _options = options;
        Data = _dataProvider() ?? throw new InvalidOperationException("Graphics settings adapter returned null.");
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
    /// <param name="options">可选的 UI 内容缩放钩子、窗口守卫与应用后通知配置。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="model" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotGraphicsSettings(ISettingsModel model, GodotGraphicsSettingsOptions? options)
        : this(model, new GodotDisplayServerBackend(options?.TargetWindow), options)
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

    /// <summary>
    ///     清除已缓存的窗口几何与恢复快照状态，使下一次 <see cref="Apply()" /> 强制重新应用窗口模式与分辨率。
    /// </summary>
    public void InvalidateGeometryCache()
    {
        _hasAppliedWindowGeometry = false;
        _hasSavedWindowedGeometry = false;
        _hasPendingRestoredWindowedGeometry = false;
    }

    /// <summary>
    ///     仅应用不触及原生窗口几何的显示参数（帧率上限、垂直同步与 UI 内容缩放/通知回调），
    ///     适用于设置页仅调整帧率、垂直同步或缩放倍率时避免触发窗口重排。
    /// </summary>
    public void ApplyNonGeometry()
    {
        var settings = ResolveCurrentSettings();
        var requestedSize = new Vector2I(settings.ResolutionWidth, settings.ResolutionHeight);
        if (settings.MaxFps is { } maxFps)
        {
            _backend.SetMaxFps(Math.Max(0, maxFps));
        }

        var skipGeometry = _options?.SkipWindowGeometry == true;
        if (skipGeometry || _backend.IsHeadless() || _backend.IsEmbeddedWindow())
        {
            if ((skipGeometry && _options?.ApplyScaleWhenSkippingGeometry == true) ||
                (!skipGeometry && _options?.ApplyScaleInEmbeddedWindow == true && _backend.IsEmbeddedWindow()))
            {
                ApplyUiScaleAndNotify(settings, requestedSize);
            }

            return;
        }

        if (settings.VSync is { } vsync)
        {
            _backend.SetVsyncMode(vsync
                ? DisplayServer.VSyncMode.Enabled
                : DisplayServer.VSyncMode.Disabled);
        }

        ApplyUiScaleAndNotify(settings, requestedSize);
    }

    /// <summary>
    ///     根据当前屏幕下标、主屏下标与可用屏幕总数解析安全的屏幕索引；无可用屏幕时返回 <c>-1</c>。
    /// </summary>
    /// <param name="currentScreen">窗口当前所在屏幕下标。</param>
    /// <param name="primaryScreen">系统主屏下标。</param>
    /// <param name="screenCount">当前可用屏幕总数。</param>
    /// <returns>位于 <c>[0, screenCount)</c> 范围内的安全屏幕索引；当 <paramref name="screenCount" /> 小于等于 0 时返回 <c>-1</c>。</returns>
    public static int ResolveSafeScreenIndex(int currentScreen, int primaryScreen, int screenCount)
    {
        if (screenCount <= 0)
        {
            return -1;
        }

        if (currentScreen >= 0 && currentScreen < screenCount)
        {
            return currentScreen;
        }

        if (primaryScreen >= 0 && primaryScreen < screenCount)
        {
            return primaryScreen;
        }

        return 0;
    }

    /// <summary>
    ///     将引擎无关的 <see cref="WindowDisplayMode" /> 映射为对应的 Godot 原生 <see cref="DisplayServer.WindowMode" />。
    /// </summary>
    /// <param name="mode">目标窗口显示模式。</param>
    /// <returns>对应的 Godot 原生窗口模式（无边框全屏直接使用原生 <see cref="DisplayServer.WindowMode.Fullscreen" />）。</returns>
    public static DisplayServer.WindowMode ResolveTargetWindowMode(WindowDisplayMode mode) => mode switch
    {
        WindowDisplayMode.BorderlessFullscreen => DisplayServer.WindowMode.Fullscreen,
        WindowDisplayMode.ExclusiveFullscreen => DisplayServer.WindowMode.ExclusiveFullscreen,
        _ => DisplayServer.WindowMode.Windowed,
    };

    private GraphicsSettings ResolveCurrentSettings()
    {
        if (_dataProvider is not null)
        {
            return _dataProvider() ?? throw new InvalidOperationException("Graphics settings adapter returned null.");
        }

        return _model?.GetData<GraphicsSettings>() ?? (GraphicsSettings)Data;
    }

    private void ApplyWindowSettings()
    {
        var settings = ResolveCurrentSettings();
        var requestedSize = new Vector2I(settings.ResolutionWidth, settings.ResolutionHeight);

        if (settings.MaxFps is { } maxFps)
        {
            _backend.SetMaxFps(Math.Max(0, maxFps));
        }

        // 无头运行环境、嵌入式编辑器窗口与显式跳过几何模式下不改动原生窗口状态。
        var skipGeometry = _options?.SkipWindowGeometry == true;
        if (skipGeometry || _backend.IsHeadless() || _backend.IsEmbeddedWindow())
        {
            if ((skipGeometry && _options?.ApplyScaleWhenSkippingGeometry == true) ||
                (!skipGeometry && _options?.ApplyScaleInEmbeddedWindow == true && _backend.IsEmbeddedWindow()))
            {
                ApplyUiScaleAndNotify(settings, requestedSize);
            }

            return;
        }

        var screenCount = _backend.GetScreenCount();
        if (screenCount > 0)
        {
            if (settings.WindowMode is WindowDisplayMode.BorderlessFullscreen or WindowDisplayMode.ExclusiveFullscreen)
            {
                ApplyFullscreen(settings.WindowMode, requestedSize);
            }
            else
            {
                ApplyWindowed(requestedSize, screenCount);
            }
        }

        if (settings.VSync is { } vsync)
        {
            _backend.SetVsyncMode(vsync
                ? DisplayServer.VSyncMode.Enabled
                : DisplayServer.VSyncMode.Disabled);
        }

        ApplyUiScaleAndNotify(settings, requestedSize);
    }

    /// <summary>
    ///     重置图形设置
    /// </summary>
    public void Reset()
    {
        InvalidateGeometryCache();
        if (_resetAction is not null)
        {
            _resetAction();
            return;
        }

        ResolveCurrentSettings().Reset();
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

    private void ApplyFullscreen(WindowDisplayMode targetDisplayMode, Vector2I requestedSize)
    {
        var currentMode = _backend.GetWindowMode();
        var targetMode = ResolveTargetWindowMode(targetDisplayMode);

        _hasPendingRestoredWindowedGeometry = false;
        if (!IsFullscreenMode(currentMode))
        {
            _savedWindowedMode = currentMode;
            _savedWindowedSize = _backend.GetWindowSize();
            _savedWindowedPosition = _backend.GetWindowPosition();
            _savedFullscreenTargetSize = requestedSize;
            _hasSavedWindowedGeometry = _savedWindowedSize.X > 0 && _savedWindowedSize.Y > 0;
        }

        if (currentMode != targetMode)
        {
            // Godot 4 的 WindowMode.Fullscreen 已是原生无边框全屏；切入全屏时不再调用 WindowFlags.Borderless，
            // 以避免在 Windows DisplayServer 上触发多余窗口样式刷新与越界屏幕索引查询。
            _backend.SetWindowMode(targetMode);
            GeometryApplyCount++;
        }

        _hasAppliedWindowGeometry = true;
        _lastAppliedMode = targetDisplayMode;
    }

    private void ApplyWindowed(Vector2I requestedSize, int screenCount)
    {
        var currentMode = _backend.GetWindowMode();
        var leavingFullscreen = IsFullscreenMode(currentMode);

        if (TryHandleSavedWindowedGeometryRestore(currentMode, leavingFullscreen, requestedSize, screenCount))
        {
            return;
        }

        _hasSavedWindowedGeometry = false;
        _hasPendingRestoredWindowedGeometry = false;
        if (requestedSize.X <= 0 || requestedSize.Y <= 0)
        {
            if (leavingFullscreen)
            {
                _backend.SetWindowMode(DisplayServer.WindowMode.Windowed);
            }

            ClearBorderlessIfNeeded();
            RecordWindowedApplyState(applied: true, requestedSize);
            return;
        }

        var needsGeometryUpdate = leavingFullscreen
            || !_hasAppliedWindowGeometry
            || _lastAppliedMode != WindowDisplayMode.Windowed
            || _lastAppliedResolution != requestedSize;

        // 窗口已处于最大化或最小化状态且本次未离开全屏、也未修改目标分辨率（例如仅切换 VSync/MaxFps）时，
        // 不得调用 SetWindowMode(Windowed) 破坏用户的最大化状态。
        if (!needsGeometryUpdate &&
            currentMode is DisplayServer.WindowMode.Maximized or DisplayServer.WindowMode.Minimized)
        {
            ClearBorderlessIfNeeded();
            return;
        }

        if (currentMode != DisplayServer.WindowMode.Windowed)
        {
            _backend.SetWindowMode(DisplayServer.WindowMode.Windowed);
        }

        ClearBorderlessIfNeeded();
        var geometryCommitted = true;
        if (needsGeometryUpdate)
        {
            geometryCommitted = ApplyCenteredWindowedGeometry(requestedSize, screenCount);
            GeometryApplyCount++;
        }

        RecordWindowedApplyState(geometryCommitted, requestedSize);
    }

    private bool TryHandleSavedWindowedGeometryRestore(
        DisplayServer.WindowMode currentMode,
        bool leavingFullscreen,
        Vector2I requestedSize,
        int screenCount)
    {
        var shouldRestoreSavedGeometry =
            (leavingFullscreen && _hasSavedWindowedGeometry && requestedSize == _savedFullscreenTargetSize)
            || (!leavingFullscreen && _hasPendingRestoredWindowedGeometry && requestedSize == _savedFullscreenTargetSize);
        if (!shouldRestoreSavedGeometry)
        {
            return false;
        }

        if (currentMode != DisplayServer.WindowMode.Windowed)
        {
            _backend.SetWindowMode(DisplayServer.WindowMode.Windowed);
        }

        ClearBorderlessIfNeeded();
        var restoredCleanly = RestoreSavedWindowedGeometry(screenCount);
        GeometryApplyCount++;

        // 窗口几何快照仅生效一次，避免外部代码绕过应用器切全屏后再回放过期位置和尺寸；
        // 若因可用区暂时为空未能完成夹取适配，则保留为待重试恢复目标，直至适配成功或设置变更。
        _hasSavedWindowedGeometry = false;
        _hasPendingRestoredWindowedGeometry = !restoredCleanly;
        RecordWindowedApplyState(restoredCleanly, requestedSize);
        return true;
    }

    private void RecordWindowedApplyState(bool applied, Vector2I requestedSize)
    {
        _hasAppliedWindowGeometry = applied;
        _lastAppliedMode = WindowDisplayMode.Windowed;
        _lastAppliedResolution = requestedSize;
    }

    private void ClearBorderlessIfNeeded()
    {
        if (_backend.GetWindowBorderless())
        {
            _backend.SetWindowBorderless(borderless: false);
        }
    }

    private bool RestoreSavedWindowedGeometry(int screenCount)
    {
        var restoredSize = _savedWindowedSize;
        var restoredPosition = _savedWindowedPosition;
        var fitted = true;

        if (_options?.ClampWindowSizeToUsableRect == true)
        {
            var screen = ResolveSafeScreenIndex(
                _backend.GetCurrentScreen(),
                _backend.GetPrimaryScreen(),
                screenCount);
            if (screen >= 0)
            {
                var usable = _backend.GetScreenUsableRect(screen);
                if (usable.Size.X > 0 && usable.Size.Y > 0)
                {
                    restoredSize = new Vector2I(
                        Math.Min(restoredSize.X, usable.Size.X),
                        Math.Min(restoredSize.Y, usable.Size.Y));
                    var maxX = usable.Position.X + Math.Max(0, usable.Size.X - restoredSize.X);
                    var maxY = usable.Position.Y + Math.Max(0, usable.Size.Y - restoredSize.Y);
                    restoredPosition = new Vector2I(
                        Math.Clamp(restoredPosition.X, usable.Position.X, maxX),
                        Math.Clamp(restoredPosition.Y, usable.Position.Y, maxY));
                }
                else
                {
                    fitted = false;
                }
            }
            else
            {
                fitted = false;
            }
        }

        _backend.SetWindowSize(restoredSize);
        _backend.SetWindowPosition(restoredPosition);
        if (_savedWindowedMode != DisplayServer.WindowMode.Windowed)
        {
            _backend.SetWindowMode(_savedWindowedMode);
        }

        return fitted;
    }

    private bool ApplyCenteredWindowedGeometry(Vector2I requestedSize, int screenCount)
    {
        var screen = ResolveSafeScreenIndex(
            _backend.GetCurrentScreen(),
            _backend.GetPrimaryScreen(),
            screenCount);
        if (screen >= 0)
        {
            var usable = _backend.GetScreenUsableRect(screen);
            if (usable.Size.X > 0 && usable.Size.Y > 0)
            {
                var targetSize = _options?.ClampWindowSizeToUsableRect == true
                    ? new Vector2I(
                        Math.Min(requestedSize.X, usable.Size.X),
                        Math.Min(requestedSize.Y, usable.Size.Y))
                    : requestedSize;
                _backend.SetWindowSize(targetSize);
                var centeredX = usable.Position.X + Math.Max(0, (usable.Size.X - targetSize.X) / 2);
                var centeredY = usable.Position.Y + Math.Max(0, (usable.Size.Y - targetSize.Y) / 2);
                _backend.SetWindowPosition(new Vector2I(centeredX, centeredY));
                return true;
            }
        }

        _backend.SetWindowSize(requestedSize);
        return false;
    }

    private void ApplyUiScaleAndNotify(GraphicsSettings settings, Vector2I requestedSize)
    {
        if (_options is null)
        {
            return;
        }

        var currentSize = _backend.GetScaleTargetSize();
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
