// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>控件的独立扫光和悬停轨道。仅借用材质，退出场景树后断开引用。</summary>
public sealed class GodotSurfaceMotion : IDisposable
{
    private readonly Control _owner;
    private Tween? _sweep;
    private Tween? _hover;
    private bool _disposed;

    /// <summary>绑定当前场景树生命周期。重新进入时重新创建。</summary>
    /// <param name="owner">当前场景树中持有补间的控件。</param>
    /// <exception cref="ArgumentNullException">目标控件为空引用。</exception>
    public GodotSurfaceMotion(Control owner)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        owner.TreeExiting += Dispose;
    }

    /// <summary>重新开始材质扫光。减少动态时使用静止相位。</summary>
    /// <param name="material">控件独占的材质。</param>
    /// <param name="seconds">扫光时长（秒）。</param>
    /// <param name="reducedMotion">是否禁用动画。</param>
    /// <param name="parameter">进度着色器参数名。</param>
    /// <exception cref="ArgumentNullException">材质为空引用。</exception>
    /// <exception cref="ObjectDisposedException">轨道已释放或所属控件已离树。</exception>
    public void StartSweep(ShaderMaterial material, double seconds, bool reducedMotion = false,
        string parameter = "sweep_phase")
    {
        ArgumentNullException.ThrowIfNull(material);
        ObjectDisposedException.ThrowIf(_disposed, this);
        Stop(ref _sweep);
        material.SetShaderParameter(parameter, 0f);
        if (reducedMotion || !_owner.IsInsideTree() || !double.IsFinite(seconds) || seconds <= 0)
        {
            return;
        }

        _sweep = _owner.CreateTween();
        _sweep.TweenMethod(Callable.From<float>(phase =>
        {
            if (GodotObject.IsInstanceValid(material))
            {
                material.SetShaderParameter(parameter, phase);
            }
        }), 0f, 1f, seconds);
    }

    /// <summary>从当前显示值插值到悬停目标；关闭动效时立即落位。</summary>
    /// <param name="from">起始值。</param>
    /// <param name="to">目标值。</param>
    /// <param name="seconds">时长（秒）。</param>
    /// <param name="apply">应用当前插值。</param>
    /// <param name="reducedMotion">是否立即落位。</param>
    /// <exception cref="ArgumentNullException">插值回调为空引用。</exception>
    /// <exception cref="ObjectDisposedException">轨道已释放或所属控件已离树。</exception>
    public void TweenHover(float from, float to, double seconds, Action<float> apply, bool reducedMotion = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(apply);
        Stop(ref _hover);
        if (reducedMotion || !_owner.IsInsideTree() || !double.IsFinite(seconds) || seconds <= 0)
        {
            apply(to);
            return;
        }

        _hover = _owner.CreateTween();
        _hover.TweenMethod(Callable.From(apply), from, to, seconds);
    }

    /// <summary>停止所有表面动效。</summary>
    public void Cancel()
    {
        Stop(ref _sweep);
        Stop(ref _hover);
    }

    private static void Stop(ref Tween? tween)
    {
        if (GodotObject.IsInstanceValid(tween))
        {
            tween!.Kill();
        }

        tween = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Cancel();
        if (GodotObject.IsInstanceValid(_owner))
        {
            _owner.TreeExiting -= Dispose;
        }
    }
}
