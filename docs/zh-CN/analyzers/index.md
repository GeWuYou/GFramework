---
title: "静态分析器"
description: "通过 .editorconfig 配置单文件/partial 规模、分层依赖边界、组合根与生命周期静态分析。"
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "GF_Size_001"
  - "GF_Arch_001"
  - "GF_Arch_002"
  - "GF_Life_001"
  - "GF_Life_002"
  - "GF_Life_003"
  - "GF_Life_004"
  - "GF_Life_005"
  - "GF_Reflect_001"
  - "GF_Godot_003"
  - "GF_Godot_004"
  - "GF_Godot_005"
  - "GF_Godot_006"
  - "GF_Godot_007"
  - "GF_Godot_008"
  - "GF_Godot_009"
  - "GF_Det_001"
difficulty: "intermediate"
---

# 静态分析器 {#overview}

真正让上线游戏返工的往往不是语法错误，而是能一路瞒过本地试玩、直到特定切场景或发布构建才爆雷的隐蔽缺陷：忘记释放的事件订阅回调落到已销毁的 `Control` 上、在 Godot 节点异步方法里误写 `.ConfigureAwait(false)` 导致续体掉到线程池后操作 `Label`、只调 `SetAnchorsPreset` 造成换分辨率后遮罩塌陷、硬编码 `InputMap` 动作字符串（`GF_Godot_002` 会捕获与已生成 `InputActions` 常量匹配的字面量，而非未知的拼写错误字符串，防止动作改名后静默失效），或在 `_Process` 热路径里随手写了 LINQ 引发间歇性 GC 卡顿。

`GeWuYou.GFramework.Analyzers` 会在你**按下 F5 之前**就把这些隐患直接标红。Godot 4.8 项目可一键开启 `GodotStrict` 预设，纯 C# / NativeAOT 模拟层可开启 `CoreAot` 预设，完整的 Godot + NativeAOT 游戏仓库可直接使用 `GodotGameStrict` 预设，高频 8 类问题还自带 IDE 一键 CodeFix 自动修复。

该包是纯编译期 Roslyn 分析器（`PrivateAssets="all"`），不携带运行时程序集，也不会向消费工程引入运行时传递依赖。分析器通过编译上下文动态解析 GFramework 与 Godot 符号，因此可独立安装到不同版本的 GFramework 或纯 C# 项目中。

```mermaid
flowchart TD
    EC[".editorconfig 规则与分层范围"] --> ANA["GeWuYou.GFramework.Analyzers (编译期 Roslyn)"]
    SRC["C# 编译单元"] --> ANA
    ANA --> SZ["文件与分部规模约束 (GF_Size_001..004)"]
    ANA --> AR["分层依赖与组合根边界 (GF_Arch_001..002)"]
    ANA --> LF["资源租约、事件与上下文安全 (GF_Life_001..005)"]
    ANA --> GD["GFramework.Godot 规范守卫 (GF_Godot_001..009)"]
    ANA --> RF["编译期反射门禁 (GF_Reflect_001)"]
    ANA --> DT["GFramework.Determinism 确定性守卫 (GF_Det_001)"]
    ANA --> CF["配置项合法性检查 (GF_Config_001)"]
```

## 安装 {#install}

在消费项目或解决方案根 `Directory.Build.props` 中添加包引用：

```bash
dotnet add package GeWuYou.GFramework.Analyzers
```

使用集中包管理（`Directory.Packages.props`）时，可在 `Directory.Build.props` 中统一引入而无需重复声明版本号：

```xml
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Analyzers">
    <PrivateAssets>all</PrivateAssets>
    <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
  </PackageReference>
</ItemGroup>
```

## 诊断规则 {#rules}

| 诊断 ID | 分类 | 默认级别 | 激活条件 | 说明 |
| --- | --- | --- | --- | --- |
| <a id="gf-size-001"></a>`GF_Size_001` | `GFramework.Size` | `Warning` | 配置 `gframework_size.max_file_lines > 0` | 检查非生成 C# 单文件行数上限（默认物理行数，与 `wc -l` 对齐） |
| <a id="gf-size-002"></a>`GF_Size_002` | `GFramework.Size` | `Warning` | 显式分部上限或继承单文件行数限制 | 按 Roslyn 类型符号汇总跨文件 `partial` 类型的总行数与文件数 |
| <a id="gf-size-003"></a>`GF_Size_003` | `GFramework.Size` | `Warning` | 默认启用 | 禁止无语义机械编号拆分文件名（如 `Foo.Part1.cs`、`Foo_part2.cs`） |
| <a id="gf-size-004"></a>`GF_Size_004` | `GFramework.Size` | `Warning` | 在 ItemGroup 中加入 `<AdditionalFiles Include="GFramework.Partials.txt" />` | 每行填写类型元数据名和相对清单的源文件路径，如 `Demo.Run\|Logic/Run.cs`。逐项核对非生成代码的声明文件。 |
| <a id="gf-arch-001"></a>`GF_Arch_001` | `GFramework.Architecture` | `Error` | 配置非空 `gframework_arch.forbidden_namespaces` | 语义级检查 `using`、类型签名、泛型实参与成员调用中的禁用命名空间 |
| <a id="gf-arch-002"></a>`GF_Arch_002` | `GFramework.Architecture` | `Warning` | 编译引用 `GFramework.Core.Abstractions` 时默认启用 | 禁止在组合根外访问 `IArchitecture.Services` 或注入/解析 `IServiceProvider` 等容器接口 |
| <a id="gf-life-001"></a>`GF_Life_001` | `GFramework.Lifecycle` | `Error` | 编译存在 `IResourceManager` / `IResourceHandle<T>` 时启用 | 禁止丢弃 `Acquire`/`AcquireAsync`/`Retain` 租约句柄或未捕获直接读取 `.Resource` |
| <a id="gf-life-002"></a>`GF_Life_002` | `GFramework.Lifecycle` | `Warning` | 编译存在受管生命周期类型时启用 | 禁止丢弃 `IEventBus.Subscribe*`、`IEvent.Register`、`IReadonlyBindableProperty<T>.Register*`、`IReadonlyStore<T>.Subscribe*`、`IPauseStackManager.PauseScope`/`Push`、`GodotPauseHandler.BindGroup`、`SignalBuilder.ToDisposable` 句柄，以及未绑定/未释放的 `UiSubscriptionScope` 实例（显式 `_ =` 放行） |
| <a id="gf-life-003"></a>`GF_Life_003` | `GFramework.Lifecycle` | `Warning` | `Godot.Node`、`SceneBehaviorBase<T>`、`IGodotUiLifecycle`、`GodotUiView`、`IAsyncArchitectureHost` 或显式配置目录 | 禁止在依赖宿主 `SynchronizationContext` 的代码中调用 `ConfigureAwait(false)` |
| <a id="gf-life-004"></a>`GF_Life_004` | `GFramework.Lifecycle` | `Warning` | 引用 `Godot.Node` 的非测试生产编译中启用 | 禁止在 Godot 生产代码中声明 `async void` 方法、局部函数与 lambda（`GodotAsyncVoidAnalyzer`），引导改用 `async Task` 与宿主安全异常观测边界；自动豁免测试程序集、`[Test]`/`[TestCase]`/测试夹具与生成代码 |
| <a id="gf-life-005"></a>`GF_Life_005` | `GFramework.Lifecycle` | `Disabled`（可选） | 通过 `.editorconfig` 或 `GodotStrict`/`GodotGameStrict` 预设启用 | 在 `Godot.Node` 派生类中仅拦截 3 类高信噪比长寿命外部事件 `+=`：静态事件、`GetViewport()`/`GetTree()` 信号以及注入的非 `GodotObject` 外部服务事件（`GodotExternalEventSubscriptionLeakAnalyzer`）；在 `_ExitTree()`/`Dispose()` 存在配对 `-=` 或位于 `UiSubscriptionScope.AddRebindable*` 回调内时放行，绝不误报自有子控件信号 |
| <a id="gf-godot-001"></a>`GF_Godot_001` | `GFramework.Godot` | `Warning` | 编译存在 `Godot.Control` 时启用 | 禁止裸调 `Control.SetAnchorsPreset` 及 `SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)` 防止过期偏移与锚点裁切，推荐 `SetAnchorsAndOffsetsPreset`（`Minsize`）或 `GodotControlAnchors.Pin*` |
| <a id="gf-godot-002"></a>`GF_Godot_002` | `GFramework.Godot` | `Warning` | 编译存在生成的 `GFramework.Godot.Generated.InputActions` 时启用 | 在 Godot `Input`/`InputEvent`/`InputMap`（含 `GetAxis`/`GetVector`）及自定义辅助方法中禁止硬编码输入动作字符串字面量 |
| <a id="gf-godot-003"></a>`GF_Godot_003` | `GFramework.Godot` | `Disabled`（可选） | 通过 `.editorconfig` 或 `GodotStrict` 预设启用 | 拦截 `Godot.Control.AddTheme*Override` 与 `Godot.Window.AddTheme*Override` 内联主题覆写，统一走共享 `Theme` / `theme_type_variation`（`GodotInlineThemeOverrideAnalyzer`）；可通过 `gframework_theme_facade_types` 与 `gframework_theme_facade_paths` 放行集中式主题门面 |
| <a id="gf-godot-004"></a>`GF_Godot_004` | `GFramework.Godot` | `Disabled`（可选） | 通过 `.editorconfig` 或 `GodotStrict` 预设启用 | 拦截 `Godot.Node._Process` / `_PhysicsProcess` / `_Input` / `_UnhandledInput` / `_UnhandledKeyInput` / `_ShortcutInput`、`Godot.Control._GuiInput` 与 `Godot.CanvasItem._Draw` 热路径中的集合、`Godot.Collections.*`、`StringBuilder`、`StringName`、`NodePath`、数组、LINQ 分配及直接调用 `GD.Load`/`ResourceLoader.Load`（`GodotProcessAllocationAnalyzer`）；可设置 `gframework_hotpath_check_input_methods = false` 排除输入回调 |
| <a id="gf-godot-005"></a>`GF_Godot_005` | `GFramework.Godot` | `Warning` | 编译存在生成的 `LocalizationKeys` 时启用（遵循 `GFrameworkLocalizationNamespace`） | 在 `ILocalizationService`、`TranslationServer`、`GodotObject.Tr`/`TrN` 及 `gframework_godot.localization_methods` 自定义辅助方法中禁止硬编码本地化键字面量（`GodotHardcodedLocalizationKeyAnalyzer`） |
| <a id="gf-godot-006"></a>`GF_Godot_006` | `GFramework.Godot` | `Disabled`（可选） | 通过 `.editorconfig` 或 `GodotStrict`/`GodotGameStrict` 预设启用 | 统一拦截直接调用 `System.IO.File` 写入/变更接口、可写 `System.IO.FileStream` 构造、路径版 `new System.IO.StreamWriter(path)`、`System.IO.FileInfo` / `System.IO.Directory` / `Godot.DirAccess` 写入/变更接口、可写或非常量 `Godot.FileAccess.Open*` 以及 `Godot.ResourceSaver.Save` 调用，引导通过 `IStorage`、`GodotFileStorage` 或 `VersionedDocumentStore<T>` 持久化（`GodotRawFileWriteAnalyzer`）；存储驱动、验收测试与离线工具可通过 `gframework_raw_file_write_allowed_paths` 或 `<GFrameworkAnalyzerPreset>CoreAot</GFrameworkAnalyzerPreset>` 豁免 |
| <a id="gf-godot-007"></a>`GF_Godot_007` | `GFramework.Godot` | `Warning` | 编译存在生成的 `ThemeVariations`/`ThemeColors`/`ThemeConstants`/`ThemeFontSizes`/`ThemeFonts` 时启用 | 拦截 `ThemeTypeVariation = "..."` 赋值与 `GetThemeColor`/`Constant`/`Font`/`FontSize`/`Stylebox`/`Icon` 调用中命中已生成主题表的裸字符串字面量（`GodotHardcodedThemeTokenAnalyzer`），对未在生成表中的未知字符串零误报 |
| <a id="gf-godot-008"></a>`GF_Godot_008` | `GFramework.Godot` | `Warning` | 编译存在携带 `[LocalizationArity(N)]` 元数据的 `LocalizationKeys` 常量时启用 | 校验 `ILocalizationService.Get`/`Format`/`GetPlural` 与 `gframework_godot.localization_methods` / `gframework_godot.localization_plural_methods` 辅助方法调用中可静态确定的格式化参数个数是否匹配 `[LocalizationArity(N)]`（`GodotLocalizationArityAnalyzer`），对动态 `object[]` 数组变量静默放行 |
| <a id="gf-godot-009"></a>`GF_Godot_009` | `GFramework.Godot` | `Disabled`（可选） | 通过 `.editorconfig` 或 `GodotStrict`/`GodotGameStrict` 预设启用 | 拦截 `ShaderMaterial.SetShaderParameter` / `GetShaderParameter` 中的裸字符串字面量（`GodotShaderParameterLiteralAnalyzer`），优先推荐使用生成的 `ShaderParams` 缓存 `StringName` 常量并对近似拼错的 uniform 给出明确提示 |
| <a id="gf-reflect-001"></a>`GF_Reflect_001` | `GFramework.Reflection` | `Warning` | 配置 `gframework_reflection.forbid_reflection = true` 或启用 `CoreAot` 预设 | 禁止运行时反射（`System.Reflection`、`System.Reflection.Emit`、`Type.Get*`、`Activator.CreateInstance`、`Delegate.DynamicInvoke`/`CreateDelegate`、`LambdaExpression.Compile`）、C# `dynamic` 与反射式 `System.Text.Json`，默认放行基础类型标识检查与可选嵌入式清单资源读取 |
| <a id="gf-det-001"></a>`GF_Det_001` | `GFramework.Determinism` | `Disabled`（可选） | 通过 `.editorconfig` 路径段或 `CoreAot` 预设启用 | 拦截启用范围内的 `System.Random`、`DateTime.Now`/`UtcNow`/`Today`、`DateTimeOffset.Now`/`UtcNow`、`TimeProvider.System`、`Guid.NewGuid`/`CreateVersion7`、`RandomNumberGenerator`、`Environment.TickCount`/`TickCount64`、`Stopwatch`（含构造/`StartNew`/`GetTimestamp`/`GetElapsedTime`）及 Godot `GD.Rand*` / `Godot.RandomNumberGenerator` / `Godot.Time`（`DeterminismAnalyzer`）；支持通过 `gframework_determinism_include_namespaces`、`gframework_determinism_exclude_namespaces` 与 `gframework_determinism_exclude_paths` 精细划定作用域 |
| <a id="gf-config-001"></a>`GF_Config_001` | `GFramework.Configuration` | `Warning` | 选项取值无法解析时触发 | 显式报告 `.editorconfig` 中非法的 `gframework_size.*` / `gframework_arch.*` / `gframework_godot.*` / `gframework_reflection.*` / `gframework_*` 值 |

## 内置 Roslyn CodeFix 快速修复 {#codefixes}

`GeWuYou.GFramework.Analyzers` 在 `analyzers/dotnet/cs` 中随分析器内置 8 个零运行时依赖的 `CodeFixProvider`，全部支持 IDE 灯泡一键修复以及项目/解决方案级 **Fix All** 批量修复：

| 诊断 ID | 自动修复动作 |
| --- | --- |
| `GF_Godot_001` | 将裸调 `SetAnchorsPreset(...)` 与 `SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)` 重写为安全的 `SetAnchorsAndOffsetsPreset(...)`（`Minsize`），并保留显式 `margin` 参数 |
| `GF_Godot_002` | 将硬编码输入动作字符串字面量替换为 `InputActions.<Constant>`（未导入命名空间时自动使用 `global::GFramework.Godot.Generated.InputActions.<Constant>`） |
| `GF_Godot_005` | 将硬编码本地化键字面量替换为 `LocalizationKeys.<Member>`，并在缺失时自动补充对应 `LocalizationKeys` 命名空间的 `using` 指令 |
| `GF_Life_001` | 将丢弃的 `IResourceHandle<T>` 租约捕获到 `using var lease = ...;`，或将内联 `.Resource` 解引用提取为作用域 `using var` 租约后再读取 `.Resource` |
| `GF_Life_002` | 提供显式丢弃（`_ = ...;`）与捕获到不冲突局部变量（`var handle = ...;`）两种修复动作 |
| `GF_Life_003` | 移除 `.ConfigureAwait(false)` / `.ConfigureAwait(ConfigureAwaitOptions.None)`，或为包含 `SuppressThrowing` 等其他标志位的调用补齐 `ConfigureAwaitOptions.ContinueOnCapturedContext` |
| `GF_Det_001` | 将非确定性时钟调用改写为作用域内已有 `TimeProvider`（或自动注入 `TimeProvider` 参数），将 `Random.Shared` 映射为作用域内 `DeterministicRandom`，或为非模拟边界插入可审计的 `#pragma warning disable/restore GF_Det_001` |
| `GF_Common_001` | 为缺失 `partial` 的源生成器目标类、`record` 与 `record struct` 自动补充 `partial` 修饰符 |

### `GF_Godot_001`：裸调 `SetAnchorsPreset` {#codefix-gf-godot-001}

**修复前**（代码动态创建控件时仅改锚点会保留旧偏移，导致全屏遮罩塌陷或错位）：

```csharp
using Godot;

namespace MyGame.UI;

public sealed partial class PauseOverlay : ColorRect
{
    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
    }
}
```

**修复后**（CodeFix：*Use SetAnchorsAndOffsetsPreset*）：

```csharp
using Godot;

namespace MyGame.UI;

public sealed partial class PauseOverlay : ColorRect
{
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
}
```

### `GF_Godot_002`：硬编码输入动作字符串 {#codefix-gf-godot-002}

**修复前**（`project.godot` 重命名动作后，手写字符串只在运行时静默失效）：

```csharp
using Godot;

namespace MyGame.Gameplay;

public sealed partial class PlayerMovement : CharacterBody2D
{
    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        Velocity = direction * 240f;
        MoveAndSlide();
    }
}
```

**修复后**（CodeFix：*Replace with InputActions.\<Constant\>*）：

```csharp
using GFramework.Godot.Generated;
using Godot;

namespace MyGame.Gameplay;

public sealed partial class PlayerMovement : CharacterBody2D
{
    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector(
            InputActions.MoveLeft,
            InputActions.MoveRight,
            InputActions.MoveUp,
            InputActions.MoveDown);
        Velocity = direction * 240f;
        MoveAndSlide();
    }
}
```

### `GF_Godot_005`：硬编码本地化键字面量 {#codefix-gf-godot-005}

**修复前**（手写字符串在 `.po` 键重命名后无法被编译期发现）：

```csharp
using GFramework.Core.Abstractions.Localization;

namespace MyGame.UI;

public sealed class MenuBanner
{
    public string ReadPlay(ILocalizationService loc) => loc.Get("menu.play");
}
```

**修复后**（CodeFix：*Replace with LocalizationKeys.\<Member\>*）：

```csharp
using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Generated;

namespace MyGame.UI;

public sealed class MenuBanner
{
    public string ReadPlay(ILocalizationService loc) => loc.Get(LocalizationKeys.Menu.Play);
}
```

### `GF_Life_001`：未捕获的资源租约 {#codefix-gf-life-001}

**修复前**（内联访问 `.Resource` 会丢弃返回的 `IResourceHandle<T>`，导致引用计数永远不会归还）：

```csharp
using GFramework.Core.Abstractions.Resource;

namespace MyGame.UI;

public sealed class PortraitLoader
{
    public string ReadTitle(IResourceManager resources)
    {
        return resources.Acquire<string>("ui/title").Resource;
    }
}
```

**修复后**（CodeFix：*Extract resource lease into 'using' variable*）：

```csharp
using GFramework.Core.Abstractions.Resource;

namespace MyGame.UI;

public sealed class PortraitLoader
{
    public string ReadTitle(IResourceManager resources)
    {
        using var lease = resources.Acquire<string>("ui/title");
        return lease.Resource;
    }
}
```

### `GF_Life_002`：丢弃订阅或暂停句柄 {#codefix-gf-life-002}

**修复前**（忽略返回的 `IDisposable` 句柄会让事件订阅持续泄漏到总线销毁）：

```csharp
using GFramework.Core.Abstractions.Events;

namespace MyGame.UI;

public sealed record ScoreChanged(int Value);

public sealed class ScoreListener
{
    public void Bind(IEventBus bus)
    {
        bus.Subscribe<ScoreChanged>(OnScoreChanged);
    }

    private void OnScoreChanged(ScoreChanged evt)
    {
    }
}
```

**修复后**（CodeFix：*Capture handle in local variable*，随后持有并在退出时释放）：

```csharp
using System;
using GFramework.Core.Abstractions.Events;

namespace MyGame.UI;

public sealed record ScoreChanged(int Value);

public sealed class ScoreListener : IDisposable
{
    private IDisposable? _subscription;

    public void Bind(IEventBus bus)
    {
        var handle = bus.Subscribe<ScoreChanged>(OnScoreChanged);
        _subscription?.Dispose();
        _subscription = handle;
    }

    public void Dispose()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void OnScoreChanged(ScoreChanged evt)
    {
    }
}
```

### `GF_Life_003`：在 Godot 宿主中使用 `ConfigureAwait(false)` {#codefix-gf-life-003}

**修复前**（`await` 恢复后切到线程池线程，紧接着操作 `Godot.Control` 会触发线程安全错误）：

```csharp
using System.Threading.Tasks;
using Godot;

namespace MyGame.UI;

public sealed partial class SaveBanner : Control
{
    private Label _status = null!;

    public override void _Ready() => _status = GetNode<Label>("Status");

    public async Task RefreshAsync(Task<string> loadTitleTask)
    {
        var title = await loadTitleTask.ConfigureAwait(false);
        _status.Text = title;
    }
}
```

**修复后**（CodeFix：*Preserve SynchronizationContext*）：

```csharp
using System.Threading.Tasks;
using Godot;

namespace MyGame.UI;

public sealed partial class SaveBanner : Control
{
    private Label _status = null!;

    public override void _Ready() => _status = GetNode<Label>("Status");

    public async Task RefreshAsync(Task<string> loadTitleTask)
    {
        var title = await loadTitleTask;
        _status.Text = title;
    }
}
```

### `GF_Det_001`：非确定性时钟或随机数调用 {#codefix-gf-det-001}

**修复前**（在确定性模拟代码中直接读取系统时钟 `DateTime.UtcNow` 会破坏回放一致性）：

```csharp
using System;

namespace MyGame.Sim;

public sealed class TurnClock(TimeProvider clock)
{
    public DateTime ReadUtc() => DateTime.UtcNow;
}
```

**修复后**（CodeFix：*Use deterministic TimeProvider 'clock'*；若作用域内尚无 `TimeProvider`，可选择 *Inject 'TimeProvider' parameter*；遥测或日志边界可选择 *Suppress GF_Det_001 for non-simulation boundary*）：

```csharp
using System;

namespace MyGame.Sim;

public sealed class TurnClock(TimeProvider clock)
{
    public DateTime ReadUtc() => clock.GetUtcNow().UtcDateTime;
}
```

### `GF_Common_001`：源生成器目标类缺少 `partial` {#codefix-gf-common-001}

**修复前**（非 `partial` 类型无法接收生成器发射的 `__InjectGetNodes_Generated()`）：

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.UI;

public sealed class HudBar : HBoxContainer
{
    [GetNode]
    private Label _scoreLabel = null!;
}
```

**修复后**（CodeFix：*Add 'partial' modifier*）：

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.UI;

public sealed partial class HudBar : HBoxContainer
{
    [GetNode]
    private Label _scoreLabel = null!;
}
```

## `.editorconfig` 配置键 {#options}

| 选项键 | 取值 | 默认值 | 用途 |
| --- | --- | --- | --- |
| `gframework_size.max_file_lines` | 非负整数或 `none` | 未启用 | 单文件行数上限；`0` 或 `none` 关闭 |
| `gframework_size.count_mode` | `physical` \| `non_blank` | `physical` | 文件与 `partial` 类型行数统计口径 |
| `gframework_size.max_partial_type_lines` | 非负整数或 `none` | 两项分部设置均省略时继承单文件上限 | 跨文件 `partial` 类型聚合行数上限 |
| `gframework_size.max_partial_files` | 非负整数或 `none` | 未启用 | 单个 `partial` 类型允许跨越的非生成文件数上限 |
| `gframework_size.forbid_numbered_split_names` | `true` \| `false` | `true` | 是否禁止机械编号拆分文件名 |
| `gframework_arch.forbidden_namespaces` | 逗号或分号分隔的模式列表 | 空 | 当前文件禁止引用的命名空间模式（支持 `Godot`、`Godot.*`、`*.Net.*`） |
| `gframework_arch.allowed_namespaces` | 逗号或分号分隔的模式列表 | 空 | 从禁止列表中豁免的命名空间模式 |
| `gframework_arch.composition_root` | `true` \| `false` | `false` | 将匹配文件标记为组合根或测试夹具，豁免 `GF_Arch_002` |
| `gframework_arch.enforce_composition_root` | `true` \| `false` | 自动 | 显式开启或关闭 `GF_Arch_002` |
| `gframework_arch.require_synchronization_context` | `true` \| `false` | 自动 | 显式开启或关闭 `GF_Life_003` |
| `gframework_godot.input_action_methods` | 逗号分隔的方法名列表 | 空 | 为 `GF_Godot_002` 额外指定接受输入动作名的项目自定义包装方法名（如 `GetActionKeyLabel`） |
| `gframework_godot.localization_methods` | 逗号分隔的方法名列表 | 空 | 为 `GF_Godot_005` 与 `GF_Godot_008` 额外指定接受本地化键的项目自定义包装方法名（如 `Tr, Fmt, GetPlural`；名称含 `Plural` 且签名为 `(key, key, integralCount, ...)` 时自动按双键复数校验；由于 `.editorconfig` 中分号表示注释，请使用逗号分隔） |
| `gframework_godot.localization_plural_methods` | 逗号分隔的方法名列表 | 空 | 显式声明项目自定义双键复数本地化辅助方法名（如 `TrN, Format`）；其 `(singularKey, pluralKey, integralCount, ...)` 重载由 `GF_Godot_008` 优先按复数校验（优先于 `ILocalizationService` 单键 `Format`/`Get` 扩展回退），并同步受 `GF_Godot_005` 硬编码键检查保护 |
| `gframework_reflection.forbid_reflection` | `true` \| `false` | `false` | 是否为匹配文件开启 `GF_Reflect_001` 编译期反射门禁（默认关闭以保持平滑升级） |
| `gframework_reflection.allow_embedded_resources` | `true` \| `false` | `true` | 开启反射门禁时是否放行 `Assembly.GetManifestResourceStream` / `GetManifestResourceNames` / `GetManifestResourceInfo` 与 `Type.Assembly` |
| `gframework_reflection.forbid_reflection_json` | `true` \| `false` | `true` | 开启反射门禁时是否禁止未传入 `JsonTypeInfo`/`JsonSerializerContext` 的 `JsonSerializer` 调用、非泛型 `JsonStringEnumConverter` 与 `DefaultJsonTypeInfoResolver` |
| `gframework_reflection.forbid_dynamic` | `true` \| `false` | `true` | 开启反射门禁时是否禁止 C# `dynamic` 声明与动态调度操作 |
| `gframework_determinism_include_namespaces` | 逗号分隔的命名空间模式列表 | 空（检查全部命名空间） | 将 `GF_Det_001` 限定在匹配的模拟层命名空间内（如 `*.Core, *.Core.*`）；非法模式会报告 `GF_Config_001` |
| `gframework_determinism_exclude_namespaces` | 逗号分隔的命名空间模式列表 | 空 | 从 `GF_Det_001` 中豁免匹配的命名空间（优先于 `gframework_determinism_include_namespaces`）；非法模式会报告 `GF_Config_001` |
| `gframework_determinism_exclude_paths` | 逗号分隔的路径 glob 或前缀列表 | 空 | 从 `GF_Det_001` 中豁免匹配的源文件路径（如 `game/Host/**, tools/`） |
| `gframework_theme_facade_types` | 逗号分隔的类型名或通配模式列表 | 空 | 从 `GF_Godot_003` 中豁免集中式主题门面类型及其嵌套辅助类（如 `UiTheme, UiStyle, Demo.Styles.ThemeFacade, *ThemeBuilder`） |
| `gframework_theme_facade_paths` | 逗号分隔的路径 glob 或前缀列表 | 空 | 从 `GF_Godot_003` 中豁免匹配的源文件路径（如 `game/UI/Theme/**, UiTheme.cs`） |
| `gframework_raw_file_write_allowed_paths` | 逗号分隔的路径 glob 或前缀列表 | 空 | 从 `GF_Godot_006` 中豁免存储驱动、验收测试与 CLI 工具路径（如 `game/Storage/**, tests/Acceptance/**, tools/`） |
| `gframework_hotpath_check_input_methods` | `true` \| `false` | `true` | 控制 `GF_Godot_004` 除 `_Process`/`_PhysicsProcess`/`_Draw` 外是否同时检查 `_Input`、`_UnhandledInput`、`_UnhandledKeyInput`、`_ShortcutInput` 与 `_GuiInput`；非法值会报告 `GF_Config_001` |

**白名单与作用域匹配规则**

- **默认不放宽**：未设置上述任一配置键时，对应规则保持严格默认行为，不引入任何隐式豁免。
- **确定性规则优先级（`GF_Det_001`）**：先匹配 `gframework_determinism_exclude_paths`，再匹配 `gframework_determinism_exclude_namespaces`，最后应用 `gframework_determinism_include_namespaces`（非空时仅检查命中命名空间）。命名空间模式与 `gframework_arch.*` 共用同一套点分段通配语义。
- **路径 glob 与前缀**：`gframework_determinism_exclude_paths`、`gframework_theme_facade_paths` 与 `gframework_raw_file_write_allowed_paths` 统一将 `\` 规范化为 `/`，大小写不敏感，支持 `**`（跨多级目录）、`*`（单级目录内）、`?`（单字符）以及按路径段边界匹配的目录/文件前缀（如 `game/Storage/`、`UiTheme.cs`），同时兼容相对路径与 Roslyn 绝对源文件路径。
- **主题门面类型（`GF_Godot_003`）**：`gframework_theme_facade_types` 支持简单类名（`UiTheme`）、剥离泛型参数后的完整命名空间与嵌套类名（`Demo.Styles.ThemeFacade`）、`*` 通配（`*ThemeBuilder`），并自动覆盖命中门面类型内部的嵌套辅助类。
- **自定义复数本地化包装器分类规则（`GF_Godot_008`）**：自定义静态、实例或 `ILocalizationService` 扩展方法仅在同时满足以下两项条件时按双键复数调用校验（`singularKey`、`pluralKey`、`count` 后接格式参数）：(1) 参数列表依次以两个 `string`/`StringName` 键参数与一个整型计数参数开头（支持 `sbyte`、`byte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`，且全范围支持编译期常量 `== 1` 与 `!= 1` 判定，包括 `ulong.MaxValue`）；(2) 方法名在 `gframework_godot.localization_methods` 中且不区分大小写包含 `Plural`，或显式列入 `gframework_godot.localization_plural_methods`。包含固定格式参数与末尾 `params` 的单键辅助方法（如 `Fmt(string key, string name, int score, params object?[] rest)`）绝不会被误判为复数；显式列入 `gframework_godot.localization_plural_methods` 的复数重载（如 `ILocalizationService` 上的双键 `Format` 扩展）会优先于单键 `Format` 回退，同时不影响同名的单键重载。
- **在 `.editorconfig` 中优先使用逗号**：配置多项时请用 `,` 分隔，避免使用 `;` 被 `.editorconfig` 解析器当作行内注释截断。

```ini
[*.cs]
# 配合 GodotGameStrict 精准划定作用域，无需全局关闭规则或大面积堆砌 #pragma
gframework_determinism_include_namespaces = *.Core, *.Core.*
gframework_determinism_exclude_namespaces = *.Core.Diagnostics, *.Core.Diagnostics.*
gframework_determinism_exclude_paths = game/Host/**, tools/
gframework_theme_facade_types = UiTheme, UiStyle
gframework_theme_facade_paths = game/UI/Theme/**
gframework_raw_file_write_allowed_paths = game/Storage/**, tests/Acceptance/**, tools/
gframework_hotpath_check_input_methods = true
```

`GF_Size_001` 检查单个文件，`GF_Size_002` 检查同一类型的全部手写声明。要在构建中阻止超限，请分别将两项设为 `error`。只配置 `max_file_lines` 时，聚合行数沿用这个值。升级后原来通过的多文件类型可能收到新诊断。显式设置任一分部选项后按该组设置执行，例如仅设 `max_partial_files = 1` 可以限制每个类型只有一份手写源文件，仍允许生成器添加代码。显式的 `0` 或 `none` 关闭对应限制。

跨目录声明会分别应用各目录的限制与计数方式，宽松目录中的同名主文件不能覆盖其他目录的约束。生成代码不参与计数。文件和行数上限只是保护措施。代码有独立的状态、更新或重置周期时，应提取独立类型，让调用者通过明确的操作修改状态。

## 快速接入预设 {#presets}

### 按需启用的 `.globalconfig` 预设（`GodotStrict`、`CoreAot` 与 `GodotGameStrict`） {#preset-globalconfig}

`GeWuYou.GFramework.Analyzers` 通过 `buildTransitive/GeWuYou.GFramework.Analyzers.targets` 提供三套按需开启的 `.globalconfig` 预设。未设置 `GFrameworkAnalyzerPreset` 时不注入任何预设文件，完全保持默认行为；`GodotStrict` 与 `CoreAot` 声明 `global_level = -10`，`GodotGameStrict` 声明 `global_level = -5`，因此组合启用预设时严格错误级别不会被丢弃，同时项目 `.editorconfig` 中的局部覆盖始终优先。

```xml
<PropertyGroup>
  <!-- 可选值：GodotStrict、CoreAot、GodotGameStrict，或以分号组合 -->
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

- **`GodotStrict`**：将 `GF_Arch_002`、`GF_Life_001..003`、`GF_Config_001` 与 `GF_Godot_001` 提升为 `error`，并以 `warning` 开启 `GF_Life_004..005` 与 `GF_Godot_002..009`。
- **`CoreAot`**：开启 `gframework_reflection.forbid_reflection = true`（`GF_Reflect_001` 为 `error`），启用 `GF_Det_001`（`warning`），并将 `GF_Arch_001..002`、`GF_Life_001..002`、`GF_Config_001` 设为 `error`。
- **`GodotGameStrict`**：面向正式 Godot + NativeAOT 游戏仓库的严格组合基线。启用 `gframework_reflection.forbid_reflection = true`、`allow_embedded_resources = true`、`forbid_reflection_json = true` 与 `forbid_dynamic = true`；将 `GF_Reflect_001`、`GF_Det_001`、`GF_Arch_001..002`、`GF_Life_001..004`、`GF_Config_001`、`GF_Size_003`、`GF_Godot_001..006` 与 `GF_Godot_008` 设为 `error`，并以 `warning` 启用 `GF_Godot_007`、`GF_Godot_009` 与 `GF_Life_005` 以支持成熟下游仓渐进迁移（测试与验收目录可在 `.editorconfig` 中对 `GF_Godot_006` 设为 `none`）。

### 零配置最小安全预设 {#preset-minimal}

仅安装 `GeWuYou.GFramework.Analyzers` 而无需额外 `.editorconfig` 配置，即可自动启用以下保护规则：
- `GF_Arch_002`（防止在业务代码中把 DI 容器当成服务定位器）
- `GF_Life_001`（防止资源租约泄漏——默认级别为 `Error`）
- `GF_Life_002`（捕获遗漏释放的 EventBus/Store/Signal/PauseScope 句柄与未绑定 `UiSubscriptionScope`）
- `GF_Life_003`（防止 Godot 节点或 UI 生命周期中误用 `ConfigureAwait(false)`）
- `GF_Life_004`（在引用 Godot 的生产代码中禁止 `async void`）
- `GF_Godot_001`（在 Godot 项目中拦截裸调 `Control.SetAnchorsPreset` 及 `LayoutPresetMode.KeepSize`）
- `GF_Godot_002`（存在生成的 `InputActions` 时拦截硬编码输入动作字符串字面量）
- `GF_Godot_005` / `GF_Godot_008`（存在生成的 `LocalizationKeys` 时拦截硬编码键并校验 `[LocalizationArity(N)]` 格式参数个数）
- `GF_Godot_007`（存在生成的 `Theme*` 令牌表时拦截硬编码主题令牌字面量）
- `GF_Size_003`（阻止无语义的机械编号拆分文件）

### 分层配置示例 {#example}

在多工程 Godot + 纯 C# 领域仓库中，推荐采用以下更严格的分层预设：

```ini
root = true

[*.cs]
dotnet_diagnostic.GF_Size_001.severity = error
dotnet_diagnostic.GF_Size_002.severity = error
dotnet_diagnostic.GF_Size_003.severity = error
dotnet_diagnostic.GF_Arch_001.severity = error
dotnet_diagnostic.GF_Arch_002.severity = error
dotnet_diagnostic.GF_Life_001.severity = error
dotnet_diagnostic.GF_Life_002.severity = error
dotnet_diagnostic.GF_Life_003.severity = error
dotnet_diagnostic.GF_Reflect_001.severity = error
dotnet_diagnostic.GF_Config_001.severity = error

# 纯领域核心层：限制单文件规模、隔离引擎与 DI 容器并启用反射门禁
[src/**.cs]
gframework_size.max_file_lines = 500
gframework_size.max_partial_type_lines = 1500
gframework_size.max_partial_files = 8
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*
gframework_reflection.forbid_reflection = true

# 客户端宿主层：限制单文件规模、隔离表现层直接访问网络实现并启用反射门禁
[game/**.cs]
gframework_size.max_file_lines = 500
gframework_size.max_partial_type_lines = 1500
gframework_size.max_partial_files = 8
gframework_reflection.forbid_reflection = true

[game/presentation/**.cs]
gframework_arch.forbidden_namespaces = System.IO.*, *.Net.*
gframework_arch.allowed_namespaces = *.Net.Contracts

# 测试与验收层：放宽行数上限并允许测试夹具直接解析容器与按需使用反射
[tests/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
gframework_reflection.forbid_reflection = false

[game/acceptance/**.cs]
gframework_size.max_file_lines = 800
gframework_arch.composition_root = true
```

## 命名空间模式语义 {#patterns}

- **精确匹配**（如 `Godot`）：仅匹配命名空间 `Godot`。
- **子树通配**（如 `Godot.*`）：匹配 `Godot` 本身及其全部子命名空间（如 `Godot.Collections`）。
- **段通配**（如 `*.Net.*`、`*.Storage`）：独立的 `*` 段匹配零个或多个命名空间段；段内 `*`（如 `*Storage`）匹配该段内的任意字符。
- **按命名空间匹配**：`gframework_arch.forbidden_namespaces` 与 `gframework_arch.allowed_namespaces` 均按命名空间名称匹配（不匹配单个类型名），命中例外模式会放行整个对应命名空间。
- **例外优先**：命中 `gframework_arch.allowed_namespaces` 的命名空间不会被 `forbidden_namespaces` 拦截。

## 组合根豁免与生成代码 {#exemptions}

- `GF_Arch_002` 自动放行继承自 `GFramework.Core.Architectures.Architecture` 的类型、实现 `IArchitectureModule` 或 `IAsyncArchitectureHost` 的类型、以 `this IServiceCollection` 为首个参数的静态扩展注册方法，以及持有 `IArchitecture` 仅调用 `InitializeAsync`/`DisposeAsync` 生命周期方法的宿主节点。
- 分析器自动跳过 Roslyn 识别的生成代码（`*.g.cs`、`*.designer.cs`、`*.generated.cs`、`<auto-generated>` 文件头以及 `.editorconfig` 中设置 `generated_code = true` 的目录）。
- 局部特殊场景可使用标准 `#pragma warning disable <ID>` 或按路径配置 `dotnet_diagnostic.<ID>.severity = none`。

::: tip 尽早发现 `.editorconfig` 拼写错误
保持 `GF_Config_001` 开启（或在 CI 中提升为 `error`），这样诸如 `gframework_size.count_mode = logical` 之类的非法取值会立刻报错，而不是悄悄导致规则失效。
:::

## 常见踩坑 {#pitfalls}

1. **忘记把 Godot 入口引导节点标记为组合根**：如果一个 `Godot.Node` 引导脚本（如 `MainRoot.cs`）在启动时通过 `architecture.Services` 解析初始服务，却既未实现 `IAsyncArchitectureHost` 也未在 `.editorconfig` 中声明 `[MainRoot*.cs]` → `gframework_arch.composition_root = true`，就会触发 `GF_Arch_002` 报错。
2. **未安装 `GeWuYou.GFramework.Godot.SourceGenerators` 却期待 `GF_Godot_002` 生效**：`GF_Godot_002` 仅在编译中存在生成的 `GFramework.Godot.Generated.InputActions` 时激活。请安装 `GeWuYou.GFramework.Godot.SourceGenerators`（或 `GeWuYou.GFramework.Godot.All`）以从 `project.godot` 生成 `InputActions`。
3. **随手屏蔽 `GF_Godot_003` 而不改用共享 `Theme`**：在每个面板构建方法里调用 `AddThemeConstantOverride` 或 `AddThemeColorOverride` 会绕过全局主题与高对比度切换。创建一份共享 `Theme` 资源（或 `theme_type_variation`）并赋给 `panel.Theme` 即可一次生效。
4. **在短生命周期 UI 面板里用 `_ =` 静默消掉 `GF_Life_002`**：显式 `_ =` 丢弃只适用于与进程同寿命的单例服务。对于会反复打开和关闭的场景或面板，请务必持有 `IDisposable` 并在 `CloseAsync` / `_ExitTree` 中释放。

## 相关文档 {#related}

- [组织项目依赖](../best-practices/architecture-patterns.md)
- [资源租约管理](../core/resource.md)
- [源码生成器](../source-generators/index.md)
