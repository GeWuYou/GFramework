// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Scene;
using Godot;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Scene;

/// <summary>Creates native scenes from an explicitly injected registry, reclaiming failed instances.</summary>
/// <remarks>Creates a factory usable with standard DI or direct composition.</remarks>
/// <param name="registry">Packed scene registry owned by the host.</param>
/// <param name="logger">Optional standard logger.</param>
public sealed class GodotSceneFactory(IGodotSceneRegistry registry, ILogger<GodotSceneFactory>? logger = null) : ISceneFactory
{
    private readonly IGodotSceneRegistry _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    private readonly ILogger<GodotSceneFactory> _logger = logger ?? NullLogger<GodotSceneFactory>.Instance;

    /// <summary>
    ///     初始化一个拥有独立默认 <see cref="GodotSceneRegistry" /> 的场景工厂，
    ///     适用于仅调用 <see cref="Create{TNode}(PackedScene, string, Action{TNode})" /> 辅助方法的宿主工厂。
    /// </summary>
    /// <param name="logger">可选标准日志记录器。</param>
    public GodotSceneFactory(ILogger<GodotSceneFactory>? logger = null)
        : this(new GodotSceneRegistry(), logger)
    {
    }

    /// <inheritdoc />
    public ISceneBehavior Create(string sceneKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneKey);
        var scene = _registry.Get(sceneKey);
        if (_registry is GodotSceneRegistry typedRegistry &&
            typedRegistry.TryGetTypedBinder(sceneKey, scene, out var binder))
        {
            return CreateCore(scene, sceneKey, node => binder(node, sceneKey));
        }

        return CreateCore(scene, sceneKey, bind: null);
    }

    /// <summary>Creates a typed native scene and binds its dependencies before the scene is mounted.</summary>
    /// <typeparam name="TNode">The expected root node type.</typeparam>
    /// <param name="scene">The borrowed scene resource to instantiate.</param>
    /// <param name="sceneKey">The key carried by the scene behavior.</param>
    /// <param name="bind">Configures the detached root and leaves it alive, unqueued and unparented.</param>
    /// <returns>The scene behavior that takes ownership of the configured root.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="scene"/> or <paramref name="bind"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="sceneKey"/> is null, empty, or whitespace.</exception>
    /// <exception cref="InvalidOperationException">The root has the wrong type or the callback invalidates its ownership.</exception>
    /// <remarks>
    /// Call on the owning Godot thread, for example from an <see cref="ISceneFactory"/> invoked by the scene router.
    /// The factory reclaims the new root if type validation, binding, or behavior creation fails.
    /// The callback exception is propagated to the caller.
    /// </remarks>
    public ISceneBehavior Create<TNode>(PackedScene scene, string sceneKey, Action<TNode> bind)
        where TNode : Node
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneKey);
        ArgumentNullException.ThrowIfNull(bind);

        return CreateCore(scene, sceneKey, node => ValidateAndBindTypedRoot(node, sceneKey, scene, bind));
    }

    /// <summary>
    ///     校验实例化后的场景根节点类型、调用可选绑定回调并验证根节点仍处于存活、未入删除队列且未挂载的游离状态。
    /// </summary>
    /// <typeparam name="TNode">期望的根节点类型。</typeparam>
    /// <param name="node">实例化得到的原生节点。</param>
    /// <param name="sceneKey">场景键名。</param>
    /// <param name="scene">来源场景资源。</param>
    /// <param name="bind">可选的挂载前依赖绑定回调。</param>
    /// <exception cref="InvalidOperationException">
    ///     当根节点类型不兼容 <typeparamref name="TNode" />，或绑定回调释放、入队删除或提前挂载了根节点时抛出。
    /// </exception>
    internal static void ValidateAndBindTypedRoot<TNode>(
        Node node,
        string sceneKey,
        PackedScene scene,
        Action<TNode>? bind)
        where TNode : Node
    {
        if (node is not TNode typed)
        {
            var actualType = node?.GetType().FullName ?? "no root";
            throw new InvalidOperationException(
                $"Scene '{sceneKey}' ({scene.ResourcePath}) requires a root assignable to '{typeof(TNode).FullName}', " +
                $"but instantiated '{actualType}'.");
        }

        bind?.Invoke(typed);
        if (!GodotObject.IsInstanceValid(typed) || typed.IsQueuedForDeletion() || typed.GetParent() is not null)
        {
            throw new InvalidOperationException(
                $"The binder for scene '{sceneKey}' must leave its root alive and unparented.");
        }
    }

    /// <summary>Owns the detached root until an initialized scene behavior is returned.</summary>
    private ISceneBehavior CreateCore(PackedScene scene, string sceneKey, Action<Node>? bind)
    {
        var node = scene.Instantiate();
        try
        {
            bind?.Invoke(node);
            var behavior = node is ISceneBehaviorProvider provider
                ? provider.GetScene()
                : SceneBehaviorFactory.Create(node, sceneKey);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Created scene {SceneKey}", sceneKey);
            }

            return behavior;
        }
        catch
        {
            // A callback that freed its root must not turn its original failure into a double free.
            if (GodotObject.IsInstanceValid(node))
                node.Free();
            throw;
        }
    }
}
