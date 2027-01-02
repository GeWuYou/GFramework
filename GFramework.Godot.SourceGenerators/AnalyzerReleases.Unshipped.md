; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

 Rule ID                    | Category                                       | Severity | Notes
----------------------------|------------------------------------------------|----------|-------------------------------------------
 GF_GodotGetNode_001        | GFramework.Godot                               | Error    | GetNodeDiagnostics
 GF_GodotGetNode_002        | GFramework.Godot                               | Error    | GetNodeDiagnostics
 GF_GodotGetNode_003        | GFramework.Godot                               | Error    | GetNodeDiagnostics
 GF_GodotGetNode_004        | GFramework.Godot                               | Error    | GetNodeDiagnostics
 GF_GodotGetNode_005        | GFramework.Godot                               | Error    | GetNodeDiagnostics
 GF_GodotGetNode_006        | GFramework.Godot                               | Warning  | GetNodeDiagnostics
 GF_GodotGetNode_007        | GFramework.Godot                               | Warning  | GetNodeDiagnostics
 GF_GodotGetNode_008        | GFramework.Godot                               | Warning  | GetNodeDiagnostics
 GF_GodotBindNodeSignal_001 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_002 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_003 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_004 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_005 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_006 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_007 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_008 | GFramework.Godot                               | Warning  | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_009 | GFramework.Godot                               | Warning  | BindNodeSignalDiagnostics
 GF_GodotBindNodeSignal_010 | GFramework.Godot                               | Error    | BindNodeSignalDiagnostics
 GF_GodotAutoScene_001      | GFramework.Godot.SourceGenerators.Behavior     | Error    | AutoBehaviorDiagnostics
 GF_GodotAutoScene_002      | GFramework.Godot.SourceGenerators.Behavior     | Error    | AutoBehaviorDiagnostics
 GF_GodotAutoScene_003      | GFramework.Godot.SourceGenerators.Behavior     | Error    | AutoBehaviorDiagnostics
 GF_GodotAutoExport_001     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_002     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_003     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_004     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_005     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_006     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_007     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotAutoExport_008     | GFramework.Godot.SourceGenerators.Registration | Error    | AutoRegisterExportedCollectionsDiagnostics
 GF_GodotProject_001        | GFramework.Godot                               | Error    | GodotProjectDiagnostics
 GF_GodotProject_002        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotProject_003        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotProject_004        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotProject_005        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotProject_006        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotProject_007        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotProject_008        | GFramework.Godot                               | Warning  | GodotProjectDiagnostics
 GF_GodotSceneTree_001      | GFramework.Godot                               | Error    | SceneTreeDiagnostics
 GF_GodotSceneTree_002      | GFramework.Godot                               | Error    | SceneTreeDiagnostics
 GF_GodotSceneTree_003      | GFramework.Godot                               | Error    | SceneTreeDiagnostics
 GF_GodotSceneTree_004      | GFramework.Godot                               | Error    | SceneTreeDiagnostics
 GF_GodotSceneTree_005      | GFramework.Godot                               | Warning  | SceneTreeDiagnostics
 GF_GodotL10n_001           | GFramework.Godot                               | Warning  | LocalizationDiagnostics
 GF_GodotL10n_002           | GFramework.Godot                               | Warning  | LocalizationDiagnostics
 GF_GodotL10n_003           | GFramework.Godot                               | Warning  | LocalizationDiagnostics
 GF_GodotL10n_004           | GFramework.Godot                               | Warning  | LocalizationDiagnostics
 GF_GodotL10n_005           | GFramework.Godot                               | Warning  | LocalizationDiagnostics
 GF_GodotTheme_001          | GFramework.Godot                               | Warning  | GodotThemeDiagnostics
 GF_GodotTheme_002          | GFramework.Godot                               | Warning  | GodotThemeDiagnostics
 GF_GodotTheme_003          | GFramework.Godot                               | Warning  | GodotThemeDiagnostics
 GF_GodotTheme_004          | GFramework.Godot                               | Warning  | GodotThemeDiagnostics
 GF_GodotShader_001         | GFramework.Godot                               | Warning  | GodotShaderDiagnostics
 GF_GodotShader_002         | GFramework.Godot                               | Warning  | GodotShaderDiagnostics
 GF_GodotAudio_001          | GFramework.Godot                               | Warning  | GodotAudioDiagnostics

### Removed Rules

 Rule ID                     | Category                                       | Severity | Notes
-----------------------------|------------------------------------------------|----------|------------------------------------------------------
 GF_Godot_GetNode_001        | GFramework.Godot                               | Error    | Replaced by GF_GodotGetNode_001 in v5.0.0
 GF_Godot_GetNode_002        | GFramework.Godot                               | Error    | Replaced by GF_GodotGetNode_002 in v5.0.0
 GF_Godot_GetNode_003        | GFramework.Godot                               | Error    | Replaced by GF_GodotGetNode_003 in v5.0.0
 GF_Godot_GetNode_004        | GFramework.Godot                               | Error    | Replaced by GF_GodotGetNode_004 in v5.0.0
 GF_Godot_GetNode_005        | GFramework.Godot                               | Error    | Replaced by GF_GodotGetNode_005 in v5.0.0
 GF_Godot_GetNode_006        | GFramework.Godot                               | Warning  | Replaced by GF_GodotGetNode_006 in v5.0.0
 GF_Godot_GetNode_007        | GFramework.Godot                               | Warning  | Replaced by GF_GodotGetNode_007 in v5.0.0
 GF_Godot_GetNode_008        | GFramework.Godot                               | Warning  | Replaced by GF_GodotGetNode_008 in v5.0.0
 GF_Godot_BindNodeSignal_001 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_001 in v5.0.0
 GF_Godot_BindNodeSignal_002 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_002 in v5.0.0
 GF_Godot_BindNodeSignal_003 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_003 in v5.0.0
 GF_Godot_BindNodeSignal_004 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_004 in v5.0.0
 GF_Godot_BindNodeSignal_005 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_005 in v5.0.0
 GF_Godot_BindNodeSignal_006 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_006 in v5.0.0
 GF_Godot_BindNodeSignal_007 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_007 in v5.0.0
 GF_Godot_BindNodeSignal_008 | GFramework.Godot                               | Warning  | Replaced by GF_GodotBindNodeSignal_008 in v5.0.0
 GF_Godot_BindNodeSignal_009 | GFramework.Godot                               | Warning  | Replaced by GF_GodotBindNodeSignal_009 in v5.0.0
 GF_Godot_BindNodeSignal_010 | GFramework.Godot                               | Error    | Replaced by GF_GodotBindNodeSignal_010 in v5.0.0
 GF_AutoBehavior_001         | GFramework.Godot.SourceGenerators.Behavior     | Error    | Replaced by GF_GodotAutoScene_001 in v5.0.0
 GF_AutoBehavior_002         | GFramework.Godot.SourceGenerators.Behavior     | Error    | Replaced by GF_GodotAutoScene_002 in v5.0.0
 GF_AutoBehavior_004         | GFramework.Godot.SourceGenerators.Behavior     | Error    | Replaced by GF_GodotAutoScene_003 in v5.0.0
 GF_AutoExport_001           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_001 in v5.0.0
 GF_AutoExport_002           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_002 in v5.0.0
 GF_AutoExport_003           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_003 in v5.0.0
 GF_AutoExport_004           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_004 in v5.0.0
 GF_AutoExport_005           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_005 in v5.0.0
 GF_AutoExport_006           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_006 in v5.0.0
 GF_AutoExport_007           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_007 in v5.0.0
 GF_AutoExport_008           | GFramework.Godot.SourceGenerators.Registration | Error    | Replaced by GF_GodotAutoExport_008 in v5.0.0
 GF_Godot_Project_001        | GFramework.Godot                               | Error    | Replaced by GF_GodotProject_001 in v5.0.0
 GF_Godot_Project_002        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_002 in v5.0.0
 GF_Godot_Project_003        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_003 in v5.0.0
 GF_Godot_Project_004        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_004 in v5.0.0
 GF_Godot_Project_005        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_005 in v5.0.0
 GF_Godot_Project_006        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_006 in v5.0.0
 GF_Godot_Project_007        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_007 in v5.0.0
 GF_Godot_Project_008        | GFramework.Godot                               | Warning  | Replaced by GF_GodotProject_008 in v5.0.0
 GF_Godot_SceneTree_001      | GFramework.Godot                               | Error    | Replaced by GF_GodotSceneTree_001 in v5.0.0
 GF_Godot_SceneTree_002      | GFramework.Godot                               | Error    | Replaced by GF_GodotSceneTree_002 in v5.0.0
 GF_Godot_SceneTree_003      | GFramework.Godot                               | Error    | Replaced by GF_GodotSceneTree_003 in v5.0.0
 GF_Godot_SceneTree_004      | GFramework.Godot                               | Error    | Replaced by GF_GodotSceneTree_004 in v5.0.0
 GF_Godot_SceneTree_005      | GFramework.Godot                               | Warning  | Replaced by GF_GodotSceneTree_005 in v5.0.0
 GF_Godot_L10n_001           | GFramework.Godot                               | Warning  | Replaced by GF_GodotL10n_001 in v5.0.0
 GF_Godot_L10n_002           | GFramework.Godot                               | Warning  | Replaced by GF_GodotL10n_002 in v5.0.0
 GF_Godot_L10n_003           | GFramework.Godot                               | Warning  | Replaced by GF_GodotL10n_003 in v5.0.0
 GF_Godot_L10n_004           | GFramework.Godot                               | Warning  | Replaced by GF_GodotL10n_004 in v5.0.0
 GF_Godot_L10n_005           | GFramework.Godot                               | Warning  | Replaced by GF_GodotL10n_005 in v5.0.0
