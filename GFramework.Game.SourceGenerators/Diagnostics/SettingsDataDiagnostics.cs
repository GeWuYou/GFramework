// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;

namespace GFramework.Game.SourceGenerators.Diagnostics;

/// <summary>
///     提供设置数据增量源代码生成器（<c>[GenerateSettingsData]</c>）相关诊断描述符。
/// </summary>
public static class SettingsDataDiagnostics
{
    private const string Category = $"{PathContests.SourceGeneratorsPath}.Settings";

    /// <summary>
    ///     标注 <c>[GenerateSettingsData]</c> 的目标类型必须是非静态 <see langword="partial" /> 类。
    /// </summary>
    public static readonly DiagnosticDescriptor TypeMustBePartialClass = new(
        "GF_SettingsData_001",
        "Settings data type must be a non-static partial class",
        "Type '{0}' decorated with [GenerateSettingsData] must be a non-static, non-abstract partial class",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     标注 <c>[GenerateSettingsData]</c> 的目标类型必须实现 <c>ISettingsData</c>。
    /// </summary>
    public static readonly DiagnosticDescriptor MustImplementISettingsData = new(
        "GF_SettingsData_002",
        "Settings data type must implement ISettingsData",
        "Type '{0}' decorated with [GenerateSettingsData] must implement GFramework.Game.Abstractions.Setting.ISettingsData",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     标注 <c>[GenerateSettingsData]</c> 的目标类型必须提供可访问的无参构造函数，以支持零反射 <c>Clone()</c>。
    /// </summary>
    public static readonly DiagnosticDescriptor ParameterlessConstructorRequired = new(
        "GF_SettingsData_003",
        "Settings data type requires an accessible parameterless constructor",
        "Type '{0}' decorated with [GenerateSettingsData] must declare an accessible parameterless constructor for AOT-safe Clone()",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     嵌套设置数据类型所在的全部外层类型都必须声明为 <see langword="partial" />。
    /// </summary>
    public static readonly DiagnosticDescriptor ContainingTypeMustBePartial = new(
        "GF_SettingsData_004",
        "Containing type of nested settings data must be partial",
        "Containing type '{0}' of settings data type '{1}' must be declared partial",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
