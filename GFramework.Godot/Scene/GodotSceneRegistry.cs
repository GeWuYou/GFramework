// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Registries;
using Godot;

namespace GFramework.Godot.Scene;

/// <summary>
///     Godot 场景注册表，使用字符串键保存 <see cref="PackedScene" /> 资源，
///     并可选关联强类型根节点绑定回调以供 <see cref="GodotSceneFactory" /> 在挂载前校验与注入依赖。
/// </summary>
public class GodotSceneRegistry()
    : KeyValueRegistryBase<string, PackedScene>(StringComparer.Ordinal), IGodotSceneRegistry
{
    private readonly Dictionary<string, (PackedScene Scene, Action<Node, string> Binder)> _typedBinders =
        new(StringComparer.Ordinal);

    /// <inheritdoc />
    public override IRegistry<string, PackedScene> Registry(string key, PackedScene value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        var result = base.Registry(key, value);
        _typedBinders.Remove(key);
        return result;
    }

    /// <summary>
    ///     从注册表中注销指定场景键，并同步清理关联的强类型根节点绑定回调以释放场景与闭包引用。
    /// </summary>
    /// <param name="key">要注销的场景键名。</param>
    /// <returns>成功移除注册项时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public new bool Unregister(string key)
    {
        var removed = base.Unregister(key);
        if (key is not null)
        {
            _typedBinders.Remove(key);
        }

        return removed;
    }

    /// <summary>
    ///     注册一个期望根节点类型为 <typeparamref name="TNode" /> 的 Godot 场景资源与可选挂载前绑定回调。
    /// </summary>
    /// <typeparam name="TNode">场景实例化后期望的根节点类型。</typeparam>
    /// <param name="sceneKey">场景路由键。</param>
    /// <param name="scene">打包场景资源。</param>
    /// <param name="bind">可选的挂载前依赖注入回调；回调必须保持根节点存活且未挂载。</param>
    /// <returns>当前注册表实例，支持链式调用。</returns>
    /// <exception cref="ArgumentException"><paramref name="sceneKey" /> 为空或该键已被注册时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="scene" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotSceneRegistry RegisterGodotScene<TNode>(
        string sceneKey,
        PackedScene scene,
        Action<TNode>? bind = null)
        where TNode : Node
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneKey);
        ArgumentNullException.ThrowIfNull(scene);

        _ = base.Registry(sceneKey, scene);
        _typedBinders[sceneKey] = (scene, (node, key) => GodotSceneFactory.ValidateAndBindTypedRoot(node, key, scene, bind));
        return this;
    }

    /// <summary>
    ///     尝试获取与指定场景键及资源实例匹配的强类型根节点绑定器。
    /// </summary>
    /// <param name="sceneKey">场景键名。</param>
    /// <param name="scene">当前注册表中对应的场景资源实例。</param>
    /// <param name="binder">匹配成功时输出绑定委托。</param>
    /// <returns>存在与该资源匹配的绑定器时返回 <see langword="true" />。</returns>
    internal bool TryGetTypedBinder(
        string sceneKey,
        PackedScene scene,
        [NotNullWhen(true)] out Action<Node, string>? binder)
    {
        if (_typedBinders.TryGetValue(sceneKey, out var entry) && ReferenceEquals(entry.Scene, scene))
        {
            binder = entry.Binder;
            return true;
        }

        binder = null;
        return false;
    }
}
