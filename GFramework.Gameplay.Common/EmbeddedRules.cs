// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace GFramework.Gameplay.Common;

/// <summary>读取程序集内嵌的规则资源，不持有流或全局配置。</summary>
public static class EmbeddedRules
{
    /// <summary>读取原始字节，可用于内容指纹计算。</summary>
    public static byte[] ReadBytes(Assembly assembly, string name)
    {
        using var stream = Open(assembly, name);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>按调用方提供的序列化策略读取规则，返回前执行领域校验。</summary>
    public static T ReadJson<T>(Assembly assembly, string name, JsonSerializerOptions? options = null, Action<T>? validate = null)
    {
        using var stream = Open(assembly, name);
        var value = JsonSerializer.Deserialize<T>(stream, options) ??
            throw new InvalidDataException($"Empty JSON resource: {name}");
        validate?.Invoke(value);
        return value;
    }

    private static Stream Open(Assembly assembly, string name)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return assembly.GetManifestResourceStream(name) ??
            throw new InvalidDataException($"Missing embedded resource: {name}");
    }
}
