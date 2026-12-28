// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     面向真实 Godot <see cref="SceneTree" />（含 <c>godot --headless</c>）的场景步进驱动器实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires a live Godot SceneTree and native signal loop.")]
public sealed class GodotSceneTreeDriver : IHeadlessSceneDriver
{
    private readonly SceneTree _sceneTree;
    private readonly Node _mountRoot;

    /// <summary>
    ///     使用活动 <see cref="SceneTree" /> 与可选挂载根节点初始化驱动器。
    /// </summary>
    /// <param name="sceneTree">当前 Godot 场景树。</param>
    /// <param name="mountRoot">测试场景挂载父节点；为空时默认使用 <c>sceneTree.Root</c>。</param>
    public GodotSceneTreeDriver(SceneTree sceneTree, Node? mountRoot = null)
    {
        _sceneTree = sceneTree ?? throw new ArgumentNullException(nameof(sceneTree));
        _mountRoot = mountRoot ?? sceneTree.Root;
    }

    /// <inheritdoc />
    public long ProcessFrameCount
    {
        get; private set;
    }

    /// <inheritdoc />
    public long PhysicsFrameCount
    {
        get; private set;
    }

    /// <inheritdoc />
    public double ElapsedSeconds
    {
        get; private set;
    }

    /// <inheritdoc />
    public async Task StepProcessFrameAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var startUsec = Time.GetTicksUsec();
        await _sceneTree.ToSignal(_sceneTree, SceneTree.SignalName.ProcessFrame);
        ProcessFrameCount++;
        ElapsedSeconds += (Time.GetTicksUsec() - startUsec) / 1_000_000.0;
    }

    /// <inheritdoc />
    public async Task StepPhysicsFrameAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var startUsec = Time.GetTicksUsec();
        await _sceneTree.ToSignal(_sceneTree, SceneTree.SignalName.PhysicsFrame);
        PhysicsFrameCount++;
        ElapsedSeconds += (Time.GetTicksUsec() - startUsec) / 1_000_000.0;
    }

    /// <inheritdoc />
    public bool TryMountNode(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!GodotObject.IsInstanceValid(_mountRoot))
        {
            return false;
        }

        _mountRoot.AddChild(node);
        return true;
    }

    /// <inheritdoc />
    public Node? FindNode(string nodePath)
    {
        if (string.IsNullOrWhiteSpace(nodePath) || !GodotObject.IsInstanceValid(_mountRoot))
        {
            return null;
        }

        return _mountRoot.GetNodeOrNull(nodePath) ?? _mountRoot.FindChild(nodePath, recursive: true, owned: false);
    }
}
