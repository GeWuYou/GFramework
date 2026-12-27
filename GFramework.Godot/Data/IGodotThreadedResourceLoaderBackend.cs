// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Data;

/// <summary>
///     抽象 Godot 线程化资源加载（<c>ResourceLoader.LoadThreaded*</c>）的最小底层后端，
///     便于在无原生 Godot 引擎环境下对进度上报、取消与叠加场景挂载进行确定性单元测试。
/// </summary>
public interface IGodotThreadedResourceLoaderBackend
{
    /// <summary>
    ///     向底层加载器发起后台线程资源加载请求。
    /// </summary>
    /// <param name="resourcePath">目标 Godot 资源路径。</param>
    /// <param name="typeHint">可选的资源类型提示。</param>
    /// <param name="useSubThreads">是否允许使用子线程加速依赖加载。</param>
    /// <param name="cacheMode">资源缓存复用策略。</param>
    /// <returns>提交请求的结果错误码；成功时返回 <see cref="Error.Ok" />。</returns>
    Error RequestLoad(
        string resourcePath,
        string typeHint = "",
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse);

    /// <summary>
    ///     查询指定资源路径的当前后台加载状态与归一化进度。
    /// </summary>
    /// <param name="resourcePath">目标资源路径。</param>
    /// <param name="progress">输出归一化加载进度（<c>0.0f</c> 到 <c>1.0f</c>）。</param>
    /// <returns>当前加载状态。</returns>
    GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress);

    /// <summary>
    ///     获取已加载完成的资源对象；未就绪或加载失败时返回 <see langword="null" />。
    /// </summary>
    /// <param name="resourcePath">目标资源路径。</param>
    /// <returns>加载完成的资源实例，或 <see langword="null" />。</returns>
    object? GetResource(string resourcePath);
}
