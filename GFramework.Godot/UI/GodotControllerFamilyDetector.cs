// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

#pragma warning disable CS0618 // Legacy GodotControllerFamily compatibility helper; scheduled for removal in v6.0.0.
/// <summary>
///     根据 Godot <c>Input.GetJoyName</c> 与 <c>Input.GetJoyGuid</c> 返回的设备信息识别控制器家族。
/// </summary>
public static class GodotControllerFamilyDetector
{
    /// <summary>
    ///     根据手柄名称与可选 GUID 推断所属的 <see cref="GodotControllerFamily" />。
    /// </summary>
    /// <param name="joyName">手柄展示名称（例如 <c>"DualSense Wireless Controller"</c>）。</param>
    /// <param name="joyGuid">可选的 SDL/Godot 手柄 GUID 字符串。</param>
    /// <returns>识别到的控制器家族；无法匹配时返回 <see cref="GodotControllerFamily.GenericGamepad" />。</returns>
    public static GodotControllerFamily DetectFromJoyName(string? joyName, string? joyGuid = null)
    {
        var name = joyName?.Trim() ?? string.Empty;
        var guid = joyGuid?.Trim() ?? string.Empty;
        if (name.Length == 0 && guid.Length == 0)
        {
            return GodotControllerFamily.GenericGamepad;
        }

        if (ContainsAny(name, "steam deck", "steamdeck", "steam virtual gamepad", "neptune"))
        {
            return GodotControllerFamily.SteamDeck;
        }

        // 显式品牌词缀优先于通用蓝牙名称（例如 "Xbox Wireless Controller"、"Nintendo Switch Wireless Controller"）。
        if (ContainsAny(name, "playstation", "dualshock", "dualsense", "ps3", "ps4", "ps5", "sony"))
        {
            return GodotControllerFamily.PlayStation;
        }

        if (ContainsAny(name, "nintendo", "switch", "joy-con", "joycon", "pro controller", "wii"))
        {
            return GodotControllerFamily.Nintendo;
        }

        if (ContainsAny(name, "xbox", "xinput", "x-box", "microsoft", "x360", "xone"))
        {
            return GodotControllerFamily.Xbox;
        }

        var guidFamily = DetectFromGuid(guid);
        if (guidFamily != GodotControllerFamily.GenericGamepad)
        {
            return guidFamily;
        }

        // 无品牌前缀且无已知厂商 VID 时，裸 "Wireless Controller" 常见于蓝牙模式下的 Sony DualShock / DualSense。
        if (name.Length > 0 && ContainsAny(name, "wireless controller"))
        {
            return GodotControllerFamily.PlayStation;
        }

        return GodotControllerFamily.GenericGamepad;
    }

    private static GodotControllerFamily DetectFromGuid(string guid)
    {
        // Standard SDL GUID layout encodes bus+CRC in hex chars 0..7 and little-endian USB VID in chars 8..11.
        if (guid.Length < 12)
        {
            return GodotControllerFamily.GenericGamepad;
        }

        var vid = guid.AsSpan(8, 4);

        // Valve USB VID 0x28DE (little-endian "de28" in SDL GUID)
        if (vid.Equals("de28".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return GodotControllerFamily.SteamDeck;
        }

        // Sony USB VID 0x054C ("4c05")
        if (vid.Equals("4c05".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return GodotControllerFamily.PlayStation;
        }

        // Nintendo USB VID 0x057E ("7e05")
        if (vid.Equals("7e05".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return GodotControllerFamily.Nintendo;
        }

        // Microsoft USB VID 0x045E ("5e04")
        if (vid.Equals("5e04".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return GodotControllerFamily.Xbox;
        }

        return GodotControllerFamily.GenericGamepad;
    }

    private static bool ContainsAny(string source, params string[] tokens)
    {
        foreach (var token in tokens)
        {
            if (source.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
#pragma warning restore CS0618
