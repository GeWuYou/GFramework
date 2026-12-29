// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.SourceGenerators.Settings;

/// <summary>
///     <see cref="SettingsDataGenerator" /> 增量管道使用的私有/内部值语义数据模型定义。
/// </summary>
public sealed partial class SettingsDataGenerator
{
    private enum SettingsPropertyCopyKind
    {
        Direct = 0,
        SingleDimensionalArray = 1,
        List = 2,
        HashSet = 3,
        Dictionary = 4,
        TypedClone = 5,
    }

    private readonly record struct ContainingTypeModel(
        string AccessibilityKeyword,
        string TypeKeyword,
        string NameWithTypeParameters);

    private sealed record CopyValuePlan(
        SettingsPropertyCopyKind Kind,
        string FullyQualifiedTypeName,
        string FirstTypeArgument,
        string SecondTypeArgument,
        string ArrayCreationBaseType,
        string ArrayCreationRankSuffix,
        CopyValuePlan? ElementPlan,
        CopyValuePlan? KeyPlan,
        bool IsValueType = false,
        bool IsNullableValueType = false)
    {
        public bool RequiresDeepElementClone =>
            ElementPlan is { Kind: not SettingsPropertyCopyKind.Direct } ||
            KeyPlan is { Kind: not SettingsPropertyCopyKind.Direct };
    }

    private readonly record struct SettingsPropertyModel(
        string EscapedName,
        CopyValuePlan CopyPlan);

    private readonly record struct SettingsDataModel(
        string HintName,
        string EscapedNamespace,
        string EscapedTypeNameWithGenerics,
        string AccessibilityKeyword,
        EquatableArray<ContainingTypeModel> ContainingTypes,
        int SchemaVersion,
        bool GenerateVersion,
        bool GenerateLastModified,
        bool ImplementICloneable,
        bool EmitExplicitICloneableMethod,
        bool HasWritableVersion,
        bool HasWritableLastModified,
        bool HasManualLoadFrom,
        bool HasManualReset,
        bool HasManualClone,
        bool HasManualCopyFrom,
        EquatableArray<SettingsPropertyModel> Properties,
        EquatableArray<DiagnosticInfo> Diagnostics)
    {
        public static SettingsDataModel FromDiagnostics(params DiagnosticInfo[] diagnostics)
        {
            return new SettingsDataModel(
                HintName: string.Empty,
                EscapedNamespace: string.Empty,
                EscapedTypeNameWithGenerics: string.Empty,
                AccessibilityKeyword: string.Empty,
                ContainingTypes: default,
                SchemaVersion: 1,
                GenerateVersion: false,
                GenerateLastModified: false,
                ImplementICloneable: false,
                EmitExplicitICloneableMethod: false,
                HasWritableVersion: false,
                HasWritableLastModified: false,
                HasManualLoadFrom: false,
                HasManualReset: false,
                HasManualClone: false,
                HasManualCopyFrom: false,
                Properties: default,
                Diagnostics: new EquatableArray<DiagnosticInfo>([.. diagnostics]));
        }
    }
}
