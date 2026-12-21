# 第三方许可证归属索引 (Third-Party License Index)

本目录保存 `GFramework` 在架构设计、实现借鉴或基准对照中参考的第三方开源项目许可证原文。本文件仅作为归属与模块映射索引使用，不修改、不替代各原始 MIT 许可证文本的法律效力；仓库主体代码仍依据根目录 [LICENSE](../LICENSE) 以 Apache License 2.0 发布。

> This directory retains the original MIT license notices for third-party open-source projects referenced by `GFramework` across implementation, design contracts, or benchmarks. This file serves strictly as an attribution index and does not modify or supersede the original MIT license texts.

## 归属总览

| 项目 | 许可证 | 版权与上游来源 | 本地许可证文件 | 对应 GFramework 模块 | 保留范围与说明 |
| --- | --- | --- | --- | --- | --- |
| `GodotLogger` | MIT | `Copyright (c) 2025 gamedo` | [`GodotLogger/LICENSE`](./GodotLogger/LICENSE) | `GFramework.Godot/Logging/` | 配置发现顺序（`GODOT_LOGGER_CONFIG` → 可执行文件目录 `appsettings.json` → `res://appsettings.json`）、基于 `FileSystemWatcher` 的热重载、`Debug`/`Release` 双输出模板及 `{level:u3}` / `{category:l16}` / `{color}` 占位符格式参考 |
| `Mediator` | MIT | `Copyright (c) 2022 Martin Othamar`<br>上游：<https://github.com/martinothamar/Mediator> | [`Mediator/LICENSE`](./Mediator/LICENSE) | `GFramework.Cqrs.Abstractions/`<br>`GFramework.Cqrs/`<br>`GFramework.Cqrs.SourceGenerators/`<br>`GFramework.Cqrs.Benchmarks/` | 消息契约、编译期分发与处理器注册表设计参考，以及 `GFramework.Cqrs.Benchmarks` 中针对 `Mediator.Abstractions` / `Mediator.SourceGenerator` 的性能对照基准 |
| `More-Effective-Godot-Coroutines` | MIT | `Copyright (c) 2023 Teal Rogers, Isar Arason (WeaverDev)` | [`More-Effective-Godot-Coroutines/LICENSE`](./More-Effective-Godot-Coroutines/LICENSE) | `GFramework.Core.Abstractions/Coroutine/`<br>`GFramework.Core/Coroutine/`<br>`GFramework.Godot/Coroutine/` | 协程调度模型、时间段切分（`Segment`）、节点生命周期归属以及句柄（`CoroutineHandle`）语义设计参考 |

## 保留与维护说明

- **为何持续保留全部三份 MIT 声明**：虽然 `GFramework` 已在核心调度、CQRS 运行时与日志适配层演进出独立实现，相关模块仍保留了源自上述项目的结构设计、契约参考、兼容语义或对照基准。依据 MIT 许可证关于保留版权声明与许可条款的要求，三份原始 `LICENSE` 文件应持续保留在本目录中，不得随意删除或合并覆盖。
- **维护约定**：后续如新增受第三方开源实现或设计启发的模块，应在本目录下为对应上游项目补充完整原始许可证文本并同步更新上表；仅引用上述原始项目未在仓库文档或提交历史中公开记录上游链接时，按本地 `LICENSE` 原文注明项目名与版权持有人，不臆测或补充未核实 URL。
