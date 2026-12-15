---
title: "游戏文本本地化"
description: "按语言子目录加载 JSON 文本表，支持回退解析、动态变量格式化器、语言切换订阅与延迟解析的结构化消息。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["LocalizationManager", "ILocalizationService", "ITableLocalizationService", "LocaleChangedEventArgs", "LocalizationConfig", "ILocalizationString", "ILocalizationFormatter", "LocalizedMessage", "LocalizedMessageArg"]
difficulty: "beginner"
---

# 游戏文本本地化 {#overview}

`LocalizationManager` 按语言子目录加载扁平 JSON 文本表，在缺失键名或整张表时自动回退到回退语言，支持通过可插拔格式化器渲染动态占位符，并在切换语言时通知视图刷新。对于引擎无关的纯领域逻辑与联机协议，`GFramework.Core.Abstractions.Localization` 还提供 `LocalizedMessage` 与 `LocalizedMessageArg`，支持在展示边界按客户端语言延迟翻译。

## 适用场景

- 需要在运行时从宿主可访问目录加载 JSON 文本表并切换显示语言的应用与游戏，使用 `LocalizationManager`（`ITableLocalizationService : ILocalizationService`）。
- 需要在纯 C# 规则层、服务端或战斗日志中传递可翻译消息而不绑定客户端当前语言时，使用 `LocalizedMessage` 与 `LocalizedMessageArg`。

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 准备文本表 {#tables}

将 `LocalizationConfig.LocalizationPath` 指向宿主可直接访问的文件系统目录（在 Godot 等引擎中，请先在宿主层解析真实路径再初始化 `LocalizationManager`）。每种语言一个子目录，每个 `.json` 文件对应一张表，不含扩展名的文件名即为表名：

```text
localization/
├── eng/
│   ├── menu.json
│   └── hud.json
└── zhs/
    └── menu.json
```

示例 `localization/eng/menu.json`：

```json
{
  "play": "Play",
  "settings": "Settings",
  "greeting": "Welcome, {player}!",
  "coins": "{count:compact:1} {count:plural:coin|coins}"
}
```

在启动阶段初始化 `LocalizationManager`，配置 `DefaultLanguage` 与 `FallbackLanguage`，并为回退语言准备完整的表。当目标语言缺少某个键，甚至缺少整张在回退语言中存在的表时，`LocalizationManager` 会自动委托回退表完成查找。

```csharp
using System;
using System.IO;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

public static class LocalizationDemo
{
    public static void Run(string localizationDirectory)
    {
        var config = new LocalizationConfig
        {
            LocalizationPath = localizationDirectory,
            DefaultLanguage = "eng",
            FallbackLanguage = "eng",
        };

        var manager = new LocalizationManager(config);
        manager.Initialize();

        // 直接读取（表或键缺失时抛出 LocalizationTableNotFoundException / LocalizationKeyNotFoundException）。
        string playLabel = manager.GetText("menu", "play");

        // 可选条目使用 TryGetText。
        if (manager.TryGetText("menu", "subtitle", out var subtitle))
        {
            Console.WriteLine(subtitle);
        }

        // 使用内置格式化器（"if"、"plural"、"compact"）渲染动态文本。
        string coinBanner = manager.GetString("menu", "coins")
            .WithVariable("count", 12500)
            .Format();

        Console.WriteLine($"{playLabel} — {coinBanner}");

        manager.Destroy();
    }
}
```

## 切换语言 {#switch}

调用 `SetLocale(locale)` 会按需加载目标语言表、更新 `CurrentLocale` 与 `CurrentCulture`，并触发统一的 `LocaleChanged` 事件（`EventHandler<LocaleChangedEventArgs>`）。

内置常见语言代码映射包括 `"eng"`（`en-US`）、`"zhs"`（`zh-CN`）、`"zht"`（`zh-TW`）、`"jpn"`（`ja-JP`）、`"kor"`（`ko-KR`）、`"fra"`（`fr-FR`）、`"deu"`（`de-DE`）、`"spa"`（`es-ES`）与 `"rus"`（`ru-RU`）；标准 BCP-47 代码（如 `"en-GB"`）会直接传给 `CultureInfo`。

订阅语言变化时请保存同一个 `EventHandler<LocaleChangedEventArgs>` 事件处理器引用，以便视图关闭时准确取消订阅：

```csharp
void OnLocaleChanged(object? sender, LocaleChangedEventArgs args)
{
    Console.WriteLine($"Locale switched {args.PreviousLocale} -> {args.CurrentLocale}: {manager.GetText("menu", "play")}");
}

manager.LocaleChanged += OnLocaleChanged;
manager.SetLocale("zhs");
// 视图关闭时取消订阅：
manager.LocaleChanged -= OnLocaleChanged;
```

`LocalizationManager` 默认注册了三个内置 `ILocalizationFormatter`，用于 `{variable:formatter:args}` 占位符语法：

- `if`（`ConditionalFormatter`）— 条件文本选择。
- `plural`（`PluralFormatter`）— 单复数选择。
- `compact`（`CompactNumberLocalizationFormatter`）— 基于 `NumericDisplay` 的紧凑数值格式。

可通过 `RegisterFormatter(name, formatter)` 注册自定义格式化器。

## 延迟解析的结构化消息 {#structured-messages}

当纯 C# 领域逻辑、无头模拟或跨语言联机协议需要传递可翻译文本而不绑定具体语言或引擎时，请使用 `GFramework.Core.Abstractions.Localization` 中的 `LocalizedMessage` 与 `LocalizedMessageArg`：

- `LocalizedMessage` 是不可变 `record`，持有消息键 `Key` 与有序只读参数列表 `IReadOnlyList<LocalizedMessageArg> Arguments`。
- `LocalizedMessageArg` 是可序列化的 `readonly record struct`，支持纯文本（`Text`）、整数（`Integer`）、浮点数（`Number`）、布尔（`Boolean`）或嵌套 `LocalizedMessage`。
- `LocalizedMessage.Join(separatorKey, parts)` 使用接收两个参数的分隔模板键将多条消息按顺序左折叠拼接。
- 在最终展示边界通过 `arg.ToFormatValue(translate)` 递归投影参数，并结合客户端 `CultureInfo` 完成格式化：

```csharp
using System;
using System.Globalization;
using GFramework.Core.Abstractions.Localization;

// 领域层产出与语言无关的结构化消息：
LocalizedMessage itemName = LocalizedMessage.From("item.potion");
LocalizedMessage logEntry = LocalizedMessage.Of("combat.used_item", "Alice", itemName, 3L);

// 展示边界按客户端当前语言递归翻译与格式化：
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

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `LocalizationManager(LocalizationConfig? config = null)` | `GFramework.Core.Localization` | 实现 `ITableLocalizationService`（`ILocalizationService`）与 `ILifecycle`，扫描语言目录并缓存 `ILocalizationTable`。 | 不含内部锁；请在 UI/宿主线程初始化与切换语言。 |
| `GetText(table, key)` / `TryGetText(table, key, out text)` | `GFramework.Core.Abstractions.Localization` | 读取原始本地化文本，并自动执行跨键/跨表回退。 | `GetText` 缺失时抛出 `LocalizationTableNotFoundException` 或 `LocalizationKeyNotFoundException`；`TryGetText` 捕获 `LocalizationException` 返回 `false`。 |
| `GetString(table, key)` | `GFramework.Core.Abstractions.Localization` | 返回链式 `ILocalizationString`（`WithVariable`、`WithVariables`、`Format`、`GetRaw`、`Exists`）。 | 键缺失时 `GetRaw()` / `Format()` 返回 `"[Table.Key]"` 占位符而不抛异常。 |
| `SetLocale(locale)` / `CurrentLocale` / `LocaleChanged` | `GFramework.Core.Abstractions.Localization` | 切换活动语言、更新 `CurrentLocale` 与 `CurrentCulture`，并广播 `LocaleChangedEventArgs`。 | 单个订阅者异常会被隔离；视图关闭时请使用 `-=` 解绑同一处理器引用。 |
| `LocalizedMessage` / `LocalizedMessageArg` | `GFramework.Core.Abstractions.Localization` | 面向延迟翻译的不可变、引擎无关结构化消息与参数联合值。 | 不可变值/记录类型，线程安全，使用序数结构相等性。 |

## 常见陷阱与最佳实践

::: warning 注销语言订阅时必须传入同一事件处理器
请保存 `EventHandler<LocaleChangedEventArgs>` 委托或方法组，并在视图关闭时通过 `manager.LocaleChanged -= handler` 解除订阅，避免视图泄漏。
:::

::: warning 语言代码的路径穿越校验
`SetLocale` 与语言加载会拒绝空白、绝对路径或包含 `..`、`/`、`\` 的非法语言代码并抛出 `ArgumentException`，确保文件读取严格限定在 `LocalizationConfig.LocalizationPath` 目录内。
:::

::: tip 初始化前解析引擎虚拟路径
`LocalizationConfig.LocalizationPath` 的默认值是 `"res://localization"`，但 Core 的 `LocalizationManager` 直接使用 `System.IO.Directory` 与 `System.IO.File` 读取文件。在使用虚拟文件系统的引擎中，请传入宿主解析后的真实文件系统路径，或使用引擎层适配器。
:::

## 相关主题

- [应用配置](./configuration.md) — 在组合根加载与校验启动参数。
- [宿主环境](./environment.md) — 按宿主解析路径与运行环境。
- [通用工具](./utility.md) — 与内置 `compact` 格式化器共享的紧凑数值格式化工具。
