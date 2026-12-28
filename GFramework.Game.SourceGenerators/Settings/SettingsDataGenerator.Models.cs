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

    private readonly record struct SettingsPropertyModel(
        string Name,
        string FullyQualifiedTypeName,
        SettingsPropertyCopyKind CopyKind,
        string CollectionTypeArguments,
        string? InitializerExpression,
        bool IsReferenceType);

    private readonly record struct SettingsDataModel(
        string HintName,
        string Namespace,
        string TypeName,
        string TypeNameWithGenerics,
        string AccessibilityKeyword,
        EquatableArray<ContainingTypeModel> ContainingTypes,
        int SchemaVersion,
        bool GenerateVersion,
        bool GenerateLastModified,
        bool ImplementICloneable,
        bool HasWritableVersion,
        bool HasWritableLastModified,
        bool HasManualLoadFrom,
        bool HasManualReset,
        bool HasManualClone,
        bool HasManualCopyFrom,
        EquatableArray<SettingsPropertyModel> Properties,
        DiagnosticInfo? Diagnostic)
    {
        public static SettingsDataModel FromDiagnostic(DiagnosticInfo diagnostic)
        {
            return new SettingsDataModel(
                HintName: string.Empty,
                Namespace: string.Empty,
                TypeName: string.Empty,
                TypeNameWithGenerics: string.Empty,
                AccessibilityKeyword: string.Empty,
                ContainingTypes: default,
                SchemaVersion: 1,
                GenerateVersion: false,
                GenerateLastModified: false,
                ImplementICloneable: false,
                HasWritableVersion: false,
                HasWritableLastModified: false,
                HasManualLoadFrom: false,
                HasManualReset: false,
                HasManualClone: false,
                HasManualCopyFrom: false,
                Properties: default,
                Diagnostic: diagnostic);
        }
    }
}
