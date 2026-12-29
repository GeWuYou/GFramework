// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Common.Commands;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="SlashCommandRegistry" /> 的默认与按调用可见性过滤器在帮助列表、命令名补全及参数补全中的行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SlashCommandVisibilityFilterTests
{
    /// <summary>验证 DefaultVisibilityFilter 与按调用过滤器能协同过滤可见定义、前缀补全与参数补全。</summary>
    [Test]
    public void VisibilityFilter_Should_FilterDefinitionsAndCompletionsWithoutBlockingDirectExecution()
    {
        var registry = new SlashCommandRegistry();
        registry.Register(new SlashCommandDefinition(
            "help",
            "/help",
            "Show help",
            static _ => SlashCommandResult.Ok("ok")));
        registry.Register(new SlashCommandDefinition(
            "spawn",
            "/spawn <kind>",
            "Spawn entity",
            static args => SlashCommandResult.Ok(args[0]),
            minArguments: 1)
        {
            ArgumentCompleter = static (_, _) => ["slime", "golem"],
        });
        registry.Register(new SlashCommandDefinition(
            "secret",
            "/secret",
            "Hidden command",
            static _ => SlashCommandResult.Ok("hidden"))
        {
            IsHidden = true,
        });

        registry.DefaultVisibilityFilter = static def => !string.Equals(def.Name, "spawn", StringComparison.Ordinal);

        var defaultVisible = registry.GetVisibleDefinitions();
        var defaultComplete = registry.Complete("/");
        var filteredArgComplete = registry.Complete("/spawn ");
        var perCallFiltered = registry.Complete("/", static def => !string.Equals(def.Name, "help", StringComparison.Ordinal));
        var directExec = registry.Execute("/spawn slime");

        Assert.Multiple(() =>
        {
            Assert.That(defaultVisible.Select(static d => d.Name), Is.EqualTo((string[])["help"]));
            Assert.That(defaultComplete, Is.EqualTo((string[])["/help"]));
            Assert.That(filteredArgComplete, Is.Empty);
            Assert.That(perCallFiltered, Is.Empty);
            Assert.That(directExec.Succeeded, Is.True);
            Assert.That(directExec.Message, Is.EqualTo("slime"));
        });
    }
}
