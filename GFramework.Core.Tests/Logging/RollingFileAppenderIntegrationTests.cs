// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Appenders;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.Logging;

/// <summary>
///     验证 <see cref="RollingFileAppender" /> 真实临时目录写入时的 UTF-8 无 BOM 编码契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class RollingFileAppenderIntegrationTests
{
    /// <summary>
    ///     验证 <see cref="RollingFileAppender" /> 写入无 UTF-8 BOM 文件，避免字节大小统计漂移。
    /// </summary>
    [Test]
    public void RollingFileAppender_ShouldWriteUtf8WithoutBom()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_nobom_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var logFile = Path.Combine(tempDir, "app.log");
        try
        {
            using (var appender = new RollingFileAppender(logFile))
            {
                appender.Append(new LogEntry(DateTime.UtcNow, LogLevel.Information, "Test", "hello", Exception: null, Properties: null));
                appender.Flush();
            }

            var bytes = File.ReadAllBytes(logFile);
            Assert.That(bytes.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, Is.False);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
