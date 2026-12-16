// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Godot.Vfx.Preview;

/// <summary>
///     纯托管确定性 A/B 参数快照存储：用于在视觉调参工作台中登记默认值、切换 A/B 对比槽位并导出与默认值的差异行。
/// </summary>
public sealed class VisualWorkbenchSnapshots
{
    /// <summary>
    ///     默认参数槽位标签。
    /// </summary>
    public const string DefaultSlotLabel = "Default";

    /// <summary>
    ///     A 对比槽位标签。
    /// </summary>
    public const string SlotALabel = "A";

    /// <summary>
    ///     B 对比槽位标签。
    /// </summary>
    public const string SlotBLabel = "B";

    /// <summary>
    ///     自定义编辑状态标签。
    /// </summary>
    public const string CustomSlotLabel = "Custom";

    private const double DiffEpsilon = 1e-6d;

    private readonly Dictionary<string, double> _defaults = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _current = new(StringComparer.Ordinal);
    private Dictionary<string, double>? _slotA;
    private Dictionary<string, double>? _slotB;

    /// <summary>
    ///     获取是否已保存 A 槽位快照。
    /// </summary>
    public bool HasSlotA => _slotA is not null;

    /// <summary>
    ///     获取是否已保存 B 槽位快照。
    /// </summary>
    public bool HasSlotB => _slotB is not null;

    /// <summary>
    ///     获取当前生效槽位标签（<c>"Default"</c>、<c>"A"</c>、<c>"B"</c> 或 <c>"Custom"</c>）。
    /// </summary>
    public string ActiveSlot { get; private set; } = DefaultSlotLabel;

    /// <summary>
    ///     登记参数默认值；若该参数尚无当前值或当前仍处于默认槽位，则同步更新当前值。
    /// </summary>
    /// <param name="key">非空参数键。</param>
    /// <param name="value">有限浮点默认值。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅含空白字符时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value" /> 为非有限值时抛出。</exception>
    public void RegisterDefault(string key, double value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ValidateFinite(value, nameof(value));

        _defaults[key] = value;
        if (!_current.ContainsKey(key) || string.Equals(ActiveSlot, DefaultSlotLabel, StringComparison.Ordinal))
        {
            _current[key] = value;
        }
    }

    /// <summary>
    ///     更新指定参数的当前值并将活跃槽位标记为 <c>"Custom"</c>。
    /// </summary>
    /// <param name="key">非空参数键。</param>
    /// <param name="value">有限浮点参数值。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅含空白字符时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value" /> 为非有限值时抛出。</exception>
    public void SetValue(string key, double value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ValidateFinite(value, nameof(value));

        _current[key] = value;
        ActiveSlot = CustomSlotLabel;
    }

    /// <summary>
    ///     尝试读取指定参数的当前值。
    /// </summary>
    /// <param name="key">参数键。</param>
    /// <param name="value">命中时输出对应参数值，否则为 <c>0d</c>。</param>
    /// <returns>若参数存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool TryGetValue(string key, out double value)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            value = 0d;
            return false;
        }

        return _current.TryGetValue(key, out value);
    }

    /// <summary>
    ///     读取指定参数的当前值。
    /// </summary>
    /// <param name="key">非空参数键。</param>
    /// <returns>该参数当前的数值。</returns>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅含空白字符时抛出。</exception>
    /// <exception cref="KeyNotFoundException">参数未登记或未设置当前值时抛出。</exception>
    public double GetValue(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (_current.TryGetValue(key, out var value))
        {
            return value;
        }

        throw new KeyNotFoundException($"Parameter key '{key}' does not exist in the snapshot store.");
    }

    /// <summary>
    ///     将当前全部参数快照保存至 A 槽位，并激活 <c>"A"</c>。
    /// </summary>
    public void SaveSlotA()
    {
        _slotA = new Dictionary<string, double>(_current, StringComparer.Ordinal);
        ActiveSlot = SlotALabel;
    }

    /// <summary>
    ///     将当前全部参数快照保存至 B 槽位，并激活 <c>"B"</c>。
    /// </summary>
    public void SaveSlotB()
    {
        _slotB = new Dictionary<string, double>(_current, StringComparer.Ordinal);
        ActiveSlot = SlotBLabel;
    }

    /// <summary>
    ///     将 A 槽位快照恢复为当前参数。
    /// </summary>
    /// <returns>若 A 槽位已保存并成功应用则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool ApplySlotA()
    {
        if (_slotA is null)
        {
            return false;
        }

        RestoreSnapshot(_slotA, SlotALabel);
        return true;
    }

    /// <summary>
    ///     将 B 槽位快照恢复为当前参数。
    /// </summary>
    /// <returns>若 B 槽位已保存并成功应用则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool ApplySlotB()
    {
        if (_slotB is null)
        {
            return false;
        }

        RestoreSnapshot(_slotB, SlotBLabel);
        return true;
    }

    /// <summary>
    ///     在已保存的 A/B 槽位间切换并返回切换后生效的槽位标签（<c>"A"</c> 或 <c>"B"</c>）。
    /// </summary>
    /// <returns>切换后生效的槽位标签（<c>"A"</c> 或 <c>"B"</c>）。</returns>
    /// <exception cref="InvalidOperationException">A 与 B 槽位均尚未保存时抛出。</exception>
    public string ToggleAB()
    {
        if (string.Equals(ActiveSlot, SlotALabel, StringComparison.Ordinal) && _slotB is not null)
        {
            RestoreSnapshot(_slotB, SlotBLabel);
            return SlotBLabel;
        }

        if (_slotA is not null)
        {
            RestoreSnapshot(_slotA, SlotALabel);
            return SlotALabel;
        }

        if (_slotB is not null)
        {
            RestoreSnapshot(_slotB, SlotBLabel);
            return SlotBLabel;
        }

        throw new InvalidOperationException("Cannot toggle A/B slots before at least one slot has been saved.");
    }

    /// <summary>
    ///     将当前参数重置为所有已登记的默认值，并将活跃槽位设为 <c>"Default"</c>（保留已保存的 A/B 快照）。
    /// </summary>
    public void ResetToDefaults()
    {
        _current.Clear();
        foreach (var pair in _defaults)
        {
            _current[pair.Key] = pair.Value;
        }

        ActiveSlot = DefaultSlotLabel;
    }

    /// <summary>
    ///     导出所有当前值相对已登记默认值偏差超过 <c>1e-6</c>（以及无默认值的自定义键）的参数行，
    ///     按序数排序并以 <see cref="CultureInfo.InvariantCulture" /> 格式化为单行 <c>key = value</c>（转义键中的回车与换行符，保留字面反斜杠）。
    /// </summary>
    /// <returns>按序数排序的差异参数行只读列表。</returns>
    public IReadOnlyList<string> ExportDiffLines()
    {
        var changedKeys = new List<string>();
        foreach (var pair in _current)
        {
            if (!_defaults.TryGetValue(pair.Key, out var defaultValue)
                || Math.Abs(pair.Value - defaultValue) > DiffEpsilon)
            {
                changedKeys.Add(pair.Key);
            }
        }

        changedKeys.Sort(StringComparer.Ordinal);
        var lines = new List<string>(changedKeys.Count);
        foreach (var key in changedKeys)
        {
            var sanitizedKey = key
                .Replace("\r", "\\r", StringComparison.Ordinal)
                .Replace("\n", "\\n", StringComparison.Ordinal);
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{sanitizedKey} = {_current[key]}"));
        }

        return lines;
    }

    private void RestoreSnapshot(Dictionary<string, double> snapshot, string slotLabel)
    {
        _current.Clear();
        foreach (var pair in _defaults)
        {
            _current[pair.Key] = pair.Value;
        }

        foreach (var pair in snapshot)
        {
            _current[pair.Key] = pair.Value;
        }

        ActiveSlot = slotLabel;
    }

    private static void ValidateFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Parameter value must be finite.");
        }
    }
}
