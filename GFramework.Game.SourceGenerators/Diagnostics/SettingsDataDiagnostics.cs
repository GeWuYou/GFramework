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

    /// <summary>
    ///     设置属性使用了无法自动深拷贝的可变引用类型（既非受支持集合也未提供强类型 <c>Clone()</c>），
    ///     拒绝隐式共享引用以保护快照隔离。
    /// </summary>
    public static readonly DiagnosticDescriptor UnsupportedPropertyType = new(
        "GF_SettingsData_005",
        "Unsupported mutable reference type in settings data",
        "Property '{0}' on settings type '{1}' uses unsupported reference type '{2}' without a public typed Clone() method; mark it with [SettingsIgnore], implement a public typed Clone(), or use a supported value/collection type",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    ///     设置类型（或其基类）包含 <see langword="required" /> 成员，但无参构造函数未标注 <c>[SetsRequiredMembers]</c>，
    ///     导致生成的 <c>Clone()</c> / <c>Reset()</c> 无法通过 <c>new T()</c> 合法构造实例。
    /// </summary>
    public static readonly DiagnosticDescriptor RequiredMembersNotSupported = new(
        "GF_SettingsData_006",
        "Required members require [SetsRequiredMembers] on parameterless constructor",
        "Type '{0}' decorated with [GenerateSettingsData] declares or inherits required member '{1}' without a parameterless constructor annotated with [SetsRequiredMembers]; remove 'required', add [SetsRequiredMembers], or implement Clone() and Reset() manually",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
