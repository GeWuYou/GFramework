---
title: "验证移动端表现"
description: "面向移动设备的帧预算、前后台生命周期、存档安全、资源内存与 Godot 导出检查清单。"
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "IPauseStackManager"
  - "IResourceManager"
  - "VersionedDocumentStore<T>"
  - "IInputDeviceTracker"
difficulty: "intermediate"
---

# 验证移动端表现 {#overview}

移动设备同时面临更紧的散热/内存预算与更频繁的系统级生命周期中断（切后台、来电打断、低内存回收、屏幕旋转与安全区变化）。尽早在真实的中低端目标机型上验证，不要仅凭桌面端帧率做推演。

## 生命周期与中断检查表 {#lifecycle-checklist}

| 场景 | 预期游戏行为 | GFramework 接入点 |
| --- | --- | --- |
| 应用进入后台（`NotificationApplicationPaused` / 失焦） | 干净暂停模拟与音频；及时刷盘关键设置与待提交自动存档 | 向 `IPauseStackManager` 压入独立 `PauseGroup` 作用域；通过 `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` 与 `SettingsModel` 执行原子落盘。 |
| 应用回到前台（`NotificationApplicationResumed`） | 弹出后台暂停作用域；恢复音频焦点；检查网络心跳或重连状态 | 使用 `IDisposable` 暂停令牌保持成对入栈/出栈，防止重复恢复造成暂停栈失衡。 |
| 系统杀掉后台进程 | 下次启动能无损读取最近一次已提交的存档 | 依托[文件存储与快照](../game/storage.md)的事务快照与备份机制。 |
| 屏幕旋转 / 刘海屏安全区 / DPI 缩放 | HUD 保持在安全区域内，按钮无裁切、文字清晰可读 | 使用响应式 Godot `Control` 锚点与容器布局，并按目标分辨率比例开展 UI 可读性校验。 |

## 内存、资源与散热预算 {#resource-budget}

- **审计场景切换时的资源租约**：核对 `IResourceManager` 租约释放情况，确保上一关卡的纹理、音频和 `PackedScene` 在新关卡加载前已正确归零释放。
- **避免持续的每帧 GC 抖动**：高频 Gen0 分配会显著推高移动 SoC 功耗并触发降频与 GC 卡顿；请遵循[测量游戏性能](./performance.md)中的零分配热路径规范。
- **在加载界面预热对象池**：在加载遮罩期间预创建[Godot 节点池](../godot/pool.md)对象，避免首波战斗叠加着色器编译与节点实例化卡顿。
- **限制静态界面与暂停期后台开销**：暂停或停留在菜单页时，停止高频轮询局域网发现或无关协程。

## 导出与 AOT 就绪检查 {#export-readiness}

- **最小化运行时反射**：启用[CQRS 处理器注册表生成器](../source-generators/cqrs-handler-registry-generator.md)、[Schema 配置生成器](../source-generators/schema-config-generator.md)与 Godot 源码生成器，避免启动期反射扫描与动态代码生成。
- **将平台 SDK 收口在宿主层**：应用内购、系统分享、震动反馈与权限弹窗应封装在窄接口（`*.Abstractions`）之后，仅在宿主项目中实现，使纯 C# 玩法测试仍可在桌面 CI 中快速运行。
- **验证真实导出包**：编辑器预览与移动端导出包在路径大小写敏感度（`res://` 与 `user://`）、纹理压缩及裁剪链接行为上存在差异。每次发版前至少验证：
  1. 全新安装冷启动（无历史 `user://` 存档与设置）。
  2. 保存 → 强杀进程 → 重启 → 读档往返。
  3. 覆盖旧版本存档的升级迁移路径。
  4. 离线 / 飞行模式启动不会卡死在网络或平台 API 初始化上。

::: warning 注意 `user://` 路径与大小写敏感差异
Windows / macOS 桌面文件系统通常大小写不敏感，而 Android / iOS / Linux 导出包严格区分资源路径大小写。配置域、Schema 文件名与资源键请统一使用小写规范，并将所有可写玩家数据统一经由 `GodotFileStorage`（`user://`）落盘。
:::

## 相关文档 {#related}

- [测量游戏性能](./performance.md)
- [暂停 Godot 场景树](../godot/pause.md)
- [Godot 读写路径](../godot/storage.md)
- [数据与版本化存档](../game/data.md)
