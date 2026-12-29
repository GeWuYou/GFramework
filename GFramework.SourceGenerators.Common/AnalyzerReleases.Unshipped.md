; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

 Rule ID       | Category          | Severity | Notes
---------------|-------------------|----------|------------------
 GF_Common_001 | GFramework.Common | Error    | CommonDiagnostics
 GF_Common_002 | GFramework.Common | Error    | CommonDiagnostics
 GF_Common_003 | GFramework.Trace  | Info     | CommonDiagnostics

### Removed Rules

 Rule ID             | Category          | Severity | Notes
---------------------|-------------------|----------|----------------------------------------
 GF_Common_Class_001 | GFramework.Common | Error    | Replaced by GF_Common_001 in v5.0.0
 GF_Common_Class_002 | GFramework.Common | Error    | Replaced by GF_Common_002 in v5.0.0
 GF_Common_Trace_001 | GFramework.Trace  | Info     | Replaced by GF_Common_003 in v5.0.0
