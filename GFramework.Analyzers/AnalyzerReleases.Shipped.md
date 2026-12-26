; Shipped analyzer releases
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 1.0

### New Rules

 Rule ID        | Category                 | Severity | Notes
----------------|--------------------------|----------|---------------------------------
 GF_Size_001    | GFramework.Size          | Warning  | FileSizeAnalyzer
 GF_Size_002    | GFramework.Size          | Warning  | PartialTypeSizeAnalyzer
 GF_Size_003    | GFramework.Size          | Warning  | FileSizeAnalyzer
 GF_Size_004    | GFramework.Size          | Warning  | PartialFileBaselineAnalyzer
 GF_Arch_001    | GFramework.Architecture  | Error    | LayerDependencyAnalyzer
 GF_Arch_002    | GFramework.Architecture  | Warning  | CompositionRootAnalyzer
 GF_Life_001    | GFramework.Lifecycle     | Error    | ResourceLeaseAnalyzer
 GF_Life_002    | GFramework.Lifecycle     | Warning  | SubscriptionAndPauseAnalyzer
 GF_Life_003    | GFramework.Lifecycle     | Warning  | SynchronizationContextAnalyzer
 GF_Config_001  | GFramework.Configuration | Warning  | AnalyzerOptionsReader
 GF_Godot_001   | GFramework.Godot         | Warning  | GodotControlAnchorAnalyzer
 GF_Godot_002   | GFramework.Godot         | Warning  | GodotHardcodedInputActionAnalyzer
 GF_Godot_003   | GFramework.Godot         | Disabled | GodotInlineThemeOverrideAnalyzer
 GF_Godot_004   | GFramework.Godot         | Disabled | GodotProcessAllocationAnalyzer
 GF_Reflect_001 | GFramework.Reflection    | Warning  | ReflectionUsageAnalyzer
 GF_Det_001     | GFramework.Determinism   | Disabled | DeterminismAnalyzer
