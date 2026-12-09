// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.Godot.Logging;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Tests.Logging;

/// <summary>
///     验证 <see cref="GodotLogConfigurationSource" /> 的配置加载、命令式覆盖、快照发布与监视器释放行为。
/// </summary>
[TestFixture]
[Category("Integration")]
[NonParallelizable]
public sealed class GodotLogConfigurationSourceTests
{
    /// <summary>验证空 JSON 配置文件回退默认日志选项并正确应用命令式选项覆盖。</summary>
    [Test]
    public void Constructor_WithEmptyJsonFile_UsesDefaultSettingsAndAppliesConfigureOverrides()
    {
        var original = System.Environment.GetEnvironmentVariable(GodotLoggerSettingsLoader.ConfigEnvironmentVariableName);
        var tempDir = Directory.CreateTempSubdirectory("gframework-godot-log-empty-").FullName;
        var configFile = Path.Combine(tempDir, "appsettings.json");
        try
        {
            File.WriteAllText(configFile, "{}");
            System.Environment.SetEnvironmentVariable(GodotLoggerSettingsLoader.ConfigEnvironmentVariableName, configFile);

            using var source = new GodotLogConfigurationSource(static options =>
            {
                options.Mode = GodotLoggerMode.Release;
                options.ReleaseMinLevel = LogLevel.Error;
            });

            Assert.Multiple(() =>
            {
                Assert.That(source.ConfigurationPath, Is.EqualTo(configFile));
                Assert.That(source.CurrentSettings.Options.Mode, Is.EqualTo(GodotLoggerMode.Release));
                Assert.That(source.CurrentSettings.Options.ReleaseMinLevel, Is.EqualTo(LogLevel.Error));
            });
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(GodotLoggerSettingsLoader.ConfigEnvironmentVariableName, original);
            Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>验证通过环境变量指定配置文件时正确加载分类级别、应用覆盖并安全释放监视器。</summary>
    [Test]
    public void Constructor_WithJsonFile_LoadsSettingsAndPreservesLoggerLevelsWithOverrides()
    {
        var original = System.Environment.GetEnvironmentVariable(GodotLoggerSettingsLoader.ConfigEnvironmentVariableName);
        var tempDir = Directory.CreateTempSubdirectory("gframework-godot-log-src-").FullName;
        var configFile = Path.Combine(tempDir, "appsettings.json");
        try
        {
            File.WriteAllText(
                configFile,
                """
                {
                  "Logging": {
                    "LogLevel": {
                      "Default": "Warning",
                      "GFramework.Game": "Debug"
                    },
                    "GodotLogger": {
                      "Mode": "Debug",
                      "DebugMinLevel": "Trace"
                    }
                  }
                }
                """);

            System.Environment.SetEnvironmentVariable(GodotLoggerSettingsLoader.ConfigEnvironmentVariableName, configFile);

            using var withoutOverride = new GodotLogConfigurationSource(configure: null);
            using var withOverride = new GodotLogConfigurationSource(static options =>
            {
                options.DebugMinLevel = LogLevel.Information;
            });

            Assert.Multiple(() =>
            {
                Assert.That(withoutOverride.ConfigurationPath, Is.EqualTo(configFile));
                Assert.That(withoutOverride.CurrentSettings.DefaultLogLevel, Is.EqualTo(LogLevel.Warning));
                Assert.That(withoutOverride.CurrentSettings.LoggerLevels["GFramework.Game"], Is.EqualTo(LogLevel.Debug));
                Assert.That(withoutOverride.CurrentSettings.Options.DebugMinLevel, Is.EqualTo(LogLevel.Trace));

                Assert.That(withOverride.ConfigurationPath, Is.EqualTo(configFile));
                Assert.That(withOverride.CurrentSettings.Options.DebugMinLevel, Is.EqualTo(LogLevel.Information));
                Assert.That(withOverride.CurrentSettings.LoggerLevels["GFramework.Game"], Is.EqualTo(LogLevel.Debug));
            });
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(GodotLoggerSettingsLoader.ConfigEnvironmentVariableName, original);
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
