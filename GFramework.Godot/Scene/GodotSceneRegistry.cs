// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Registries;
using GFramework.Game.Abstractions.Scene;
using GFramework.Godot.Data;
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
    ///     使用 <see cref="GodotThreadedResourceLoader" /> 异步加载 <see cref="PackedScene" /> 并以无类型方式注册到当前注册表，
    ///     同时通过 <see cref="ISceneLoadingProgress" /> 上报单调加载进度；仅在注册完成后发出 <c>IsCompleted = true</c> 通知。
    /// </summary>
    /// <param name="sceneKey">场景路由键。</param>
    /// <param name="resourcePath">目标 <see cref="PackedScene" /> 路径（例如 <c>res://scenes/play.tscn</c>）。</param>
    /// <param name="loader">可选线程化资源加载器；为空时创建默认实例。</param>
    /// <param name="progress">可选场景加载进度接收器。</param>
    /// <param name="useSubThreads">是否允许使用子线程并行加载依赖资源。</param>
    /// <param name="cacheMode">资源缓存模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前注册表实例，支持链式调用。</returns>
    /// <exception cref="ArgumentException"><paramref name="sceneKey" /> 或 <paramref name="resourcePath" /> 为空，或该键已被注册时抛出。</exception>
    /// <exception cref="InvalidOperationException">异步加载失败或资源不是 <see cref="PackedScene" /> 时抛出。</exception>
    /// <exception cref="OperationCanceledException">加载在完成前被取消时抛出。</exception>
    public async Task<GodotSceneRegistry> RegisterGodotSceneAsync(
        string sceneKey,
        string resourcePath,
        GodotThreadedResourceLoader? loader = null,
        IProgress<ISceneLoadingProgress>? progress = null,
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse,
        CancellationToken cancellationToken = default)
    {
        var (scene, normalizedPath) = await LoadSceneForRegistrationAsync(
            sceneKey,
            resourcePath,
            loader,
            progress,
            useSubThreads,
            cacheMode,
            cancellationToken).ConfigureAwait(true);

        _ = Registry(sceneKey, scene);
        ReportSceneRegistrationCompleted(sceneKey, normalizedPath, progress);
        return this;
    }

    /// <summary>
    ///     使用 <see cref="GodotThreadedResourceLoader" /> 异步加载 <see cref="PackedScene" />，
    ///     并在加载完成后连同强类型根节点类型与可选挂载前绑定回调一起注册到当前注册表；
    ///     仅在注册完成后发出 <c>IsCompleted = true</c> 通知，确保监听者在收到完成信号时即可直接通过 <paramref name="sceneKey" /> 路由。
    /// </summary>
    /// <typeparam name="TNode">场景实例化后期望的根节点类型。</typeparam>
    /// <param name="sceneKey">场景路由键。</param>
    /// <param name="resourcePath">目标 <see cref="PackedScene" /> 路径（例如 <c>res://scenes/play.tscn</c>）。</param>
    /// <param name="loader">可选线程化资源加载器；为空时创建默认实例。</param>
    /// <param name="bind">可选的挂载前依赖注入回调。</param>
    /// <param name="progress">可选场景加载进度接收器。</param>
    /// <param name="useSubThreads">是否允许使用子线程并行加载依赖资源。</param>
    /// <param name="cacheMode">资源缓存模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前注册表实例，支持链式调用。</returns>
    /// <exception cref="ArgumentException"><paramref name="sceneKey" /> 或 <paramref name="resourcePath" /> 为空，或该键已被注册时抛出。</exception>
    /// <exception cref="InvalidOperationException">异步加载失败或资源不是 <see cref="PackedScene" /> 时抛出。</exception>
    /// <exception cref="OperationCanceledException">加载在完成前被取消时抛出。</exception>
    public async Task<GodotSceneRegistry> RegisterGodotSceneAsync<TNode>(
        string sceneKey,
        string resourcePath,
        GodotThreadedResourceLoader? loader = null,
        Action<TNode>? bind = null,
        IProgress<ISceneLoadingProgress>? progress = null,
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse,
        CancellationToken cancellationToken = default)
        where TNode : Node
    {
        var (scene, normalizedPath) = await LoadSceneForRegistrationAsync(
            sceneKey,
            resourcePath,
            loader,
            progress,
            useSubThreads,
            cacheMode,
            cancellationToken).ConfigureAwait(true);

        _ = RegisterGodotScene(sceneKey, scene, bind);
        ReportSceneRegistrationCompleted(sceneKey, normalizedPath, progress);
        return this;
    }

    private async Task<(PackedScene Scene, string NormalizedPath)> LoadSceneForRegistrationAsync(
        string sceneKey,
        string resourcePath,
        GodotThreadedResourceLoader? loader,
        IProgress<ISceneLoadingProgress>? progress,
        bool useSubThreads,
        ResourceLoader.CacheMode cacheMode,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourcePath);
        cancellationToken.ThrowIfCancellationRequested();

        if (Contains(sceneKey))
        {
            throw new ArgumentException($"Scene key '{sceneKey}' is already registered.", nameof(sceneKey));
        }

        var effectiveLoader = loader ?? new GodotThreadedResourceLoader();
        var normalizedPath = GodotThreadedResourceLoader.NormalizeResourcePath(resourcePath);
        IProgress<GodotThreadedLoadProgress>? bridge = progress is not null
            ? new SceneLoadingProgressBridge(sceneKey, progress)
            : null;

        var scene = await effectiveLoader.LoadAsync<PackedScene>(
            normalizedPath,
            bridge,
            typeHint: nameof(PackedScene),
            useSubThreads,
            cacheMode,
            cancellationToken).ConfigureAwait(true);

        cancellationToken.ThrowIfCancellationRequested();
        return (scene, normalizedPath);
    }

    private static void ReportSceneRegistrationCompleted(
        string sceneKey,
        string normalizedPath,
        IProgress<ISceneLoadingProgress>? progress)
    {
        progress?.Report(new GodotSceneLoadingProgress(
            sceneKey,
            normalizedPath,
            Progress: 1f,
            Message: "Loaded",
            IsCompleted: true,
            GodotThreadedLoadStatus.Loaded));
    }

    private sealed class SceneLoadingProgressBridge(
        string sceneKey,
        IProgress<ISceneLoadingProgress> target) : IProgress<GodotThreadedLoadProgress>
    {
        public void Report(GodotThreadedLoadProgress value)
        {
            // 推迟到实际写入注册表后再由外层发出 IsCompleted = true，防止调用方在注册前读取 sceneKey 失败。
            if (value.Status == GodotThreadedLoadStatus.Loaded)
            {
                return;
            }

            var progress = value.Status == GodotThreadedLoadStatus.InProgress
                ? Math.Clamp(value.Progress, 0f, 0.99f)
                : Math.Clamp(value.Progress, 0f, 1f);
            var message = value.Status == GodotThreadedLoadStatus.InProgress
                ? "Loading"
                : value.Status.ToString();
            target.Report(new GodotSceneLoadingProgress(
                sceneKey,
                value.ResourcePath,
                progress,
                message,
                IsCompleted: false,
                value.Status));
        }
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
