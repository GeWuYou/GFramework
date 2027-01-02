// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Input;

/// <summary>
///     Describes the fields Godot uses to match a configured keyboard action.
/// </summary>
/// <param name="Code">The key value in the selected Godot matching mode.</param>
/// <param name="Mode">The event field Godot matches.</param>
/// <param name="Modifiers">The required modifiers, preserving platform-neutral Cmd or Ctrl.</param>
/// <param name="Location">The optional left or right location of a physical key.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct GodotKeyboardBinding(
    Key Code,
    GodotKeyboardBinding.MatchMode Mode,
    KeyModifierMask Modifiers = (KeyModifierMask)0,
    KeyLocation Location = KeyLocation.Unspecified)
{
    private const KeyModifierMask NoModifiers = (KeyModifierMask)0;
    private const string Prefix = "key";
    private const KeyModifierMask SupportedModifiers = KeyModifierMask.MaskShift | KeyModifierMask.MaskAlt |
                                                       KeyModifierMask.MaskCtrl | KeyModifierMask.MaskMeta |
                                                       KeyModifierMask.MaskCmdOrCtrl;

    /// <summary>
    ///     Identifies the key field used to match a native keyboard event.
    /// </summary>
    public enum MatchMode
    {
        /// <summary>Matches the layout-dependent keycode.</summary>
        Logical,

        /// <summary>Matches the key's physical position and optional location.</summary>
        Physical,

        /// <summary>Matches the label produced by the active keyboard layout.</summary>
        Label,
    }

    /// <summary>
    ///     Captures the configured key, following Godot's keycode, physical keycode, then label priority.
    /// </summary>
    /// <param name="keyEvent">The native keyboard binding in the action map.</param>
    /// <param name="binding">The matchable fields, when the event declares a key.</param>
    /// <returns>Whether the event declares a key Godot can match as an action.</returns>
    public static bool TryRead(InputEventKey keyEvent, out GodotKeyboardBinding binding)
    {
        var modifiers = keyEvent.GetModifiersMask();
        if (keyEvent.CommandOrControlAutoremap)
        {
            modifiers &= ~(KeyModifierMask.MaskCtrl | KeyModifierMask.MaskMeta);
            modifiers |= KeyModifierMask.MaskCmdOrCtrl;
        }

        if (keyEvent.Keycode != Key.None)
        {
            binding = new GodotKeyboardBinding(keyEvent.Keycode, MatchMode.Logical, modifiers);
        }
        else if (keyEvent.PhysicalKeycode != Key.None)
        {
            binding = new GodotKeyboardBinding(keyEvent.PhysicalKeycode, MatchMode.Physical, modifiers,
                keyEvent.Location);
        }
        else if (keyEvent.KeyLabel != Key.None)
        {
            binding = new GodotKeyboardBinding(keyEvent.KeyLabel, MatchMode.Label, modifiers);
        }
        else
        {
            binding = default;
            return false;
        }

        return true;
    }

    /// <summary>
    ///     Serializes the match identity for storage and exact binding-conflict detection.
    /// </summary>
    /// <returns>A layout-independent identifier in the Godot adapter's snapshot format.</returns>
    public string ToCode()
    {
        // The old writer set both key fields. Godot gives its logical keycode priority.
        if (Mode == MatchMode.Logical && Modifiers == NoModifiers)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{Prefix}:{(int)Code}");
        }

        return string.Create(CultureInfo.InvariantCulture,
            $"{Prefix}:{(int)Code}:{(int)Mode}:{(int)Modifiers}:{(int)Location}");
    }

    /// <summary>
    ///     Reads the current match identity or a legacy unmodified logical keycode.
    /// </summary>
    /// <param name="code">A keyboard code from a binding descriptor.</param>
    /// <returns>The fields needed to reconstruct the native binding.</returns>
    /// <exception cref="ArgumentException">The code does not describe a supported keyboard binding.</exception>
    public static GodotKeyboardBinding Parse(string code)
    {
        if (TryParse(code, out var binding))
        {
            return binding;
        }

        throw new ArgumentException($"Binding code '{code}' is not a valid Godot keyboard code.", nameof(code));
    }

    /// <summary>
    ///     尝试无异常解析键盘绑定编码（兼容旧版未修饰逻辑键码与完整五段编码）。
    /// </summary>
    /// <param name="code">绑定描述符中的键盘编码字符串。</param>
    /// <param name="binding">解析成功时输出键盘匹配结构，否则为默认值。</param>
    /// <returns>编码有效返回 <see langword="true" />。</returns>
    public static bool TryParse(string? code, out GodotKeyboardBinding binding)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            binding = default;
            return false;
        }

        var parts = code.Split(':', StringSplitOptions.TrimEntries);
        if (parts.Length >= 2 && string.Equals(parts[0], Prefix, StringComparison.Ordinal) &&
            TryParseNumber(parts[1], out var value))
        {
            if (parts.Length == 2)
            {
                binding = new GodotKeyboardBinding((Key)value, MatchMode.Logical);
                return true;
            }

            if (parts.Length == 5 &&
                TryParseNumber(parts[2], out var mode) &&
                TryParseNumber(parts[3], out var modifiers) &&
                TryParseNumber(parts[4], out var location) &&
                IsValidCombination((MatchMode)mode, (KeyModifierMask)modifiers, (KeyLocation)location))
            {
                binding = new GodotKeyboardBinding((Key)value, (MatchMode)mode, (KeyModifierMask)modifiers,
                    (KeyLocation)location);
                return true;
            }
        }

        binding = default;
        return false;
    }

    /// <summary>
    ///     构造保留相同键值与修饰符的纯物理键匹配兜底绑定（不限定左右键位置），
    ///     用于在 CJK IME 激活导致 <c>Keycode == Key.None</c> 时维持快捷键命中。
    /// </summary>
    /// <returns>物理键模式的伴生绑定。</returns>
    public GodotKeyboardBinding CreatePhysicalFallback() =>
        new(Code, MatchMode.Physical, Modifiers, KeyLocation.Unspecified);

    /// <summary>
    ///     Builds a native action mapping with only the selected matching field populated.
    /// </summary>
    /// <returns>A Godot input event ready to add to an action.</returns>
    public InputEventKey CreateEvent()
    {
        var keyEvent = new InputEventKey
        {
            Keycode = Mode == MatchMode.Logical ? Code : Key.None,
            PhysicalKeycode = Mode == MatchMode.Physical ? Code : Key.None,
            KeyLabel = Mode == MatchMode.Label ? Code : Key.None,
            Location = Location,
            ShiftPressed = Modifiers.HasFlag(KeyModifierMask.MaskShift),
            AltPressed = Modifiers.HasFlag(KeyModifierMask.MaskAlt),
        };

        // Godot resolves Ctrl/Meta itself when autoremap is active and rejects direct setters in that mode.
        if (Modifiers.HasFlag(KeyModifierMask.MaskCmdOrCtrl))
        {
            keyEvent.CommandOrControlAutoremap = true;
        }
        else
        {
            keyEvent.CtrlPressed = Modifiers.HasFlag(KeyModifierMask.MaskCtrl);
            keyEvent.MetaPressed = Modifiers.HasFlag(KeyModifierMask.MaskMeta);
        }

        return keyEvent;
    }

    private static bool IsValidCombination(MatchMode mode, KeyModifierMask modifiers, KeyLocation location)
    {
        return Enum.IsDefined(mode)
               && Enum.IsDefined(location)
               && (mode == MatchMode.Physical || location == KeyLocation.Unspecified)
               && (modifiers & ~SupportedModifiers) == NoModifiers
               && (!modifiers.HasFlag(KeyModifierMask.MaskCmdOrCtrl) ||
                   (modifiers & (KeyModifierMask.MaskCtrl | KeyModifierMask.MaskMeta)) == NoModifiers);
    }

    private static bool TryParseNumber(string value, out int number)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }
}
