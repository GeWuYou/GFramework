# 当前架构

源码、项目文件和行为测试定义当前实现。本页说明稳定边界；框架采用说明见[Core 指南](../../docs/zh-CN/core/index.md)。

## 依赖方向

Core.Abstractions 定义能力契约（含统一 `ILocalizationService` 根抽象），Core 提供实现。Core 不引用 CQRS、Game、Godot 或生成器。CQRS runtime 独立使用标准 DI；Game 仅内置 `System.Text.Json`（零第三方 JSON/YAML 依赖）提供 Mod、存档、UI 与场景服务；YAML 配置与内容包加载器按需拆分到 `Game.Yaml` 与 `Godot.Yaml`；Godot 和 ECS 提供各自宿主适配。

编译期能力仅进入消费项目，运行时、契约和聚合包不引用生成器。Core 生成器保留枚举与优先级，CQRS、Game 和 Godot 生成器负责各自输入。

## 组合根与生命周期

普通业务对象使用构造注入，Model/System/Utility 是职责约定。容器仅在组合根和宿主接线访问。标准 IServiceCollection 描述依赖；异步宿主通过 IAsyncArchitectureHost 声明接线能力，Core 不反射探测覆写；Architecture 构建并拥有唯一 provider，通过受阶段检查的 Services 暴露标准解析接口。

普通服务不自动启动。AddComponent 登记服务键与生命周期元数据，按 order 升序、同值登记顺序启动，逆实际开始顺序停止；失败的初始化尝试也参与清理。组件键在最终配置完成后检查唯一且未被替换的原始非 keyed Singleton 描述符，再构建 provider；后续模块不能悄然覆盖该约束。配置型模块只组织 IServiceCollection，不拥有第二套容器或进程级注册表。

启动失败、取消和正常停止均闭合业务停止、宿主分离与 provider 释放。停止调用共享同一结果；单个清理失败不跳过其余清理。外部实例由调用者拥有，DI 创建的资源由 provider 拥有。避免工厂别名将同一资源重复登记为拥有对象。

日志使用实例级标准 ILoggerFactory/ILogger&lt;T&gt;。业务不通过全局上下文、角色基类或通用服务定位器取依赖。

## 运行能力

- EventBus 每个类型一个同步通道，优先级与普通订阅统一快照；订阅返回独立 IDisposable。
- StateMachine 独立于容器和事件系统，串行切换、回退与终态清理，失败后只允许停止。
- ResourceManager 合并同键加载并返回独立租约；调用者取消不取消其他等待者，关闭等待加载与已开始的释放回调，关闭后已有租约有效至归还。
- Option/Result 是可选的显式返回工具；取消按异步取消语义传播。
- 协程、Store、属性、暂停和其他能力可独立采用，其所有权与线程契约由各接口说明。

## 宿主与线程

Godot 保留其场景树和主循环，拥有者负责装配节点依赖。原生访问通过宿主 dispatcher 进入拥有线程。DI 解析安全不等于服务或引擎安全；标准 provider 的异步释放也不保证延续在调用线程。持有原生对象的适配器在自身清理边界调度。

`GodotSceneFactory` 在拥有线程实例化并持有原生场景根。强类型入口在挂载前校验根类型并执行应用绑定，在成功返回行为时转交所有权。失败时回收新实例。游戏场景与 UI 页面分别沿用各自的路由和宿主。

`IUiService.MountExternalViewAsync`（及 Godot 侧 `MountExternalControlAsync`）允许将外部预创建控件纳入统一模态栈、暂停与返回管理而不转移其释放所有权；`GodotUiInputBridge` 委托统一迟滞追踪器 `GodotInputDeviceHysteresisTracker`，并在 `UiFocusPolicy.GamepadOnly` 模式下按顶层激活模态边界自动切换手柄焦点与键鼠焦点抑制。

资源加载器及其释放能力必须存活到最后租约归还。管理器关闭完成与全部外部租约归还是不同条件；应用停止应先收回任务、订阅和租约，再释放所属基础设施。

## 示例与维护

GodotIntegration 的 GettingStarted 场景提供资源登记、页面、确认窗口及 Architecture 生命周期的精简采用路径，教程直接引用其可编译源码。

MinimalApp 展示普通 DI 和可选编排。GodotIntegration 展示宿主接线。DodgeTheCreeps 提供完整直接采用路径；DodgeTheCreeps.Advanced 用相同功能展示纯 C# 规则/用例与宿主适配，拥有独立数据目录。

新增功能优先放在所属功能内，以实际依赖决定接口与程序集边界。行为测试验证规则、生命周期和错误语义；原生测试验证场景树、输入、资源、导出与跨进程数据。构建、托管测试和原生运行分别提供各自范围的证据。

历史评估与阶段执行报告通过 Git 历史查阅，不作为当前架构或待办依据。

## 可选消息与原生 ECS 边界

Godot 不引用 CQRS，消息分发由消费工程显式选择。CQRS 管道登记使用标准 ServiceLifetime，默认 Transient，开放泛型映射在登记时校验；Scoped runtime 和行为共享调用方作用域，流的作用域覆盖完整枚举。

ArchEcsModule 只配置服务，ArchRuntime 管理借用 World／系统的业务生命周期。宿主驱动原生 ISystem 的三阶段更新；稳定优先级排序，失败后封闭更新，逆序停止已尝试启动的 IDestroyable 系统。provider 或直接创建者分别负责最终释放。Group 是一个顶层拥有对象，不重复登记内部子系统。

ECS 的统计策略在构造时固定，默认关闭。启用后复用帧测量存储，读取时生成不可变快照；未执行阶段与失败阶段明确区分。runtime 限定宿主拥有线程，快照可跨线程分享。采用和关闭的可执行路径见[Arch ECS 接入](../../docs/zh-CN/ecs/arch.md)。

Godot 等具有线程约束的宿主应显式提供 `AddArch(..., hostContext: SynchronizationContext.Current)`，并用异步 Architecture 启动／停止。该路径把 World、系统和 runtime 的激活、初始化及业务停止派发回拥有上下文，避免前置异步组件导致线程切换；普通同步宿主省略此参数。最终资源释放仍由对象拥有者负责，持有原生对象的系统应在自己的释放边界进行宿主调度。

## 观察与动态边界

完成／状态变化通知在提交后逐个隔离直接订阅者及诊断通道异常，业务 hook、guard、reducer 和 EventBus 保留原异常契约。根服务入口覆盖 keyed 解析和自身 provider 身份，不追踪全部作用域；宿主先停止工作并结束其作用域。

YAML 保留泛型提交委托，配置表提供非泛型键存在能力；独立数据仓库用显式类型登记处理异构批次。消费端 CQRS 生成入口直接创建注册器并提供编译委托（`AddCqrsHandlers(CqrsRegistration.CreateRegistry())` 或显式强类型注册），v5.0 起已移除运行时程序集扫描与反射回退。Mod 激活、Harmony 加载上下文桥接和任意委托弱订阅继续使用局部必要反射。

## 独立规则包与工具

Gameplay.Timing、Gameplay.Grid 和 Gameplay.Common 可单独引用，无引擎、容器或生成器依赖。Core 经类型转发兼容既有时钟。Godot 组合根仍由 GameRuntimeModule 协调停止，宿主承担原生线程与生命周期。独立 Python 工具从 tools/gframework-game-tools 分发，编排器保留 `.NET` 编译服务器、按子进程隔离阶段一静态门禁并开放阶段三过滤与后置钩子，工程入口保留自身策略。

## 纯无头 Core 范式与可选维护冻结层

- **纯无头 Core 一等公民范式**：核心架构、玩法计算（`Gameplay.*`）、版本化存档（`Game`）与联机协议（`Networking`）保持零引擎依赖，直接在纯 `.NET 10` NUnit 测试中执行确定性验证；Godot 层（`Godot`、`Godot.Acceptance`）定位为薄宿主展示壳，负责场景树挂载、输入路由、主题渲染、一站式诊断运行时（`GodotDiagnosticsRuntime`）与运行期 UI 验收探针。
- **12 个可选维护冻结包**：`GeWuYou.GFramework`（聚合壳）、`Core.SourceGenerators`、`Cqrs`、`Cqrs.Abstractions`、`Cqrs.SourceGenerators`、`Ecs.Arch`、`Ecs.Arch.Abstractions`、`Game.Yaml`、`Godot.Yaml`、`Game.Modding`、`Game.Harmony` 与 `Godot.Testing`。
- **5 个可选维护冻结节点生成器**：`[GetNode]`、`[BindNodeSignal]`、`[AutoScene]`、`[AutoLoad]` 与 `[AutoRegisterExportedCollections]`。
- **兼容与演进边界**：以上 12 个包与 5 个节点生成器全部继续保留并在 `v5.x` 保持向后兼容、不做破坏性移除，仅作为按需采用的可选维护扩展层；增量演进资源优先投入无头 Core/Gameplay/Data 基座、薄 Godot 宿主/UI/验收层、编译期分析器与单向资产元数据生成器。
