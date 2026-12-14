// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace GFramework.Godot.Vfx.Sprites;

/// <summary>
///     纯托管精灵图集清单解析器：将符合 schema v1 的 JSON 文本解析并校验为 <see cref="SpriteSheetSpec" />，不依赖 Godot 原生运行时。
/// </summary>
public static class SpriteSheetManifestParser
{
    /// <summary>
    ///     解析并校验精灵图集 JSON 清单文本。
    /// </summary>
    /// <param name="json">清单 JSON 文本。</param>
    /// <returns>校验通过的 <see cref="SpriteSheetSpec" /> 实例。</returns>
    /// <exception cref="ArgumentException">JSON 空白、版本非法或必填字段缺失时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">数值字段越界时抛出。</exception>
    /// <exception cref="JsonException">JSON 语法非法时抛出。</exception>
    public static SpriteSheetSpec Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Sprite sheet manifest root must be a JSON object.", nameof(json));
        }

        var schemaVersion = ReadRequiredInt(root, "schemaVersion", nameof(json));
        if (schemaVersion != SpriteSheetSpec.SupportedSchemaVersion)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Unsupported sprite sheet schemaVersion: {schemaVersion}."),
                nameof(json));
        }

        var animations = ParseAnimations(root, nameof(json));
        var spec = new SpriteSheetSpec
        {
            SchemaVersion = schemaVersion,
            TexturePath = ReadRequiredString(root, "texturePath", nameof(json)),
            FrameWidth = ReadRequiredInt(root, "frameWidth", nameof(json)),
            FrameHeight = ReadRequiredInt(root, "frameHeight", nameof(json)),
            Columns = ReadRequiredInt(root, "columns", nameof(json)),
            Rows = ReadRequiredInt(root, "rows", nameof(json)),
            PivotX = ReadOptionalFloat(root, "pivotX", 0.5f, nameof(json)),
            PivotY = ReadOptionalFloat(root, "pivotY", 0.5f, nameof(json)),
            Animations = animations,
        };

        spec.Validate(nameof(json));
        return spec;
    }

    private static List<SpriteSheetAnimationSpec> ParseAnimations(JsonElement root, string paramName)
    {
        if (!root.TryGetProperty("animations", out var arrayProp) || arrayProp.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Sprite sheet manifest requires an 'animations' array.", paramName);
        }

        var list = new List<SpriteSheetAnimationSpec>();
        foreach (var item in arrayProp.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("Each sprite sheet animation entry must be a JSON object.", paramName);
            }

            list.Add(new SpriteSheetAnimationSpec
            {
                Name = ReadRequiredString(item, "name", paramName),
                Row = ReadOptionalInt(item, "row", 0, paramName),
                StartColumn = ReadOptionalInt(item, "startColumn", 0, paramName),
                FrameCount = ReadRequiredInt(item, "frameCount", paramName),
                Fps = ReadOptionalFloat(item, "fps", 12f, paramName),
                Loop = ReadOptionalBool(item, "loop", fallback: true, paramName),
            });
        }

        return list;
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

    private static int ReadRequiredInt(JsonElement element, string name, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop) ||
            prop.ValueKind != JsonValueKind.Number ||
            !prop.TryGetInt32(out var value))
        {
            throw new ArgumentException($"Missing required integer property '{name}'.", paramName);
        }

        return value;
    }

    private static int ReadOptionalInt(JsonElement element, string name, int fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop))
        {
            return fallback;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt32(out var value))
        {
            throw new ArgumentException($"Optional integer property '{name}' must be a valid 32-bit integer.", paramName);
        }

        return value;
    }

    private static float ReadOptionalFloat(JsonElement element, string name, float fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop))
        {
            return fallback;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetSingle(out var value) || !float.IsFinite(value))
        {
            throw new ArgumentException($"Optional numeric property '{name}' must be a finite number.", paramName);
        }

        return value;
    }

    private static bool ReadOptionalBool(JsonElement element, string name, bool fallback, string paramName)
    {
        if (!element.TryGetProperty(name, out var prop))
        {
            return fallback;
        }

        if (prop.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            throw new ArgumentException($"Optional boolean property '{name}' must be a boolean.", paramName);
        }

        return prop.GetBoolean();
    }
}
