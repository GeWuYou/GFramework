// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证运行时性能诊断服务的依赖注入容器装配集成行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class RuntimePerformanceServiceCollectionIntegrationTests
{
    /// <summary>
    ///     验证标准依赖注入扩展注册单例监控器与诊断包写入器。
    /// </summary>
    [Test]
    public void ServiceCollectionExtensions_ShouldRegisterMonitorAndBundleWriter()
    {
        var services = new ServiceCollection();
        services.AddRuntimePerformanceMonitor(opt => opt.DetailedScopesEnabled = true);
        services.AddDiagnosticBundleWriter();

        using var provider = services.BuildServiceProvider();
        var monitor = provider.GetRequiredService<IRuntimePerformanceMonitor>();
        var writer = provider.GetRequiredService<IDiagnosticBundleWriter>();

        Assert.That(monitor.Options.DetailedScopesEnabled, Is.True);
        Assert.That(writer, Is.InstanceOf<ZipDiagnosticBundleWriter>());
    }
}
