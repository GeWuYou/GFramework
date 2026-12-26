// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     动作键帽标签缓存：订阅 <see cref="IInputBindingStore.BindingsChanged" /> 并在热路径以 <c>O(1)</c> 返回格式化后的主按键提示文本，
///     避免每帧重复解析绑定编码与拼接字符串。
/// </summary>
/// <remarks>
///     <b>线程安全约定</b>：本类型非线程安全，读取、手动失效（<see cref="Invalidate" />）、<see cref="IInputBindingStore.BindingsChanged" /> 回调
///     以及 <see cref="Dispose" /> 均须在 Godot 主线程或由调用方通过外部锁串行执行。
///     调用 <see cref="Dispose" /> 后继续调用 <see cref="GetPrimaryLabel" /> 将抛出 <see cref="ObjectDisposedException" />。
/// </remarks>
public sealed class GodotInputActionLabelCache : IDisposable
{
    private readonly IInputBindingStore _store;
    private readonly Func<InputBindingDescriptor, string> _formatter;
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    private bool _disposed;

    /// <summary>使用输入绑定存储与可选格式化委托初始化动作标签缓存。</summary>
    /// <param name="store">输入绑定存储。</param>
    /// <param name="formatter">可选绑定描述符格式化委托；为空时自动解析键盘逻辑/物理键与修饰键组合。</param>
    public GodotInputActionLabelCache(
        IInputBindingStore store,
        Func<InputBindingDescriptor, string>? formatter = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _formatter = formatter ?? DefaultFormatBinding;
        _store.BindingsChanged += OnBindingsChanged;
    }

    /// <summary>当底层绑定变更导致缓存失效清空时触发。</summary>
    public event EventHandler? Invalidated;

    /// <summary>获取当前缓存的动作键帽数量。</summary>
    public int CachedCount => _cache.Count;

    /// <summary>获取指定动作主绑定的格式化键帽标签；未绑定时返回 <paramref name="unboundFallback" />。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="unboundFallback">动作无主绑定时的回退文本。</param>
    /// <returns>格式化键帽标签。</returns>
    public string GetPrimaryLabel(string actionName, string unboundFallback = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        if (_cache.TryGetValue(actionName, out var cached))
        {
            return cached.Length > 0 ? cached : unboundFallback;
        }

        var bindings = _store.GetBindings(actionName).Bindings;
        var binding = bindings.Count > 0 ? bindings[0] : null;
        var formatted = binding is null ? string.Empty : (_formatter(binding) ?? string.Empty);
        _cache[actionName] = formatted;
        return formatted.Length > 0 ? formatted : unboundFallback;
    }

    /// <summary>手动清空缓存并广播 <see cref="Invalidated" /> 事件。</summary>
    public void Invalidate()
    {
        _cache.Clear();
        Invalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _store.BindingsChanged -= OnBindingsChanged;
        _cache.Clear();
    }

    private void OnBindingsChanged(object? sender, EventArgs e) => Invalidate();

    private static string DefaultFormatBinding(InputBindingDescriptor binding)
    {
        if (binding.BindingKind == InputBindingKind.Key)
        {
            try
            {
                var parsed = GodotKeyboardBinding.Parse(binding.Code);
                return GodotKeyFormatting.FormatKeyCombo(parsed.Code, parsed.Modifiers, binding.DisplayName, static k => k.ToString());
            }
            catch (ArgumentException)
            {
                // 非 GodotKeyboardBinding 编码格式时回退到 DisplayName。
            }
        }

        return string.IsNullOrWhiteSpace(binding.DisplayName) ? binding.Code : binding.DisplayName;
    }
}
