// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     面向 Godot 无头验收测试与确定性单元测试的场景步进与输入驱动脚手架：
///     统一编排帧步进、条件等待、场景节点挂载清理与合成输入派发，并在释放时自动归零按住输入与清理已挂载节点。
/// </summary>
public sealed class HeadlessSceneHarness : IDisposable
{
    private readonly IHeadlessSceneDriver _driver;
    private readonly List<Node> _mountedNodes = [];
    private bool _disposed;

    /// <summary>
    ///     使用自定义场景步进驱动器与输入事件接收端初始化无头场景脚手架。
    /// </summary>
    /// <param name="driver">场景步进驱动器。</param>
    /// <param name="inputSink">输入事件接收端。</param>
    public HeadlessSceneHarness(IHeadlessSceneDriver driver, IInputEventSink inputSink)
    {
        _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        ArgumentNullException.ThrowIfNull(inputSink);
        Input = new GodotInputSimulator(_driver, inputSink);
    }

    /// <summary>
    ///     为真实 Godot <see cref="SceneTree" /> 快速构造无头验收脚手架。
    /// </summary>
    /// <param name="sceneTree">当前活动场景树。</param>
    /// <param name="mountRoot">可选测试场景挂载父节点；为空时使用 <c>sceneTree.Root</c>。</param>
    /// <returns>绑定原生 Godot 驱动与输入接收端的 <see cref="HeadlessSceneHarness" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree.")]
    public static HeadlessSceneHarness ForSceneTree(SceneTree sceneTree, Node? mountRoot = null)
    {
        return new HeadlessSceneHarness(
            new GodotSceneTreeDriver(sceneTree, mountRoot),
            new GodotNativeInputEventSink());
    }

    /// <summary>获取底层场景步进驱动器。</summary>
    public IHeadlessSceneDriver Driver => _driver;

    /// <summary>获取绑定到此脚手架的确定性输入模拟器。</summary>
    public GodotInputSimulator Input
    {
        get;
    }

    /// <summary>连续推进指定数量的逻辑处理帧。</summary>
    /// <param name="frameCount">要推进的非负帧数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示步进完成的异步任务。</returns>
    public async Task StepFramesAsync(int frameCount, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);
        for (var i = 0; i < frameCount; i++)
        {
            await _driver.StepProcessFrameAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>连续推进指定数量的物理处理帧。</summary>
    /// <param name="frameCount">要推进的非负物理帧数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示步进完成的异步任务。</returns>
    public async Task StepPhysicsFramesAsync(int frameCount, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);
        for (var i = 0; i < frameCount; i++)
        {
            await _driver.StepPhysicsFrameAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     每步推进一帧逻辑处理直至 <paramref name="predicate" /> 返回 <see langword="true" /> 或达到最大帧数上限。
    /// </summary>
    /// <param name="predicate">终止条件谓词（在步进第一帧前先检查一次）。</param>
    /// <param name="maxFrames">允许推进的最大帧数（必须大于等于 0）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含条件达成状态、实际步进帧数与推进模拟时长的结构化结果。</returns>
    public async Task<SceneWaitResult> StepUntilAsync(
        Func<bool> predicate,
        int maxFrames,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentOutOfRangeException.ThrowIfNegative(maxFrames);

        var startElapsed = _driver.ElapsedSeconds;
        if (predicate())
        {
            return new SceneWaitResult(ConditionMet: true, FramesStepped: 0, SimulatedElapsedSeconds: 0d);
        }

        for (var frame = 1; frame <= maxFrames; frame++)
        {
            await _driver.StepProcessFrameAsync(cancellationToken).ConfigureAwait(false);
            if (predicate())
            {
                return new SceneWaitResult(
                    ConditionMet: true,
                    FramesStepped: frame,
                    SimulatedElapsedSeconds: _driver.ElapsedSeconds - startElapsed);
            }
        }

        return new SceneWaitResult(
            ConditionMet: false,
            FramesStepped: maxFrames,
            SimulatedElapsedSeconds: _driver.ElapsedSeconds - startElapsed);
    }

    /// <summary>挂载指定测试节点并登记到释放清理列表。</summary>
    /// <typeparam name="TNode">节点类型。</typeparam>
    /// <param name="node">待挂载的节点实例。</param>
    /// <returns>原样返回已挂载的节点实例。</returns>
    /// <exception cref="InvalidOperationException">当前驱动器不支持原生节点挂载时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Mounts live Godot Node instances into SceneTree.")]
    public TNode MountNode<TNode>(TNode node)
        where TNode : Node
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(node);
        if (!_driver.TryMountNode(node))
        {
            throw new InvalidOperationException("Current headless scene driver does not support mounting native Godot nodes.");
        }

        _mountedNodes.Add(node);
        return node;
    }

    /// <summary>实例化并挂载指定 <see cref="PackedScene" />，在释放时自动清理。</summary>
    /// <typeparam name="TNode">期望的根节点类型。</typeparam>
    /// <param name="scene">预打包场景资源。</param>
    /// <returns>实例化并已挂载的根节点。</returns>
    [ExcludeFromCodeCoverage(Justification = "Instantiates live Godot PackedScene instances.")]
    public TNode MountPackedScene<TNode>(PackedScene scene)
        where TNode : Node
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(scene);
        var instance = scene.Instantiate<TNode>();
        return MountNode(instance);
    }

    /// <summary>按节点名称或相对路径查找指定类型的节点。</summary>
    /// <typeparam name="TNode">期望节点类型。</typeparam>
    /// <param name="nodePath">节点路径或名称。</param>
    /// <returns>匹配节点；未找到或类型不符时返回 <see langword="null" />。</returns>
    public TNode? FindNode<TNode>(string nodePath)
        where TNode : Node
    {
        ThrowIfDisposed();
        return _driver.FindNode(nodePath) as TNode;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Input.ResetAll();
        CleanupMountedNodes();
    }

    [ExcludeFromCodeCoverage(Justification = "Frees native Godot Node instances when mounted.")]
    private void CleanupMountedNodes()
    {
        for (var i = _mountedNodes.Count - 1; i >= 0; i--)
        {
            var node = _mountedNodes[i];
            if (GodotObject.IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }

        _mountedNodes.Clear();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
