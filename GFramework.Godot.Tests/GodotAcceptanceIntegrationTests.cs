// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Host;
using GFramework.Godot.Acceptance;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Godot.Tests;

/// <summary>
///     验证 <see cref="GodotRuntimeExtensions.AddGodotAcceptance(IServiceCollection, GodotAcceptance)" />
///     及其重载在依赖注入容器中的集成解析契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotAcceptanceIntegrationTests
{
    /// <summary>验证将既有 GodotAcceptance 实例注册进 DI 容器后可同时按具体类型与 IAcceptanceContext 解析。</summary>
    [Test]
    public void AddGodotAcceptance_WithExistingInstance_Should_ResolveSingletonAndInterface()
    {
        var acceptance = new GodotAcceptance(["--smoke", "--capture-dir", "/tmp/out"]);
        var services = new ServiceCollection();
        services.AddGodotAcceptance(acceptance);
        using var provider = services.BuildServiceProvider();

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetRequiredService<GodotAcceptance>(), Is.SameAs(acceptance));
            Assert.That(provider.GetRequiredService<IAcceptanceContext>(), Is.SameAs(acceptance));
        });
    }

    /// <summary>验证通过结构化 AcceptanceFlagSpec 集合注册验收上下文后，隔离标志在 DI 解析时已生效。</summary>
    [Test]
    public void AddGodotAcceptance_WithFlagSpecs_Should_ResolveIsolatedContext()
    {
        var specs = (AcceptanceFlagSpec[])
        [
            new("--dev-check", RequiresValue: false, TriggersIsolation: true),
        ];
        var services = new ServiceCollection();
        services.AddGodotAcceptance(["--dev-check"], specs);
        using var provider = services.BuildServiceProvider();

        var resolved = provider.GetRequiredService<IAcceptanceContext>();
        Assert.Multiple(() =>
        {
            Assert.That(resolved.IsIsolated, Is.True);
            Assert.That(resolved.ValidateArguments().IsValid, Is.True);
        });
    }
}
