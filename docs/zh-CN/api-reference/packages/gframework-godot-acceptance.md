---
title: "GFramework.Godot.Acceptance API 参考"
description: "GeWuYou.GFramework.Godot.Acceptance 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Godot.Acceptance"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Acceptance API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Godot.Acceptance` |
| 程序集 | `GFramework.Godot.Acceptance` |
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 42 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-godot-acceptance)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Acceptance`](#ns-gframework-godot-acceptance) | 42 |

## `GFramework.Godot.Acceptance` {#ns-gframework-godot-acceptance}

### `AcceptanceFlagSpec` {#type-gframework-godot-acceptance-acceptanceflagspec}

`public sealed class AcceptanceFlagSpec`

声明验收或开发命令行标志的规格，供 `IAcceptanceContext.ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` 校验拼写、缺失参数值与隔离触发规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AcceptanceFlagSpec(string Flag, bool RequiresValue, bool TriggersIsolation)` | 声明验收或开发命令行标志的规格，供 `IAcceptanceContext.ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` 校验拼写、缺失参数值与隔离触发规则。 |
| 属性 | `bool AllowBlankValue { get; init; }` | 获取或设置当 `AcceptanceFlagSpec.RequiresValue` 为 `true` 时是否允许空白参数值（默认 `false`，拒绝空串或纯空白值）。 |
| 属性 | `bool RequiresValue { get; init; }` | 指示该标志后是否必须紧跟一个非标志参数值。 |
| 属性 | `bool TriggersIsolation { get; init; }` | 指示该标志是否代表隔离验收模式。 |
| 属性 | `string Flag { get; init; }` | 完整标志名（例如 `"--smoke"` 或 `"--capture-dir"`）。 |
| 属性 | `string? ExclusiveGroup { get; init; }` | 获取或设置可选的互斥参数组名称；属于同一非空互斥组的多个标志不能在同一命令行中同时出现。 |

### `AcceptanceValidationResult` {#type-gframework-godot-acceptance-acceptancevalidationresult}

`public sealed class AcceptanceValidationResult`

表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AcceptanceValidationResult(bool IsValid, IReadOnlyList<string> Errors)` | 表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。 |
| 属性 | `bool IsValid { get; init; }` | 所有参数均符合已声明规格时为 `true`。 |
| 属性 | `IReadOnlyList<string> Errors { get; init; }` | 诊断错误消息列表；校验通过时为空集合。 |

### `FloatingPopoverGeometryOptions` {#type-gframework-godot-acceptance-floatingpopovergeometryoptions}

`public sealed class FloatingPopoverGeometryOptions`

配置浮动气泡/悬浮卡片（Tooltip、上下文菜单、检查卡）几何合理性校验阈值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FloatingPopoverGeometryOptions()` | — |
| 属性 | `float MaxAspectRatio { get; set; }` | 获取或设置浮层允许的最大宽高比或高宽比上限（默认 `4.5f`，用于捕获窄栏重排拉长膨胀）。 |
| 属性 | `float MaxBlankRatio { get; set; }` | 获取或设置浮层内部允许的最大留白面积占比（`[0, 1]`，默认 `0.60f`）。 |
| 属性 | `float MaxReflowHeightRatio { get; set; }` | 获取或设置相对 `FloatingPopoverGeometryOptions.BaselineHeightPx` 允许的最大高度膨胀倍率（默认 `1.8f`）。 |
| 属性 | `float MaxViewportHeightRatio { get; set; }` | 获取或设置浮层高度占视口高度的最大允许比例（默认 `0.80f`）。 |
| 属性 | `float MaxViewportWidthRatio { get; set; }` | 获取或设置浮层宽度占视口宽度的最大允许比例（默认 `0.65f`）。 |
| 属性 | `float ViewportClipTolerancePx { get; set; }` | 获取或设置浮层视口边界裁切容差（像素，默认 `2f`）。 |
| 属性 | `float? BaselineHeightPx { get; set; }` | 获取或设置可选基准期望高度（像素）；提供时若实际高度超过 `BaselineHeightPx * MaxReflowHeightRatio` 则判定为重排膨胀。 |

### `FloatingPopoverGeometryResult` {#type-gframework-godot-acceptance-floatingpopovergeometryresult}

`public sealed class FloatingPopoverGeometryResult`

浮动气泡/悬浮卡片几何合理性校验的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FloatingPopoverGeometryResult(bool IsValid, float BlankRatio, float AspectRatio, IReadOnlyList<UiReadabilityIssue> Issues)` | 浮动气泡/悬浮卡片几何合理性校验的结构化结果。 |
| 属性 | `bool IsValid { get; init; }` | 不存在任何错误或告警问题时为 `true`。 |
| 属性 | `float AspectRatio { get; init; }` | 浮层宽高的较大边与较小边之比（`>= 1`；非法尺寸为 `0`）。 |
| 属性 | `float BlankRatio { get; init; }` | 浮层内部未被内容矩形覆盖的留白面积占比（`[0, 1]`）。 |
| 属性 | `IReadOnlyList<UiReadabilityIssue> Issues { get; init; }` | 检测到的几何异常问题列表。 |

### `FormRowWidthMetrics` {#type-gframework-godot-acceptance-formrowwidthmetrics}

`public readonly struct FormRowWidthMetrics`

描述单条两列表单行的纯托管宽度度量快照，供 `FormWidthAudit.EvaluateFormRows(IReadOnlyList<FormRowWidthMetrics>, FormWidthAuditOptions)` 执行列宽对齐与溢出审计。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FormRowWidthMetrics(string RowPath, float RowWidth, float LabelWidth, float EditorWidth)` | 描述单条两列表单行的纯托管宽度度量快照，供 `FormWidthAudit.EvaluateFormRows(IReadOnlyList<FormRowWidthMetrics>, FormWidthAuditOptions)` 执行列宽对齐与溢出审计。 |
| 属性 | `float EditorWidth { get; init; }` | 右侧输入控件列实际宽度（像素）。 |
| 属性 | `float LabelWidth { get; init; }` | 左侧标签列实际宽度（像素）。 |
| 属性 | `float RowWidth { get; init; }` | 表单行总宽度（像素）。 |
| 属性 | `string RowPath { get; init; }` | 表单行完整节点路径。 |

### `FormWidthAudit` {#type-gframework-godot-acceptance-formwidthaudit}

`public static class FormWidthAudit`

表单行宽度预算审计探针：检测设置页或配置表单中的标签被压扁、下拉框/控件失控横向撑宽或行内容溢出父容器的问题。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<UiReadabilityIssue> EvaluateFormRows(IReadOnlyList<FormRowWidthMetrics> rows, FormWidthAuditOptions? options)` | 对同一表单内多条两列行的宽度预算与左侧标签列对齐一致性执行纯托管综合审计。 返回：发现的所有单行宽度问题与跨行标签列对齐漂移问题。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> EvaluateRow(string rowPath, float rowWidth, float labelWidth, float editorWidth, float minLabelWidthPx, float maxEditorWidthRatio, float minEditorWidthPx)` | 纯托管校验单条两列表单行的标签宽度、右侧控件宽度占比与行宽溢出情况。 返回：发现的所有表单行宽度预算问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> EvaluateRow(string rowPath, float rowWidth, float labelWidth, float editorWidth, FormWidthAuditOptions? options)` | 使用结构化 `FormWidthAuditOptions` 纯托管校验单条两列表单行的宽度预算与溢出情况。 返回：发现的所有表单行宽度预算问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Inspect(Node formRoot, float minLabelWidthPx, float maxEditorWidthRatio, float minEditorWidthPx)` | 扫描场景子树内全部两列表单 `HBoxContainer` 行，校验标签与控件宽度预算。 返回：发现的所有表单宽度问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Inspect(Node formRoot, FormWidthAuditOptions? options)` | 使用结构化 `FormWidthAuditOptions` 扫描场景子树内全部两列表单行，校验宽度预算与列宽对齐一致性。 返回：发现的所有表单宽度与对齐问题列表。 |
| 方法 | `string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)` | 将表单宽度审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。 返回：人类可读的诊断报告文本。 |

### `FormWidthAuditOptions` {#type-gframework-godot-acceptance-formwidthauditoptions}

`public sealed class FormWidthAuditOptions`

配置 `FormWidthAudit` 的表单标签最小宽度、输入控件占比上限、水平溢出容差与多行标签列对齐漂移阈值， 提供默认、紧凑视口与严格门禁三套预设。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FormWidthAuditOptions()` | — |
| 属性 | `bool CheckColumnAlignment { get; set; }` | 获取或设置是否检查同一表单内多行左侧标签列的宽度对齐漂移（默认 `true`）。 |
| 属性 | `float HorizontalOverflowTolerancePx { get; set; }` | 获取或设置行内子控件总宽超出容器宽度的判定容差（像素，默认 `2f`）。 |
| 属性 | `float MaxEditorWidthRatio { get; set; }` | 获取或设置右侧编辑控件占整行宽度的最大建议比例（默认 `0.72f`）。 |
| 属性 | `float MaxLabelColumnDriftPx { get; set; }` | 获取或设置同一表单内各行左侧标签列宽允许的最大极差漂移（像素，默认 `16f`）。 |
| 属性 | `float MinEditorWidthPx { get; set; }` | 获取或设置右侧交互控件最低可操作宽度（像素，默认 `44f`）。 |
| 属性 | `float MinLabelWidthPx { get; set; }` | 获取或设置左侧标签最低可读宽度（像素，默认 `80f`）。 |
| 方法 | `FormWidthAuditOptions CreateCompactViewport()` | 创建适用于 720p / 1280×800 与高缩放字号表单的紧凑视口预设。 返回：紧凑视口配置实例。 |
| 方法 | `FormWidthAuditOptions CreateDefault()` | 创建标准默认表单列宽审计配置。 返回：默认配置实例。 |
| 方法 | `FormWidthAuditOptions CreateStrict()` | 创建用于 CI 严格视觉门禁的表单列宽审计预设。 返回：严格模式配置实例。 |

### `GodotAcceptance` {#type-gframework-godot-acceptance-godotacceptance}

`public sealed class GodotAcceptance`

显式选择隔离验收环境，宿主保留场景断言与成功标记。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAcceptance(string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | 读取用户参数与结构化验收标志规格，使自定义标志的隔离语义在创建存储与音频前立即生效。 |
| 构造函数 | `GodotAcceptance(string[] arguments, params string[] additionalFlags)` | 读取用户参数，附加触发器用于特定工程的测试模式。 |
| 属性 | `bool IsIsolated { get; }` | 是否启用内存存档与静音。 |
| 属性 | `IReadOnlyList<string> Arguments { get; }` | 继承自基类或接口文档。 |
| 方法 | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | 继承自基类或接口文档。 |
| 方法 | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs, IEnumerable<IReadOnlyCollection<string>>? exclusiveGroups)` | 按已声明的标志规格与可选互斥参数组校验当前命令行参数，检测未知标志、重复标志、缺失或空白值、 非法孤立位置参数以及互斥参数冲突。 返回：结构化校验结果。 |
| 方法 | `bool Has(string flag)` | 是否提供指定参数。 返回：按大小写精确匹配的结果。 |
| 方法 | `bool TryParse(string[]? arguments, IEnumerable<AcceptanceFlagSpec>? flagSpecs, out GodotAcceptance? acceptance, out AcceptanceValidationResult validation, IEnumerable<IReadOnlyCollection<string>>? exclusiveGroups)` | 使用自定义标志规格与可选互斥参数组无异常解析并校验验收命令行参数。 返回：全部参数合法时返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryParse(string[]? arguments, out GodotAcceptance? acceptance, out AcceptanceValidationResult validation)` | 无异常解析并校验验收命令行参数；参数数组为 `null` 或存在未知标志、缺失/空白参数值、重复标志或互斥冲突时返回 `false` 并通过 `validation` 输出完整诊断错误。 返回：全部参数合法时返回 `true`；否则返回 `false`。 |
| 方法 | `GodotDiagnosticsRootScope CreateDiagnosticsRoot(string? nonIsolatedRootDirectory, string? tempDirectoryPrefix, bool? autoCleanup)` | 创建与当前验收模式匹配的诊断根目录作用域： 隔离模式下自动在系统临时目录下创建唯一隔离目录并于 `IDisposable.Dispose()` 时自动清理； 非隔离模式下复用指定目录（或 `user://` 全局路径）且默认不自动删除。 返回：受控生命周期的诊断根目录作用域。 |
| 方法 | `IStorage CreateStorage()` | 创建当前模式的存储，调用者负责回收。 返回：仅处理原始快照的存储，类型化读写请使用序列化器重载。 |
| 方法 | `IStorage CreateStorage(ISerializer? serializer)` | 为类型化读写配置存储层序列化器。 返回：隔离模式的内存存储或以 `user://` 为默认裸相对键根目录的文件存储，调用方负责释放。 |
| 方法 | `string? Value(string flag)` | 读取紧邻参数的值，缺少值或值为空白（除非标志显式允许空白值）时返回 `null`。 返回：首个匹配后的值，缺失或为空白时返回 `null`。 |
| 方法 | `Task CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken)` | 等待绘制，保存视口图像。仅适用于带渲染的隔离显示器。 返回：写入完成的任务。 |
| 方法 | `Task WaitFramesAsync(Node node, int count, CancellationToken cancellationToken)` | 等待指定数量的处理帧。 返回：指定帧数结束时完成的任务。 |
| 方法 | `Task<int> RunAsync(GodotHostLifecycle lifecycle, Func<CancellationToken, Task> test, TimeSpan timeout)` | 以超时令牌执行验收并通过宿主记录异常和非零退出码。 返回：宿主退出码，异常或超时为非零。 |
| 方法 | `void ConfigureAudio(GodotAudioService audio)` | 在音频节点挂载前配置静音。 |

### `GodotAcceptanceExtensions` {#type-gframework-godot-acceptance-godotacceptanceextensions}

`public static class GodotAcceptanceExtensions`

提供将 `GodotAcceptance` 与 `IAcceptanceContext` 注册到依赖注入容器的扩展方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddGodotAcceptance(IServiceCollection services, GodotAcceptance acceptance)` | 将既有的 `GodotAcceptance` 实例及其只读契约 `IAcceptanceContext` 注册为单例服务。 返回：包含验收上下文服务的原集合。 |
| 方法 | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | 使用结构化验收标志规格创建并注册 `GodotAcceptance` 及其只读契约 `IAcceptanceContext`。 返回：包含验收上下文服务的原集合。 |
| 方法 | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, params string[] additionalFlags)` | 创建并将 `GodotAcceptance` 及其只读契约 `IAcceptanceContext` 注册为单例服务， 使下游模块可通过依赖注入读取隔离状态与命令行参数。 返回：包含验收上下文服务的原集合。 |

### `GodotDebugConsoleLabels` {#type-gframework-godot-acceptance-godotdebugconsolelabels}

`public sealed class GodotDebugConsoleLabels`

配置 `GodotDebugConsoleOverlay` 的可本地化界面文案，支持宿主在语言切换时动态刷新。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleLabels()` | — |
| 属性 | `string ClearButton { get; init; }` | 清空日志按钮文本。 |
| 属性 | `string CloseButton { get; init; }` | 关闭控制台按钮文本。 |
| 属性 | `string CopiedMessage { get; init; }` | 复制成功提示文案。 |
| 属性 | `string CopyButton { get; init; }` | 复制日志按钮文本。 |
| 属性 | `string ExportButton { get; init; }` | 导出日志按钮文本。 |
| 属性 | `string InputPlaceholder { get; init; }` | 命令行输入框占位提示文本。 |
| 属性 | `string Title { get; init; }` | 控制台标题栏文本。 |
| 属性 | `string WelcomeMessage { get; init; }` | 初始欢迎日志行。 |

### `GodotDebugConsoleOptions` {#type-gframework-godot-acceptance-godotdebugconsoleoptions}

`public sealed class GodotDebugConsoleOptions`

配置 `GodotDebugConsoleOverlay` 的命令执行器、补全提供器、样式与容量限制。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleOptions()` | — |
| 属性 | `bool BlockWorldInputWhenOpen { get; set; }` | 获取或设置控制台打开时是否拦截底层世界输入事件（默认 `true`）。 |
| 属性 | `bool EnableBuiltInCommands { get; set; }` | 获取或设置是否启用内置 `/help` 与 `/clear` 命令（默认 `true`）。 |
| 属性 | `bool EnableGamepadToggle { get; set; }` | 获取或设置是否启用手柄默认组合键呼出/关闭控制台（默认 `true`）。 |
| 属性 | `Control? QuickDockSlot { get; set; }` | 获取或设置可选的快捷操作停靠插槽控件，挂载于控制台标题栏与日志输出区之间。 |
| 属性 | `Func<SlashCommandDefinition, bool>? CommandVisibilityFilter { get; set; }` | 获取或设置可选的命令可见性过滤器，用于在控制台自动补全时按上下文动态过滤 `GodotDebugConsoleOptions.Registry` 中的命令。 |
| 属性 | `Func<string, IReadOnlyList<GodotDebugConsoleSuggestion>>? CompletionProvider { get; set; }` | 获取或设置可选的自定义补全建议提供器；为空时自动从 `GodotDebugConsoleOptions.Registry` 生成前缀补全。 |
| 属性 | `Func<string, string?>? ExportLogHandler { get; set; }` | 获取或设置可选的日志导出回调，接收纯文本日志并返回导出路径。 |
| 属性 | `Func<string, Task<SlashCommandResult>>? AsyncCommandExecutor { get; set; }` | 获取或设置可选的异步命令执行回调；设置后优先于 `GodotDebugConsoleOptions.Registry` 执行。 |
| 属性 | `GodotDebugConsoleLabels Labels { get; set; }` | 获取或设置初始界面文案配置。 |
| 属性 | `int Layer { get; set; }` | 获取或设置 `CanvasLayer.Layer` 层级（默认 `110`）。 |
| 属性 | `int MaxHistoryEntries { get; set; }` | 获取或设置保留的最大历史命令条数（默认 `64`）。 |
| 属性 | `int MaxLogLines { get; set; }` | 获取或设置保留的最大纯文本日志行数（默认 `256`）。 |
| 属性 | `JoyButton GamepadTogglePrimaryButton { get; set; }` | 获取或设置手柄呼出控制台的主按键（默认左摇杆按下 `JoyButton.LeftStick`）。 |
| 属性 | `JoyButton GamepadToggleSecondaryButton { get; set; }` | 获取或设置手柄呼出控制台的辅助组合键（默认右摇杆按下 `JoyButton.RightStick`）； 设为 `JoyButton.Invalid` 时仅需单按 `GodotDebugConsoleOptions.GamepadTogglePrimaryButton` 即可切换。 |
| 属性 | `SlashCommandRegistry? Registry { get; set; }` | 获取或设置可选的内置同步斜杠命令注册表。 |
| 属性 | `string? ToggleActionName { get; set; }` | 获取或设置呼出/关闭控制台的 Godot 动作名称（为空时默认响应 `Key.Quoteleft`、`Key.Asciitilde` 与 `Key.F10`）。 |
| 属性 | `StyleBox? PanelStyle { get; set; }` | 获取或设置可选的自定义面板背景样式；为空时使用内置深色调试面板样式。 |

### `GodotDebugConsoleOverlay` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay}

`public class GodotDebugConsoleOverlay`

`GodotDebugConsoleOverlay` 的手柄切换、前缀补全与内置 `/help`、`/clear` 命令辅助实现。

> 控制台打开时会通过全屏 `MouseFilterEnum.Stop` 透明遮罩拦截全部 GUI 与 `Node._UnhandledInput(InputEvent)` 鼠标事件，并在 `Node._Input(InputEvent)` 阶段直接消费面板区域外的鼠标按下与移动事件； 面板区域内的鼠标事件会保留进入 Godot GUI 阶段以维持按钮、输入框与日志选择交互。若游戏世界脚本在 `Node._Input(InputEvent)` 直接监听鼠标点击，应同时订阅 `GodotDebugConsoleOverlay.OpenStateChanged` 或检查 `GodotDebugConsoleOverlay.IsOpen` 暂停世界输入。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleOverlay()` | — |
| 属性 | `bool IsOpen { get; }` | 获取控制台当前是否处于打开状态。 |
| 属性 | `Control? InputShieldPanel { get; }` | 获取输入拦截全屏遮罩节点（在视觉树构建完成后可用）。 |
| 属性 | `HBoxContainer? HeaderRow { get; }` | 获取控制台标题与工具按钮行容器（在视觉树构建完成后可用）。 |
| 属性 | `IReadOnlyList<string> CommandHistory { get; }` | 获取当前历史命令列表只读视图。 |
| 属性 | `IReadOnlyList<string> LogLines { get; }` | 获取当前缓冲的纯文本日志行只读视图。 |
| 属性 | `ItemList? SuggestionList { get; }` | 获取控制台命令补全列表控件（在视觉树构建完成后可用）。 |
| 属性 | `LineEdit? InputEdit { get; }` | 获取控制台命令输入框控件（在视觉树构建完成后可用）。 |
| 属性 | `PanelContainer? ConsolePanel { get; }` | 获取控制台主体面板容器（在视觉树构建完成后可用）。 |
| 属性 | `RichTextLabel? OutputView { get; }` | 获取控制台日志富文本输出控件（在视觉树构建完成后可用）。 |
| 方法 | `bool IsGamepadToggleChordTriggered(JoyButton pressedButton, JoyButton primaryButton, JoyButton secondaryButton, Func<JoyButton, bool> isButtonHeld)` | 判定手柄按键事件是否命中控制台切换单键或双键组合（纯托管可测试辅助）。 返回：命中切换组合时返回 `true`。 |
| 方法 | `string ApplySuggestionText(string? currentInput, GodotDebugConsoleSuggestion suggestion)` | 在保留用户输入命令前缀（包括前导 `/` 与已输入的命令及前序参数）的前提下应用补全建议（纯托管可测试辅助）。 返回：应用补全后的完整命令行文本。 |
| 方法 | `string FormatBuiltInHelpText(SlashCommandRegistry? registry, Func<SlashCommandDefinition, bool>? visibilityFilter, string? topic)` | 生成内置 `/help` 命令的帮助文本，自动合并内置命令与 `registry` 中可见命令（纯托管可测试辅助）。 返回：格式化后的帮助文本。 |
| 方法 | `string GetPlainTextLog()` | 返回所有缓冲日志拼接而成的纯文本。 返回：按换行符拼接的日志文本。 |
| 方法 | `Task<SlashCommandResult> SubmitCommandAsync(string rawInput)` | 提交并执行一行斜杠命令（可由 UI 回车或自动化验收脚本直接调用）。 返回：结构化命令执行结果。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void _ShortcutInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledKeyInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void AppendLine(string message, string hexColor)` | 向控制台输出一行带十六进制颜色的文本并写入纯文本环形缓冲。 |
| 方法 | `void ApplyConsoleTheme()` | 当控制台完成构建或调用 `GodotDebugConsoleOverlay.Configure(GodotDebugConsoleOptions)` 刷新样式后调用； 子类可覆写此钩子统一应用主题变体与自定义外观。 |
| 方法 | `void ApplyLabels(GodotDebugConsoleLabels labels)` | 更新控制台的可本地化文案（例如在语言切换回调中调用）。 |
| 方法 | `void ClearOutput()` | 清空控制台输出缓冲区与视图。 |
| 方法 | `void Close()` | 关闭控制台并恢复打开前的控件焦点。 |
| 方法 | `void Configure(GodotDebugConsoleOptions options)` | 使用新选项配置控制台，并刷新面板样式、快捷停靠插槽、文案与导出按钮可用状态。 |
| 方法 | `void OnConsoleBuilt()` | 当控制台内置视觉树构建完成后调用；子类可覆写此钩子挂载自定义补全浮窗、额外按钮或布局调整。 |
| 方法 | `void Open()` | 打开控制台并聚焦命令行输入框。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void Toggle()` | 切换控制台显隐状态。 |
| 事件 | `event EventHandler? OpenStateChanged` | 当控制台打开或关闭状态发生变化时触发；订阅方可通过 `GodotDebugConsoleOverlay.IsOpen` 读取最新状态。 |

### `GodotDebugConsoleOverlay.GodotInternal` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-godotinternal}

`protected static class GodotDebugConsoleOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotDebugConsoleOverlay.MethodName` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-methodname}

`public class GodotDebugConsoleOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _ShortcutInput` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName _UnhandledKeyInput` | — |
| 字段 | `static readonly StringName AcceptSelectedSuggestion` | — |
| 字段 | `static readonly StringName AppendLine` | — |
| 字段 | `static readonly StringName ApplyConsoleTheme` | — |
| 字段 | `static readonly StringName ApplyIncrementalOutputUpdate` | — |
| 字段 | `static readonly StringName ApplyPanelStyle` | — |
| 字段 | `static readonly StringName ApplyQuickDockSlot` | — |
| 字段 | `static readonly StringName BindControlSignals` | — |
| 字段 | `static readonly StringName BuildHeaderRow` | — |
| 字段 | `static readonly StringName BuildInputEdit` | — |
| 字段 | `static readonly StringName BuildOutputView` | — |
| 字段 | `static readonly StringName BuildSuggestionList` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName ClearOutput` | — |
| 字段 | `static readonly StringName Close` | — |
| 字段 | `static readonly StringName ContainsInnerWhitespace` | — |
| 字段 | `static readonly StringName CreateDefaultPanelStyle` | — |
| 字段 | `static readonly StringName FindLastWhitespaceIndex` | — |
| 字段 | `static readonly StringName FlushBufferedLinesToOutputView` | — |
| 字段 | `static readonly StringName FocusInputLine` | — |
| 字段 | `static readonly StringName GetPlainTextLog` | — |
| 字段 | `static readonly StringName HandleOpenKeyInput` | — |
| 字段 | `static readonly StringName HasActiveOutputSelection` | — |
| 字段 | `static readonly StringName HideSuggestions` | — |
| 字段 | `static readonly StringName IsActionToggleTriggered` | — |
| 字段 | `static readonly StringName IsDefaultToggleKey` | — |
| 字段 | `static readonly StringName IsFullLineReplacement` | — |
| 字段 | `static readonly StringName IsGamepadToggleEventTriggered` | — |
| 字段 | `static readonly StringName IsKeyboardToggleTriggered` | — |
| 字段 | `static readonly StringName IsPointInsideConsolePanel` | — |
| 字段 | `static readonly StringName MoveSuggestionSelection` | — |
| 字段 | `static readonly StringName NavigateHistory` | — |
| 字段 | `static readonly StringName OnConsoleBuilt` | — |
| 字段 | `static readonly StringName OnCopyPressed` | — |
| 字段 | `static readonly StringName OnExportPressed` | — |
| 字段 | `static readonly StringName OnInputSubmitted` | — |
| 字段 | `static readonly StringName OnSuggestionActivated` | — |
| 字段 | `static readonly StringName Open` | — |
| 字段 | `static readonly StringName RecordHistory` | — |
| 字段 | `static readonly StringName RefreshSuggestions` | — |
| 字段 | `static readonly StringName ResolveToggleActionName` | — |
| 字段 | `static readonly StringName SetButtonText` | — |
| 字段 | `static readonly StringName ShouldConsumeOpenInput` | — |
| 字段 | `static readonly StringName ShouldConsumeOpenMouseButton` | — |
| 字段 | `static readonly StringName Toggle` | — |
| 字段 | `static readonly StringName UnbindControlSignals` | — |

### `GodotDebugConsoleOverlay.PropertyName` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-propertyname}

`public class GodotDebugConsoleOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _cachedToggleAction` | — |
| 字段 | `static readonly StringName _cachedToggleActionName` | — |
| 字段 | `static readonly StringName _clearButton` | — |
| 字段 | `static readonly StringName _closeButton` | — |
| 字段 | `static readonly StringName _copyButton` | — |
| 字段 | `static readonly StringName _exportButton` | — |
| 字段 | `static readonly StringName _headerRow` | — |
| 字段 | `static readonly StringName _historyCursor` | — |
| 字段 | `static readonly StringName _historyDraft` | — |
| 字段 | `static readonly StringName _inputEdit` | — |
| 字段 | `static readonly StringName _inputShield` | — |
| 字段 | `static readonly StringName _mountedQuickDock` | — |
| 字段 | `static readonly StringName _outputView` | — |
| 字段 | `static readonly StringName _outputViewDirty` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _previousFocusOwner` | — |
| 字段 | `static readonly StringName _quickDockHost` | — |
| 字段 | `static readonly StringName _signalsBound` | — |
| 字段 | `static readonly StringName _suggestionList` | — |
| 字段 | `static readonly StringName _titleLabel` | — |
| 字段 | `static readonly StringName ConsolePanel` | — |
| 字段 | `static readonly StringName HeaderRow` | — |
| 字段 | `static readonly StringName InputEdit` | — |
| 字段 | `static readonly StringName InputShieldPanel` | — |
| 字段 | `static readonly StringName IsOpen` | — |
| 字段 | `static readonly StringName OutputView` | — |
| 字段 | `static readonly StringName SuggestionList` | — |

### `GodotDebugConsoleOverlay.SignalName` {#type-gframework-godot-acceptance-godotdebugconsoleoverlay-signalname}

`public class GodotDebugConsoleOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotDebugConsoleSuggestion` {#type-gframework-godot-acceptance-godotdebugconsolesuggestion}

`public sealed class GodotDebugConsoleSuggestion`

表示调试控制台输入补全浮窗中的单条候选建议项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleSuggestion(string InsertText, string? DisplayText, string? Description, bool AppendSpaceOnAccept)` | 表示调试控制台输入补全浮窗中的单条候选建议项。 |
| 属性 | `bool AppendSpaceOnAccept { get; init; }` | 采纳后是否自动追加空格以继续输入下一个参数。 |
| 属性 | `string InsertText { get; init; }` | 采纳该建议时写入输入框的文本。 |
| 属性 | `string? Description { get; init; }` | 可选的右侧说明文案。 |
| 属性 | `string? DisplayText { get; init; }` | 展示给用户的候选标签文本（为空时默认回退到 `InsertText`）。 |

### `GodotDevCommandResult` {#type-gframework-godot-acceptance-godotdevcommandresult}

`public sealed class GodotDevCommandResult`

表示宿主自定义开发脚本命令的执行结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevCommandResult(bool Succeeded, string? Message, string? ArtifactPath)` | 表示宿主自定义开发脚本命令的执行结果。 |
| 属性 | `bool Succeeded { get; init; }` | 命令是否成功执行。 |
| 属性 | `string? ArtifactPath { get; init; }` | 可选的产出物完整路径。 |
| 属性 | `string? Message { get; init; }` | 可选的状态或错误消息。 |
| 方法 | `GodotDevCommandResult Fail(string message)` | 创建失败结果。 返回：失败状态的命令结果。 |
| 方法 | `GodotDevCommandResult Ok(string? message, string? artifactPath)` | 创建成功结果。 返回：成功状态的命令结果。 |

### `GodotDevScriptCommand` {#type-gframework-godot-acceptance-godotdevscriptcommand}

`public sealed class GodotDevScriptCommand`

表示由 `GodotDevScriptParser` 解析出的单条开发脚本命令。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptCommand(int Index, string RawLine, string Verb, IReadOnlyList<string> Arguments)` | 表示由 `GodotDevScriptParser` 解析出的单条开发脚本命令。 |
| 属性 | `int Index { get; init; }` | 1-based 命令序号。 |
| 属性 | `IReadOnlyList<string> Arguments { get; init; }` | 命令参数列表。 |
| 属性 | `string RawLine { get; init; }` | 规范化后的原始命令文本。 |
| 属性 | `string Verb { get; init; }` | 命令动词（首个词元）。 |

### `GodotDevScriptOptions` {#type-gframework-godot-acceptance-godotdevscriptoptions}

`public sealed class GodotDevScriptOptions`

配置 `GodotDevScriptRunner` 的宿主回调、超时与报告输出选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptOptions()` | — |
| 属性 | `bool StopOnError { get; set; }` | 遇单步失败时是否立即中止后续步骤，默认 `true`。 注意：单步超时因底层宿主回调可能仍在运行，始终中止后续步骤以避免并发竞争。 |
| 属性 | `Func<CancellationToken, Task<string>>? DumpStateJsonAsync { get; set; }` | 宿主运行期状态 JSON 导出器，供内置 `dump-state` 命令调用。 |
| 属性 | `Func<Node>? ResolveAuditRoot { get; set; }` | 可选的 UI 审计根节点解析器；未指定时默认使用当前宿主节点。 |
| 属性 | `Func<string, IReadOnlyList<string>, CancellationToken, Task<GodotDevCommandResult>>? ExecuteCommandAsync { get; set; }` | 宿主自定义命令处理器；当命令动词非内置指令时调用。 |
| 属性 | `Func<UiReadabilityOptions>? ResolveUiReadabilityOptions { get; set; }` | 可选的 UI 可读性审计配置解析器，供内置 `ui-audit` 命令调用。 |
| 属性 | `string? ReportOutputPath { get; set; }` | 可选的结构化执行报告 JSON 输出路径。 |
| 属性 | `TimeSpan StepTimeout { get; set; }` | 单步命令的最大执行超时，默认 30 秒。 |

### `GodotDevScriptParser` {#type-gframework-godot-acceptance-godotdevscriptparser}

`public static class GodotDevScriptParser`

纯托管开发探测脚本词法解析器：支持分号与换行分隔、单双引号参数、转义与注释行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryParseWaitDuration(string? token, out int frames, out int milliseconds)` | 解析 `wait` 命令的时长参数（如 `30f`、`250ms` 或裸整数帧数 `10`）。 返回：格式有效且非负时返回 `true`。 |
| 方法 | `IReadOnlyList<GodotDevScriptCommand> Parse(string? script)` | 将脚本源码解析为按序编号的命令列表。 返回：不可变命令列表；空白脚本返回空列表。 |

### `GodotDevScriptReport` {#type-gframework-godot-acceptance-godotdevscriptreport}

`public sealed class GodotDevScriptReport`

汇总一次 `GodotDevScriptRunner` 脚本执行的完整报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptReport(int SchemaVersion, bool Ok, string GeneratedAtUtc, double TotalDurationMs, int PassedSteps, int FailedSteps, IReadOnlyList<GodotDevScriptStepResult> Steps)` | 汇总一次 `GodotDevScriptRunner` 脚本执行的完整报告。 |
| 属性 | `bool Ok { get; init; }` | 是否全部步骤均成功完成。 |
| 属性 | `double TotalDurationMs { get; init; }` | 脚本总耗时（毫秒）。 |
| 属性 | `int FailedSteps { get; init; }` | 失败步骤数。 |
| 属性 | `int PassedSteps { get; init; }` | 通过步骤数。 |
| 属性 | `int SchemaVersion { get; init; }` | 报告结构版本号。 |
| 属性 | `IReadOnlyList<GodotDevScriptStepResult> Steps { get; init; }` | 各步骤执行明细。 |
| 属性 | `string GeneratedAtUtc { get; init; }` | UTC ISO-8601 生成时间。 |
| 方法 | `string ToJson()` | 使用零反射 JSON 源生成上下文序列化当前报告。 返回：格式化后的 UTF-8 JSON 字符串。 |

### `GodotDevScriptRunner` {#type-gframework-godot-acceptance-godotdevscriptrunner}

`public static class GodotDevScriptRunner`

在 Godot 运行时宿主线程上执行非交互式开发探测脚本：串联帧等待、视口截图、UI 可读性审计、 宿主状态导出与自定义调试命令，并输出结构化 JSON 报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<GodotDevScriptReport> RunAsync(Node host, Viewport viewport, string script, GodotDevScriptOptions? options, CancellationToken cancellationToken)` | 按序执行脚本中的所有命令并返回结构化报告。 返回：包含所有步骤状态与产出物路径的执行报告。 |

### `GodotDevScriptStepResult` {#type-gframework-godot-acceptance-godotdevscriptstepresult}

`public sealed class GodotDevScriptStepResult`

记录开发脚本单步命令的执行状态、耗时与产出物。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptStepResult(int Index, string Command, bool Succeeded, double DurationMs, string? Message, string? ArtifactPath)` | 记录开发脚本单步命令的执行状态、耗时与产出物。 |
| 属性 | `bool Succeeded { get; init; }` | 该步骤是否成功。 |
| 属性 | `double DurationMs { get; init; }` | 步骤耗时（毫秒）。 |
| 属性 | `int Index { get; init; }` | 1-based 步骤序号。 |
| 属性 | `string Command { get; init; }` | 执行的原始命令文本。 |
| 属性 | `string? ArtifactPath { get; init; }` | 可选产出物路径。 |
| 属性 | `string? Message { get; init; }` | 可选输出或失败原因。 |

### `GodotDiagnosticsRootScope` {#type-gframework-godot-acceptance-godotdiagnosticsrootscope}

`public sealed class GodotDiagnosticsRootScope`

验收或常规运行期间的诊断根目录作用域： 在隔离冒烟模式下自动分配唯一临时目录并于 `GodotDiagnosticsRootScope.Dispose()` 时自动清理， 在常规模式下保留宿主持久目录而不误删用户数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDiagnosticsRootScope(string rootDirectory, bool isIsolated, bool autoCleanup)` | 初始化诊断根目录作用域。 |
| 属性 | `bool AutoCleanup { get; }` | 获取释放作用域时是否自动清理临时目录。 |
| 属性 | `bool IsDisposed { get; }` | 获取该作用域是否已完成释放。 |
| 属性 | `bool IsIsolated { get; }` | 获取该作用域是否创建于隔离验收/冒烟模式下。 |
| 属性 | `string RootDirectory { get; }` | 获取诊断根目录的规范物理路径。 |
| 方法 | `GodotDiagnosticsCoordinator CreateCoordinator(string appVersion, bool? skipEngineLogCollection, string? sessionId)` | 使用当前作用域目录创建一个 `GodotDiagnosticsCoordinator`； 隔离模式下默认跳过默认 `user://logs` 引擎日志采集，避免污染或读取本机历史日志。 返回：新的诊断协调器实例（调用方负责释放）。 |
| 方法 | `void Dispose()` | 幂等释放作用域；启用 `GodotDiagnosticsRootScope.AutoCleanup` 时尽力删除隔离临时目录并忽略文件占用异常。 |

### `GodotUiReadabilityProbe` {#type-gframework-godot-acceptance-godotuireadabilityprobe}

`public static class GodotUiReadabilityProbe`

在 Godot 场景树与渲染视口帧缓冲上执行自动化 UI 可读性审计：覆盖空屏、非祖先重叠、视口裁切、 文本截断、未本地化键名/禁用词、过小按钮目标、HUD 占屏比与 WCAG 2.1 像素对比度采样。

> 场景树遍历与视口截图读取必须在 Godot 主线程执行；内部正则表达式缓存为线程安全且带上限（128 条）的不可变只读 `Regex` 实例集合，超出上限的模式会直接按需编译且不写入缓存，避免长生命周期内存增长。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `FloatingPopoverGeometryResult ValidateFloatingPopoverGeometry(Control popover, Viewport? viewport, FloatingPopoverGeometryOptions? options)` | 校验单个浮动气泡/悬浮卡片控件的几何健康度（重排膨胀、留白占比与视口边界）。 返回：包含留白占比、长宽比与全部异常条目的结构化校验结果。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> AssertButtonChromeFit(Node root, float marginParityTolerancePx, IReadOnlyCollection<string>? ignoredSubtreeNames)` | 断言子树内所有可见交互按钮不存在九宫格/内容边距坍塌，且 `normal`/`hover`/`pressed`/`disabled` 样式边距保持一致。 返回：发现的所有按钮外观/边距异常问题列表；通过时为空列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> AssertNoCollapsedWrappedLabels(Node root, float minWrappedWidthPx, float verticalClipTolerancePx, IReadOnlyCollection<string>? ignoredSubtreeNames)` | 断言子树内所有开启自动换行的可见 `Label` 与 `RichTextLabel` 均未发生宽度坍塌或垂直内容裁切。 返回：发现的所有坍塌或垂直裁切问题列表；通过时为空列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> AssertSubpixelSafeBorders(Node root, float contentScaleFactor, float tolerancePx, IReadOnlyCollection<string>? ignoredSubtreeNames)` | 断言子树内所有带边框的可见控件在当前缩放倍率下均满足整像素边框与边界对齐要求。 返回：发现的所有亚像素边框问题列表；通过时为空列表。 |
| 方法 | `string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)` | 将 UI 可读性审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。 返回：人类可读的诊断报告文本。 |
| 方法 | `string GetControlNodePath(Node node)` | 获取节点的完整场景树路径；若节点尚未入树则回退拼接祖先链路径，避免仅上报裸节点名导致难以定位。 返回：规范化的完整层级路径字符串。 |
| 方法 | `string WriteManifest(string outputDirectory, Vector2I resolution, IReadOnlyList<UiAuditScreenEntry> screens)` | 将多画面审计结果序列化并写入目标目录下的 `audit_manifest.json`。 返回：落盘后的 `audit_manifest.json` 完整路径。 |
| 方法 | `UiAuditScreenEntry InspectScreen(Node auditRoot, Viewport viewport, string screenId, string? imagePath, UiReadabilityOptions? options, string? title, Image? capturedImage, IReadOnlyDictionary<string, string>? metadata)` | 对指定节点子树与当前视口图像执行完整可读性检查并返回结构化条目。 返回：包含所有检测指标与问题列表的审计条目。 |

### `IAcceptanceContext` {#type-gframework-godot-acceptance-iacceptancecontext}

`public interface IAcceptanceContext`

可注入 DI 容器的只读验收与命令行上下文契约，避免业务服务直接重复解析 `OS.GetCmdlineUserArgs()`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsIsolated { get; }` | 获取当前运行是否处于隔离验收模式（内存存储、静音与隔离网络/发现）。 |
| 属性 | `IReadOnlyList<string> Arguments { get; }` | 获取启动时捕获的只读用户命令行参数副本。 |
| 方法 | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | 按已声明的标志规格校验当前命令行参数，检测未知标志、缺失必需值及未预期的孤立位置参数。 返回：结构化校验结果。 |
| 方法 | `bool Has(string flag)` | 检查命令行参数中是否精确包含指定标志。 返回：包含时返回 `true`。 |
| 方法 | `string? Value(string flag)` | 读取紧跟在指定标志之后的非标志参数值；不存在或缺失值时返回 `null`。 返回：参数值或 `null`。 |

### `ModalTightnessAudit` {#type-gframework-godot-acceptance-modaltightnessaudit}

`public static class ModalTightnessAudit`

模态卡片紧致度与视口安全边距审计探针： 检测弹窗在 `720p + ExtraLarge` / `1280×800` 等紧凑视口下是否溢出、贴边过紧或出现过大空白浪费。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Evaluate(string nodePath, Rect2 modalCardRect, IReadOnlyList<Rect2> contentRects, Rect2 viewportRect, float minViewportMarginPx, float maxBlankRatio)` | 纯托管评估单个模态卡片的视口边距、越界裁切与内容留白占比。 返回：发现的所有紧致度或越界问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Evaluate(string nodePath, Rect2 modalCardRect, IReadOnlyList<Rect2> contentRects, Rect2 viewportRect, ModalTightnessAuditOptions? options)` | 使用结构化 `ModalTightnessAuditOptions` 纯托管评估单个模态卡片的紧致度、占屏比例与内容覆盖率。 返回：发现的所有紧致度、占屏比例或越界问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Inspect(Control modalCard, Viewport? viewport, float minViewportMarginPx, float maxBlankRatio)` | 检查实时模态卡片控件在当前视口下的紧致度与安全边距。 返回：发现的所有紧致度问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> InspectWithOptions(Control modalCard, ModalTightnessAuditOptions? options, Viewport? viewport)` | 使用结构化 `ModalTightnessAuditOptions` 检查实时模态卡片控件在当前视口下的紧致度与安全边距。 返回：发现的所有紧致度问题列表。 |
| 方法 | `string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)` | 将模态紧致度审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。 返回：人类可读的诊断报告文本。 |

### `ModalTightnessAuditOptions` {#type-gframework-godot-acceptance-modaltightnessauditoptions}

`public sealed class ModalTightnessAuditOptions`

配置 `ModalTightnessAudit` 的视口安全边距、留白比例与占屏上限选项，并提供面向常规桌面、 紧凑视口（720p / 1280×800）与严格验收的预设工厂。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModalTightnessAuditOptions()` | — |
| 属性 | `float MaxBlankRatio { get; set; }` | 获取或设置模态卡片内部允许的最大空白占比（`0..1`，默认 `0.72f`）。 |
| 属性 | `float MaxViewportHeightRatio { get; set; }` | 获取或设置模态卡片允许占据视口高度的最大比例（`0..1`，默认 `1.0f` 表示仅禁止越界）。 |
| 属性 | `float MaxViewportWidthRatio { get; set; }` | 获取或设置模态卡片允许占据视口宽度的最大比例（`0..1`，默认 `1.0f` 表示仅禁止越界）。 |
| 属性 | `float MinContentCoverageRatio { get; set; }` | 获取或设置模态卡片内可见内容覆盖面积的最低比例下限（`0..1`，默认 `0f` 表示关闭）。 |
| 属性 | `float MinViewportMarginPx { get; set; }` | 获取或设置模态卡片四边距离视口边缘的最低建议留白（像素，默认 `16f`）。 |
| 属性 | `IReadOnlyCollection<string> IgnoredControlNames { get; set; }` | 获取或设置扫描内容控件时跳过的节点名称集合。 |
| 方法 | `ModalTightnessAuditOptions CreateCompactViewport()` | 创建适用于 720p / 1280×800 与大字号缩放场景的紧凑视口模态紧致度预设。 返回：紧凑视口配置实例。 |
| 方法 | `ModalTightnessAuditOptions CreateDefault()` | 创建标准默认模态紧致度审计配置。 返回：默认配置实例。 |
| 方法 | `ModalTightnessAuditOptions CreateStrict()` | 创建用于 CI 严格视觉门禁的高标准模态紧致度预设。 返回：严格模式配置实例。 |

### `UiAuditManifest` {#type-gframework-godot-acceptance-uiauditmanifest}

`public sealed class UiAuditManifest`

多画面 UI 可读性审计清单根对象（落盘为 `audit_manifest.json`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiAuditManifest(int SchemaVersion, string Resolution, int ViewportWidth, int ViewportHeight, string GeneratedAtUtc, bool OverallPass, int TotalErrors, int TotalWarnings, IReadOnlyList<UiAuditScreenEntry> Screens)` | 多画面 UI 可读性审计清单根对象（落盘为 `audit_manifest.json`）。 |
| 属性 | `bool OverallPass { get; init; }` | 所有画面是否均通过可读性误差门禁。 |
| 属性 | `int SchemaVersion { get; init; }` | 审计清单格式版本号。 |
| 属性 | `int TotalErrors { get; init; }` | 所有画面累计发现的错误级问题数。 |
| 属性 | `int TotalWarnings { get; init; }` | 所有画面累计发现的警告级问题数。 |
| 属性 | `int ViewportHeight { get; init; }` | 审计视口高度（像素）。 |
| 属性 | `int ViewportWidth { get; init; }` | 审计视口宽度（像素）。 |
| 属性 | `IReadOnlyList<UiAuditScreenEntry> Screens { get; init; }` | 按采集顺序排列的各画面审计结果列表。 |
| 属性 | `string GeneratedAtUtc { get; init; }` | 清单生成时间的 ISO-8601 UTC 字符串。 |
| 属性 | `string Resolution { get; init; }` | 审计运行使用的分辨率标签（例如 `1920x1080`）。 |

### `UiAuditMatrix` {#type-gframework-godot-acceptance-uiauditmatrix}

`public static class UiAuditMatrix`

多分辨率 × 全局文字缩放档位 UI 验收矩阵生成器与顺序执行辅助器（纯托管，便于单元测试与自动化验收脚本复用）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IReadOnlyList<GodotTextScalePreset> DefaultTextScalePresets { get; }` | 获取默认覆盖的全部 `GodotTextScalePreset` 档位集合。 |
| 属性 | `IReadOnlyList<Vector2I> DefaultResolutions { get; }` | 获取默认常用桌面 16:9 验收分辨率集合（720p / 1080p / 1440p）。 |
| 方法 | `float ResolveDefaultScaleFactor(GodotTextScalePreset preset)` | 将内置 `GodotTextScalePreset` 映射为默认缩放倍率。 返回：对应的缩放系数。 |
| 方法 | `GodotTextScalePreset MapScaleFactorToNearestPreset(float scaleFactor)` | 将连续缩放系数映射至最接近的内置 `GodotTextScalePreset` 档位。 返回：最接近的档位枚举值。 |
| 方法 | `IReadOnlyList<UiAuditMatrixEntry> BuildMatrix(IEnumerable<Vector2I>? resolutions, IEnumerable<float> textScaleFactors)` | 使用显式浮点文字缩放倍率构造分辨率 × 缩放系数笛卡尔积矩阵。 返回：确定性顺序的矩阵条目只读列表。 |
| 方法 | `IReadOnlyList<UiAuditMatrixEntry> BuildMatrix(IEnumerable<Vector2I>? resolutions, IEnumerable<GodotTextScalePreset>? textScalePresets, Func<GodotTextScalePreset, float>? scaleFactorResolver)` | 构造分辨率 × `GodotTextScalePreset` 笛卡尔积矩阵，自动去重并跳过非法分辨率。 返回：确定性顺序的矩阵条目只读列表。 |
| 方法 | `Task<IReadOnlyList<UiAuditMatrixRunResult<TResult>>> RunMatrixAsync<TResult>(IReadOnlyList<UiAuditMatrixEntry> entries, Func<UiAuditMatrixEntry, CancellationToken, Task<TResult>> runner, CancellationToken cancellationToken)` | 顺序遍历矩阵中每个分辨率 × 文字缩放组合并执行验收回调（每次迭代前检查取消令牌）。 返回：按矩阵顺序返回的所有执行结果。 |

### `UiAuditMatrixEntry` {#type-gframework-godot-acceptance-uiauditmatrixentry}

`public sealed class UiAuditMatrixEntry`

表示多分辨率 × 文字缩放矩阵中的单个验收测试组合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiAuditMatrixEntry(Vector2I Resolution, GodotTextScalePreset TextScalePreset, float TextScaleFactor, string Label)` | 表示多分辨率 × 文字缩放矩阵中的单个验收测试组合。 |
| 属性 | `float TextScaleFactor { get; init; }` | 对应的数值缩放系数（例如 `1.0f`、`1.15f`、`1.30f`）。 |
| 属性 | `GodotTextScalePreset TextScalePreset { get; init; }` | 目标全局文字缩放档位。 |
| 属性 | `string Label { get; init; }` | 便于写入报告目录与清单的规范化组合标识（如 `1920x1080_Large_1.15x`）。 |
| 属性 | `Vector2I Resolution { get; init; }` | 目标逻辑或帧缓冲分辨率（像素）。 |

### `UiAuditMatrixRunResult<TResult>` {#type-gframework-godot-acceptance-uiauditmatrixrunresult-1}

`public sealed class UiAuditMatrixRunResult<TResult>`

多分辨率 × 文字缩放矩阵单次执行的配对结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiAuditMatrixRunResult(UiAuditMatrixEntry Entry, TResult Result)` | 多分辨率 × 文字缩放矩阵单次执行的配对结果。 |
| 属性 | `TResult Result { get; init; }` | 该单元执行得到的验收结果。 |
| 属性 | `UiAuditMatrixEntry Entry { get; init; }` | 对应的分辨率与文字缩放矩阵单元。 |

### `UiAuditScreenEntry` {#type-gframework-godot-acceptance-uiauditscreenentry}

`public sealed class UiAuditScreenEntry`

单个审计画面的完整布局、像素、对比度与可选业务元数据条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiAuditScreenEntry(string ScreenId, string FileName, string Title, int Width, int Height, long FileSizeBytes, bool IsNonBlank, double LumaStdDev, double NonBlackRatio, int DistinctSampledColors, double HudCoveragePercent, int VisibleControls, int VisibleLabels, int VisibleButtons, int OverlapCount, int ViewportClipCount, int LabelTruncationCount, int UnlocalizedKeyCount, int SmallButtonCount, UiContrastSummary Contrast, IReadOnlyList<UiReadabilityIssue> Issues, IReadOnlyDictionary<string, string>? Metadata)` | 单个审计画面的完整布局、像素、对比度与可选业务元数据条目。 |
| 属性 | `bool IsNonBlank { get; init; }` | 截图是否包含有效非纯色画面内容。 |
| 属性 | `double HudCoveragePercent { get; init; }` | 可见 HUD 控件占视口面积百分比。 |
| 属性 | `double LumaStdDev { get; init; }` | 采样像素亮度标准差。 |
| 属性 | `double NonBlackRatio { get; init; }` | 非纯黑采样像素占比（0.0–1.0）。 |
| 属性 | `int DistinctSampledColors { get; init; }` | 采样区域内的独立颜色数量。 |
| 属性 | `int Height { get; init; }` | 截图像素高度。 |
| 属性 | `int LabelTruncationCount { get; init; }` | 文本发生截断的标签数量。 |
| 属性 | `int OverlapCount { get; init; }` | 检测到的非预期控件重叠数量。 |
| 属性 | `int SmallButtonCount { get; init; }` | 点击区域小于最小触控/易读阈值的按钮数量。 |
| 属性 | `int UnlocalizedKeyCount { get; init; }` | 疑似未本地化的原始键文本数量。 |
| 属性 | `int ViewportClipCount { get; init; }` | 超出视口边界被裁切的控件数量。 |
| 属性 | `int VisibleButtons { get; init; }` | 当前画面中可见按钮总数。 |
| 属性 | `int VisibleControls { get; init; }` | 当前画面中可见控件总数。 |
| 属性 | `int VisibleLabels { get; init; }` | 当前画面中可见标签总数。 |
| 属性 | `int Width { get; init; }` | 截图像素宽度。 |
| 属性 | `IReadOnlyDictionary<string, string>? Metadata { get; init; }` | 可选的附加业务元数据键值对。 |
| 属性 | `IReadOnlyList<UiReadabilityIssue> Issues { get; init; }` | 当前画面检测到的全部可读性问题明细。 |
| 属性 | `long FileSizeBytes { get; init; }` | 截图文件大小（字节）。 |
| 属性 | `string FileName { get; init; }` | 导出的截图文件名。 |
| 属性 | `string ScreenId { get; init; }` | 画面稳定标识符。 |
| 属性 | `string Title { get; init; }` | 用于人类审计报告的画面标题。 |
| 属性 | `UiContrastSummary Contrast { get; init; }` | 画面前景与背景文字对比度汇总指标。 |

### `UiBorderAuditOptions` {#type-gframework-godot-acceptance-uiborderauditoptions}

`public sealed class UiBorderAuditOptions`

配置 `UiBorderAuditProbe` 的边框缩放容差、圆角裁剪比例、九宫格与聚焦环开关及同层边框重叠阈值， 提供默认、高 DPI 与严格验收三套预设。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiBorderAuditOptions()` | — |
| 属性 | `bool CheckButtonChromeFit { get; set; }` | 获取或设置是否检查按钮九宫格与状态边距一致性（默认 `true`）。 |
| 属性 | `bool CheckCornerRadiusOverflow { get; set; }` | 获取或设置是否检查圆角半径越界或相邻圆角碰撞裁剪（默认 `true`）。 |
| 属性 | `bool CheckFocusRingHollow { get; set; }` | 获取或设置是否检查按钮聚焦框为空心描边 `UIB006`（默认 `true`）。 |
| 属性 | `bool CheckSiblingBorderOverlap { get; set; }` | 获取或设置是否检查同层相邻带边框面板的重叠冲突（默认 `true`）。 |
| 属性 | `bool CheckStationaryClipOverflow { get; set; }` | 获取或设置是否检查非滚动、非动画态静止 `ClipContents = true` 祖先对内部文本/交互子控件的静默裁切（默认 `false`，在 `UiBorderAuditOptions.CreateStrict()` 中启用）。 |
| 属性 | `bool CheckSubpixelBorders { get; set; }` | 获取或设置是否检查亚像素边框与整像素位置对齐（默认 `true`）。 |
| 属性 | `float ButtonMarginParityTolerancePx { get; set; }` | 获取或设置按钮多状态内容边距差异容差（像素，默认 `0.5f`）。 |
| 属性 | `float ClipOverflowTolerancePx { get; set; }` | 获取或设置静止 `ClipContents` 越界检测的像素容差（像素，默认 `2f`）。 |
| 属性 | `float ContentScaleFactor { get; set; }` | 获取或设置有效内容/像素缩放系数（默认 `1f`）。 |
| 属性 | `float MaxCornerRadiusRatio { get; set; }` | 获取或设置单个圆角半径占控件最短边长的最大建议比例（默认 `0.5f`）。 |
| 属性 | `float OverlapThreshold { get; set; }` | 获取或设置相邻边框面板触发重叠告警的交集面积占比阈值（默认 `0.05f`）。 |
| 属性 | `float SubpixelTolerancePx { get; set; }` | 获取或设置亚像素边框与坐标整像素对齐容差（像素，默认 `0.01f`）。 |
| 属性 | `IReadOnlyCollection<string> ExemptClipHostNames { get; set; }` | 获取或设置按节点名称豁免静止 `ClipContents` 裁剪检查的宿主白名单（例如自定义视口/画布容器）。 |
| 属性 | `IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; }` | 获取或设置跳过检查的子树节点名称集合。 |
| 属性 | `string ClipExemptMetaKey { get; set; }` | 获取或设置用于声明节点豁免静止 `ClipContents` 越界检测的 Godot 元数据键名（默认 `"gf_clip_exempt"`）。 |
| 方法 | `UiBorderAuditOptions CreateDefault()` | 创建标准默认 UI 边框审计配置。 返回：默认配置实例。 |
| 方法 | `UiBorderAuditOptions CreateHighDpi(float contentScaleFactor)` | 创建适用于高 DPI / 非整倍缩放显示环境的 UI 边框审计预设。 返回：高 DPI 配置实例。 |
| 方法 | `UiBorderAuditOptions CreateStrict()` | 创建用于 CI 严格视觉门禁的 UI 边框审计预设。 返回：严格模式配置实例。 |

### `UiBorderAuditProbe` {#type-gframework-godot-acceptance-uiborderauditprobe}

`public static class UiBorderAuditProbe`

统一 UI 边框、九宫格与空心聚焦环（`UIB001`–`UIB006`）运行态审计探针： 纯托管核心规则支持 NUnit 离线单元测试，场景树遍历入口可在 Godot 冒烟与视觉验收中直接调用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<UiReadabilityIssue> EvaluateBorderBox(string nodePath, Rect2 globalRect, UiBoxMargins borderMargins, UiBoxMargins contentMargins, UiBoxMargins? patchMargins, bool focusDrawsCenter, float contentScaleFactor, float tolerancePx)` | 对单个控件的边框、九宫格切片与聚焦环样式执行纯托管规则校验（覆盖亚像素边宽、九宫格坍塌与实心聚焦遮挡 `UIB006`）。 返回：发现的所有边框与九宫格问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> EvaluateBorderBoxWithOptions(string nodePath, Rect2 globalRect, UiBoxMargins borderMargins, UiBoxMargins contentMargins, UiBorderAuditOptions? options, UiBoxMargins? patchMargins, UiBoxMargins? cornerRadii, bool focusDrawsCenter)` | 使用结构化 `UiBorderAuditOptions` 对单个控件的边框、圆角裁剪、九宫格切片与聚焦环执行纯托管规则校验。 返回：发现的所有边框、圆角与九宫格问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> EvaluateSiblingBorderOverlaps(IReadOnlyList<UiOverlapCandidate<string>> borderedBoxes, UiBorderAuditOptions? options)` | 检测同一渲染作用域内相邻带边框容器是否存在超出阈值的重叠冲突（纯托管可测试辅助）。 返回：发现的所有边框重叠问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Inspect(Node root, float contentScaleFactor, float tolerancePx, IReadOnlyCollection<string>? ignoredSubtreeNames)` | 扫描场景子树内全部可见面板与按钮，综合检测亚像素边框、九宫格坍塌与实心聚焦框（`UIB006`）。 返回：发现的所有边框合规问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> Inspect(Node root, UiBorderAuditOptions? options)` | 使用结构化 `UiBorderAuditOptions` 扫描场景子树内全部可见面板与按钮的边框、圆角、九宫格、聚焦环与重叠合规性。 返回：发现的所有边框合规问题列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> InspectStationaryClipOverflow(Node root, UiBorderAuditOptions? options)` | 扫描场景子树内全部可见交互与文本控件，检测静止态非滚动 `ClipContents = true` 祖先导致的静默裁切越界。 自动跳过内置滚动/编辑控件、正处于过渡动画中的 `GodotCollapsibleContainer`、携带豁免元数据或位于名称白名单中的宿主。 返回：发现的所有静止态裁剪越界问题列表。 |
| 方法 | `string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)` | 将边框审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。 返回：人类可读的诊断报告文本。 |
| 方法 | `UiReadabilityIssue? EvaluateStationaryClipOverflow(string childPath, Rect2 childRect, string clipHostPath, Rect2 clipHostRect, float tolerancePx)` | 评估单个子控件的全局矩形是否超出其静止态 `ClipContents = true` 祖先裁剪边界（纯托管可测试辅助）。 返回：存在越界裁切时返回严重级别为 `error` 的 `UiReadabilityIssue`；合规时返回 `null`。 |

### `UiBoxMargins` {#type-gframework-godot-acceptance-uiboxmargins}

`public readonly struct UiBoxMargins`

表示控件样式盒或九宫格贴图的四边像素边距（左、上、右、下）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiBoxMargins(float Left, float Top, float Right, float Bottom)` | 表示控件样式盒或九宫格贴图的四边像素边距（左、上、右、下）。 |
| 属性 | `float Bottom { get; init; }` | 下边距（像素）。 |
| 属性 | `float HorizontalTotal { get; }` | 获取水平边距总和（`Left + Right`）。 |
| 属性 | `float Left { get; init; }` | 左边距（像素）。 |
| 属性 | `float Right { get; init; }` | 右边距（像素）。 |
| 属性 | `float Top { get; init; }` | 上边距（像素）。 |
| 属性 | `float VerticalTotal { get; }` | 获取垂直边距总和（`Top + Bottom`）。 |

### `UiContrastSummary` {#type-gframework-godot-acceptance-uicontrastsummary}

`public sealed class UiContrastSummary`

单帧渲染图 WCAG 2.1 对比度采样汇总。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiContrastSummary(int EvaluatedLabels, double MinContrastRatio, double MeanContrastRatio, int LowContrastCount, int CriticalContrastCount)` | 单帧渲染图 WCAG 2.1 对比度采样汇总。 |
| 属性 | `double MeanContrastRatio { get; init; }` | 采样到的平均对比度比值（无样本时为 `0`）。 |
| 属性 | `double MinContrastRatio { get; init; }` | 采样到的最低对比度比值（无样本时为 `0`）。 |
| 属性 | `int CriticalContrastCount { get; init; }` | 低于严重低对比度阈值的标签数。 |
| 属性 | `int EvaluatedLabels { get; init; }` | 参与对比度采样的可见文本标签数量。 |
| 属性 | `int LowContrastCount { get; init; }` | 低于最低可读阈值的标签数。 |

### `UiOverlapCandidate<TTag>` {#type-gframework-godot-acceptance-uioverlapcandidate-1}

`public readonly struct UiOverlapCandidate<TTag>`

表示按 `CanvasLayer` 或可见分组作用域划分的重叠检查候选控件条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiOverlapCandidate(TTag Tag, string ScopeKey, Rect2 Rect)` | 表示按 `CanvasLayer` 或可见分组作用域划分的重叠检查候选控件条目。 |
| 属性 | `Rect2 Rect { get; init; }` | 控件的全局屏幕矩形。 |
| 属性 | `string ScopeKey { get; init; }` | 所属渲染层或可见分组键；仅相同作用域键的控件之间才会判定重叠。 |
| 属性 | `TTag Tag { get; init; }` | 候选控件标识载荷。 |

### `UiReadabilityAnalyzer` {#type-gframework-godot-acceptance-uireadabilityanalyzer}

`public static class UiReadabilityAnalyzer`

纯托管 UI 可读性几何与像素指标计算内核，与原生场景树解耦，便于单元测试与跨工程复用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsFontSizeTooSmall(int effectiveFontSizePx, int? minFontSizePx)` | 判定文本控件有效字号是否低于可选最小可读字号下限。 返回：低于下限时返回 `true`。 |
| 方法 | `bool IsHudCoverageExceeded(double coveragePercent, double? maxCoveragePercent)` | 判定 HUD 占屏百分比是否超过可选上限阈值。 返回：超过上限时返回 `true`。 |
| 方法 | `bool IsLineLengthExceeded(string? text, int? maxLineLengthChars)` | 判定未自动换行的单行文本是否超过可选最大行长上限。 返回：任一行超过上限时返回 `true`。 |
| 方法 | `bool IsOutsideViewport(Rect2 controlRect, Rect2 viewportRect, float tolerancePx)` | 判断控件矩形是否超出视口可见边界（允许指定像素容差）。 返回：超出任一边界时返回 `true`。 |
| 方法 | `double ComputeContrastRatio(double luminanceA, double luminanceB)` | 按 WCAG 2.1 公式计算两种相对亮度之间的对比度比值（范围 `[1, 21]`）。 返回：对比度比值。 |
| 方法 | `double ComputeHudCoveragePercent(IReadOnlyList<Rect2> hudRects, Rect2 viewportRect)` | 通过均匀网格并集采样估算一组 HUD 区域占据视口面积的百分比（避免重叠面板重复计数）。 返回：HUD 覆盖百分比（`0..100`）。 |
| 方法 | `double ComputeRelativeLuminance(Color color)` | 按 WCAG 2.1 定义将 sRGB 颜色转换为线性相对亮度（范围 `[0, 1]`）。 返回：相对亮度值。 |
| 方法 | `float ComputeEffectiveLineHeight(int effectiveFontSizePx, float measuredLineHeightPx, float fontHeightPx, float lineSpacingPx)` | 基于实测渲染行高（优先 `Label.GetLineHeight()`，次选 `Font.GetHeight(fontSize)`，最后回退字号）与有效行间距， 计算多行文本控件的真实基线行高（纯托管可测试辅助）。 返回：真实渲染行高（像素）；无法解析有效基准高度时返回 `0f`。 |
| 方法 | `float ComputeOverlapRatio(Rect2 first, Rect2 second)` | 计算两个矩形的交集面积占较小矩形面积的比例（范围 `[0, 1]`）。 返回：重叠比例；任一矩形面积非正或无交集时返回 `0`。 |
| 方法 | `FloatingPopoverGeometryResult ValidateFloatingPopoverGeometry(string nodePath, Rect2 popoverRect, IReadOnlyList<Rect2> contentRects, Rect2 viewportRect, FloatingPopoverGeometryOptions? options)` | 校验浮动气泡/悬浮卡片（Tooltip、右键菜单、检查卡）的几何质量，检测重排膨胀、过高留白占比与视口越界（纯托管可测试辅助）。 返回：包含留白占比、长宽比与全部异常条目的结构化结果。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> CheckCollapsedWrappedLabel(string nodePath, string? text, Vector2 actualSize, float requiredContentHeight, int fontSizePx, bool isAutowrapped, bool isScrollable, float minWrappedWidthPx, float verticalClipTolerancePx)` | 检查开启自动换行的文本控件是否发生宽度坍塌（零宽或单字竖排）或垂直方向内容裁切（纯托管可测试辅助）。 返回：发现的坍塌或垂直裁切问题列表；通过时为空列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> CheckSubpixelSafeBorder(string nodePath, Rect2 globalRect, UiBoxMargins borderMargins, float contentScaleFactor, float tolerancePx)` | 检查控件全局矩形与四边边框宽度在指定缩放因子下是否保持整像素安全（避免 1px 细线消失或亚像素模糊，纯托管可测试辅助）。 返回：发现的亚像素边框问题列表；通过时为空列表。 |
| 方法 | `IReadOnlyList<UiReadabilityIssue> ValidateButtonChromeFit(string nodePath, Vector2 buttonSize, UiBoxMargins normalContentMargins, UiBoxMargins? patchMargins, IReadOnlyDictionary<string, UiBoxMargins>? stateContentMargins, float marginParityTolerancePx)` | 检查按钮尺寸与九宫格贴图/内容边距是否发生坍塌，并校验 `normal` 与其它交互状态样式盒的边距一致性（纯托管可测试辅助）。 返回：发现的按钮边框/九宫格异常列表；通过时为空列表。 |
| 方法 | `IReadOnlyList<ValueTuple<TTag, TTag, float>> FindOverlappingPairs<TTag>(IReadOnlyList<UiOverlapCandidate<TTag>> candidates, float overlapThreshold, Func<TTag, TTag, bool>? isExempt)` | 仅在同一渲染层/可见分组作用域键（`UiOverlapCandidate<T>.ScopeKey`）内部检测重叠超过阈值的控件对（纯托管可测试辅助）。 返回：命中的重叠对及其交集占比列表。 |
| 方法 | `string? FindForbiddenTextToken(string? text, IReadOnlyList<Regex> rawKeyRegexes, IReadOnlyList<string> forbiddenSubstrings)` | 检查可见文本是否命中未本地化键名正则或禁用子串。 返回：命中的首个违规标记；未命中时返回 `null`。 |
| 方法 | `UiReadabilityIssue? CheckLineHeightRatio(string nodePath, int fontSizePx, float lineHeightPx, float? minLineHeightRatio)` | 检查多行文本控件的有效行高与字号比值是否低于可读性下限（纯托管可测试辅助）。 返回：发现行距过紧时返回告警条目；否则返回 `null`。 |
| 方法 | `ValueTuple<bool, double, double, int> AnalyzePixelBlankness(ReadOnlySpan<Color> sampledPixels, double minLumaStdDev, double minNonBlackRatio)` | 统计抽样像素的亮度标准差、非黑像素占比与量化色数，用于判定渲染帧是否为空屏或纯黑屏。 返回：包含非空判定、亮度标准差、非黑比例与量化色数的元组。 |

### `UiReadabilityIssue` {#type-gframework-godot-acceptance-uireadabilityissue}

`public sealed class UiReadabilityIssue`

单条 UI 可读性或布局检测记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiReadabilityIssue(string Severity, string Category, string NodePath, string Message)` | 单条 UI 可读性或布局检测记录。 |
| 属性 | `string Category { get; init; }` | 问题分类（例如 `blank_frame`、`overlap`、`viewport_clip`、`truncation`、`unlocalized`、`small_target`、`contrast`）。 |
| 属性 | `string Message { get; init; }` | 简洁可诊断的问题说明。 |
| 属性 | `string NodePath { get; init; }` | 触发问题的节点路径或区域标识。 |
| 属性 | `string Severity { get; init; }` | 严重级别：`"error"` 或 `"warning"`。 |

### `UiReadabilityOptions` {#type-gframework-godot-acceptance-uireadabilityoptions}

`public sealed class UiReadabilityOptions`

配置 `GodotUiReadabilityProbe` 的检测阈值、作用域过滤与文本规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiReadabilityOptions()` | — |
| 属性 | `bool CheckButtonChromeFit { get; set; }` | 是否在 `GodotUiReadabilityProbe.InspectScreen(Node, Viewport, string, string, UiReadabilityOptions, string, Image, IReadOnlyDictionary<string, string>)` 中同时执行按钮九宫格贴合与多状态边距一致性断言，默认 `false`。 |
| 属性 | `bool CheckCollapsedWrappedLabels { get; set; }` | 是否在 `GodotUiReadabilityProbe.InspectScreen(Node, Viewport, string, string, UiReadabilityOptions, string, Image, IReadOnlyDictionary<string, string>)` 中同时执行自动换行标签坍塌与垂直裁切断言，默认 `false`。 |
| 属性 | `bool CheckSubpixelSafeBorders { get; set; }` | 是否在 `GodotUiReadabilityProbe.InspectScreen(Node, Viewport, string, string, UiReadabilityOptions, string, Image, IReadOnlyDictionary<string, string>)` 中同时执行亚像素安全边框断言，默认 `false`。 |
| 属性 | `bool DisallowEmptyInteractiveLabels { get; set; }` | 是否禁止可见且未禁用的无图标按钮显示空白文案，默认 `false`。 |
| 属性 | `bool RequireFocusVisibleOnInteractive { get; set; }` | 是否要求所有可见且未禁用的交互按钮开启焦点模式（非 `FocusModeEnum.None`），默认 `false`。 |
| 属性 | `bool ScopeOverlapsByCanvasLayer { get; set; }` | 是否将非祖先重叠检查限定在同一个 `CanvasLayer` / 可见渲染层分组内（默认 `true`）， 避免不同层级浮层与底层 HUD 之间产生误报。 |
| 属性 | `bool SkipScrollClippedControls { get; set; }` | 是否跳过位于 `ScrollContainer` 可视区之外的裁剪控件，默认 `true`。 |
| 属性 | `double CriticalWcagContrast { get; set; }` | 文本 WCAG 2.1 严重低对比度阈值，默认 `2.0`。 |
| 属性 | `double MinBlankLumaStdDev { get; set; }` | 判定渲染帧非纯色/非空屏的最低亮度标准差，默认 `0.008`。 |
| 属性 | `double MinNonBlackRatio { get; set; }` | 判定渲染帧非黑屏的最低非黑像素比例，默认 `0.01`。 |
| 属性 | `double MinWcagContrast { get; set; }` | 文本 WCAG 2.1 最低可读对比度告警阈值，默认 `3.0`。 |
| 属性 | `double? MaxHudCoveragePercent { get; set; }` | 可选的 HUD 最大屏幕占比阈值（百分比，如 `35.0`）；启用后若 `HudCoveragePercent` 超出该阈值将上报 `hud_coverage_exceeded` 错误。 |
| 属性 | `float ButtonChromeMarginParityTolerancePx { get; set; }` | 按钮 `normal`/`hover`/`pressed`/`disabled` 样式盒内容边距差异容差（像素，默认 `0.5f`）。 |
| 属性 | `float CollapsedLabelVerticalClipTolerancePx { get; set; }` | 自动换行文本控件垂直裁切判定容差（像素，默认 `2f`）。 |
| 属性 | `float MinButtonHeight { get; set; }` | 交互按钮最小建议高度（像素），默认 `22f`。 |
| 属性 | `float MinButtonWidth { get; set; }` | 交互按钮最小建议宽度（像素），默认 `24f`。 |
| 属性 | `float MinWrappedLabelWidthPx { get; set; }` | 自动换行文本控件允许的最小有效宽度（像素，默认 `24f`）。 |
| 属性 | `float OverlapThreshold { get; set; }` | 非祖先控件交集面积占较小控件面积的告警阈值，默认 `0.15f`（15%）。 |
| 属性 | `float SubpixelBorderTolerancePx { get; set; }` | 亚像素边框与整像素坐标对齐判定的容差（像素，默认 `0.01f`）。 |
| 属性 | `float TruncationTolerancePx { get; set; }` | 标签最小尺寸超过实际尺寸的截断判定容差，默认 `2f`。 |
| 属性 | `float ViewportClipTolerancePx { get; set; }` | 视口边界裁切检测的像素容差，默认 `2f`。 |
| 属性 | `float? MinLineHeightRatio { get; set; }` | 可选的多行文本最小行高/字号比下限（例如 `1.12f`）；启用后若有效行高比低于该值将上报 `line_height_too_tight` 告警。 |
| 属性 | `Func<Control, bool>? OverlapCandidateFilter { get; set; }` | 可选的重叠检查候选控件过滤器；非空时替代默认叶控件集合以决定参与重叠检查的可见控件。 |
| 属性 | `Func<Control, Control, bool>? OverlapExemption { get; set; }` | 可选的重叠豁免谓词；返回 `true` 时忽略指定两个控件之间的预期重叠（如容器背景与覆盖瓦片）。 |
| 属性 | `int? MaxTextLineLengthChars { get; set; }` | 可选的未换行单行标签最大字符长度上限（如 `120`）；启用后超出上限的可见标签将上报 `line_too_long` 告警。 |
| 属性 | `int? MinFontSizePx { get; set; }` | 可选的最小可见字号下限（像素，如 `12`）；启用后若可见文本控件有效字号低于该值将上报 `font_too_small` 告警。 |
| 属性 | `IReadOnlyCollection<string> HudRegionNames { get; set; }` | 用于统计 HUD 屏幕占比的顶层区域节点名称列表（为空时跳过占比统计）。 |
| 属性 | `IReadOnlyCollection<string> IgnoredControlNames { get; set; }` | 跳过重叠/裁切检查的结构性容器或全屏遮罩节点名称列表。 |
| 属性 | `IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; }` | 跳过重叠/裁切检查的子树根节点名称列表（匹配节点本身及其全部后代均跳过检查）。 |
| 属性 | `IReadOnlyCollection<string> ModalScopeNames { get; set; }` | 按优先级顺序排列的模态覆盖层节点名称列表；匹配首个当前可见的模态子树，避免被遮挡底层控件产生误报。 |
| 属性 | `IReadOnlyList<string> ForbiddenSubstrings { get; set; }` | 禁止出现在玩家可见文本中的原始子串列表（例如占位符或内部开发术语）。 |
| 属性 | `IReadOnlyList<string> RawKeyRegexPatterns { get; set; }` | 用于检测未本地化原始键名的正则表达式列表（例如 `\bl10n\.[a-z0-9_.]+\b`）。 |
| 方法 | `UiReadabilityOptions CreateCompactViewport()` | 创建面向 720p / 1280×800 与高字号缩放视口的紧凑画面可读性预设（同时开启 HUD 占屏上限、边框与按钮九宫格检查）。 返回：紧凑视口预设实例。 |
| 方法 | `UiReadabilityOptions CreateDefault()` | 创建标准默认可读性探针配置（保持向后兼容默认阈值）。 返回：默认配置实例。 |
| 方法 | `UiReadabilityOptions CreateDesktopStandard()` | 创建面向常规 1080p 桌面画面的可读性审计预设（启用最小字号、WCAG 4.5 对比度、行高比与自动换行坍塌检测）。 返回：桌面标准预设实例。 |
| 方法 | `UiReadabilityOptions CreateStrictAccessibility()` | 创建面向 CI 严格无障碍门禁的全量可读性预设（强制焦点可见、禁止空白按钮文案、WCAG AA 对比度与完整几何检查）。 返回：严格无障碍预设实例。 |
