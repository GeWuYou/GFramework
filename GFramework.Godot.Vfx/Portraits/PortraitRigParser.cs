// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     纯托管分层立绘骨架 JSON 解析器：零反射读取并校验为 <see cref="PortraitRigSpec" />，不依赖 Godot 原生运行时。
/// </summary>
public static class PortraitRigParser
{
    /// <summary>
    ///     解析并校验分层立绘骨架 JSON 文本。
    /// </summary>
    /// <param name="json">立绘骨架 JSON 清单文本。</param>
    /// <returns>校验通过的 <see cref="PortraitRigSpec" /> 实例。</returns>
    /// <exception cref="ArgumentException">JSON 空白、版本非法、枚举值未知或必填字段缺失时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">画布尺寸、网格细分数或图层参数越界时抛出。</exception>
    /// <exception cref="JsonException">JSON 语法非法时抛出。</exception>
    public static PortraitRigSpec Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Portrait rig manifest root must be a JSON object.", nameof(json));
        }

        var schemaVersion = ReadOptionalInt(root, "schemaVersion", PortraitRigSpec.SupportedSchemaVersion, nameof(json));
        if (schemaVersion != PortraitRigSpec.SupportedSchemaVersion)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Unsupported portrait rig schemaVersion: {schemaVersion}."),
                nameof(json));
        }

        var layers = ParseLayers(root, nameof(json));
        var spec = new PortraitRigSpec
        {
            SchemaVersion = schemaVersion,
            CanvasWidth = ReadOptionalInt(root, "canvasWidth", 1024, nameof(json)),
            CanvasHeight = ReadOptionalInt(root, "canvasHeight", 1024, nameof(json)),
            LoopDurationSeconds = ReadOptionalDouble(root, "loopDurationSeconds", 4.0d, nameof(json)),
            GridCols = ReadOptionalInt(root, "gridCols", 12, nameof(json)),
            GridRows = ReadOptionalInt(root, "gridRows", 12, nameof(json)),
            Layers = layers,
        };

        spec.Validate(nameof(json));
        return spec;
    }

    private static List<PortraitLayerSpec> ParseLayers(JsonElement root, string paramName)
    {
        if (!root.TryGetProperty("layers", out var arrayProp) || arrayProp.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Portrait rig manifest requires a 'layers' array.", paramName);
        }

        var list = new List<PortraitLayerSpec>();
        foreach (var item in arrayProp.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("Each portrait layer entry must be a JSON object.", paramName);
            }

            list.Add(ParseLayer(item, paramName));
        }

        return list;
    }

    private static PortraitLayerSpec ParseLayer(JsonElement item, string paramName)
    {
        var texturePath = ReadOptionalString(item, "texturePath", paramName)
            ?? ReadOptionalString(item, "file", paramName);

        return new PortraitLayerSpec
        {
            Id = ReadRequiredString(item, "id", paramName),
            TexturePath = texturePath,
            Kind = ParseLayerKind(item, paramName),
            Role = ReadOptionalString(item, "role", paramName),
            Opacity = ReadOptionalFloat(item, "opacity", 1f, paramName),
            ZDepth = ReadOptionalFloat(item, "zDepth", 0f, paramName),
            Bounds = ParseBounds(item, paramName),
            Pin = ParsePin(item, paramName),
            Sway = ParseSway(item, paramName),
            Motion = ParseMotion(item, paramName),
            ParentPivot = ParseParentPivot(item, paramName),
            Blink = ParseBlink(item, paramName),
            ChestBounce = ParseChestBounce(item, paramName),
            Pulse = ParsePulse(item, paramName),
            Glint = ParseGlint(item, paramName),
        };
    }

    private static PortraitLayerKind ParseLayerKind(JsonElement item, string paramName)
    {
        var raw = ReadOptionalString(item, "kind", paramName);
        if (raw is null)
        {
            return PortraitLayerKind.Part;
        }

        if (string.Equals(raw, "background", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitLayerKind.Background;
        }

        if (string.Equals(raw, "part", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitLayerKind.Part;
        }

        if (string.Equals(raw, "blink", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitLayerKind.Blink;
        }

        if (string.Equals(raw, "glow", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitLayerKind.Glow;
        }

        throw new ArgumentException($"Unsupported portrait layer kind: '{raw}'.", paramName);
    }

    private static PortraitDeformMode ParseDeformMode(JsonElement swayElement, string paramName)
    {
        var raw = ReadOptionalString(swayElement, "mode", paramName);
        if (raw is null || string.Equals(raw, "rigid", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitDeformMode.Rigid;
        }

        if (string.Equals(raw, "linear", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitDeformMode.Linear;
        }

        if (string.Equals(raw, "strand_flow", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(raw, "strandFlow", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitDeformMode.StrandFlow;
        }

        if (string.Equals(raw, "spline_flow", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(raw, "splineFlow", StringComparison.OrdinalIgnoreCase))
        {
            return PortraitDeformMode.SplineFlow;
        }

        throw new ArgumentException($"Unsupported portrait sway mode: '{raw}'.", paramName);
    }

    private static PortraitBounds ParseBounds(JsonElement item, string paramName)
    {
        if (!item.TryGetProperty("bounds", out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return PortraitBounds.Full;
        }

        if (prop.ValueKind == JsonValueKind.Object)
        {
            return new PortraitBounds(
                ReadOptionalFloat(prop, "x0", 0f, paramName),
                ReadOptionalFloat(prop, "y0", 0f, paramName),
                ReadOptionalFloat(prop, "x1", 1f, paramName),
                ReadOptionalFloat(prop, "y1", 1f, paramName));
        }

        if (prop.ValueKind == JsonValueKind.Array && prop.GetArrayLength() == 4)
        {
            return new PortraitBounds(
                ReadArrayFloat(prop, 0, "bounds", paramName),
                ReadArrayFloat(prop, 1, "bounds", paramName),
                ReadArrayFloat(prop, 2, "bounds", paramName),
                ReadArrayFloat(prop, 3, "bounds", paramName));
        }

        throw new ArgumentException("Property 'bounds' must be an object {x0, y0, x1, y1} or a 4-number array.", paramName);
    }

    private static PortraitPinSpec? ParsePin(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "pin", paramName, out var obj))
        {
            return null;
        }

        return new PortraitPinSpec(
            ReadRequiredFloat(obj, "x0", paramName),
            ReadRequiredFloat(obj, "y0", paramName),
            ReadRequiredFloat(obj, "x1", paramName),
            ReadRequiredFloat(obj, "y1", paramName),
            ReadOptionalFloat(obj, "fixedRadius", 0.05f, paramName),
            ReadOptionalFloat(obj, "influenceRadius", 0.25f, paramName));
    }

    private static PortraitSwaySpec? ParseSway(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "sway", paramName, out var obj))
        {
            return null;
        }

        return new PortraitSwaySpec
        {
            Mode = ParseDeformMode(obj, paramName),
            Amplitude = ReadOptionalFloat(obj, "amplitude", 0f, paramName),
            WaveFreq = ReadOptionalFloat(obj, "waveFreq", 1f, paramName),
            PeriodMult = ReadOptionalInt(obj, "periodMult", 1, paramName),
            PhaseOffset = ReadOptionalFloat(obj, "phaseOffset", 0f, paramName),
            DirectionDeg = ReadOptionalFloat(obj, "directionDeg", 0f, paramName),
            Irregularity = ReadOptionalFloat(obj, "irregularity", 0f, paramName),
            StrandSpread = ReadOptionalFloat(obj, "strandSpread", 1f, paramName),
        };
    }

    private static PortraitMotionSpec? ParseMotion(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "motion", paramName, out var obj))
        {
            return null;
        }

        return new PortraitMotionSpec
        {
            PendulumDeg = ReadOptionalFloat(obj, "pendulumDeg", 0f, paramName),
            PeriodMult = ReadOptionalInt(obj, "periodMult", 1, paramName),
            PhaseOffset = ReadOptionalFloat(obj, "phaseOffset", 0f, paramName),
            FloatEnabled = ReadOptionalBool(obj, "floatEnabled", fallback: false, paramName),
        };
    }

    private static PortraitParentPivotSpec? ParseParentPivot(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "parentPivot", paramName, out var obj))
        {
            return null;
        }

        return new PortraitParentPivotSpec(
            ReadRequiredFloat(obj, "x", paramName),
            ReadRequiredFloat(obj, "y", paramName),
            ReadOptionalFloat(obj, "pendulumDeg", 0f, paramName),
            ReadOptionalInt(obj, "periodMult", 1, paramName),
            ReadOptionalFloat(obj, "phaseOffset", 0f, paramName));
    }

    private static PortraitBlinkSpec? ParseBlink(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "blink", paramName, out var obj))
        {
            return null;
        }

        var ellipses = new List<PortraitEyeEllipse>();
        if (obj.TryGetProperty("eyeEllipses", out var arrayProp) && arrayProp.ValueKind != JsonValueKind.Null)
        {
            if (arrayProp.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("Property 'blink.eyeEllipses' must be a JSON array.", paramName);
            }

            foreach (var ellipse in arrayProp.EnumerateArray())
            {
                if (ellipse.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException("Each entry in 'blink.eyeEllipses' must be a JSON object.", paramName);
                }

                ellipses.Add(new PortraitEyeEllipse(
                    ReadRequiredFloat(ellipse, "cx", paramName),
                    ReadRequiredFloat(ellipse, "cy", paramName),
                    ReadRequiredFloat(ellipse, "rx", paramName),
                    ReadRequiredFloat(ellipse, "ry", paramName)));
            }
        }

        return new PortraitBlinkSpec
        {
            HeadLayerId = ReadOptionalString(obj, "headLayerId", paramName),
            EyeEllipses = ellipses,
            BlinkDurationSec = ReadOptionalFloat(obj, "blinkDurationSec", 0.16f, paramName),
            BlinkPhase = ReadOptionalFloat(obj, "blinkPhase", 0.5f, paramName),
        };
    }

    private static PortraitChestBounceSpec? ParseChestBounce(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "chestBounce", paramName, out var obj))
        {
            return null;
        }

        return new PortraitChestBounceSpec
        {
            Cx = ReadOptionalFloat(obj, "cx", 0.5f, paramName),
            Cy = ReadOptionalFloat(obj, "cy", 0.5f, paramName),
            Rx = ReadOptionalFloat(obj, "rx", 0.08f, paramName),
            Ry = ReadOptionalFloat(obj, "ry", 0.06f, paramName),
            BreathLift = ReadOptionalFloat(obj, "breathLift", 0f, paramName),
            JiggleAmp = ReadOptionalFloat(obj, "jiggleAmp", 0f, paramName),
            BreathSwell = ReadOptionalFloat(obj, "breathSwell", 0f, paramName),
            PeriodMult = ReadOptionalInt(obj, "periodMult", 1, paramName),
        };
    }

    private static PortraitPulseSpec? ParsePulse(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "pulse", paramName, out var obj))
        {
            return null;
        }

        return new PortraitPulseSpec
        {
            MinOpacity = ReadOptionalFloat(obj, "minOpacity", 0.5f, paramName),
            MaxOpacity = ReadOptionalFloat(obj, "maxOpacity", 1f, paramName),
            PeriodMult = ReadOptionalInt(obj, "periodMult", 1, paramName),
            PhaseOffset = ReadOptionalFloat(obj, "phaseOffset", 0f, paramName),
        };
    }

    private static PortraitGlintSpec? ParseGlint(JsonElement item, string paramName)
    {
        if (!TryGetOptionalObject(item, "glint", paramName, out var obj))
        {
            return null;
        }

        var dirX = 0.75f;
        var dirY = 0.66f;
        if (obj.TryGetProperty("dir", out var dirProp) && dirProp.ValueKind != JsonValueKind.Null)
        {
            if (dirProp.ValueKind != JsonValueKind.Array || dirProp.GetArrayLength() != 2)
            {
                throw new ArgumentException("Property 'glint.dir' must be a 2-number array.", paramName);
            }

            dirX = ReadArrayFloat(dirProp, 0, "glint.dir", paramName);
            dirY = ReadArrayFloat(dirProp, 1, "glint.dir", paramName);
        }

        dirX = ReadOptionalFloat(obj, "dirX", dirX, paramName);
        dirY = ReadOptionalFloat(obj, "dirY", dirY, paramName);

        return new PortraitGlintSpec
        {
            Strength = ReadOptionalFloat(obj, "strength", 0.6f, paramName),
            DarkBoost = ReadOptionalFloat(obj, "darkBoost", 0.25f, paramName),
            DirX = dirX,
            DirY = dirY,
            SweepStart = ReadOptionalFloat(obj, "sweepStart", -0.25f, paramName),
            SweepSpan = ReadOptionalFloat(obj, "sweepSpan", 1.5f, paramName),
            PeriodMult = ReadOptionalInt(obj, "periodMult", 1, paramName),
            PhaseOffset = ReadOptionalFloat(obj, "phaseOffset", 0f, paramName),
        };
    }

    private static bool TryGetOptionalObject(JsonElement element, string name, string paramName, out JsonElement value)
    {
        if (!element.TryGetProperty(name, out value) || value.ValueKind == JsonValueKind.Null)
        {
            value = default;
            return false;
        }

        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException($"Property '{name}' must be a JSON object.", paramName);
        }

        return true;
    }

    private static string ReadRequiredString(JsonElement element, string name, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException($"Missing required string property '{name}'.", paramName);
        }

        var value = prop.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Property '{name}' cannot be null or whitespace.", paramName);
        }

        return value;
    }

    private static string? ReadOptionalString(JsonElement element, string name, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException($"Optional string property '{name}' must be a string.", paramName);
        }

        return prop.GetString();
    }

    private static int ReadOptionalInt(JsonElement element, string name, int fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return fallback;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt32(out var value))
        {
            throw new ArgumentException($"Integer property '{name}' must be a valid 32-bit integer.", paramName);
        }

        return value;
    }

    private static float ReadRequiredFloat(JsonElement element, string name, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) ||
            prop.ValueKind != JsonValueKind.Number ||
            !prop.TryGetSingle(out var value) ||
            !float.IsFinite(value))
        {
            throw new ArgumentException($"Missing required finite numeric property '{name}'.", paramName);
        }

        return value;
    }

    private static float ReadOptionalFloat(JsonElement element, string name, float fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return fallback;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetSingle(out var value) || !float.IsFinite(value))
        {
            throw new ArgumentException($"Optional numeric property '{name}' must be a finite number.", paramName);
        }

        return value;
    }

    private static double ReadOptionalDouble(JsonElement element, string name, double fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return fallback;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetDouble(out var value) || !double.IsFinite(value))
        {
            throw new ArgumentException($"Optional numeric property '{name}' must be a finite number.", paramName);
        }

        return value;
    }

    private static bool ReadOptionalBool(JsonElement element, string name, bool fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return fallback;
        }

        if (prop.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            throw new ArgumentException($"Optional boolean property '{name}' must be a boolean.", paramName);
        }

        return prop.GetBoolean();
    }

    private static float ReadArrayFloat(JsonElement array, int index, string propertyName, string paramName)
    {
        var item = array[index];
        if (item.ValueKind != JsonValueKind.Number || !item.TryGetSingle(out var value) || !float.IsFinite(value))
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Element {index} of '{propertyName}' must be a finite number."),
                paramName);
        }

        return value;
    }
}
