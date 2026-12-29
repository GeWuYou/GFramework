<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import { computed, ref } from 'vue'
import { useData, withBase } from 'vitepress'

type TabId = 'minimal' | 'godot' | 'cqrs' | 'config'

const { lang } = useData()
const zh = computed(() => lang.value === 'zh-CN')
const activeTab = ref<TabId>('minimal')

const copy = computed(() =>
  zh.value
    ? {
        version: 'v5.0.0',
        versionNote: '.NET 10 单基线 · 零反射 AOT · Godot.Acceptance · 7 项 Roslyn 自动修复 →',
        heading: '为你的 C# 与 Godot 4 游戏，搭一套顺手的模块骨架',
        description:
          '把场景、物理和渲染留给 Godot，把状态流转、事件通信、类型化 YAML 配置、版本化存档和可测试玩法规则交给 GFramework。从零反射的 .NET 10 NativeAOT 核心起步，项目长到哪一步，就按需装配哪一层。',
        caps: [
          'v5.0.0 · .NET 10 LTS',
          'Godot.All 一行接入',
          '零反射 NativeAOT 核心',
          '全异步快照存储',
          '7 项 Roslyn 自动修复'
        ],
        start: '5 分钟快速开始',
        install: '安装与选包（Godot.All）',
        release: '查看 v5.0.0 新特性',
        tabs: [
          {
            id: 'minimal' as TabId,
            label: '最小游戏循环',
            cmd: 'dotnet run --project Samples/MinimalGameLoop -c Release',
            guide: '/getting-started/quick-start.html',
            guideLabel: '跟着跑通快速开始 →'
          },
          {
            id: 'godot' as TabId,
            label: 'Godot 4.8 宿主与 UI',
            cmd: 'godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn',
            guide: '/tutorials/godot-integration.html',
            guideLabel: '查看 Godot 接入教程 →'
          },
          {
            id: 'cqrs' as TabId,
            label: 'CQRS 管道',
            cmd: 'dotnet run --project Samples/CqrsPipelineDemo -c Release',
            guide: '/core/cqrs.html',
            guideLabel: '查看 CQRS 手册 →'
          },
          {
            id: 'config' as TabId,
            label: 'YAML + Schema 配置',
            cmd: 'dotnet add package GeWuYou.GFramework.Game.SourceGenerators',
            guide: '/game/config-system.html',
            guideLabel: '查看配置系统手册 →'
          }
        ],
        archTitle: '四层模块化架构',
        archDesc: '严格单向依赖：你可以只引入纯 C# 玩法规则包做单元测试，也可以用 Godot.All 一行装配完整运行时。',
        layers: [
          {
            kicker: 'Layer 4 · Host & Platform',
            title: '引擎宿主与平台适配',
            nodes: [
              ['Godot 4.8 · Godot.All', '场景 · GodotRuntimeOptions · UI 桥接 · 验收 · 音频/VFX', '/godot/'],
              ['Godot.Acceptance', '验收隔离 · 开发脚本 · UI 可读性探针 · 调试控制台', '/godot/'],
              ['Godot.Networking', 'ENet · LAN 发现', '/networking/'],
              ['Networking.Steam', 'Steam Cloud · SDR · 私有大厅 · 成就', '/networking/steam'],
              ['Arch ECS', '多阶段调度 · CommandBuffer', '/ecs/']
            ]
          },
          {
            kicker: 'Layer 3 · Game & Gameplay',
            title: '游戏系统与独立玩法包',
            nodes: [
              ['Game & Game.Modding', '全异步快照存储 · 版本化存档 · SettingsModel · 独立代码 Mod', '/game/'],
              ['Gameplay.Stats', 'StatContainer · 零分配属性求值', '/game/gameplay-stats.html'],
              ['Gameplay.Common / Timing / Grid', 'GameplayTag · InputBuffer · CoyoteTime', '/game/gameplay-packages.html'],
              ['Networking', '席位权威与重连协调', '/networking/']
            ]
          },
          {
            kicker: 'Layer 2 · NativeAOT Core',
            title: '引擎无关核心与测试基座',
            nodes: [
              ['Core', '组合根 · 事件 · HFSM 状态机 · 本地化 · 对象池', '/core/'],
              ['CQRS', '零反射注册表 · 请求 · 通知 · 流与可观测性管道', '/core/cqrs.html'],
              ['Testing', 'TestArchitectureHarness · ManualTimeSource', '/tutorials/unit-testing.html'],
              ['Abstractions', 'net10.0 轻量契约', '/abstractions/']
            ]
          },
          {
            kicker: 'Layer 1 · Compile-Time & Tools',
            title: '编译期增强与开发工具',
            nodes: [
              ['Source Generators', '零运行时 DLL · 配置 · CQRS · Godot 节点与信号生成', '/source-generators/'],
              ['Analyzers & CodeFixes', '7 项自动修复 · GodotGameStrict / GodotStrict / CoreAot 预设', '/analyzers/'],
              ['Developer Tools', 'VS Code 插件 · gframework-game-tools 2.0.0 (gft)', '/tools/']
            ]
          }
        ],
        pathsTitle: '从最适合你的起点出发',
        pathsDesc: '像阅读 Godot 官方文档一样循序渐进：先选你正在做的项目形态，再跟着可运行的真实游戏样例动手。',
        paths: [
          {
            tag: '路线 A · Godot 4.8 游戏开发',
            title: '一行接入 Godot.All，跑通完整游戏骨架',
            desc: '基于 Godot 4.8 .NET（net10.0），从异步场景加载、手柄图标与安全区容器到版本化存档，把工程基础设施一次理顺。',
            links: [
              ['安装与选包', '/getting-started/installation.html'],
              ['制作完整小游戏', '/tutorials/godot-complete-project.html']
            ]
          },
          {
            tag: '路线 B · 纯 C# 规则核与单元测试',
            title: '5 分钟跑通无引擎波次防御循环',
            desc: '不启动引擎也能验证核心玩法：在 NativeAOT 核心上组合响应式属性、事件总线、输入缓冲、状态机与 Testing 测试替身。',
            links: [
              ['5 分钟快速开始', '/getting-started/quick-start.html'],
              ['测试游戏规则', '/tutorials/unit-testing.html']
            ]
          },
          {
            tag: '路线 C · 升级 v5.0 与工程治理',
            title: '对照清单平滑迁移，开启 GodotGameStrict 护栏',
            desc: '查看 v5.0.0 全量破坏性清理、97 条统一诊断 ID 映射与零反射 AOT 清单，并一键启用 GodotGameStrict 预设与 7 项 Roslyn 自动修复。',
            links: [
              ['v5.0.0 迁移指南', '/guides/migration-v5.html'],
              ['分析器与自动修复', '/analyzers/']
            ]
          }
        ],
        tasksTitle: '按游戏开发任务直达手册',
        tasksDesc: '每个专题都附带真实的适用边界、常见踩坑与可编译代码。',
        tasks: [
          ['Godot.All', '选包与一站式安装', '用一行 Godot.All 启动 Godot 4.8 项目，或按需拆分纯 C# 规则包与 Game.Modding。', '/getting-started/installation.html'],
          ['Core', '组合根与确定性启停', '用标准 DI 与 AddComponent 统一编排启动顺序与逆序停机清理。', '/core/architecture.html'],
          ['Gameplay', '标签、属性与动作手感', '直接复用零引擎依赖的 GameplayTag、StatContainer、InputBuffer 与 CoyoteTime。', '/game/gameplay-packages.html'],
          ['Game', '类型化 YAML 数值配置', '用 JSON Schema 校验并生成强类型配置表，支持 DLC 与资料模组覆盖。', '/game/config-system.html'],
          ['Saves', '版本化存档与全异步快照', '通过 VersionedDocumentStore、SaveCatalogStore、SettingsModel<UnifiedSettingsDataRepository> 与迁移链保护玩家数据。', '/game/data.html'],
          ['Godot UI', '强类型 UI、手柄图标与安全区', '在主线程路由页面与对话框，自动处理焦点恢复、手柄字形与屏幕安全区。', '/godot/ui.html'],
          ['Testing', '不启动引擎测试游戏逻辑', '使用 TestArchitectureHarness、ManualTimeSource 与可注错内存存储编写确定性测试。', '/tutorials/unit-testing.html'],
          ['Networking', 'ENet 与 Steam 联机集成', '组合席位权威、局域网发现、Steam Cloud 云存档、私有大厅与 SDR 中继。', '/networking/'],
          ['Analyzers', '编译期护栏与 7 项自动修复', '一键启用 GodotGameStrict / GodotStrict / CoreAot 预设，用 Roslyn CodeFix 自动修正高频踩坑。', '/analyzers/']
        ]
      }
    : {
        version: 'v5.0.0',
        versionNote: '.NET 10 baseline · Zero-reflection AOT · Godot.Acceptance · 7 Roslyn CodeFixes →',
        heading: 'Modular C# architecture for Godot 4 and .NET games',
        description:
          'Let Godot handle scenes, physics, and rendering while GFramework structures state, events, typed YAML config, versioned saves, and testable gameplay rules. Start with a zero-reflection .NET 10 NativeAOT core and compose only the layers your game needs.',
        caps: [
          'v5.0.0 · .NET 10 LTS',
          'Single-Package Godot.All',
          'Zero-Reflection NativeAOT',
          'Async-Only Snapshot Storage',
          '7 Roslyn CodeFixes'
        ],
        start: '5-Min Quickstart',
        install: 'Install (Godot.All)',
        release: "What's New in v5.0",
        tabs: [
          {
            id: 'minimal' as TabId,
            label: 'Game Loop',
            cmd: 'dotnet run --project Samples/MinimalGameLoop -c Release',
            guide: '/getting-started/quick-start.html',
            guideLabel: 'Follow the Quickstart →'
          },
          {
            id: 'godot' as TabId,
            label: 'Godot 4.8 Host & UI',
            cmd: 'godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn',
            guide: '/tutorials/godot-integration.html',
            guideLabel: 'Read Godot Tutorial →'
          },
          {
            id: 'cqrs' as TabId,
            label: 'CQRS Pipeline',
            cmd: 'dotnet run --project Samples/CqrsPipelineDemo -c Release',
            guide: '/core/cqrs.html',
            guideLabel: 'Read CQRS Manual →'
          },
          {
            id: 'config' as TabId,
            label: 'YAML + Schema Config',
            cmd: 'dotnet add package GeWuYou.GFramework.Game.SourceGenerators',
            guide: '/game/config-system.html',
            guideLabel: 'Read Config Manual →'
          }
        ],
        archTitle: 'Four-Layer Modular Architecture',
        archDesc: 'Strict one-way dependencies let you adopt standalone C# gameplay packages or install the full Godot 4.8 stack in one line.',
        layers: [
          {
            kicker: 'Layer 4 · Host & Platform',
            title: 'Engine & Platform Adapters',
            nodes: [
              ['Godot 4.8 · Godot.All', 'Scenes · GodotRuntimeOptions · UI Bridge · Acceptance · Audio/VFX', '/godot/'],
              ['Godot.Acceptance', 'Acceptance Isolation · Dev Scripts · UI Probe · Debug Console', '/godot/'],
              ['Godot.Networking', 'ENet · LAN Discovery', '/networking/'],
              ['Networking.Steam', 'Steam Cloud · SDR · Private Lobbies · Stats', '/networking/steam'],
              ['Arch ECS', 'Phased Scheduling · CommandBuffer', '/ecs/']
            ]
          },
          {
            kicker: 'Layer 3 · Game & Gameplay',
            title: 'Game Systems & Rule Packages',
            nodes: [
              ['Game & Game.Modding', 'Async Snapshot Storage · Versioned Saves · SettingsModel · Isolated Mods', '/game/'],
              ['Gameplay.Stats', 'StatContainer · Zero-Alloc Evaluation', '/game/gameplay-stats.html'],
              ['Gameplay.Common / Timing / Grid', 'GameplayTag · InputBuffer · CoyoteTime', '/game/gameplay-packages.html'],
              ['Networking', 'Seat Authority & Reconnect', '/networking/']
            ]
          },
          {
            kicker: 'Layer 2 · NativeAOT Core',
            title: 'Engine-Free Core & Testing',
            nodes: [
              ['Core', 'Composition · Events · HFSM · Localization · Pools', '/core/'],
              ['CQRS', 'Zero-Reflection Registry · Requests · Notifications · Streams', '/core/cqrs.html'],
              ['Testing', 'TestArchitectureHarness · ManualTimeSource', '/tutorials/unit-testing.html'],
              ['Abstractions', 'net10.0 Contracts', '/abstractions/']
            ]
          },
          {
            kicker: 'Layer 1 · Compile-Time & Tools',
            title: 'Generators, Analyzers & CLI',
            nodes: [
              ['Source Generators', 'Zero Runtime DLLs · Config · CQRS · Godot Bindings', '/source-generators/'],
              ['Analyzers & CodeFixes', '7 CodeFixes · GodotGameStrict / GodotStrict / CoreAot Presets', '/analyzers/'],
              ['Developer Tools', 'VS Code Extension · gframework-game-tools 2.0.0 (gft)', '/tools/']
            ]
          }
        ],
        pathsTitle: 'Choose Your Starting Track',
        pathsDesc: 'Pick the path that fits what you are building today, backed by runnable game examples instead of toy abstractions.',
        paths: [
          {
            tag: 'Track A · Godot 4.8 Games',
            title: 'Install Godot.All and Ship a Clean Game Skeleton',
            desc: 'Built for Godot 4.8 .NET (net10.0). Wire threaded scene loading, controller glyphs, safe-area layouts, settings, and versioned saves cleanly.',
            links: [
              ['Installation & Packages', '/getting-started/installation.html'],
              ['Build a Complete Game', '/tutorials/godot-complete-project.html']
            ]
          },
          {
            tag: 'Track B · Pure C# Rules & Testing',
            title: 'Run a Zero-Engine Wave Combat Loop in 5 Minutes',
            desc: 'Design and unit-test gameplay without launching an editor: combine reactive state, event bus, input buffering, state machines, and test doubles.',
            links: [
              ['5-Min Quickstart', '/getting-started/quick-start.html'],
              ['Test Game Rules', '/tutorials/unit-testing.html']
            ]
          },
          {
            tag: 'Track C · v5.0 Upgrade & Guardrails',
            title: 'Migrate Smoothly to v5.0 & Enable GodotGameStrict',
            desc: 'Walk through the v5.0.0 breaking-change checklist, 97 normalized GF_* diagnostics, and zero-reflection AOT boundaries with 7 built-in Roslyn CodeFixes.',
            links: [
              ['v5.0.0 Migration Guide', '/guides/migration-v5.html'],
              ['Analyzers & CodeFixes', '/analyzers/']
            ]
          }
        ],
        tasksTitle: 'Jump Straight to a Game-Dev Task',
        tasksDesc: 'Focused manuals with practical boundaries, common pitfalls, and compiled code.',
        tasks: [
          ['Godot.All', 'Pick Your NuGet Packages', 'Start Godot 4.8 games with one Godot.All reference or split pure C# rules & Game.Modding.', '/getting-started/installation.html'],
          ['Core', 'Compose Lifecycle & Ownership', 'Order startup and reverse teardown cleanly with standard DI and AddComponent.', '/core/architecture.html'],
          ['Gameplay', 'Tags, Stats & Action Feel', 'Reuse engine-free GameplayTag, StatContainer, InputBuffer, and CoyoteTime.', '/game/gameplay-packages.html'],
          ['Game', 'Drive Balance with YAML', 'Validate data tables via JSON Schema, generate typed accessors, and layer DLC/mods.', '/game/config-system.html'],
          ['Saves', 'Build Versioned Saves', 'Protect progress with VersionedDocumentStore, SaveCatalogStore, SettingsModel<UnifiedSettingsDataRepository>, and migrations.', '/game/data.html'],
          ['Godot UI', 'Typed UI, Glyphs & Safe Area', 'Route Control scenes on the main thread with focus recovery, controller glyphs, and insets.', '/godot/ui.html'],
          ['Testing', 'Unit-Test Without Godot', 'Drive deterministic tests with TestArchitectureHarness, ManualTimeSource, and InMemoryStorage.', '/tutorials/unit-testing.html'],
          ['Networking', 'Ship ENet & Steam Multiplayer', 'Combine host seat authority, LAN discovery, Steam Cloud, private lobbies, and SDR.', '/networking/'],
          ['Analyzers', 'Guard Architecture at Compile Time', 'Opt into GodotGameStrict / GodotStrict / CoreAot presets and apply 7 built-in Roslyn CodeFixes.', '/analyzers/']
        ]
      }
)

const currentTab = computed(() => copy.value.tabs.find(t => t.id === activeTab.value) ?? copy.value.tabs[0])

function href(path: string): string {
  if (path.endsWith('llms.txt')) {
    return withBase(path)
  }
  return withBase((zh.value ? '/zh-CN' : '') + path)
}
</script>

<template>
  <main class="docs-home" aria-labelledby="home-heading">
    <section class="docs-hero">
      <div class="docs-hero-intro">
        <a class="docs-hero-badge" :href="href('/guides/migration-v5.html')">
          <span class="docs-hero-badge-ver">{{ copy.version }}</span>
          <span>{{ copy.versionNote }}</span>
        </a>
        <h1 id="home-heading">{{ copy.heading }}</h1>
        <p class="docs-lede">{{ copy.description }}</p>
        <ul class="docs-caps">
          <li v-for="cap in copy.caps" :key="cap">{{ cap }}</li>
        </ul>
        <div class="docs-actions">
          <a class="docs-primary" :href="href('/getting-started/quick-start.html')">{{ copy.start }}</a>
          <a class="docs-secondary" :href="href('/getting-started/installation.html')">{{ copy.install }}</a>
          <a class="docs-ghost" :href="href('/guides/migration-v5.html')">{{ copy.release }}</a>
        </div>
      </div>

      <div class="docs-example vp-doc">
        <div class="docs-example-tabs" role="tablist" :aria-label="zh ? '代码示例切换' : 'Code sample switcher'">
          <button
            v-for="tab in copy.tabs"
            :key="tab.id"
            type="button"
            role="tab"
            class="docs-tab-btn"
            :class="{ 'is-active': activeTab === tab.id }"
            :aria-selected="activeTab === tab.id"
            @click="activeTab = tab.id"
          >
            {{ tab.label }}
          </button>
        </div>
        <div class="docs-example-pane" role="tabpanel">
          <div v-show="activeTab === 'minimal'"><slot name="minimal" /></div>
          <div v-show="activeTab === 'godot'"><slot name="godot" /></div>
          <div v-show="activeTab === 'cqrs'"><slot name="cqrs" /></div>
          <div v-show="activeTab === 'config'"><slot name="config" /></div>
        </div>
        <div class="docs-example-footer">
          <code>{{ currentTab.cmd }}</code>
          <a :href="href(currentTab.guide)">{{ currentTab.guideLabel }}</a>
        </div>
      </div>
    </section>

    <section class="docs-section" aria-labelledby="arch-heading">
      <div class="docs-section-head">
        <h2 id="arch-heading">{{ copy.archTitle }}</h2>
        <p>{{ copy.archDesc }}</p>
      </div>
      <div class="docs-layers">
        <div v-for="layer in copy.layers" :key="layer.kicker" class="docs-layer">
          <div class="docs-layer-label">
            <span class="docs-layer-kicker">{{ layer.kicker }}</span>
            <strong>{{ layer.title }}</strong>
          </div>
          <div class="docs-layer-nodes">
            <a v-for="[name, sub, path] in layer.nodes" :key="name" class="docs-layer-node" :href="href(path)">
              {{ name }} <span>{{ sub }}</span>
            </a>
          </div>
        </div>
      </div>
    </section>

    <section class="docs-section" aria-labelledby="paths-heading">
      <div class="docs-section-head">
        <h2 id="paths-heading">{{ copy.pathsTitle }}</h2>
        <p>{{ copy.pathsDesc }}</p>
      </div>
      <div class="docs-paths">
        <article v-for="track in copy.paths" :key="track.tag" class="docs-path-card">
          <div>
            <span class="docs-path-tag">{{ track.tag }}</span>
            <h3>{{ track.title }}</h3>
            <p>{{ track.desc }}</p>
          </div>
          <div class="docs-path-steps">
            <a v-for="[label, path] in track.links" :key="path" :href="href(path)">{{ label }} →</a>
          </div>
        </article>
      </div>
    </section>

    <section class="docs-section" aria-labelledby="task-heading">
      <div class="docs-section-head">
        <h2 id="task-heading">{{ copy.tasksTitle }}</h2>
        <p>{{ copy.tasksDesc }}</p>
      </div>
      <ul class="docs-task-list">
        <li v-for="[badge, title, description, path] in copy.tasks" :key="path">
          <a :href="href(path)">
            <span class="docs-task-badge">{{ badge }}</span>
            <h3>{{ title }}</h3>
            <p>{{ description }}</p>
          </a>
        </li>
      </ul>
    </section>
  </main>
</template>
