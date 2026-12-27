// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     非破坏性 Steam <c>steam_display</c> Rich Presence 管理助手：
///     在更新本地化展示令牌与替换参数时仅清理自身先前写入的过期键，绝不覆盖或清空大厅 <c>connect</c>、<c>status</c> 或其他外部键。
/// </summary>
/// <remarks>
///     使用目标 Steam 平台实例初始化非破坏性 Rich Presence 助手。
/// </remarks>
/// <param name="platform">目标 Steam 平台实例。</param>
/// <exception cref="ArgumentNullException"><paramref name="platform" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class SteamRichPresenceHelper(ISteamPlatform platform)
{
    /// <summary>Steam 本地化 Rich Presence 展示令牌键名。</summary>
    public const string DisplayKey = "steam_display";

    /// <summary>由大厅会话管理的保留连接键名，本助手永不覆写或清空该键。</summary>
    public const string ConnectKey = "connect";

    private readonly ISteamPlatform _platform = platform ?? throw new ArgumentNullException(nameof(platform));
    private readonly HashSet<string> _managedTokenKeys = new(StringComparer.Ordinal);

    /// <summary>获取当前由本助手设置的 <c>steam_display</c> 令牌；已清空时为 <see langword="null" />。</summary>
    public string? CurrentDisplayToken
    {
        get;
        private set;
    }

    /// <summary>获取当前由本助手托管的附加替换令牌键集合。</summary>
    public IReadOnlyCollection<string> ManagedTokenKeys => _managedTokenKeys;

    /// <summary>
    ///     非破坏性地更新 <c>steam_display</c> 与对应替换令牌字典：
    ///     先清理不再存在于新集合中的历史托管令牌，再写入新令牌与 <c>steam_display</c>，同时保留 <c>connect</c> 及其他外部键。
    /// </summary>
    /// <param name="displayToken">本地化展示令牌（例如 <c>"#Status_InMatch"</c>）。</param>
    /// <param name="tokens">可选的模板替换键值对字典（不得包含保留键 <c>connect</c> 或 <c>steam_display</c>）。</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="displayToken" /> 为空或 <paramref name="tokens" /> 包含保留键时抛出。
    /// </exception>
    public void SetDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayToken);
        var normalizedTokens = ValidateTokens(tokens);

        var staleKeys = _managedTokenKeys
            .Where(key => !normalizedTokens.ContainsKey(key))
            .ToArray();
        if (staleKeys.Length > 0)
        {
            _platform.ClearRichPresenceKeys(staleKeys);
            foreach (var staleKey in staleKeys)
            {
                _managedTokenKeys.Remove(staleKey);
            }
        }

        foreach (var (key, value) in normalizedTokens)
        {
            _platform.SetRichPresenceKey(key, value);
            _managedTokenKeys.Add(key);
        }

        var trimmedToken = displayToken.Trim();
        _platform.SetRichPresenceKey(DisplayKey, trimmedToken);
        CurrentDisplayToken = trimmedToken;
    }

    /// <summary>
    ///     非破坏性地新增、更新或删除单个托管替换令牌键。
    /// </summary>
    /// <param name="key">替换令牌键名（不得为保留键 <c>connect</c> 或 <c>steam_display</c>）。</param>
    /// <param name="value">新值；为 <see langword="null" /> 或空字符串时仅移除该单个键。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或为保留键时抛出。</exception>
    public void SetToken(string key, string? value)
    {
        var normalizedKey = ValidateTokenKey(key);
        if (string.IsNullOrEmpty(value))
        {
            _platform.SetRichPresenceKey(normalizedKey, value: null);
            _managedTokenKeys.Remove(normalizedKey);
            return;
        }

        _platform.SetRichPresenceKey(normalizedKey, value);
        _managedTokenKeys.Add(normalizedKey);
    }

    /// <summary>
    ///     仅清理 <c>steam_display</c> 与本助手写入的全部托管令牌键，保留 <c>connect</c>、<c>status</c> 及外部键不受影响。
    /// </summary>
    public void ClearDisplay()
    {
        var keysToClear = new List<string>(_managedTokenKeys.Count + 1);
        keysToClear.AddRange(_managedTokenKeys);
        keysToClear.Add(DisplayKey);
        _platform.ClearRichPresenceKeys(keysToClear);
        _managedTokenKeys.Clear();
        CurrentDisplayToken = null;
    }

    private static Dictionary<string, string> ValidateTokens(IReadOnlyDictionary<string, string>? tokens)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (tokens is null)
        {
            return result;
        }

        foreach (var (key, value) in tokens)
        {
            var normalizedKey = ValidateTokenKey(key);
            result[normalizedKey] = value ?? string.Empty;
        }

        return result;
    }

    private static string ValidateTokenKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var trimmed = key.Trim();
        if (string.Equals(trimmed, ConnectKey, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trimmed, DisplayKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Rich Presence key '{trimmed}' is reserved and cannot be managed as a display token.",
                nameof(key));
        }

        return trimmed;
    }
}
