// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管总线效果控制器生命周期注册表：跟踪附加到 <see cref="GodotAudioService" /> 的
///     <see cref="GodotAudioBusEffectsController" /> 实例，并在音频服务关闭时幂等、安全地统一释放。
/// </summary>
internal sealed class AudioBusEffectsLifecycleRegistry
{
    private readonly List<GodotAudioBusEffectsController> _controllers = [];

    /// <summary>获取当前已注册的控制器数量。</summary>
    public int Count => _controllers.Count;

    /// <summary>
    ///     注册一个总线效果控制器（按引用去重）。
    /// </summary>
    /// <param name="controller">待受生命周期托管的控制器实例。</param>
    /// <returns>首次加入注册表返回 <see langword="true" />；已注册返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="controller" /> 为空引用时抛出。</exception>
    public bool Register(GodotAudioBusEffectsController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        for (var i = 0; i < _controllers.Count; i++)
        {
            if (ReferenceEquals(_controllers[i], controller))
            {
                return false;
            }
        }

        _controllers.Add(controller);
        return true;
    }

    /// <summary>
    ///     从生命周期注册表中注销指定控制器（不释放该实例）。
    /// </summary>
    /// <param name="controller">待注销的控制器实例。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    public bool Unregister(GodotAudioBusEffectsController? controller)
    {
        if (controller is null)
        {
            return false;
        }

        for (var i = 0; i < _controllers.Count; i++)
        {
            if (ReferenceEquals(_controllers[i], controller))
            {
                _controllers.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     清空注册表并依次释放全部已注册控制器，隔离单个控制器释放时的异常以保证其余控制器均被清理。
    /// </summary>
    /// <returns>本次调用释放的控制器数量。</returns>
    public int DisposeAll()
    {
        if (_controllers.Count == 0)
        {
            return 0;
        }

        var snapshot = _controllers.ToArray();
        _controllers.Clear();
        for (var i = 0; i < snapshot.Length; i++)
        {
            try
            {
                snapshot[i].Dispose();
            }
            catch (Exception)
            {
                // 隔离单个控制器释放异常，确保所有总线效果都能恢复中性并释放。
            }
        }

        return snapshot.Length;
    }
}
