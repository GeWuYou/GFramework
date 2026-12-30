// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;
using GFramework.Godot.Audio;
using GFramework.Godot.Storage;
using System.IO;

namespace GFramework.Godot.Acceptance;

/// <summary>显式选择隔离验收环境，宿主保留场景断言与成功标记。</summary>
public sealed class GodotAcceptance : IAcceptanceContext
{
    private static readonly AcceptanceFlagSpec[] BuiltInSpecs =
    [
        new("--smoke", RequiresValue: false, TriggersIsolation: true),
        new("--capture", RequiresValue: true, TriggersIsolation: true),
        new("--capture-dir", RequiresValue: true, TriggersIsolation: true),
    ];

    private readonly string[] _arguments;
    private readonly AcceptanceFlagSpec[] _registeredSpecs;

    /// <summary>读取用户参数，附加触发器用于特定工程的测试模式。</summary>
    /// <param name="arguments">宿主用户参数。</param>
    /// <param name="additionalFlags">除内置标志外会触发隔离的选项。</param>
    /// <exception cref="ArgumentNullException">用户参数或附加标志数组为空引用。</exception>
    public GodotAcceptance(string[] arguments, params string[] additionalFlags)
        : this(
            arguments,
            ConvertAdditionalFlags(additionalFlags))
    {
    }

    /// <summary>读取用户参数与结构化验收标志规格，使自定义标志的隔离语义在创建存储与音频前立即生效。</summary>
    /// <param name="arguments">宿主用户参数。</param>
    /// <param name="flagSpecs">除内置标志外附加的验收标志规格集合。</param>
    /// <exception cref="ArgumentNullException">用户参数或标志规格集合为空引用。</exception>
    public GodotAcceptance(string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(flagSpecs);
        _arguments = (string[])arguments.Clone();
        _registeredSpecs = [.. flagSpecs.Where(static spec => spec is not null && !string.IsNullOrWhiteSpace(spec.Flag))];
        var initialSpecs = BuildSpecLookup(specs: null);
        IsIsolated = initialSpecs.Values.Any(spec => spec.TriggersIsolation && Has(spec.Flag));
    }

    /// <summary>是否启用内存存档与静音。</summary>
    public bool IsIsolated
    {
        get;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Arguments => _arguments;

    /// <inheritdoc />
    public AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs = null)
    {
        var lookup = BuildSpecLookup(specs);
        var errors = new List<string>();
        var seenFlags = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < _arguments.Length; i++)
        {
            var token = _arguments[i];
            if (string.IsNullOrWhiteSpace(token))
            {
                continue;
            }

            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                errors.Add($"Unexpected positional argument '{token}'.");
                continue;
            }

            if (!lookup.TryGetValue(token, out var spec))
            {
                errors.Add($"Unknown acceptance flag '{token}'.");
                continue;
            }

            if (!seenFlags.Add(token))
            {
                errors.Add($"Duplicate acceptance flag '{token}'.");
            }

            if (spec.RequiresValue)
            {
                if (i + 1 >= _arguments.Length || _arguments[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    errors.Add($"Flag '{token}' requires a value.");
                }
                else
                {
                    i++;
                }
            }
        }

        return new AcceptanceValidationResult(errors.Count == 0, errors);
    }

    private Dictionary<string, AcceptanceFlagSpec> BuildSpecLookup(IEnumerable<AcceptanceFlagSpec>? specs)
    {
        var map = new Dictionary<string, AcceptanceFlagSpec>(StringComparer.Ordinal);
        foreach (var builtIn in BuiltInSpecs)
        {
            map[builtIn.Flag] = builtIn;
        }

        foreach (var registered in _registeredSpecs)
        {
            MergeSpec(map, registered);
        }

        if (specs is not null)
        {
            foreach (var spec in specs)
            {
                if (spec is not null && !string.IsNullOrWhiteSpace(spec.Flag))
                {
                    MergeSpec(map, spec);
                }
            }
        }

        return map;
    }

    private static void MergeSpec(Dictionary<string, AcceptanceFlagSpec> map, AcceptanceFlagSpec spec)
    {
        if (map.TryGetValue(spec.Flag, out var existing))
        {
            map[spec.Flag] = spec with
            {
                RequiresValue = existing.RequiresValue || spec.RequiresValue,
                TriggersIsolation = existing.TriggersIsolation || spec.TriggersIsolation,
            };
            return;
        }

        map[spec.Flag] = spec;
    }

    private static AcceptanceFlagSpec[] ConvertAdditionalFlags(string[] additionalFlags)
    {
        ArgumentNullException.ThrowIfNull(additionalFlags);
        var specs = new List<AcceptanceFlagSpec>(additionalFlags.Length);
        foreach (var flag in additionalFlags)
        {
            if (!string.IsNullOrWhiteSpace(flag))
            {
                specs.Add(new AcceptanceFlagSpec(flag, RequiresValue: false, TriggersIsolation: true));
            }
        }

        return [.. specs];
    }

    /// <summary>是否提供指定参数。</summary>
    /// <param name="flag">完整参数名。</param>
    /// <returns>按大小写精确匹配的结果。</returns>
    public bool Has(string flag) => Array.IndexOf(_arguments, flag) >= 0;

    /// <summary>读取紧邻参数的值，缺少值返回空。</summary>
    /// <param name="flag">完整参数名。</param>
    /// <returns>首个匹配后的值，缺失时为空。</returns>
    public string? Value(string flag)
    {
        var index = Array.IndexOf(_arguments, flag) + 1;
        return index > 0 && index < _arguments.Length && !_arguments[index].StartsWith("--", StringComparison.Ordinal)
            ? _arguments[index] : null;
    }

    /// <summary>创建当前模式的存储，调用者负责回收。</summary>
    /// <returns>仅处理原始快照的存储，类型化读写请使用序列化器重载。</returns>
    public IStorage CreateStorage() => CreateStorage(serializer: null);

    /// <summary>为类型化读写配置存储层序列化器。</summary>
    /// <param name="serializer">应与设置仓库使用相同的序列化器，仅使用原始快照时可为空。</param>
    /// <returns>隔离模式的内存存储或以 <c>user://</c> 为默认裸相对键根目录的文件存储，调用方负责释放。</returns>
    public IStorage CreateStorage(ISerializer? serializer) =>
        IsIsolated ? new InMemoryStorage(serializer) : GodotFileStorage.ForUserData(serializer);

    /// <summary>在音频节点挂载前配置静音。</summary>
    /// <param name="audio">挂载前的音频节点。</param>
    /// <exception cref="ArgumentNullException">音频节点为空引用。</exception>
    public void ConfigureAudio(GodotAudioService audio)
    {
        ArgumentNullException.ThrowIfNull(audio);
        audio.IsPlaybackSuppressed = IsIsolated;
    }

    /// <summary>
    ///     创建与当前验收模式匹配的诊断根目录作用域：
    ///     隔离模式下自动在系统临时目录下创建唯一隔离目录并于 <see cref="IDisposable.Dispose" /> 时自动清理；
    ///     非隔离模式下复用指定目录（或 <c>user://</c> 全局路径）且默认不自动删除。
    /// </summary>
    /// <param name="nonIsolatedRootDirectory">非隔离模式下使用的物理根目录；为空时回退至 Godot <c>user://</c> 全局路径。</param>
    /// <param name="tempDirectoryPrefix">隔离模式下临时目录前缀（默认 <c>"gf-smoke-diag"</c>）。</param>
    /// <param name="autoCleanup">可选显式覆盖释放时自动清理策略；为空时在隔离模式下为 <see langword="true" />，非隔离模式下为 <see langword="false" />。</param>
    /// <returns>受控生命周期的诊断根目录作用域。</returns>
    public GodotDiagnosticsRootScope CreateDiagnosticsRoot(
        string? nonIsolatedRootDirectory = null,
        string? tempDirectoryPrefix = null,
        bool? autoCleanup = null)
    {
        if (IsIsolated)
        {
            var safePrefix = SanitizeTempPrefix(tempDirectoryPrefix);
            var tempRoot = Path.Combine(Path.GetTempPath(), $"{safePrefix}-{Guid.NewGuid():N}");
            return new GodotDiagnosticsRootScope(tempRoot, isIsolated: true, autoCleanup: autoCleanup ?? true);
        }

        var targetRoot = string.IsNullOrWhiteSpace(nonIsolatedRootDirectory)
            ? ProjectSettings.GlobalizePath("user://")
            : Path.GetFullPath(nonIsolatedRootDirectory);
        return new GodotDiagnosticsRootScope(targetRoot, isIsolated: false, autoCleanup: autoCleanup ?? false);
    }

    private static string SanitizeTempPrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return "gf-smoke-diag";
        }

        var trimmed = prefix.Trim();
        var chars = new char[trimmed.Length];
        var len = 0;
        for (var i = 0; i < trimmed.Length; i++)
        {
            var ch = trimmed[i];
            if (char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')
            {
                chars[len++] = ch;
            }
        }

        return len == 0 ? "gf-smoke-diag" : new string(chars, 0, len);
    }

    /// <summary>等待指定数量的处理帧。</summary>
    /// <param name="node">在树中的宿主节点。</param>
    /// <param name="count">非负帧数。</param>
    /// <param name="cancellationToken">每帧等待前检查的取消令牌。</param>
    /// <returns>指定帧数结束时完成的任务。</returns>
    /// <exception cref="ArgumentOutOfRangeException">帧数为负。</exception>
    /// <exception cref="ArgumentNullException">节点为空引用。</exception>
    /// <exception cref="OperationCanceledException">等待帧之前已请求取消。</exception>
    public static async Task WaitFramesAsync(Node node, int count, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        for (var i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await node.ToSignal(node.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    /// <summary>等待绘制，保存视口图像。仅适用于带渲染的隔离显示器。</summary>
    /// <param name="viewport">可渲染的原生视口。</param>
    /// <param name="path">文件系统 PNG 输出路径。</param>
    /// <param name="cancellationToken">取消等待绘制。</param>
    /// <returns>写入完成的任务。</returns>
    /// <exception cref="TimeoutException">十秒内未收到绘制信号。</exception>
    /// <exception cref="IOException">文件写入失败。</exception>
    /// <exception cref="ArgumentNullException">视口或路径为空引用。</exception>
    /// <exception cref="ArgumentException">路径为空白或无法解析。</exception>
    /// <exception cref="OperationCanceledException">等待绘制期间请求取消。</exception>
    public static async Task CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var frame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Drawn() => frame.TrySetResult();
        RenderingServer.FramePostDraw += Drawn;
        try
        {
            await frame.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(true);
            var full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            using var image = viewport.GetTexture().GetImage();
            var error = image.SavePng(full);
            if (error != Error.Ok)
            {
                throw new IOException($"PNG capture failed: {error}");
            }
        }
        finally
        {
            RenderingServer.FramePostDraw -= Drawn;
        }
    }

    /// <summary>以超时令牌执行验收并通过宿主记录异常和非零退出码。</summary>
    /// <param name="lifecycle">负责观察失败的宿主生命周期。</param>
    /// <param name="test">必须响应取消的验收操作。</param>
    /// <param name="timeout">等待上限，零表示立即请求取消，Timeout.InfiniteTimeSpan 表示无限等待。</param>
    /// <returns>宿主退出码，异常或超时为非零。</returns>
    /// <exception cref="ArgumentNullException">宿主生命周期或验收委托为空引用。</exception>
    /// <exception cref="ArgumentOutOfRangeException">超时时长超出 CancellationTokenSource 允许的范围。</exception>
    /// <remarks>在宿主线程调用。测试异常或超时由生命周期记录并转换为退出码。超时仅取消等待，操作须响应令牌并自行完成清理；本方法不关闭宿主。</remarks>
    /// <example>
    /// <code>
    /// var lifecycle = new GodotHostLifecycle();
    /// int exitCode = await GodotAcceptance.RunAsync(lifecycle, _ =&gt; Task.CompletedTask, TimeSpan.FromSeconds(10));
    /// </code>
    /// </example>
    public static async Task<int> RunAsync(Host.GodotHostLifecycle lifecycle,
        Func<CancellationToken, Task> test, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(test);
        using var deadline = new CancellationTokenSource(timeout);
        await lifecycle.ObserveAsync(() => test(deadline.Token).WaitAsync(deadline.Token)).ConfigureAwait(true);
        return lifecycle.ExitCode;
    }
}
