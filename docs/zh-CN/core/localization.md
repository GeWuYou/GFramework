---
title: "游戏文本本地化"
description: "用 LocalizationManager 配合可插拔 ILocalizationTableSource、BCP-47 回退链、CLDR 复数规则、无锁不可变快照热重载与延迟结构化消息，让多语言游戏文本既准确又线程安全。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["LocalizationManager", "ILocalizationService", "ITableLocalizationService", "ILocalizationTableSource", "FileLocalizationTableSource", "InMemoryLocalizationTableSource", "JsonLocalizationTableSource", "Bcp47LocaleFallbackChain", "IPluralRuleResolver", "CldrPluralRuleResolver", "LocalizationPluralCategory", "PluralFormatter", "LocaleChangedEventArgs", "LocalizationConfig", "ILocalizationString", "ILocalizationFormatter", "LocalizedMessage", "LocalizedMessageArg"]
difficulty: "beginner"
---

# 游戏文本本地化 {#overview}

刚开始做游戏时，把 `"HP不足"` 或 `"Press E to Open"` 直接写死在界面脚本里很快捷；但只要你准备上架多语言版本，麻烦就会接踵而至：台湾繁体缺了几个新版本词条，你希望它先回退到简体中文或通用中文再回退到英文，而不是满屏 `[MISSING]`；俄语、波兰语或阿拉伯语的复数远不止 `singular | plural` 两种形态；更头疼的是，玩家在设置面板切换语言或开发期热重载文本表时，如果其他线程或 UI 正在读文本，半加载的字典会直接把新旧语言混在一起。

`LocalizationManager`（`GFramework.Core.Localization`）把这些问题统一收口：它通过可插拔的 **`ILocalizationTableSource`** 读取文本表，用 **`Bcp47LocaleFallbackChain`** 逐级回退，用 **`CldrPluralRuleResolver`** 与 **`PluralFormatter`** 正确处理多语种复数，并在 `SetLocale` 和 `Reload` 时通过**无锁不可变快照原子替换**保证并发读取永远读到完整一致的版本。对于纯规则层或联机服务器，还提供引擎无关的 **`LocalizedMessage`**，让服务端只发消息键和参数，由客户端在展示边界按各自语言延迟翻译。

## 何时使用与何时不用 {#when-to-use}

- **适合使用 `LocalizationManager` 的场景**：
  - 你的游戏需要支持多语言切换、按功能模块拆表（`menu.json`、`hud.json`、`items.json`）、带变量的富模板以及运行时热重载。
  - 你想在单元测试、内嵌资源或模组覆写中直接替换文本来源（`InMemoryLocalizationTableSource` / `JsonLocalizationTableSource`），而不用造一堆临时磁盘目录。
- **适合使用 `LocalizedMessage` 的场景**：
  - 纯 C# 战斗结算、无头规则引擎或权威服务器需要产出“Alice 使用了 生命药水（x3）”这样的战报，但规则层不该知道也不该绑定某一位客户端的当前语言。
- **不必过早引入的场景**：
  - 只面向单一语言的 48 小时 Game Jam 原型——先把玩法做有趣，确认要发多语言再把 UI 文案抽进文本表也不迟。

## 安装 {#install}

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0`、`net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 准备文本表 {#tables}

默认情况下，`LocalizationManager(config)` 使用 `FileLocalizationTableSource` 从 `LocalizationConfig.LocalizationPath` 读取目录：每种语言占一个子目录，每个 `.json` 文件对应一张表（不含扩展名的文件名即表名）：

```text
localization/
├── en/
│   ├── menu.json
│   └── hud.json
├── zh-Hans/
│   └── menu.json
└── zh-Hans-CN/
    └── menu.json
```

示例 `localization/en/menu.json`：

```json
{
  "play": "Play",
  "settings": "Settings",
  "greeting": "Welcome, {player}!",
  "coins": "{count:compact:1} {count:plural:coin|coins}"
}
```

初始化后，你可以用 `GetText`（缺失时抛异常，适合关键界面校验）、`TryGetText`（可选文本）或链式 `GetString`（带变量与格式化器，缺失时安全返回 `"[Table.Key]"` 占位符而不崩溃）：

```csharp
using System;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

public static class LocalizationDemo
{
    public static void Run(string localizationDirectory)
    {
        var config = new LocalizationConfig
        {
            LocalizationPath = localizationDirectory,
            DefaultLanguage = "en",
            FallbackLanguage = "en",
        };

        var manager = new LocalizationManager(config);
        manager.Initialize();

        string playLabel = manager.GetText("menu", "play");

        if (manager.TryGetText("menu", "subtitle", out var subtitle))
        {
            Console.WriteLine(subtitle);
        }

        // 内置 "compact" 与 "plural" 格式化器
        string coinBanner = manager.GetString("menu", "coins")
            .WithVariable("count", 12500)
            .Format();

        Console.WriteLine($"{playLabel} — {coinBanner}");

        manager.Destroy();
    }
}
```

## 切换语言与格式化器 {#switch}

调用 `SetLocale(locale)` 会按需加载目标语言及其回退链、更新 `CurrentLocale` 与 `CurrentCulture`，并在语言确实变化时触发 `LocaleChanged`（`EventHandler<LocaleChangedEventArgs>`）。

常见短代码映射已内置支持，如 `"eng"`（`en-US`）、`"zhs"`（`zh-CN`）、`"zht"`（`zh-TW`）、`"jpn"`（`ja-JP`）、`"kor"`（`ko-KR`）、`"fra"`（`fr-FR`）、`"deu"`（`de-DE`）、`"spa"`（`es-ES`）与 `"rus"`（`ru-RU`）；标准 BCP-47 代码（如 `"zh-Hans-CN"`、`"en-GB"`）会直接传给 `CultureInfo`。

订阅语言变化时务必保留同一个处理器引用，方便视图退出时准确解绑：

```csharp
using System;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

static void SubscribeLocale(LocalizationManager manager)
{
    void OnLocaleChanged(object? sender, LocaleChangedEventArgs args)
    {
        Console.WriteLine(
            $"Locale switched {args.PreviousLocale} -> {args.CurrentLocale}: {manager.GetText("menu", "play")}");
    }

    manager.LocaleChanged += OnLocaleChanged;
    manager.SetLocale("zh-Hans-CN");
    // 视图退出时务必解除订阅：
    manager.LocaleChanged -= OnLocaleChanged;
}
```

`LocalizationManager` 默认注册了三个内置 `ILocalizationFormatter`，用于 `{variable:formatter:args}` 占位符语法：

- `if`（`ConditionalFormatter`）：条件文本选择。
- `plural`（`PluralFormatter`）：单复数与完整 CLDR 复数分类选择。
- `compact`（`CompactNumberLocalizationFormatter`）：复用 `NumericDisplay` 的紧凑数值缩写（如 `12.5K`）。

你也可以调用 `RegisterFormatter(name, formatter)` 注册游戏自定义的格式化器（例如装备稀有度颜色或时长格式）。

## 延迟解析的结构化消息 {#structured-messages}

当纯 C# 领域逻辑、无头模拟或联机服务器需要生成可翻译战报，但不能绑定单个客户端语言时，请使用 `GFramework.Core.Abstractions.Localization` 中的 `LocalizedMessage` 与 `LocalizedMessageArg`：

- `LocalizedMessage` 是不可变 `record`，封装消息键 `Key` 与只读参数列表 `IReadOnlyList<LocalizedMessageArg> Arguments`。
- `LocalizedMessageArg` 是可序列化的 `readonly record struct`，支持纯文本（`Text`）、整数（`Integer`）、浮点数（`Number`）、布尔（`Boolean`）或嵌套 `LocalizedMessage`。
- `LocalizedMessage.Join(separatorKey, parts)` 用双参数分隔模板键把多条消息折叠拼接。
- 到达客户端展示边界后，既可以直接调用 `manager.Get(message)`，也可以用 `arg.ToFormatValue(translate)` 按客户端的 `CultureInfo` 递归渲染：

```csharp
using System;
using System.Globalization;
using GFramework.Core.Abstractions.Localization;

// 领域层产出与语言无关的结构化消息：
LocalizedMessage itemName = LocalizedMessage.From("item.potion");
LocalizedMessage logEntry = LocalizedMessage.Of("combat.used_item", "Alice", itemName, 3L);

// 展示边界按客户端当前语言递归翻译：
string Translate(LocalizedMessage message)
{
    string template = message.Key switch
    {
        "item.potion" => "生命药水",
        "combat.used_item" => "{0} 使用了 {1}（x{2}）",
        _ => message.Key,
    };

    if (message.Arguments.Count == 0)
    {
        return template;
    }

    var args = new object?[message.Arguments.Count];
    for (var i = 0; i < message.Arguments.Count; i++)
    {
        args[i] = message.Arguments[i].ToFormatValue(Translate);
    }

    return string.Format(CultureInfo.CurrentCulture, template, args);
}

Console.WriteLine(Translate(logEntry)); // "Alice 使用了 生命药水（x3）"
```

## 可插拔数据源、BCP-47 回退链、CLDR 复数与无锁快照 {#v4-capabilities}

v4.0 将本地化管线升级为完全可插拔、原生支持多语种复数且并发读取零锁的架构：

```mermaid
flowchart LR
    Src["ILocalizationTableSource (File / InMemory / Json / 自定义)"] --> Chain["Bcp47LocaleFallbackChain (zh-Hans-CN -> zh-Hans -> zh -> en)"]
    Chain --> Build["写锁内构建全新不可变 LocalizationSnapshot"]
    Build -- "Volatile.Write 原子替换" --> Snap["活动快照 (CurrentLocale + Tables)"]
    Snap -- "Volatile.Read 无锁并发读取" --> Readers["UI / 战斗日志 / 后台任务"]
```

### 1. 可插拔表数据源（`ILocalizationTableSource`）

除默认的文件目录数据源 `FileLocalizationTableSource` 外，v4.0 还内置了两种零磁盘数据源，并支持通过 `LocalizationManager.FromSource(...)` 或构造函数注入任意自定义数据源（如加密包、远端热更新配置或 Godot 虚拟资源）：

- **`InMemoryLocalizationTableSource`**：线程安全的内存字典源，支持链式 `AddTable(...)` 与 `SetEntry(...)`，最适合单元测试和运行期覆写。
- **`JsonLocalizationTableSource`**：直接从原始 JSON 字符串注册表（`AddTableJson(locale, tableName, json)`），内部通过源生成 `LocalizationJsonContext` 解析，**100% 兼容 NativeAOT 与 IL 裁剪**。

```csharp
using System;
using System.Collections.Generic;
using GFramework.Core.Localization;

// 内存数据源：测试与动态覆写最顺手
var memorySource = new InMemoryLocalizationTableSource()
    .AddTable("en", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["title"] = "Adventure",
        ["ok"] = "OK",
    })
    .SetEntry("zh-Hans", "ui", "title", "冒险")
    .SetEntry("zh-Hans-CN", "ui", "ok", "确定");

var manager = LocalizationManager.FromSource(
    memorySource,
    new LocalizationConfig { DefaultLanguage = "en", FallbackLanguage = "en" });
manager.Initialize();
manager.SetLocale("zh-Hans-CN");

// "title" 自动沿 BCP-47 回退链命中 zh-Hans，"ok" 命中 zh-Hans-CN
Console.WriteLine($"{manager.GetText("ui", "title")} / {manager.GetText("ui", "ok")}"); // 冒险 / 确定

// 原始 JSON 字符串数据源（零反射，NativeAOT 友好）
var jsonSource = new JsonLocalizationTableSource()
    .AddTableJson("en", "hud", """{"hp":"HP {0}","gold":"{count:plural:zero=No gold|one=1 coin|other={count} coins}"}""");
```

### 2. BCP-47 语言标签回退链（`Bcp47LocaleFallbackChain`）

加载 `zh-Hans-CN` 或 `pt-BR` 这类多段区域标签时，`LocalizationManager` 会通过 `Bcp47LocaleFallbackChain.Build(locale, config.FallbackLanguage)` 自动展开完整父级链：

- `zh-Hans-CN` → `zh-Hans` → `zh` → `FallbackLanguage`（自动跳过 `-u-`、`-t-`、`-x-` 等孤立扩展子标签，也兼容旧下划线写法 `zh_Hans_CN`）。
- 每一级表自动串联为 `LocalizationTable.Fallback`：无论是单个词条缺失还是整张子区域表缺失，都能无缝回退到上一级语言。

### 3. CLDR 复数规则（`CldrPluralRuleResolver` 与 `PluralFormatter`）

`LocalizationManager` 默认使用无状态、零反射的 `CldrPluralRuleResolver.Default`，为当前 `CurrentCulture` 的整数或小数解析 6 种 Unicode CLDR 基数复数分类（`LocalizationPluralCategory`：`Zero`、`One`、`Two`、`Few`、`Many`、`Other`）。你有三种方式使用它：

1. **约定后缀键**：`manager.GetPlural("bag.apples", count, count)` 会按当前文化依次查找 `bag.apples.{category}` → `bag.apples.other` → `bag.apples`。
2. **显式分类映射**：`manager.GetPlural(categoryKeyMap, count, count)` 传入 `IReadOnlyDictionary<LocalizationPluralCategory, string>`，未命中时自动回退至 `LocalizationPluralCategory.Other`。
3. **模板内联复数（`PluralFormatter`）**：同时兼容简洁双段式 `{count:plural:coin|coins}` 和完整 CLDR 分类语法 `{count:plural:zero=none|one=1 item|few=a few items|many=many items|other=items}`。

### 4. 无锁不可变快照原子替换（`SetLocale` / `Reload`）

`LocalizationManager` 把当前 locale、`CurrentCulture`、`AvailableLocales` 和已链接表集合整体打包进不可变快照：

- **写路径串行，先建后换**：`Initialize()`、`SetLocale(...)` 与 `Reload()` 在内部写锁下构建完**整份**新快照后，才通过 `Volatile.Write` 原子发布。
- **读路径完全无锁**：所有 `Get*`、`TryGet*`、`CurrentLocale`、`CurrentCulture` 都通过 `Volatile.Read` 读取当前快照——即便开发期在游戏运行时调用 `Reload()` 热重载磁盘文案，其他正在读取文案的界面或后台任务也绝不会看到半加载或新旧撕裂的脏数据。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `LocalizationManager` | `GFramework.Core.Localization` | 实现 `ITableLocalizationService`、`ILocalizationService` 与 `ILifecycle` | 读取无锁并发安全；`Initialize`、`SetLocale`、`Reload`、`Destroy` 串行并原子替换快照 |
| `ILocalizationTableSource` / `File~` / `InMemory~` / `Json~` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | 目录文件、内存字典、原始 JSON 字符串与自定义本地化表数据源 | `JsonLocalizationTableSource` 使用源生成 `LocalizationJsonContext`，AOT 安全 |
| `Bcp47LocaleFallbackChain` | `GFramework.Core.Localization` | 展开 BCP-47 父级回退链并衔接 `FallbackLanguage` | 无状态、线程安全 |
| `IPluralRuleResolver` / `CldrPluralRuleResolver` / `LocalizationPluralCategory` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | 解析 6 种 CLDR 基数复数分类（`Zero`/`One`/`Two`/`Few`/`Many`/`Other`） | 无状态、线程安全、零反射 |
| `PluralFormatter` | `GFramework.Core.Localization.Formatters` | 模板占位符 `{count:plural:...}` 格式化器，支持双段式与 CLDR 分类式 | 线程安全；默认已按名称 `"plural"` 注册 |
| `GetText` / `TryGetText` / `GetString` / `GetPlural` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | 读表、可选查表、带变量链式格式化与 CLDR 复数选择 | `GetText` 缺失抛异常；`GetString` 缺失返回 `"[Table.Key]"` 占位符 |
| `SetLocale(locale)` / `Reload()` / `LocaleChanged` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | 切换语言、热重载表数据并广播 `LocaleChangedEventArgs` | 订阅者异常会被隔离；退出视图时务必用同一委托引用 `-=` 解绑 |
| `LocalizedMessage` / `LocalizedMessageArg` | `GFramework.Core.Abstractions.Localization` | 引擎无关、延迟翻译的结构化消息与参数联合值 | 不可变值/记录类型，线程安全，支持结构相等性 |

## 常见踩坑 {#pitfalls}

::: warning 视图销毁时忘记解绑 `LocaleChanged` 会泄漏整个 UI 面板
`LocaleChanged` 是标准 C# 事件，订阅时务必把 `EventHandler<LocaleChangedEventArgs>` 保存成方法或字段，在面板关闭或 Godot `_ExitTree()` 里用 `manager.LocaleChanged -= handler` 精确解绑；切勿直接订阅一个无法解绑的匿名 lambda。
:::

::: warning 在 Godot 等虚拟文件系统引擎中，别把 `"res://localization"` 直接喂给 `FileLocalizationTableSource`
`LocalizationConfig.LocalizationPath` 的默认值是 `"res://localization"`，但 Core 层的 `FileLocalizationTableSource` 底层走的是 `System.IO.Directory` / `System.IO.File`。在 Godot 导出包（`.pck`）里，请先解析真实路径、或使用 `JsonLocalizationTableSource` / 自定义 `ILocalizationTableSource` 读取引擎打包资源。
:::

::: warning 非法语言代码会被路径穿越校验直接拒绝
`SetLocale` 与文件数据源会拒绝空白、绝对路径或包含 `..`、`/`、`\` 的语言代码并抛出 `ArgumentException`，避免玩家配置文件被篡改后读取目录外文件。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"通用工具","description":"了解与本地化 compact 格式化器共享的 NumericDisplayFormatter 数值缩写规则。","href":"/core/utility.html","badge":"工具"},
  {"title":"应用配置","description":"在组合根读取并校验初始语言等启动配置。","href":"/core/configuration.html","badge":"配置"},
  {"title":"玩家设置","description":"把玩家选择的语言偏好持久化到统一设置文件并与本地化联动。","href":"/game/setting.html","badge":"游戏层"},
  {"title":"宿主环境","description":"按不同宿主解析资源目录与运行环境。","href":"/core/environment.html","badge":"环境"}
]' />
