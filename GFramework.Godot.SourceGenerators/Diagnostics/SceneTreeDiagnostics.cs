// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;

namespace GFramework.Godot.SourceGenerators.Diagnostics;

/// <summary>
///     <c>[SceneTree]</c> 场景节点强类型访问器生成相关诊断。
/// </summary>
public static class SceneTreeDiagnostics
{
    /// <summary>
    ///     嵌套类型不受支持。
    /// </summary>
    public static readonly DiagnosticDescriptor NestedClassNotSupported = new(
        "GF_Godot_SceneTree_001",
        "Nested classes are not supported",
        "Class '{0}' cannot use [SceneTree] inside a nested type",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     目标类型必须继承自 <c>Godot.Node</c>。
    /// </summary>
    public static readonly DiagnosticDescriptor TypeMustDeriveFromNode = new(
        "GF_Godot_SceneTree_002",
        "SceneTree target must derive from Godot.Node",
        "Class '{0}' must derive from Godot.Node to use [SceneTree]",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     在 <c>AdditionalFiles</c> 中未找到匹配的 <c>.tscn</c> 场景文件。
    /// </summary>
    public static readonly DiagnosticDescriptor SceneFileNotFound = new(
        "GF_Godot_SceneTree_003",
        "Matching .tscn scene file was not found",
        "Class '{0}' could not resolve a matching .tscn AdditionalFile{1}",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     在 <c>AdditionalFiles</c> 中匹配到多个候选 <c>.tscn</c> 场景文件。
    /// </summary>
    public static readonly DiagnosticDescriptor AmbiguousSceneFile = new(
        "GF_Godot_SceneTree_004",
        "Multiple .tscn scene files matched",
        "Class '{0}' matched multiple .tscn files ({1}); specify an explicit ScenePath in [SceneTree(\"...\")]",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     多个场景节点规范化为同一 C# 属性标识符时自动附加稳定数字后缀。
    /// </summary>
    public static readonly DiagnosticDescriptor NodeIdentifierCollision = new(
        "GF_Godot_SceneTree_005",
        "Generated scene node identifier collision",
        "Scene node '{0}' collides with generated property '{1}'; a stable numeric suffix was appended",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
