// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.UI;

/// <summary>
///     为 <see cref="IUiService" /> 提供无参 <see cref="UiRoute" /> 与 <see cref="UiDialogRoute{TResult}" /> 导航扩展方法。
/// </summary>
public static class UiServiceExtensions
{
    /// <summary>
    ///     压入一个无参页面，隐藏上一页面并保留其导航历史。
    /// </summary>
    /// <param name="service">目标 UI 服务。</param>
    /// <param name="route">已注册的无参页面路由。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果与实例句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="service" /> 或 <paramref name="route" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Task<UiOperationResult> PushAsync(
        this IUiService service,
        UiRoute route,
        CancellationToken cancellationToken = default)
    {
        if (service is null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (route is null)
        {
            throw new ArgumentNullException(nameof(route));
        }

        return service.PushAsync(route, UiNoArgs.Value, cancellationToken);
    }

    /// <summary>
    ///     准备无参页面并替换当前页面历史，保持独立窗口打开。
    /// </summary>
    /// <param name="service">目标 UI 服务。</param>
    /// <param name="route">已注册的无参页面路由。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果与实例句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="service" /> 或 <paramref name="route" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Task<UiOperationResult> ReplaceAsync(
        this IUiService service,
        UiRoute route,
        CancellationToken cancellationToken = default)
    {
        if (service is null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (route is null)
        {
            throw new ArgumentNullException(nameof(route));
        }

        return service.ReplaceAsync(route, UiNoArgs.Value, cancellationToken);
    }

    /// <summary>
    ///     显示一个无参独立窗口。
    /// </summary>
    /// <param name="service">目标 UI 服务。</param>
    /// <param name="route">已注册的无参窗口路由。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果与实例句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="service" /> 或 <paramref name="route" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Task<UiOperationResult> ShowAsync(
        this IUiService service,
        UiRoute route,
        CancellationToken cancellationToken = default)
    {
        if (service is null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (route is null)
        {
            throw new ArgumentNullException(nameof(route));
        }

        return service.ShowAsync(route, UiNoArgs.Value, cancellationToken);
    }

    /// <summary>
    ///     使用可选单次表现覆盖显示一个无参独立窗口（支持开启弹性呈现的路由）。
    /// </summary>
    /// <param name="service">目标 UI 服务。</param>
    /// <param name="route">已注册的无参窗口或弹性呈现路由。</param>
    /// <param name="openOptions">单次打开的表现策略覆盖。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作结果与实例句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="service" /> 或 <paramref name="route" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Task<UiOperationResult> ShowAsync(
        this IUiService service,
        UiRoute route,
        UiOpenOptions? openOptions,
        CancellationToken cancellationToken = default)
    {
        if (service is null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (route is null)
        {
            throw new ArgumentNullException(nameof(route));
        }

        return service.ShowAsync(route, UiNoArgs.Value, openOptions, cancellationToken);
    }

    /// <summary>
    ///     显示一个无参对话框并在变更队列之外等待其关闭结果。
    /// </summary>
    /// <typeparam name="TResult">对话框业务结果类型。</typeparam>
    /// <param name="service">目标 UI 服务。</param>
    /// <param name="route">已注册的无参对话框路由。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>对话框确认值或取消结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="service" /> 或 <paramref name="route" /> 为 <see langword="null" /> 时抛出。</exception>
    public static Task<DialogResult<TResult>> ShowDialogAsync<TResult>(
        this IUiService service,
        UiDialogRoute<TResult> route,
        CancellationToken cancellationToken = default)
    {
        if (service is null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (route is null)
        {
            throw new ArgumentNullException(nameof(route));
        }

        return service.ShowDialogAsync(route, UiNoArgs.Value, cancellationToken);
    }
}
