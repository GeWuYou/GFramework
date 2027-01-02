// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;

namespace GFramework.Godot.SourceGenerators.Diagnostics;

/// <summary>
///     基于 Godot <c>.gdshader</c> 着色器元数据生成的相关诊断。
/// </summary>
public static class GodotShaderDiagnostics
{
    /// <summary>
    ///     跨目录存在同名 <c>.gdshader</c> 文件时按相对路径前缀消歧并发出告警。
    /// </summary>
    public static readonly DiagnosticDescriptor ShaderNameCollision = new(
        "GF_GodotShader_001",
        "Generated shader class name collision",
        "Shader file '{0}' shares base name '{1}' with another .gdshader file; generated class was disambiguated as '{2}'",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     单个着色器内多个 uniform 名称规范化为同一 C# 标识符时自动附加稳定数字后缀。
    /// </summary>
    public static readonly DiagnosticDescriptor UniformIdentifierCollision = new(
        "GF_GodotShader_002",
        "Generated shader uniform identifier collision",
        "Shader uniform '{0}' in '{1}' collides with another generated identifier '{2}'; a stable numeric suffix was appended",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
