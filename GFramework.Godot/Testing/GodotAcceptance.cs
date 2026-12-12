// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;
using GFramework.Godot.Audio;
using GFramework.Godot.Storage;
using System.IO;

namespace GFramework.Godot.Testing;

/// <summary>显式选择隔离验收环境，宿主保留场景断言与成功标记。</summary>
public sealed class GodotAcceptance
{
    private readonly string[] _arguments;

    /// <summary>读取用户参数，附加触发器用于特定工程的测试模式。</summary>
    public GodotAcceptance(string[] arguments, params string[] additionalFlags)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        _arguments = (string[])arguments.Clone();
        IsIsolated = Has("--smoke") || Has("--capture") || Has("--capture-dir") || additionalFlags.Any(Has);
    }

    /// <summary>是否启用内存存档与静音。</summary>
    public bool IsIsolated { get; }

    /// <summary>是否提供指定参数。</summary>
    public bool Has(string flag) => Array.IndexOf(_arguments, flag) >= 0;

    /// <summary>读取紧邻参数的值，缺少值返回空。</summary>
    public string? Value(string flag)
    {
        var index = Array.IndexOf(_arguments, flag) + 1;
        return index > 0 && index < _arguments.Length && !_arguments[index].StartsWith("--", StringComparison.Ordinal)
            ? _arguments[index] : null;
    }

    /// <summary>创建当前模式的存储，调用者负责回收。</summary>
    public IStorage CreateStorage() => IsIsolated ? new InMemoryStorage() : new GodotFileStorage();

    /// <summary>在音频节点挂载前配置静音。</summary>
    public void ConfigureAudio(GodotAudioService audio) => audio.IsPlaybackSuppressed = IsIsolated;

    /// <summary>等待指定数量的处理帧。</summary>
    public static async Task WaitFramesAsync(Node node, int count, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        for (var i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await node.ToSignal(node.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    /// <summary>等待绘制，保存视口图像。仅适用于带渲染的隔离显示器。</summary>
    public static async Task CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken = default)
    {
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
    public static async Task<int> RunAsync(Host.GodotHostLifecycle lifecycle,
        Func<CancellationToken, Task> test, TimeSpan timeout)
    {
        using var deadline = new CancellationTokenSource(timeout);
        await lifecycle.ObserveAsync(() => test(deadline.Token).WaitAsync(deadline.Token)).ConfigureAwait(true);
        return lifecycle.ExitCode;
    }
}
