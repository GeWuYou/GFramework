// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Tests.Logging;
using Microsoft.Extensions.Logging;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 AOT 安全 CQRS 处理器注册在显式注册器、强类型扩展与确定性顺序层面的可观察行为。
/// </summary>
[TestFixture]
[Category("Integration")]
internal sealed class CqrsHandlerRegistrarTests
{
    private ServiceTestHost? _container;
    private CqrsTestHost? _context;

    /// <summary>
    ///     初始化测试容器并重置共享状态。
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        DeterministicNotificationHandlerState.Reset();

        _container = new ServiceTestHost();
        CqrsTestRuntime.RegisterInfrastructure(_container);
        _container.Services
            .AddCqrsNotificationHandler<DeterministicOrderNotification, AlphaDeterministicNotificationHandler>()
            .AddCqrsNotificationHandler<DeterministicOrderNotification, ZetaDeterministicNotificationHandler>();

        _container.Freeze();
        _context = new CqrsTestHost(_container);
    }

    /// <summary>
    ///     清理测试过程中创建的上下文与共享状态。
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        _context = null;
        _container = null;
        DeterministicNotificationHandlerState.Reset();
    }

    /// <summary>
    ///     验证显式注册的通知处理器会按注册顺序确定性执行。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Run_Notification_Handlers_In_Deterministic_Order()
    {
        await _context!.PublishAsync(new DeterministicOrderNotification());

        Assert.That(
            DeterministicNotificationHandlerState.InvocationOrder,
            Is.EqualTo(
            [
                nameof(AlphaDeterministicNotificationHandler),
                nameof(ZetaDeterministicNotificationHandler),
            ]));
    }

    /// <summary>
    ///     验证通过 <see cref="CqrsServiceCollectionExtensions.AddCqrsHandlers" /> 显式传入生成注册器实例可完成处理器注册。
    /// </summary>
    [Test]
    public void RegisterRegistry_Should_Register_Generated_Registry_Handlers()
    {
        var container = new ServiceTestHost();
        CqrsTestRuntime.RegisterRegistry(container, new GeneratedNotificationHandlerRegistry());
        container.Freeze();

        var handlers = container.GetAll<INotificationHandler<GeneratedRegistryNotification>>();

        Assert.That(
            handlers.Select(static handler => handler.GetType()),
            Is.EqualTo([typeof(GeneratedRegistryNotificationHandler)]));
    }

    /// <summary>
    ///     验证捕获型日志工厂在更新最小日志级别后，会将新值应用到后续创建的日志器。
    /// </summary>
    [Test]
    public void CapturingLoggerFactoryProvider_Should_Apply_Updated_MinLevel_To_Subsequent_Loggers()
    {
        using var provider = new CapturingLoggerFactoryProvider(LogLevel.Warning);
        var warningLogger = (TestLogger)provider.CreateLogger("warning");

        provider.MinLevel = LogLevel.Debug;

        var debugLogger = (TestLogger)provider.CreateLogger("debug");

        Assert.Multiple(() =>
        {
            Assert.That(warningLogger.IsEnabled(LogLevel.Debug), Is.False);
            Assert.That(debugLogger.IsEnabled(LogLevel.Debug), Is.True);
            Assert.That(provider.Loggers, Has.Count.EqualTo(2));
        });
    }
}
