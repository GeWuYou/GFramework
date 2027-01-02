// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Testing.Contracts;

/// <summary>
///     配置 <see cref="ReflectionGateContractAssert" /> 的源码扫描规则、目录排除项、白名单与自定义元数据标记。
/// </summary>
public sealed class ReflectionGateOptions
{
    /// <summary>禁止未豁免 <see langword="dynamic" /> 关键字的规则标识。</summary>
    public const string DynamicRuleId = "AOT001";

    /// <summary>禁止未豁免运行时 <c>System.Reflection</c> 危险调用的规则标识。</summary>
    public const string RuntimeReflectionRuleId = "AOT002";

    /// <summary>禁止缺少 <c>JsonTypeInfo</c> 或 <c>JsonSerializerContext</c> 的 <c>JsonSerializer.*</c> 调用的规则标识。</summary>
    public const string ReflectionJsonRuleId = "AOT003";

    /// <summary>禁止引用受限命名空间前缀（例如纯领域层中的 <c>Godot</c>）的规则标识。</summary>
    public const string ForbiddenNamespaceRuleId = "BOUNDARY001";

    /// <summary>
    ///     获取或设置是否禁止使用 <see langword="dynamic" /> 关键字（默认 <see langword="true" />）。
    /// </summary>
    public bool ForbidDynamic { get; set; } = true;

    /// <summary>
    ///     获取或设置是否禁止运行时 <c>System.Reflection</c> 导入与危险反射调用（默认 <see langword="true" />）。
    /// </summary>
    public bool ForbidRuntimeReflection { get; set; } = true;

    /// <summary>
    ///     获取或设置是否禁止未显式传入 <c>JsonTypeInfo</c> / <c>JsonSerializerContext</c> 的 <c>JsonSerializer.*</c> 调用（默认 <see langword="true" />）。
    /// </summary>
    public bool ForbidReflectionJsonSerializer { get; set; } = true;

    /// <summary>
    ///     获取或设置是否自动跳过源码生成的 C# 文件（<c>*.g.cs</c>、<c>*.generated.cs</c>、<c>*.Designer.cs</c>，默认 <see langword="true" />）。
    /// </summary>
    public bool SkipGeneratedFiles { get; set; } = true;

    /// <summary>
    ///     获取或设置禁止引入或显式引用的命名空间前缀列表（默认包含 <c>"Godot"</c>，保护纯领域层零引擎依赖）。
    /// </summary>
    public IReadOnlyList<string> ForbiddenNamespacePrefixes { get; set; } = ["Godot"];

    /// <summary>
    ///     获取或设置扫描目录时跳过的子目录名称列表（不区分大小写）。
    /// </summary>
    public IReadOnlyList<string> ExcludedDirectoryNames { get; set; } = ["bin", "obj", ".godot", ".git", ".vs"];

    /// <summary>
    ///     获取或设置完全豁免检查的相对文件路径白名单（自动归一化为 <c>/</c> 分隔，不区分大小写）。
    /// </summary>
    public IReadOnlyList<string> AllowedRelativeFiles { get; set; } = [];

    /// <summary>
    ///     获取或设置完全豁免检查的相对路径前缀白名单（例如 <c>"Diagnostics/"</c>，不区分大小写）。
    /// </summary>
    public IReadOnlyList<string> AllowedPathPrefixes { get; set; } = [];

    /// <summary>
    ///     获取或设置允许被识别为 AOT 安全 JSON 元数据实参的标识符片段（不区分大小写）。
    /// </summary>
    public IReadOnlyList<string> AllowedJsonMetadataMarkers { get; set; } = ["TypeInfo", "JsonContext", "SerializerContext", ".Default."];

    /// <summary>
    ///     获取或设置可选的按文件与规则细粒度豁免谓词（接收归一化相对路径与规则 ID，返回 <see langword="true" /> 表示豁免该条违规）。
    /// </summary>
    public Func<string, string, bool>? IsExempt
    {
        get;
        set;
    }

    /// <summary>
    ///     创建面向纯领域层（Pure Core）的默认配置：启用全部 AOT 反射检查并禁止引用 <c>Godot</c> 及额外指定的命名空间前缀。
    /// </summary>
    /// <param name="extraForbiddenNamespaces">额外禁止的命名空间前缀（例如宿主适配器命名空间）。</param>
    /// <returns>配置完成的 <see cref="ReflectionGateOptions" /> 实例。</returns>
    public static ReflectionGateOptions ForPureDomainLayer(params string[] extraForbiddenNamespaces)
    {
        var prefixes = new List<string> { "Godot" };
        if (extraForbiddenNamespaces is not null)
        {
            for (var i = 0; i < extraForbiddenNamespaces.Length; i++)
            {
                var prefix = extraForbiddenNamespaces[i];
                if (!string.IsNullOrWhiteSpace(prefix))
                {
                    prefixes.Add(prefix.Trim());
                }
            }
        }

        return new ReflectionGateOptions
        {
            ForbiddenNamespacePrefixes = prefixes,
        };
    }

    /// <summary>
    ///     创建面向引擎宿主层（Host / Presentation）的默认配置：启用全部 AOT 反射检查并允许引用 <c>Godot</c> 命名空间。
    /// </summary>
    /// <returns>配置完成的 <see cref="ReflectionGateOptions" /> 实例。</returns>
    public static ReflectionGateOptions ForHostLayer() =>
        new()
        {
            ForbiddenNamespacePrefixes = [],
        };
}
