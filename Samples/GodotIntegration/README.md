# Godot Runtime Sample

[简体中文](#简体中文) · [English](#english)

## 简体中文

主场景展示移动、收集、暂停、设置和存档。GettingStarted 场景展示资源索引、页面、确认结果与关闭。运行时流程见[完整示例](https://gewuyou.github.io/GFramework/zh-CN/godot/runtime-sample.html)。

[查看教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/godot-integration.html)

## English

The main scene shows movement, collection, pause, settings, and saving. The GettingStarted scene demonstrates resource indexing, page opening, dialog results, and shutdown. See the [runtime walkthrough](https://gewuyou.github.io/GFramework/godot/runtime-sample.html).

[Read the walkthrough](https://gewuyou.github.io/GFramework/tutorials/godot-integration.html)

## 运行 · Run

```bash
dotnet build Samples/GodotIntegration/GodotIntegration.csproj -c Debug
godot --headless --editor --path Samples/GodotIntegration --import
godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn
```

## 自检 · Smoke tests

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke
godot --headless --path Samples/GodotIntegration -- --smoke
```

GettingStarted 的无头自检同时覆盖场景工厂的类型校验、绑定失败释放、按键创建，以及音效总线的父子路由。

The GettingStarted smoke also checks typed binding and cleanup, registered scene creation, and audio bus routing.

## 场景工厂与本地诊断 · Scene factory and local diagnostics

完成 Debug 构建和 Godot 导入后，可以由 Godot 测试项目运行场景工厂原生契约。将 `GFRAMEWORK_GODOT_TEST_EXECUTABLE` 指向 Godot .NET 可执行文件。

```bash
GFRAMEWORK_GODOT_TEST_EXECUTABLE="$(command -v godot)" dotnet test GFramework.Godot.Tests/GFramework.Godot.Tests.csproj -c Release --filter 'FullyQualifiedName=GFramework.Godot.Tests.Scene.GodotSceneFactoryTests.CreateTyped_RejectsInvalidRoots_InGodot'
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --diagnostics-example
```

诊断示例仅使用合成输入，输出默认、附带存档和附件超限三份 ZIP。终端会显示它们在 `user://diagnostics-example/` 下的路径。

See the [local diagnostic export guide](https://gewuyou.github.io/GFramework/zh-CN/godot/storage#本地诊断包示例).
