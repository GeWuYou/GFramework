// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.IO;
using System.Text;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Formatters;

namespace GFramework.Core.Logging.Appenders;

/// <summary>
///     滚动文件日志输出器，支持按大小自动轮转日志文件
/// </summary>
public sealed class RollingFileAppender : ILogAppender, IDisposable
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    private static readonly TimeSpan DefaultInitialRollBackoff = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan DefaultMaxRollBackoff = TimeSpan.FromSeconds(60);
    private readonly string _baseFilePath;
    private readonly Action<string> _deleteFile;
    private readonly ILogFilter? _filter;
    private readonly ILogFormatter _formatter;
    private readonly TimeSpan _initialRollBackoff;
#if NET9_0_OR_GREATER
    // net9.0 及以上目标使用专用 Lock，以满足分析器对专用同步原语的建议。
    private readonly System.Threading.Lock _lock = new();
#else
    // net8.0 目标仍回退到 object 锁，以保持多目标编译兼容性。
    private readonly object _lock = new();
#endif
    private readonly int _maxFileCount;
    private readonly long _maxFileSize;
    private readonly TimeSpan _maxRollBackoff;
    private readonly Action<string, string> _moveFile;
    private readonly TimeProvider _timeProvider;
    private int _consecutiveRollFailures;
    private TimeSpan _currentRollBackoff;
    private long _currentSize;
    private volatile bool _disposed;
    private long _lastRollFailureTimestamp;
    private StreamWriter? _writer;

    /// <summary>
    ///     创建滚动文件日志输出器
    /// </summary>
    /// <param name="baseFilePath">基础文件路径（例如: logs/app.log）</param>
    /// <param name="maxFileSize">单个文件最大大小（字节），默认 10MB</param>
    /// <param name="maxFileCount">保留的文件数量，默认 5</param>
    /// <param name="formatter">日志格式化器</param>
    /// <param name="filter">日志过滤器（可选）</param>
    public RollingFileAppender(
        string baseFilePath,
        long maxFileSize = 10 * 1024 * 1024,
        int maxFileCount = 5,
        ILogFormatter? formatter = null,
        ILogFilter? filter = null)
        : this(
            baseFilePath,
            maxFileSize,
            maxFileCount,
            formatter,
            filter,
            new RollRetryOptions(TimeProvider.System, DefaultInitialRollBackoff, DefaultMaxRollBackoff))
    {
    }

    /// <summary>
    ///     使用自定义退避时钟与文件操作钩子创建滚动文件日志输出器（内部测试构造入口）。
    /// </summary>
    /// <param name="baseFilePath">基础文件路径（例如: logs/app.log）。</param>
    /// <param name="maxFileSize">单个文件最大大小（字节）。</param>
    /// <param name="maxFileCount">保留的文件数量。</param>
    /// <param name="formatter">日志格式化器。</param>
    /// <param name="filter">日志过滤器（可选）。</param>
    /// <param name="retryOptions">轮转失败重试退避与文件操作配置。</param>
    internal RollingFileAppender(
        string baseFilePath,
        long maxFileSize,
        int maxFileCount,
        ILogFormatter? formatter,
        ILogFilter? filter,
        RollRetryOptions retryOptions)
    {
        if (string.IsNullOrWhiteSpace(baseFilePath))
            throw new ArgumentException("Base file path cannot be null or whitespace.", nameof(baseFilePath));

        if (maxFileSize <= 0)
            throw new ArgumentException("Max file size must be greater than 0.", nameof(maxFileSize));

        if (maxFileCount <= 0)
            throw new ArgumentException("Max file count must be greater than 0.", nameof(maxFileCount));

        ArgumentNullException.ThrowIfNull(retryOptions.TimeProvider, nameof(retryOptions));
        if (retryOptions.InitialBackoff <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(retryOptions), retryOptions.InitialBackoff, "Initial backoff must be positive.");

        if (retryOptions.MaxBackoff < retryOptions.InitialBackoff)
            throw new ArgumentOutOfRangeException(nameof(retryOptions), retryOptions.MaxBackoff, "Max backoff must be at least initial backoff.");

        _baseFilePath = baseFilePath;
        _maxFileSize = maxFileSize;
        _maxFileCount = maxFileCount;
        _formatter = formatter ?? new DefaultLogFormatter();
        _filter = filter;
        _timeProvider = retryOptions.TimeProvider;
        _initialRollBackoff = retryOptions.InitialBackoff;
        _maxRollBackoff = retryOptions.MaxBackoff;
        _deleteFile = retryOptions.DeleteFile ?? File.Delete;
        _moveFile = retryOptions.MoveFile ?? File.Move;

        EnsureDirectoryExists();
        InitializeWriter();
    }

    /// <summary>
    ///     获取当前连续轮转失败次数，供诊断与测试观察退避状态。
    /// </summary>
    internal int ConsecutiveRollFailures
    {
        get
        {
            lock (_lock)
            {
                return _consecutiveRollFailures;
            }
        }
    }

    /// <summary>
    ///     滚动轮转失败时的指数退避参数与文件操作钩子配置。
    /// </summary>
    /// <param name="TimeProvider">用于测量退避窗口的时钟源。</param>
    /// <param name="InitialBackoff">首次轮转失败后的初始退避时长。</param>
    /// <param name="MaxBackoff">指数退避允许达到的最大时长上限。</param>
    /// <param name="DeleteFile">可选文件删除操作覆写；为 <see langword="null" /> 时使用 <see cref="File.Delete" />。</param>
    /// <param name="MoveFile">可选文件移动操作覆写；为 <see langword="null" /> 时使用 <see cref="File.Move(string, string)" />。</param>
    internal readonly record struct RollRetryOptions(
        TimeProvider TimeProvider,
        TimeSpan InitialBackoff,
        TimeSpan MaxBackoff,
        Action<string>? DeleteFile = null,
        Action<string, string>? MoveFile = null);

    /// <summary>
    ///     释放资源
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        lock (_lock)
        {
            if (_disposed)
                return;

            _writer?.Flush();
            _writer?.Dispose();
            _writer = null;
            _disposed = true;
        }
    }

    /// <summary>
    ///     追加日志条目到文件
    /// </summary>
    /// <param name="entry">日志条目</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA1513",
        Justification = "Preserve the established short ObjectName RollingFileAppender; the ThrowIf instance overload reports the qualified runtime type.")]
    public void Append(LogEntry entry)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(RollingFileAppender));

        if (_filter != null && !_filter.ShouldLog(entry))
            return;

        var message = _formatter.Format(entry);
        var messageBytes = Encoding.UTF8.GetByteCount(message) + global::System.Environment.NewLine.Length;

        lock (_lock)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RollingFileAppender));

            // 检查是否需要轮转（当前文件非空且追加后会超出上限时才轮转，避免单条超长日志空转；
            // 若上一次轮转因磁盘/权限错误失败，则在指数退避窗口到期前跳过轮转重试，避免每条日志热循环）
            if (_currentSize > 0 && _currentSize + messageBytes > _maxFileSize && CanAttemptRoll())
            {
                RollFiles();
            }

            if (_writer is null)
            {
                if (!CanAttemptRoll())
                {
                    return;
                }

                TryReopenWriterWithBackoff();
            }

            if (_writer is not null)
            {
                _writer.WriteLine(message);
                _currentSize += messageBytes;
            }
        }
    }

    /// <summary>
    ///     刷新文件缓冲区
    /// </summary>
    public void Flush()
    {
        lock (_lock)
        {
            _writer?.Flush();
        }
    }

    /// <summary>
    ///     轮转日志文件；任一删除、移动或重开写入器步骤失败时记录有界指数退避，成功时重置退避状态。
    /// </summary>
    private void RollFiles()
    {
        // 关闭当前文件
        _writer?.Flush();
        _writer?.Dispose();
        _writer = null;

        var rollFailed = _maxFileCount == 1
            ? !TryDeleteFile(_baseFilePath)
            : !TryShiftRolledFiles();

        try
        {
            InitializeWriter();
        }
        catch
        {
            rollFailed = true;
        }

        if (rollFailed)
        {
            RecordRollFailure();
        }
        else
        {
            ResetRollBackoff();
        }
    }

    private bool TryShiftRolledFiles()
    {
        var succeeded = TryDeleteFile(GetRolledFileName(_maxFileCount - 1));

        // 重命名现有文件: app.log -> app.1.log -> app.2.log -> ...
        for (int i = _maxFileCount - 2; i >= 0; i--)
        {
            var sourceFile = i == 0 ? _baseFilePath : GetRolledFileName(i);
            var targetFile = GetRolledFileName(i + 1);

            if (!File.Exists(sourceFile))
            {
                continue;
            }

            try
            {
                if (!TryDeleteFile(targetFile))
                {
                    succeeded = false;
                }

                _moveFile(sourceFile, targetFile);
            }
            catch
            {
                // 记录失败以进入退避窗口，不向上抛出以免中断业务日志调用。
                succeeded = false;
            }
        }

        return succeeded;
    }

    private void TryReopenWriterWithBackoff()
    {
        try
        {
            InitializeWriter();
            ResetRollBackoff();
        }
        catch
        {
            RecordRollFailure();
        }
    }

    private bool CanAttemptRoll()
    {
        return _consecutiveRollFailures == 0
            || _timeProvider.GetElapsedTime(_lastRollFailureTimestamp) >= _currentRollBackoff;
    }

    private void RecordRollFailure()
    {
        TimeSpan nextBackoff;
        if (_consecutiveRollFailures == 0)
        {
            nextBackoff = _initialRollBackoff;
        }
        else if (_currentRollBackoff.Ticks >= _maxRollBackoff.Ticks / 2)
        {
            nextBackoff = _maxRollBackoff;
        }
        else
        {
            nextBackoff = TimeSpan.FromTicks(_currentRollBackoff.Ticks * 2);
        }

        if (_consecutiveRollFailures < int.MaxValue)
        {
            _consecutiveRollFailures++;
        }

        _currentRollBackoff = nextBackoff;
        _lastRollFailureTimestamp = _timeProvider.GetTimestamp();
    }

    private void ResetRollBackoff()
    {
        _consecutiveRollFailures = 0;
        _currentRollBackoff = TimeSpan.Zero;
        _lastRollFailureTimestamp = 0;
    }

    private bool TryDeleteFile(string path)
    {
        if (!File.Exists(path))
        {
            return true;
        }

        try
        {
            _deleteFile(path);
            return true;
        }
        catch
        {
            // 忽略删除错误并向调用方报告失败以触发退避。
            return false;
        }
    }

    /// <summary>
    ///     获取轮转后的文件名
    /// </summary>
    /// <param name="index">文件索引</param>
    /// <returns>轮转后的文件路径</returns>
    private string GetRolledFileName(int index)
    {
        var directory = Path.GetDirectoryName(_baseFilePath);
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(_baseFilePath);
        var extension = Path.GetExtension(_baseFilePath);

        var rolledFileName = string.Create(CultureInfo.InvariantCulture, $"{fileNameWithoutExt}.{index}{extension}");

        return string.IsNullOrEmpty(directory)
            ? rolledFileName
            : Path.Combine(directory, rolledFileName);
    }

    /// <summary>
    ///     确保目录存在
    /// </summary>
    private void EnsureDirectoryExists()
    {
        var directory = Path.GetDirectoryName(_baseFilePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <summary>
    ///     初始化写入器
    /// </summary>
    private void InitializeWriter()
    {
        // 使用无 BOM UTF-8，避免每次轮转新文件头写入 3 字节 BOM 导致 _currentSize 统计偏移。
        _writer = new StreamWriter(_baseFilePath, append: true, Utf8NoBom)
        {
            AutoFlush = true,
        };

        // 获取当前文件大小
        _currentSize = File.Exists(_baseFilePath) ? new FileInfo(_baseFilePath).Length : 0;
    }
}
