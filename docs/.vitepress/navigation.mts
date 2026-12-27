// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

import type { DefaultTheme } from 'vitepress'

export type DocItem = readonly [zh: string, en: string, route: string]

export interface DocSubgroup {
  readonly zh: string
  readonly en: string
  readonly items: readonly DocItem[]
}

export interface DocSection {
  readonly id: string
  readonly domain: 'getting-started' | 'guides' | 'tutorials' | 'reference'
  readonly zh: string
  readonly en: string
  readonly routePrefixes: readonly string[]
  readonly items?: readonly DocItem[]
  readonly subgroups?: readonly DocSubgroup[]
}

export interface LlmsBundleSpec {
  readonly id: string
  readonly zhTitle: string
  readonly enTitle: string
  readonly zhDescription: string
  readonly enDescription: string
  readonly routePrefixes: readonly string[]
  readonly exactRoutes?: readonly string[]
}

export const DOC_SECTIONS: readonly DocSection[] = [
  {
    id: 'getting-started',
    domain: 'getting-started',
    zh: '入门引导',
    en: 'Getting Started',
    routePrefixes: ['getting-started/', 'ai-docs'],
    items: [
      ['入门总览', 'Overview', 'getting-started/index'],
      ['架构与核心概念', 'Architecture & Concepts', 'getting-started/architecture-overview'],
      ['安装与选包', 'Installation & Packages', 'getting-started/installation'],
      ['5 分钟快速开始', 'Quickstart', 'getting-started/quick-start'],
      ['AI 辅助开发与爬取接入', 'AI & LLM Docs Guide', 'ai-docs']
    ]
  },
  {
    id: 'guides',
    domain: 'guides',
    zh: '任务速查与版本固定',
    en: 'Task Index & Pinning',
    routePrefixes: ['guides/'],
    items: [
      ['任务速查与接入指南', 'Task Index & Guides', 'guides/index'],
      ['v4.0.0 迁移指南', 'v4.0.0 Migration Guide', 'guides/migration-v4'],
      ['v3.0.0 迁移指南', 'v3.0.0 Migration Guide', 'guides/migration-v3']
    ]
  },
  {
    id: 'core',
    domain: 'guides',
    zh: 'Core 基础框架',
    en: 'Core Framework',
    routePrefixes: ['core/'],
    subgroups: [
      {
        zh: '应用装配与生命周期',
        en: 'Composition & Lifecycle',
        items: [
          ['Core 概览', 'Core Overview', 'core/index'],
          ['应用装配与生命周期', 'Application Composition & Lifecycle', 'core/architecture'],
          ['依赖注入', 'Dependency Injection', 'core/ioc'],
          ['生命周期组件', 'Lifecycle Components', 'core/lifecycle'],
          ['异步初始化', 'Asynchronous Initialization', 'core/async-initialization'],
          ['声明服务与节点依赖', 'Service & Node Dependencies', 'core/context']
        ]
      },
      {
        zh: '领域建模与消息通信',
        en: 'Domain Modeling & Messaging',
        items: [
          ['领域状态（Model）', 'Domain State (Model)', 'core/model'],
          ['应用服务（System）', 'Application Services (System)', 'core/system'],
          ['业务规则（Rule）', 'Domain Rules (Rule)', 'core/rule'],
          ['写入请求（Command）', 'Write Requests (Command)', 'core/command'],
          ['读取请求（Query）', 'Read Requests (Query)', 'core/query'],
          ['CQRS 请求、通知与流', 'CQRS Requests, Notifications & Streams', 'core/cqrs'],
          ['同步事件总线', 'Synchronous Event Bus', 'core/events']
        ]
      },
      {
        zh: '状态与流程控制',
        en: 'State & Flow Control',
        items: [
          ['可绑定属性', 'Bindable Properties', 'core/property'],
          ['集中状态管理', 'Shared State Management', 'core/state-management'],
          ['异步状态机', 'Asynchronous State Machines', 'core/state-machine'],
          ['协程调度', 'Coroutine Scheduling', 'core/coroutine'],
          ['暂停请求栈', 'Pause Request Stack', 'core/pause']
        ]
      },
      {
        zh: '资源与运行基础设施',
        en: 'Resources & Runtime Facilities',
        items: [
          ['资源租约管理', 'Resource Leases', 'core/resource'],
          ['对象池', 'Object Pools', 'core/pool'],
          ['游戏文本本地化', 'Game Text Localization', 'core/localization'],
          ['应用日志', 'Application Logging', 'core/logging'],
          ['运行时性能监控与诊断导出', 'Runtime Performance & Diagnostics', 'core/runtime-performance'],
          ['应用配置', 'Application Configuration', 'core/configuration'],
          ['宿主环境', 'Host Environment', 'core/environment']
        ]
      },
      {
        zh: '函数式与通用工具',
        en: 'Functional & Utilities',
        items: [
          ['Option 与 Result', 'Option & Result', 'core/functional'],
          ['通用扩展方法', 'General Extensions', 'core/extensions'],
          ['通用工具与时钟', 'Utilities & Simulation Helpers', 'core/utility']
        ]
      }
    ]
  },
  {
    id: 'game',
    domain: 'guides',
    zh: 'Game 业务与玩法系统',
    en: 'Game & Gameplay Systems',
    routePrefixes: ['game/'],
    subgroups: [
      {
        zh: '配置与内容扩展',
        en: 'Configuration & Content',
        items: [
          ['Game 概览', 'Game Overview', 'game/index'],
          ['类型化游戏配置', 'Typed Game Configuration', 'game/config-system'],
          ['VS Code 配置工具', 'VS Code Configuration Tool', 'game/config-tool'],
          ['DLC 与资料型模组', 'DLC & Data Mods', 'game/content-packs'],
          ['代码模组与 Harmony', 'Code Mods & Harmony', 'game/code-mods']
        ]
      },
      {
        zh: '存档、存储与设置',
        en: 'Persistence & Settings',
        items: [
          ['数据与版本化存档', 'Data & Versioned Saves', 'game/data'],
          ['文件存储与快照', 'File Storage & Snapshots', 'game/storage'],
          ['JSON 序列化', 'JSON Serialization', 'game/serialization'],
          ['玩家设置管理', 'Player Settings', 'game/setting']
        ]
      },
      {
        zh: '场景、界面与输入',
        en: 'Scenes, UI & Input',
        items: [
          ['场景路由', 'Scene Routing', 'game/scene'],
          ['UI 路由与对话框', 'UI Routes & Dialogs', 'game/ui'],
          ['输入绑定与 UI 动作', 'Input Bindings & UI Actions', 'game/input']
        ]
      },
      {
        zh: '独立玩法规则包',
        en: 'Standalone Gameplay Packages',
        items: [
          ['独立玩法规则包总览', 'Standalone Gameplay Packages', 'game/gameplay-packages'],
          ['游戏属性求值（Stats）', 'Gameplay Stat Evaluation', 'game/gameplay-stats']
        ]
      }
    ]
  },
  {
    id: 'godot',
    domain: 'guides',
    zh: 'Godot 4.8 集成',
    en: 'Godot 4.8 Integration',
    routePrefixes: ['godot/'],
    subgroups: [
      {
        zh: '宿主装配与运行示例',
        en: 'Host Composition & Samples',
        items: [
          ['Godot 集成概览', 'Godot Integration Overview', 'godot/index'],
          ['Godot 宿主装配', 'Compose a Godot Host', 'godot/architecture'],
          ['运行 Godot 示例', 'Run the Godot Runtime Sample', 'godot/runtime-sample']
        ]
      },
      {
        zh: '场景、UI 与交互',
        en: 'Scenes, UI & Input',
        items: [
          ['挂载 Godot 场景与开屏', 'Mount Godot Scenes & Splash', 'godot/scene'],
          ['挂载 Godot UI', 'Mount Godot UI', 'godot/ui'],
          ['适配 Godot InputMap', 'Adapt Godot InputMap', 'godot/input'],
          ['连接 Godot 信号', 'Connect Godot Signals', 'godot/signal'],
          ['暂停 Godot 场景树', 'Pause the Godot Scene Tree', 'godot/pause']
        ]
      },
      {
        zh: '运行设施与持久化',
        en: 'Runtime & Persistence',
        items: [
          ['在 Godot 中运行协程', 'Run Coroutines in Godot', 'godot/coroutine'],
          ['复用 Godot 节点', 'Reuse Godot Nodes', 'godot/pool'],
          ['加载 Godot 资源', 'Load Godot Resources', 'godot/resource'],
          ['Godot 读写路径', 'Godot Storage Paths', 'godot/storage'],
          ['应用 Godot 设置与本地化', 'Apply Godot Settings & Localization', 'godot/setting'],
          ['Godot 音频服务与程序化音效', 'Godot Audio Service & Procedural SFX', 'godot/audio'],
          ['Godot 视觉特效与打击感编排', 'Godot VFX, Choreography & Shaders', 'godot/vfx'],
          ['输出到 Godot 控制台', 'Log to the Godot Console', 'godot/logging'],
          ['Godot 扩展方法', 'Godot Extensions', 'godot/extensions']
        ]
      }
    ]
  },
  {
    id: 'networking',
    domain: 'guides',
    zh: '联机网络',
    en: 'Networking',
    routePrefixes: ['networking/'],
    items: [
      ['联机网络与传输适配', 'Networking & Transports', 'networking/index']
    ]
  },
  {
    id: 'ecs',
    domain: 'guides',
    zh: 'Arch ECS',
    en: 'Arch ECS',
    routePrefixes: ['ecs/'],
    items: [
      ['Arch ECS 概览', 'Arch ECS Overview', 'ecs/index'],
      ['运行 Arch ECS 系统', 'Run Arch ECS Systems', 'ecs/arch']
    ]
  },
  {
    id: 'best-practices',
    domain: 'guides',
    zh: '项目实践',
    en: 'Project Practices',
    routePrefixes: ['best-practices/'],
    items: [
      ['项目设计实践概览', 'Project Practices Overview', 'best-practices/index'],
      ['组织项目依赖', 'Organize Project Dependencies', 'best-practices/architecture-patterns'],
      ['处理失败与取消', 'Handle Failures & Cancellation', 'best-practices/error-handling'],
      ['测量游戏性能', 'Measure Game Performance', 'best-practices/performance'],
      ['验证移动端表现', 'Verify Mobile Behavior', 'best-practices/mobile-optimization'],
      ['接入游戏网络同步', 'Integrate Network Synchronization', 'best-practices/multiplayer']
    ]
  },
  {
    id: 'tutorials-overview',
    domain: 'tutorials',
    zh: '教程与示例',
    en: 'Tutorials & Examples',
    routePrefixes: ['tutorials/'],
    items: [
      ['可运行示例总览', 'Runnable Examples Overview', 'tutorials/index']
    ]
  },
  {
    id: 'tutorials-basic',
    domain: 'tutorials',
    zh: '第一个 C# 应用（7 步教程）',
    en: 'First C# Application (7 Steps)',
    routePrefixes: ['tutorials/basic/'],
    items: [
      ['教程导览', 'Series Overview', 'tutorials/basic/index'],
      ['1. 准备示例环境', '1. Prepare the Environment', 'tutorials/basic/01-environment'],
      ['2. 理解启动入口', '2. Understand the Entry Point', 'tutorials/basic/02-project-setup'],
      ['3. 管理订单状态', '3. Manage Order State', 'tutorials/basic/03-counter-basic'],
      ['4. 定义领域规则', '4. Define Domain Rules', 'tutorials/basic/04-model-refactor'],
      ['5. 执行业务用例', '5. Run an Application Use Case', 'tutorials/basic/05-command-system'],
      ['6. 装配依赖与组合根', '6. Compose Dependencies', 'tutorials/basic/06-utility-system'],
      ['7. 总结与进阶路线', '7. Summary & Next Steps', 'tutorials/basic/07-summary']
    ]
  },
  {
    id: 'tutorials-godot',
    domain: 'tutorials',
    zh: 'Godot 实战项目',
    en: 'Godot Projects',
    routePrefixes: ['tutorials/'],
    items: [
      ['接入 Godot（最小场景）', 'Integrate Godot (Minimal Scene)', 'tutorials/godot-integration'],
      ['制作 Godot 完整小游戏', 'Build a Complete Godot Game', 'tutorials/godot-complete-project'],
      ['组织进阶 Godot 分层项目', 'Structure an Advanced Godot Project', 'tutorials/godot-advanced-project']
    ]
  },
  {
    id: 'tutorials-topics',
    domain: 'tutorials',
    zh: '专题实战教程',
    en: 'Topic Tutorials',
    routePrefixes: ['tutorials/'],
    items: [
      ['实现版本化存档', 'Implement Versioned Saves', 'tutorials/save-system'],
      ['迁移版本化存档', 'Migrate Versioned Saves', 'tutorials/data-migration'],
      ['实现嵌套暂停菜单', 'Implement Nested Pause Menus', 'tutorials/pause-system'],
      ['编排跨帧游戏流程', 'Compose Frame-Based Gameplay', 'tutorials/coroutine-tutorial'],
      ['在场景间管理资源', 'Manage Resources Between Scenes', 'tutorials/resource-management'],
      ['编排游戏状态切换', 'Coordinate Game State Transitions', 'tutorials/state-machine-tutorial'],
      ['测试游戏规则与用例', 'Test Game Rules & Use Cases', 'tutorials/unit-testing'],
      ['组合可失败的计算', 'Compose Fallible Computations', 'tutorials/functional-programming'],
      ['扩展已有游戏', 'Extend an Existing Game', 'tutorials/advanced-patterns'],
      ['按功能组织大型项目', 'Organize a Large Game Project', 'tutorials/large-project-organization']
    ]
  },
  {
    id: 'api-reference',
    domain: 'reference',
    zh: 'API 参考',
    en: 'API Reference',
    routePrefixes: ['api-reference/'],
    items: [
      ['API 入口与包地图', 'API Entry Points & Package Map', 'api-reference/index']
    ]
  },
  {
    id: 'abstractions',
    domain: 'reference',
    zh: '抽象契约包',
    en: 'Abstractions',
    routePrefixes: ['abstractions/'],
    items: [
      ['抽象契约概览', 'Abstractions Overview', 'abstractions/index'],
      ['Core 接口契约', 'Core Contracts', 'abstractions/core-abstractions'],
      ['Game 接口契约', 'Game Contracts', 'abstractions/game-abstractions'],
      ['Arch ECS 接口契约', 'Arch ECS Contracts', 'abstractions/ecs-arch-abstractions'],
      ['网络接口契约', 'Networking Contracts', 'abstractions/networking-abstractions']
    ]
  },
  {
    id: 'source-generators',
    domain: 'reference',
    zh: '源码生成器',
    en: 'Source Generators',
    routePrefixes: ['source-generators/'],
    items: [
      ['源码生成器概览', 'Source Generators Overview', 'source-generators/index'],
      ['枚举扩展生成器', 'Enum Extensions Generator', 'source-generators/enum-generator'],
      ['优先级属性生成器', 'Priority Property Generator', 'source-generators/priority-generator'],
      ['Schema 配置生成器', 'Schema Config Generator', 'source-generators/schema-config-generator'],
      ['CQRS 处理器注册表生成器', 'CQRS Handler Registry Generator', 'source-generators/cqrs-handler-registry-generator'],
      ['Godot 项目元数据生成器', 'Godot Project Metadata Generator', 'source-generators/godot-project-generator'],
      ['PO 本地化生成器', 'PO Localization Generator', 'source-generators/po-localization-generator'],
      ['场景树访问器生成器', 'Scene Tree Generator', 'source-generators/scene-tree-generator'],
      ['节点查找生成器', 'Node Lookup Generator', 'source-generators/get-node-generator'],
      ['节点信号绑定生成器', 'Node Signal Binding Generator', 'source-generators/bind-node-signal-generator'],
      ['场景包装生成器', 'Scene Wrapper Generator', 'source-generators/auto-scene-generator'],
      ['导出集合注册生成器', 'Exported Collections Generator', 'source-generators/auto-register-exported-collections-generator']
    ]
  },
  {
    id: 'analyzers-tools',
    domain: 'reference',
    zh: '静态分析器与开发工具',
    en: 'Analyzers & Developer Tools',
    routePrefixes: ['analyzers/', 'tools/'],
    items: [
      ['静态分析器', 'Roslyn Analyzers', 'analyzers/index'],
      ['开发工具集（VS Code 与 CLI）', 'Developer Tools (VS Code & CLI)', 'tools/index']
    ]
  },
  {
    id: 'support',
    domain: 'reference',
    zh: '帮助与贡献',
    en: 'Help & Contributing',
    routePrefixes: ['faq', 'troubleshooting', 'contributing', 'contributor/'],
    items: [
      ['常见问题（FAQ）', 'Frequently Asked Questions', 'faq'],
      ['故障排查', 'Troubleshooting', 'troubleshooting'],
      ['贡献指南', 'Contributing', 'contributing'],
      ['开发环境配置', 'Development Environment', 'contributor/development-environment']
    ]
  }
] as const

export const LLMS_BUNDLES: readonly LlmsBundleSpec[] = [
  {
    id: 'getting-started',
    zhTitle: '入门、架构认知与基础教程',
    enTitle: 'Getting Started, Architecture & Basic Tutorial',
    zhDescription: '框架定位、安装选包、5 分钟快速开始、任务索引、AI 接入及 7 步 C# 入门教程。',
    enDescription: 'Architecture overview, package selection, quickstart, task index, AI docs guide, and the 7-step C# tutorial.',
    routePrefixes: ['getting-started/', 'guides/', 'tutorials/basic/'],
    exactRoutes: ['index', 'ai-docs', 'tutorials/index']
  },
  {
    id: 'core',
    zhTitle: 'Core 基础框架与 CQRS',
    enTitle: 'Core Framework & CQRS',
    zhDescription: '应用组合根、生命周期、DI、CQRS 管道、事件总线、状态机、协程、资源租约与 Core 抽象接口。',
    enDescription: 'Composition root, lifecycle, DI, CQRS pipelines, event bus, state machines, coroutines, resource leases, and Core abstractions.',
    routePrefixes: ['core/'],
    exactRoutes: ['abstractions/core-abstractions']
  },
  {
    id: 'game',
    zhTitle: 'Game 业务系统与独立玩法规则包',
    enTitle: 'Game Systems & Standalone Gameplay Packages',
    zhDescription: 'YAML/Schema 配置、内容包、代码模组、版本化存档、存储、UI/场景/输入路由与 Gameplay.* 独立包。',
    enDescription: 'Typed YAML/Schema configuration, content packs, code mods, versioned saves, storage, UI/scene/input routing, and Gameplay.* packages.',
    routePrefixes: ['game/'],
    exactRoutes: [
      'abstractions/game-abstractions',
      'tutorials/save-system',
      'tutorials/data-migration',
      'tutorials/pause-system'
    ]
  },
  {
    id: 'godot',
    zhTitle: 'Godot 4.8 集成与实战教程',
    enTitle: 'Godot 4.8 Integration & Tutorials',
    zhDescription: 'Godot 宿主装配、主线程调度、原生 UI/场景/开屏、InputMap、信号、设置与完整 Godot 示例教程。',
    enDescription: 'Godot host composition, main-thread dispatch, native UI/scenes/splash, InputMap, signals, settings, and full Godot tutorials.',
    routePrefixes: ['godot/'],
    exactRoutes: [
      'tutorials/godot-integration',
      'tutorials/godot-complete-project',
      'tutorials/godot-advanced-project'
    ]
  },
  {
    id: 'tooling',
    zhTitle: '源码生成器、静态分析器与开发工具',
    enTitle: 'Source Generators, Analyzers & Developer Tools',
    zhDescription: '全部 Roslyn 源码生成器、静态分析规则（GF_*）、gframework-game-tools 1.6.0、VS Code 插件与 API 入口。',
    enDescription: 'All Roslyn source generators, analyzer rules (GF_*), gframework-game-tools 1.6.0, VS Code extension, and API reference.',
    routePrefixes: ['source-generators/', 'analyzers/', 'tools/', 'api-reference/'],
    exactRoutes: ['abstractions/index', 'faq', 'troubleshooting']
  },
  {
    id: 'networking-ecs',
    zhTitle: '联机网络（ENet / Steam）与 Arch ECS',
    enTitle: 'Networking (ENet / Steam) & Arch ECS',
    zhDescription: '主机席位权威、零反射编解码、Godot ENet、Steam 传输与大厅、Arch ECS 原生系统及联机同步实践。',
    enDescription: 'Host seat authority, zero-reflection codecs, Godot ENet, Steam transport & lobbies, Arch ECS systems, and multiplayer practices.',
    routePrefixes: ['networking/', 'ecs/'],
    exactRoutes: [
      'abstractions/networking-abstractions',
      'abstractions/ecs-arch-abstractions',
      'best-practices/multiplayer'
    ]
  }
] as const

export function allNavigationRoutes(): string[] {
  const routes: string[] = []
  for (const section of DOC_SECTIONS) {
    if (section.items) {
      for (const [, , route] of section.items) routes.push(route)
    }
    if (section.subgroups) {
      for (const subgroup of section.subgroups) {
        for (const [, , route] of subgroup.items) routes.push(route)
      }
    }
  }
  return routes
}

function toSidebarLink(prefix: string, route: string): string {
  return prefix + '/' + route.replace(/(^|\/)index$/, '$1')
}

function buildSectionGroup(
  section: DocSection,
  language: 0 | 1,
  prefix: string,
  collapsed: boolean
): DefaultTheme.SidebarItem {
  const title = language === 0 ? section.zh : section.en
  if (section.subgroups) {
    return {
      text: title,
      collapsed,
      items: section.subgroups.map(sub => ({
        text: language === 0 ? sub.zh : sub.en,
        collapsed: false,
        items: sub.items.map(item => ({
          text: item[language],
          link: toSidebarLink(prefix, item[2])
        }))
      }))
    }
  }
  return {
    text: title,
    collapsed,
    items: (section.items ?? []).map(item => ({
      text: item[language],
      link: toSidebarLink(prefix, item[2])
    }))
  }
}

export function navigation(locale: 'en' | 'zh', prefix: string): DefaultTheme.Config {
  const language: 0 | 1 = locale === 'zh' ? 0 : 1
  const link = (route: string) => toSidebarLink(prefix, route)
  const key = (path: string) => `${prefix}/${path}`

  const byDomain = (domain: DocSection['domain']) =>
    DOC_SECTIONS.filter(section => section.domain === domain)

  const gettingStartedSidebar: DefaultTheme.SidebarItem[] = byDomain('getting-started').map(section =>
    buildSectionGroup(section, language, prefix, false)
  )

  const makeGuidesSidebar = (activeSectionId: string): DefaultTheme.SidebarItem[] =>
    byDomain('guides').map(section =>
      buildSectionGroup(section, language, prefix, section.id !== activeSectionId)
    )

  const tutorialsSidebar: DefaultTheme.SidebarItem[] = byDomain('tutorials').map(section =>
    buildSectionGroup(section, language, prefix, false)
  )

  const makeReferenceSidebar = (activeSectionId: string): DefaultTheme.SidebarItem[] =>
    byDomain('reference').map(section =>
      buildSectionGroup(section, language, prefix, section.id !== activeSectionId)
    )

  const sidebar: DefaultTheme.SidebarMulti = {
    [key('getting-started/')]: gettingStartedSidebar,
    [key('ai-docs')]: gettingStartedSidebar,
    [key('guides/')]: makeGuidesSidebar('guides'),
    [key('core/')]: makeGuidesSidebar('core'),
    [key('game/')]: makeGuidesSidebar('game'),
    [key('godot/')]: makeGuidesSidebar('godot'),
    [key('networking/')]: makeGuidesSidebar('networking'),
    [key('ecs/')]: makeGuidesSidebar('ecs'),
    [key('best-practices/')]: makeGuidesSidebar('best-practices'),
    [key('tutorials/')]: tutorialsSidebar,
    [key('api-reference/')]: makeReferenceSidebar('api-reference'),
    [key('abstractions/')]: makeReferenceSidebar('abstractions'),
    [key('source-generators/')]: makeReferenceSidebar('source-generators'),
    [key('analyzers/')]: makeReferenceSidebar('analyzers-tools'),
    [key('tools/')]: makeReferenceSidebar('analyzers-tools'),
    [key('faq')]: makeReferenceSidebar('support'),
    [key('troubleshooting')]: makeReferenceSidebar('support'),
    [key('contributing')]: makeReferenceSidebar('support'),
    [key('contributor/')]: makeReferenceSidebar('support')
  }

  const nav: DefaultTheme.NavItem[] = [
    {
      text: language === 0 ? '入门' : 'Get started',
      link: link('getting-started/index'),
      activeMatch: `^${prefix}/getting-started/`
    },
    {
      text: language === 0 ? '指南' : 'Guides',
      activeMatch: `^${prefix}/(?:guides|core|game|godot|ecs|networking|best-practices)/`,
      items: [
        { text: language === 0 ? '任务速查与接入' : 'Task Index & Guides', link: link('guides/index') },
        { text: language === 0 ? 'Core 基础框架' : 'Core Framework', link: link('core/index') },
        { text: language === 0 ? 'Game 与玩法系统' : 'Game & Gameplay', link: link('game/index') },
        { text: language === 0 ? 'Godot 4.8 集成' : 'Godot 4.8 Integration', link: link('godot/index') },
        { text: language === 0 ? '联机网络' : 'Networking', link: link('networking/index') },
        { text: 'Arch ECS', link: link('ecs/index') },
        { text: language === 0 ? '项目实践' : 'Project Practices', link: link('best-practices/index') }
      ]
    },
    {
      text: language === 0 ? '教程与示例' : 'Tutorials',
      link: link('tutorials/index'),
      activeMatch: `^${prefix}/tutorials/`
    },
    {
      text: language === 0 ? '参考与工具' : 'Reference',
      activeMatch: `^${prefix}/(?:api-reference|abstractions|source-generators|analyzers|tools|contributor)/|^${prefix}/(?:faq|troubleshooting|contributing)(?:\\.html)?$`,
      items: [
        { text: language === 0 ? 'API 入口地图' : 'API Reference', link: link('api-reference/index') },
        { text: language === 0 ? '抽象契约包' : 'Abstractions', link: link('abstractions/index') },
        { text: language === 0 ? '源码生成器' : 'Source Generators', link: link('source-generators/index') },
        { text: language === 0 ? '静态分析器' : 'Analyzers', link: link('analyzers/index') },
        { text: language === 0 ? '开发工具集' : 'Developer Tools', link: link('tools/index') },
        { text: language === 0 ? '常见问题（FAQ）' : 'FAQ', link: link('faq') },
        { text: language === 0 ? '故障排查' : 'Troubleshooting', link: link('troubleshooting') },
        { text: language === 0 ? '参与贡献' : 'Contributing', link: link('contributing') }
      ]
    },
    {
      text: language === 0 ? 'AI 接入' : 'AI Docs',
      link: link('ai-docs'),
      activeMatch: `^${prefix}/ai-docs(?:\\.html)?$`
    }
  ]

  return { nav, sidebar }
}
