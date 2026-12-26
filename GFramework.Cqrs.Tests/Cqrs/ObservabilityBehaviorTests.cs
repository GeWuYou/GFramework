// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs.Behaviors;
using GFramework.Cqrs.Diagnostics;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 <see cref="CqrsExecutionContext" />、<see cref="ICqrsObserver" />、<see cref="CqrsDiagnostics" />
///     与 <see cref="ObservabilityBehavior{TRequest, TResponse}" /> 的单元测试契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ObservabilityBehaviorTests
{
    /// <summary>验证 CqrsExecutionContext 校验非空参数并暴露请求与响应元数据。</summary>
    [Test]
    public void CqrsExecutionContext_ValidatesArgumentsAndExposesProperties()
    {
        var context = new CqrsExecutionContext(nameof(FastPathRequest), typeof(FastPathRequest), typeof(string));

        Assert.Multiple(() =>
        {
            Assert.That(context.RequestName, Is.EqualTo(nameof(FastPathRequest)));
            Assert.That(context.RequestType, Is.EqualTo(typeof(FastPathRequest)));
            Assert.That(context.ResponseType, Is.EqualTo(typeof(string)));
        });

        Assert.Throws<ArgumentNullException>(() =>
            _ = new CqrsExecutionContext(null!, typeof(FastPathRequest), typeof(string)));
        Assert.Throws<ArgumentNullException>(() =>
            _ = new CqrsExecutionContext(nameof(FastPathRequest), null!, typeof(string)));
        Assert.Throws<ArgumentNullException>(() =>
            _ = new CqrsExecutionContext(nameof(FastPathRequest), typeof(FastPathRequest), null!));
    }

    /// <summary>验证在未注册观察者且未附着监听器时直接透传下游响应。</summary>
    [Test]
    public async Task ObservabilityBehavior_WithoutObserversOrListeners_ReturnsNextResponse()
    {
        var behavior = new ObservabilityBehavior<FastPathRequest, string>();

        var result = await behavior.Handle(
            new FastPathRequest("ping"),
            static (request, _) => ValueTask.FromResult($"pong:{request.Payload}"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo("pong:ping"));
    }

    /// <summary>验证同步与异步成功请求都会按顺序触发观察者的 Started 与 Completed 回调。</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ObservabilityBehavior_OnSuccess_InvokesObserversInOrder(bool asyncHandler)
    {
        var observerA = new RecordingObserver("A");
        var observerB = new RecordingObserver("B");
        var behavior = new ObservabilityBehavior<ObserverSuccessRequest, string>([observerA, observerB]);

        var result = await behavior.Handle(
            new ObserverSuccessRequest(),
            asyncHandler
                ? static async (_, ct) =>
                {
                    await Task.Yield();
                    ct.ThrowIfCancellationRequested();
                    return "async-ok";
                }
        : static (_, _) => ValueTask.FromResult("sync-ok"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(asyncHandler ? "async-ok" : "sync-ok"));
            Assert.That(observerA.Events, Is.EqualTo(["A:started", "A:completed"]));
            Assert.That(observerB.Events, Is.EqualTo(["B:started", "B:completed"]));
            Assert.That(observerA.LastContext.RequestType, Is.EqualTo(typeof(ObserverSuccessRequest)));
            Assert.That(observerA.LastContext.ResponseType, Is.EqualTo(typeof(string)));
            Assert.That(observerA.LastElapsed, Is.GreaterThanOrEqualTo(TimeSpan.Zero));
        });
    }

    /// <summary>验证同步抛出与异步失败请求都会触发观察者的 Started 与 Failed 回调并保留原异常。</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ObservabilityBehavior_OnFailure_InvokesFailedAndRethrows(bool syncThrow)
    {
        var observer = new RecordingObserver("obs");
        var behavior = new ObservabilityBehavior<ObserverFailureRequest, string>([observer]);
        var expected = new InvalidOperationException("handler-failed");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(
                new ObserverFailureRequest(),
                syncThrow
                    ? (_, _) => throw expected
                    : (_, _) => ValueTask.FromException<string>(expected),
                CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(expected));
            Assert.That(observer.Events, Is.EqualTo(["obs:started", "obs:failed"]));
            Assert.That(observer.LastException, Is.SameAs(expected));
        });
    }

    /// <summary>验证单个观察者回调抛出异常时不会中断后续观察者或影响主请求返回值。</summary>
    [Test]
    public async Task ObservabilityBehavior_WhenObserverThrows_IsolatesFailureAndContinuesRemainingObservers()
    {
        var logger = new RecordingLogger<ObservabilityBehavior<ObserverIsolationRequest, string>>(LogLevel.Warning);
        var healthy = new RecordingObserver("healthy");
        var behavior = new ObservabilityBehavior<ObserverIsolationRequest, string>(
            [new ThrowingObserver(), healthy],
            logger);

        var result = await behavior.Handle(
            new ObserverIsolationRequest(),
            static (_, _) => ValueTask.FromResult("survived"),
            CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("survived"));
            Assert.That(healthy.Events, Is.EqualTo(["healthy:started", "healthy:completed"]));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries[0].Message, Does.Contain(nameof(ICqrsObserver.OnRequestStarted)));
            Assert.That(logger.Entries[1].Message, Does.Contain(nameof(ICqrsObserver.OnRequestCompleted)));
        });
    }

    /// <summary>验证附着 ActivityListener 时会为成功、失败与取消请求创建带有标准标签与状态的 Activity。</summary>
    [Test]
    public async Task ObservabilityBehavior_WithActivityListener_EmitsActivitiesAndTags()
    {
        var activities = new List<Activity>();
        var requestTypeName = typeof(ActivityTrackedRequest).FullName!;
        using var listener = new ActivityListener
        {
            ShouldListenTo = static source => string.Equals(source.Name, CqrsDiagnostics.ActivitySourceName, StringComparison.Ordinal),
            Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (string.Equals(activity.GetTagItem(CqrsDiagnostics.RequestTypeTag) as string, requestTypeName, StringComparison.Ordinal))
                {
                    activities.Add(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        var behavior = new ObservabilityBehavior<ActivityTrackedRequest, int>();
        var ok = await behavior.Handle(new ActivityTrackedRequest(), static (_, _) => ValueTask.FromResult(42), CancellationToken.None).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(new ActivityTrackedRequest(), static (_, _) => ValueTask.FromException<int>(new InvalidOperationException("err")), CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);
        _ = await Assert.CatchAsync<OperationCanceledException>(async () =>
            await behavior.Handle(new ActivityTrackedRequest(), static (_, _) => ValueTask.FromException<int>(new OperationCanceledException("cancel")), CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.EqualTo(42));
            Assert.That(activities, Has.Count.EqualTo(3));
            Assert.That(activities[0].DisplayName, Is.EqualTo($"CQRS {nameof(ActivityTrackedRequest)}"));
            Assert.That(activities[0].Status, Is.EqualTo(ActivityStatusCode.Ok));
            Assert.That(activities[0].GetTagItem(CqrsDiagnostics.OutcomeTag), Is.EqualTo(CqrsDiagnostics.OutcomeSuccess));
            Assert.That(activities[1].Status, Is.EqualTo(ActivityStatusCode.Error));
            Assert.That(activities[1].GetTagItem(CqrsDiagnostics.OutcomeTag), Is.EqualTo(CqrsDiagnostics.OutcomeError));
            Assert.That(activities[1].GetTagItem(CqrsDiagnostics.ExceptionTypeTag), Is.EqualTo(typeof(InvalidOperationException).FullName));
            Assert.That(activities[2].Status, Is.EqualTo(ActivityStatusCode.Error));
            Assert.That(activities[2].GetTagItem(CqrsDiagnostics.OutcomeTag), Is.EqualTo(CqrsDiagnostics.OutcomeCancelled));
        });
    }

    /// <summary>验证附着 MeterListener 时会记录请求总数、错误数与处理耗时直方图。</summary>
    [Test]
    public async Task ObservabilityBehavior_WithMeterListener_RecordsCountersAndDuration()
    {
        var recorder = new MetricRecorder(typeof(MetricTrackedRequest).FullName!);
        using var listener = CreateMetricListener(recorder);
        listener.Start();

        var behavior = new ObservabilityBehavior<MetricTrackedRequest, int>();
        _ = await behavior.Handle(new MetricTrackedRequest(), static (_, _) => ValueTask.FromResult(1), CancellationToken.None).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await behavior.Handle(new MetricTrackedRequest(), static (_, _) => ValueTask.FromException<int>(new InvalidOperationException("metric-err")), CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(recorder.RequestCount, Is.EqualTo(2));
            Assert.That(recorder.ErrorCount, Is.EqualTo(1));
            Assert.That(recorder.Durations, Has.Count.EqualTo(2));
            Assert.That(recorder.Durations.TrueForAll(static value => value >= 0d), Is.True);
        });
    }

    private static MeterListener CreateMetricListener(MetricRecorder recorder)
    {
        var listener = new MeterListener
        {
            InstrumentPublished = static (instrument, meterListener) =>
            {
                if (string.Equals(instrument.Meter.Name, CqrsDiagnostics.MeterName, StringComparison.Ordinal))
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            },
        };
        listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) =>
            recorder.RecordLong(instrument.Name, measurement, tags));
        listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, _) =>
            recorder.RecordDouble(instrument.Name, measurement, tags));
        return listener;
    }

    private static bool MatchesRequestType(ReadOnlySpan<KeyValuePair<string, object?>> tags, string expectedType)
    {
        foreach (var tag in tags)
        {
            if (string.Equals(tag.Key, CqrsDiagnostics.RequestTypeTag, StringComparison.Ordinal) &&
                string.Equals(tag.Value as string, expectedType, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>按指定请求类型过滤并累计 CQRS 指标测量值。</summary>
    /// <param name="requestTypeName">要匹配的请求类型全名。</param>
    private sealed class MetricRecorder(string requestTypeName)
    {
        private long _requestCount;
        private long _errorCount;

        /// <summary>获取匹配请求的累计执行次数。</summary>
        public long RequestCount => Interlocked.Read(ref _requestCount);

        /// <summary>获取匹配请求的累计错误次数。</summary>
        public long ErrorCount => Interlocked.Read(ref _errorCount);

        /// <summary>获取匹配请求记录到的耗时样本列表（毫秒）。</summary>
        public List<double> Durations { get; } = [];

        /// <summary>记录长整型计数器样本。</summary>
        /// <param name="instrumentName">仪器名称。</param>
        /// <param name="measurement">测量值。</param>
        /// <param name="tags">随样本上报的标签集合。</param>
        public void RecordLong(string instrumentName, long measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            if (!MatchesRequestType(tags, requestTypeName))
            {
                return;
            }

            if (string.Equals(instrumentName, CqrsDiagnostics.RequestCountInstrumentName, StringComparison.Ordinal))
            {
                Interlocked.Add(ref _requestCount, measurement);
            }
            else if (string.Equals(instrumentName, CqrsDiagnostics.RequestErrorCountInstrumentName, StringComparison.Ordinal))
            {
                Interlocked.Add(ref _errorCount, measurement);
            }
        }

        /// <summary>记录浮点耗时直方图样本。</summary>
        /// <param name="instrumentName">仪器名称。</param>
        /// <param name="measurement">耗时测量值（毫秒）。</param>
        /// <param name="tags">随样本上报的标签集合。</param>
        public void RecordDouble(string instrumentName, double measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            if (MatchesRequestType(tags, requestTypeName) &&
                string.Equals(instrumentName, CqrsDiagnostics.RequestDurationInstrumentName, StringComparison.Ordinal))
            {
                Durations.Add(measurement);
            }
        }
    }

    /// <summary>无监听器快速路径测试请求。</summary>
    /// <param name="Payload">请求载荷。</param>
    private sealed record FastPathRequest(string Payload) : IRequest<string>;

    /// <summary>观察者成功路径测试请求。</summary>
    private sealed record ObserverSuccessRequest : IRequest<string>;

    /// <summary>观察者失败路径测试请求。</summary>
    private sealed record ObserverFailureRequest : IRequest<string>;

    /// <summary>观察者异常隔离测试请求。</summary>
    private sealed record ObserverIsolationRequest : IRequest<string>;

    /// <summary>追踪监听器测试专用请求。</summary>
    private sealed record ActivityTrackedRequest : IRequest<int>;

    /// <summary>指标监听器测试专用请求。</summary>
    private sealed record MetricTrackedRequest : IRequest<int>;

    /// <summary>记录生命周期回调序列的内存观察者。</summary>
    /// <param name="name">观察者标识名。</param>
    private sealed class RecordingObserver(string name) : ICqrsObserver
    {
        /// <summary>获取按触发顺序记录的事件标签集合。</summary>
        public List<string> Events { get; } = [];

        /// <summary>获取最近一次收到的执行上下文。</summary>
        public CqrsExecutionContext LastContext
        {
            get; private set;
        }

        /// <summary>获取最近一次完成或失败时上报的耗时。</summary>
        public TimeSpan LastElapsed
        {
            get; private set;
        }

        /// <summary>获取最近一次失败回调收到的异常。</summary>
        public Exception? LastException
        {
            get; private set;
        }

        /// <inheritdoc />
        public void OnRequestStarted(CqrsExecutionContext context)
        {
            LastContext = context;
            Events.Add($"{name}:started");
        }

        /// <inheritdoc />
        public void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed)
        {
            LastContext = context;
            LastElapsed = elapsed;
            Events.Add($"{name}:completed");
        }

        /// <inheritdoc />
        public void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception)
        {
            LastContext = context;
            LastElapsed = elapsed;
            LastException = exception;
            Events.Add($"{name}:failed");
        }
    }

    /// <summary>所有回调均抛出异常的故障观察者。</summary>
    private sealed class ThrowingObserver : ICqrsObserver
    {
        /// <inheritdoc />
        public void OnRequestStarted(CqrsExecutionContext context) =>
            throw new InvalidOperationException("observer-start-boom");

        /// <inheritdoc />
        public void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed) =>
            throw new InvalidOperationException("observer-complete-boom");

        /// <inheritdoc />
        public void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception) =>
            throw new InvalidOperationException("observer-fail-boom");
    }

    /// <summary>单条记录下来的日志条目快照。</summary>
    /// <param name="Level">日志级别。</param>
    /// <param name="Message">格式化后的日志文本。</param>
    private sealed record LogRecord(LogLevel Level, string Message);

    /// <summary>用于捕获观察者异常告警的内存日志器。</summary>
    /// <typeparam name="TCategoryName">日志分类类型。</typeparam>
    private sealed class RecordingLogger<TCategoryName>(LogLevel minLevel) : ILogger<TCategoryName>
    {
        /// <summary>获取记录下来的日志条目。</summary>
        public List<LogRecord> Entries { get; } = [];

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
            if (IsEnabled(logLevel))
            {
                Entries.Add(new LogRecord(logLevel, formatter(state, exception)));
            }
        }
    }
}
