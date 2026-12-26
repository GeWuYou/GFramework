// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Rendering;

/// <summary>
///     着色器管线预热节点：在加载画面期间将一组 <see cref="ShaderMaterial" /> 分批挂载到极小不可见离屏四边形上绘制若干帧，
///     提前触发 GPU 着色器编译，消除首战首次触发特效时的卡顿尖峰。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and GPU CanvasItem rendering.")]
public partial class GodotShaderPrewarmer : CanvasLayer
{
    private readonly List<Material> _pending = [];
    private ColorRect? _quad;
    private int _currentIndex;
    private int _framesOnCurrent;
    private int _framesPerMaterial = 2;
    private bool _running;
    private bool _subscribedPostDraw;
    private bool _stepScheduled;
    private bool _quadAttachScheduled;

    /// <summary>获取已完成预热的材质数量。</summary>
    public int CompletedCount => _currentIndex;

    /// <summary>获取本次预热队列的材质总数。</summary>
    public int TotalCount => _pending.Count;

    /// <summary>获取当前预热是否正在进行。</summary>
    public bool IsRunning => _running;

    /// <summary>当单个材质完成预热时触发。</summary>
    public event EventHandler<ShaderPrewarmProgressEventArgs>? ProgressChanged;

    /// <summary>当队列内全部材质完成预热时触发。</summary>
    public event EventHandler? PrewarmCompleted;

    /// <summary>启动一批材质的逐帧 GPU 预热。</summary>
    /// <param name="materials">待预热的着色器材质集合。</param>
    /// <param name="framesPerMaterial">每个材质停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    public void StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentOutOfRangeException.ThrowIfLessThan(framesPerMaterial, 1);

        _pending.Clear();
        foreach (var material in materials)
        {
            if (material is not null)
            {
                _pending.Add(material);
            }
        }

        _framesPerMaterial = framesPerMaterial;
        _currentIndex = 0;
        _framesOnCurrent = 0;
        _stepScheduled = false;

        if (_pending.Count == 0)
        {
            StopPrewarmSubscription();
            _running = false;
            PrewarmCompleted?.Invoke(this, EventArgs.Empty);
            return;
        }

        _running = true;
        if (IsInsideTree() && !IsQueuedForDeletion())
        {
            EnsureQuadAndApplyCurrentMaterial();
            EnsurePostDrawSubscribed();
        }
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        if (_running && !IsQueuedForDeletion() && _currentIndex < _pending.Count)
        {
            EnsureQuadAndApplyCurrentMaterial();
            EnsurePostDrawSubscribed();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        StopPrewarmSubscription();
        _stepScheduled = false;
        _quadAttachScheduled = false;
    }

    private void OnFramePostDraw()
    {
        if (!_running)
        {
            StopPrewarmSubscription();
            return;
        }

        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || IsQueuedForDeletion())
        {
            StopPrewarmSubscription();
            return;
        }

        if (_stepScheduled || _quad is null || !GodotObject.IsInstanceValid(_quad) || !_quad.IsInsideTree())
        {
            return;
        }

        _framesOnCurrent++;
        if (_framesOnCurrent < _framesPerMaterial)
        {
            return;
        }

        _framesOnCurrent = 0;
        _stepScheduled = true;
        // 将材质切换、清理与事件派发延后到场景树安全阶段，避免在 FramePostDraw 渲染回调内直接修改节点树。
        Callable.From(AdvancePrewarmStepDeferred).CallDeferred();
    }

    private void AdvancePrewarmStepDeferred()
    {
        _stepScheduled = false;
        if (!_running || !GodotObject.IsInstanceValid(this) || !IsInsideTree() || IsQueuedForDeletion())
        {
            StopPrewarmSubscription();
            return;
        }

        _currentIndex++;
        ProgressChanged?.Invoke(this, new ShaderPrewarmProgressEventArgs(_currentIndex, _pending.Count));

        if (_currentIndex >= _pending.Count)
        {
            _running = false;
            StopPrewarmSubscription();
            if (_quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.IsInsideTree())
            {
                _quad.Material = null;
                _quad.Visible = false;
            }

            PrewarmCompleted?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.IsInsideTree())
        {
            _quad.Material = _pending[_currentIndex];
        }
    }

    private void EnsurePostDrawSubscribed()
    {
        if (_subscribedPostDraw)
        {
            return;
        }

        RenderingServer.FramePostDraw += OnFramePostDraw;
        _subscribedPostDraw = true;
    }

    private void StopPrewarmSubscription()
    {
        if (!_subscribedPostDraw)
        {
            return;
        }

        RenderingServer.FramePostDraw -= OnFramePostDraw;
        _subscribedPostDraw = false;
    }

    private void EnsureQuadAndApplyCurrentMaterial()
    {
        if (!IsInsideTree() || IsQueuedForDeletion())
        {
            return;
        }

        if (_quad is null || !GodotObject.IsInstanceValid(_quad))
        {
            _quad = new ColorRect
            {
                Name = "ShaderPrewarmQuad",
                Size = new Vector2(4f, 4f),
                Position = new Vector2(0f, 0f),
                Modulate = new Color(1f, 1f, 1f, 0.01f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
        }

        _quad.Material = _pending[_currentIndex];
        _quad.Visible = true;

        if (_quad.GetParent() is null && !_quadAttachScheduled)
        {
            _quadAttachScheduled = true;
            // 通过 CallDeferred 挂载预热节点，防止在父节点 _Ready 或树构建期间调用 AddChild 触发冲突。
            Callable.From(AttachQuadDeferred).CallDeferred();
        }
    }

    private void AttachQuadDeferred()
    {
        _quadAttachScheduled = false;
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || IsQueuedForDeletion())
        {
            return;
        }

        if (_quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.GetParent() is null)
        {
            AddChild(_quad);
        }
    }
}
