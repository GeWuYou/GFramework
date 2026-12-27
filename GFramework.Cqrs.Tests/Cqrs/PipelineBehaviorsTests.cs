// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs.Behaviors;
using Microsoft.Extensions.Logging;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 <see cref="LoggingBehavior{TRequest, TResponse}" /> 与
///     <see cref="PerformanceBehavior{TRequest, TResponse}" /> 的正常、取消、异常与慢请求日志契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PipelineBehaviorsTests
{
    /// <summary>验证 LoggingBehavior 在未注入日志器时安全回退到 NullLogger 并返回响应。</summary>
    [Test]
    public async Task LoggingBehavior_WithNullLogger_ReturnsNextResponse()
    {
        var behavior = new LoggingBehavior<PingRequest, string>();

        var result = await behavior.Handle(
            new PingRequest("hello"),
            static (request, _) => ValueTask.FromResult($"pong:{request.Payload}"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("pong:hello"));
    }

    /// <summary>验证 LoggingBehavior 在启用 Debug 级别时记录开始与成功完成两条日志。</summary>
    [Test]
    public async Task LoggingBehavior_WhenDebugEnabled_LogsStartAndCompletion()
    {
        var logger = new RecordingLogger<LoggingBehavior<PingRequest, string>>(LogLevel.Debug);
        var behavior = new LoggingBehavior<PingRequest, string>(logger);

        var result = await behavior.Handle(
            new PingRequest("ok"),
            static (_, _) => ValueTask.FromResult("done"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("done"));
        Assert.That(logger.Entries, Has.Count.EqualTo(2));
        Assert.That(logger.Entries[0].Level, Is.EqualTo(LogLevel.Debug));
        Assert.That(logger.Entries[0].Message, Does.Contain("Handling PingRequest"));
        Assert.That(logger.Entries[1].Level, Is.EqualTo(LogLevel.Debug));
        Assert.That(logger.Entries[1].Message, Does.Contain("Handled PingRequest successfully"));
    }

    /// <summary>验证 LoggingBehavior 在日志级别高于 Debug 时跳过 Debug 日志输出。</summary>
    [Test]
    public async Task LoggingBehavior_WhenDebugDisabled_SkipsDebugLogs()
    {
        var logger = new RecordingLogger<LoggingBehavior<PingRequest, string>>(LogLevel.Information);
        var behavior = new LoggingBehavior<PingRequest, string>(logger);

        var result = await behavior.Handle(
            new PingRequest("quiet"),
            static (_, _) => ValueTask.FromResult("ok"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("ok"));
        Assert.That(logger.Entries, Is.Empty);
    }

    /// <summary>验证 LoggingBehavior 捕获 OperationCanceledException 后记录 Warning 并原样重抛。</summary>
    [Test]
    public async Task LoggingBehavior_WhenCancelled_LogsWarningAndRethrows()
    {
        var logger = new RecordingLogger<LoggingBehavior<PingRequest, string>>(LogLevel.Debug);
        var behavior = new LoggingBehavior<PingRequest, string>(logger);

        await Assert.CatchAsync<OperationCanceledException>(async () =>
            await behavior.Handle(
                new PingRequest("cancel"),
                static (_, _) => ValueTask.FromException<string>(new OperationCanceledException("cancelled")),
                CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.That(logger.Entries.Exists(static e =>
            e.Level == LogLevel.Warning && e.Message.Contains("PingRequest", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证 LoggingBehavior 捕获一般异常后记录 Error 并保留异常实例重抛。</summary>
    [Test]
    public async Task LoggingBehavior_WhenNextThrows_LogsErrorAndRethrows()
    {
        var logger = new RecordingLogger<LoggingBehavior<PingRequest, string>>(LogLevel.Debug);
        var behavior = new LoggingBehavior<PingRequest, string>(logger);
        var failure = new InvalidOperationException("boom");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(
                new PingRequest("fail"),
                (_, _) => ValueTask.FromException<string>(failure),
                CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.That(thrown, Is.SameAs(failure));
        var errorEntry = logger.Entries.Single(static e => e.Level == LogLevel.Error);
        Assert.That(errorEntry.Exception, Is.SameAs(failure));
        Assert.That(errorEntry.Message, Does.Contain("Error handling PingRequest"));
    }

    /// <summary>验证 PerformanceBehavior 在未注入日志器时正常执行并返回结果。</summary>
    [Test]
    public async Task PerformanceBehavior_WithNullLogger_ReturnsNextResponse()
    {
        var behavior = new PerformanceBehavior<PingRequest, string>();

        var result = await behavior.Handle(
            new PingRequest("fast"),
            static (_, _) => ValueTask.FromResult("ok"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("ok"));
    }

    /// <summary>验证 PerformanceBehavior 对快速请求不输出慢请求警告。</summary>
    [Test]
    public async Task PerformanceBehavior_ForFastRequest_DoesNotLogWarning()
    {
        var logger = new RecordingLogger<PerformanceBehavior<PingRequest, string>>(LogLevel.Warning);
        var behavior = new PerformanceBehavior<PingRequest, string>(logger);

        var result = await behavior.Handle(
            new PingRequest("fast"),
            static (_, _) => ValueTask.FromResult("ok"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("ok"));
        Assert.That(logger.Entries, Is.Empty);
    }

    /// <summary>验证 PerformanceBehavior 在请求超过慢请求阈值后记录 Warning 日志。</summary>
    [Test]
    public async Task PerformanceBehavior_ForSlowRequest_LogsWarning()
    {
        var logger = new RecordingLogger<PerformanceBehavior<PingRequest, string>>(LogLevel.Warning);
        var behavior = new PerformanceBehavior<PingRequest, string>(logger);

        var result = await behavior.Handle(
            new PingRequest("slow"),
            static async (_, ct) =>
            {
                await Task.Delay(520, ct).ConfigureAwait(false);
                return "slow-done";
            },
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("slow-done"));
        Assert.That(logger.Entries, Has.Count.EqualTo(1));
        Assert.That(logger.Entries[0].Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(logger.Entries[0].Message, Does.Contain("Long Running Request: PingRequest"));
    }

    /// <summary>验证 PerformanceBehavior 在下游抛出异常时正确传播异常。</summary>
    [Test]
    public async Task PerformanceBehavior_WhenNextThrows_PropagatesException()
    {
        var logger = new RecordingLogger<PerformanceBehavior<PingRequest, string>>(LogLevel.Warning);
        var behavior = new PerformanceBehavior<PingRequest, string>(logger);
        var failure = new InvalidOperationException("handler-error");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(
                new PingRequest("err"),
                (_, _) => ValueTask.FromException<string>(failure),
                CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.That(thrown, Is.SameAs(failure));
    }

    /// <summary>验证 PerformanceBehaviorOptions 默认值与参数校验契约。</summary>
    [Test]
    public void PerformanceBehaviorOptions_DefaultsAndValidation_WorkAsExpected()
    {
        var options = new PerformanceBehaviorOptions();

        Assert.Multiple(() =>
        {
            Assert.That(options.Enabled, Is.True);
            Assert.That(options.WarningThreshold, Is.EqualTo(TimeSpan.FromMilliseconds(500)));
            Assert.That(options.WarningThresholdMilliseconds, Is.EqualTo(500d));
            Assert.That(options.OnSlowRequest, Is.Null);
        });

        options.WarningThresholdMilliseconds = 125.5;
        Assert.That(options.WarningThreshold, Is.EqualTo(TimeSpan.FromMilliseconds(125.5)));

        options.WarningThreshold = TimeSpan.Zero;
        Assert.That(options.WarningThresholdMilliseconds, Is.EqualTo(0d));

        Assert.Throws<ArgumentOutOfRangeException>(() => options.WarningThreshold = TimeSpan.FromMilliseconds(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.WarningThresholdMilliseconds = -0.1);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.WarningThresholdMilliseconds = double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.WarningThresholdMilliseconds = double.PositiveInfinity);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.WarningThresholdMilliseconds = double.MaxValue);
    }

    /// <summary>验证 PerformanceBehaviorSlowRequestContext 校验非空参数并暴露元数据属性。</summary>
    [Test]
    public void PerformanceBehaviorSlowRequestContext_ValidatesArgumentsAndExposesProperties()
    {
        var failure = new InvalidOperationException("slow-fail");
        var context = new PerformanceBehaviorSlowRequestContext(
            nameof(PingRequest),
            typeof(PingRequest),
            typeof(string),
            TimeSpan.FromMilliseconds(250),
            TimeSpan.FromMilliseconds(100),
            failure);

        Assert.Multiple(() =>
        {
            Assert.That(context.RequestName, Is.EqualTo(nameof(PingRequest)));
            Assert.That(context.RequestType, Is.EqualTo(typeof(PingRequest)));
            Assert.That(context.ResponseType, Is.EqualTo(typeof(string)));
            Assert.That(context.Elapsed, Is.EqualTo(TimeSpan.FromMilliseconds(250)));
            Assert.That(context.ElapsedMilliseconds, Is.EqualTo(250d));
            Assert.That(context.Threshold, Is.EqualTo(TimeSpan.FromMilliseconds(100)));
            Assert.That(context.Exception, Is.SameAs(failure));
        });

        Assert.Throws<ArgumentNullException>(() =>
            _ = new PerformanceBehaviorSlowRequestContext(null!, typeof(PingRequest), typeof(string), TimeSpan.Zero, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() =>
            _ = new PerformanceBehaviorSlowRequestContext(nameof(PingRequest), null!, typeof(string), TimeSpan.Zero, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() =>
            _ = new PerformanceBehaviorSlowRequestContext(nameof(PingRequest), typeof(PingRequest), null!, TimeSpan.Zero, TimeSpan.Zero));
    }

    /// <summary>验证 PerformanceBehavior 在禁用时完全绕过计时、日志与慢请求回调。</summary>
    [Test]
    public async Task PerformanceBehavior_WhenDisabled_BypassesLoggingAndCallback()
    {
        var logger = new RecordingLogger<PerformanceBehavior<PingRequest, string>>(LogLevel.Warning);
        var callbackCount = 0;
        var options = new PerformanceBehaviorOptions
        {
            Enabled = false,
            WarningThreshold = TimeSpan.Zero,
            OnSlowRequest = _ => callbackCount++,
        };
        var behavior = new PerformanceBehavior<PingRequest, string>(logger, options);

        var result = await behavior.Handle(
            new PingRequest("bypass"),
            static (_, _) => ValueTask.FromResult("ok"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("ok"));
            Assert.That(logger.Entries, Is.Empty);
            Assert.That(callbackCount, Is.EqualTo(0));
        });
    }

    /// <summary>验证 PerformanceBehavior 使用自定义低阈值触发警告日志与 OnSlowRequest 回调。</summary>
    [Test]
    public async Task PerformanceBehavior_WithCustomThresholdAndCallback_ReportsSlowRequestContext()
    {
        var logger = new RecordingLogger<PerformanceBehavior<PingRequest, string>>(LogLevel.Warning);
        var captured = new List<PerformanceBehaviorSlowRequestContext>();
        var options = new PerformanceBehaviorOptions
        {
            WarningThreshold = TimeSpan.Zero,
            OnSlowRequest = captured.Add,
        };
        var behavior = new PerformanceBehavior<PingRequest, string>(logger, options);

        var result = await behavior.Handle(
            new PingRequest("custom"),
            static (_, _) => ValueTask.FromResult("done"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("done"));
            Assert.That(logger.Entries, Has.Count.EqualTo(1));
            Assert.That(captured, Has.Count.EqualTo(1));
            Assert.That(captured[0].RequestName, Is.EqualTo(nameof(PingRequest)));
            Assert.That(captured[0].RequestType, Is.EqualTo(typeof(PingRequest)));
            Assert.That(captured[0].ResponseType, Is.EqualTo(typeof(string)));
            Assert.That(captured[0].Threshold, Is.EqualTo(TimeSpan.Zero));
            Assert.That(captured[0].Exception, Is.Null);
        });
    }

    /// <summary>验证即使未启用日志或未注入日志器，OnSlowRequest 回调仍会在超阈值时执行并携带失败异常。</summary>
    [Test]
    public async Task PerformanceBehavior_WithNullLoggerAndCallback_InvokesCallbackOnFailure()
    {
        var captured = new List<PerformanceBehaviorSlowRequestContext>();
        var options = new PerformanceBehaviorOptions
        {
            WarningThreshold = TimeSpan.Zero,
            OnSlowRequest = captured.Add,
        };
        var behavior = new PerformanceBehavior<PingRequest, string>(logger: null, options: options);
        var failure = new InvalidOperationException("slow-boom");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(
                new PingRequest("fail"),
                (_, _) => ValueTask.FromException<string>(failure),
                CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(failure));
            Assert.That(captured, Has.Count.EqualTo(1));
            Assert.That(captured[0].Exception, Is.SameAs(failure));
        });
    }

    /// <summary>验证 OnSlowRequest 回调内部抛出异常时不会破坏请求返回值，并记录回调失败警告。</summary>
    [Test]
    public async Task PerformanceBehavior_WhenSlowRequestCallbackThrows_IsolatesCallbackFailure()
    {
        var logger = new RecordingLogger<PerformanceBehavior<PingRequest, string>>(LogLevel.Warning);
        var options = new PerformanceBehaviorOptions
        {
            WarningThreshold = TimeSpan.Zero,
            OnSlowRequest = static _ => throw new InvalidOperationException("callback-boom"),
        };
        var behavior = new PerformanceBehavior<PingRequest, string>(logger, options);

        var result = await behavior.Handle(
            new PingRequest("isolated"),
            static (_, _) => ValueTask.FromResult("ok"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("ok"));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries[1].Level, Is.EqualTo(LogLevel.Warning));
            Assert.That(logger.Entries[1].Message, Does.Contain("Slow request callback failed for PingRequest"));
        });
    }

    /// <summary>用于行为单元测试的最小请求消息。</summary>
    /// <param name="Payload">测试载荷文本。</param>
    private sealed record PingRequest(string Payload) : IRequest<string>;

    /// <summary>单条记录下来的日志条目快照。</summary>
    /// <param name="Level">日志级别。</param>
    /// <param name="Message">格式化后的日志文本。</param>
    /// <param name="Exception">关联异常。</param>
    private sealed record LogRecord(LogLevel Level, string Message, Exception? Exception);

    /// <summary>按最低启用级别收集日志条目的内存日志器。</summary>
    /// <typeparam name="TCategoryName">日志分类类型。</typeparam>
    private sealed class RecordingLogger<TCategoryName>(LogLevel minLevel) : ILogger<TCategoryName>
    {
        /// <summary>获取按写入顺序记录的日志条目集合。</summary>
        public List<LogRecord> Entries
        {
            get;
        } = [];

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => logLevel >= minLevel;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            Entries.Add(new LogRecord(logLevel, formatter(state, exception), exception));
        }
    }
}
