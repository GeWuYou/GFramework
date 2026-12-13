<!-- Copyright (c) 2025-2026 GeWuYou -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

<script setup lang="ts">
import { computed, ref } from 'vue'
import { useData, withBase } from 'vitepress'

type TabId = 'minimal' | 'cqrs' | 'godot' | 'config'

const { lang } = useData()
const zh = computed(() => lang.value === 'zh-CN')
const activeTab = ref<TabId>('minimal')

const copy = computed(() =>
  zh.value
    ? {
        heading: '面向 C# 与 Godot 的模块化游戏框架',
        description:
          '从零引擎依赖的核心生命周期与规则包起步，按项目需要组合 CQRS、类型化 YAML 配置、版本化存档、场景与 UI 路由、Arch ECS 以及 ENet / Steam 联机。',
        caps: ['.NET 8 / 9 / 10', 'Godot 4.8 .NET (net10.0)', '源码生成与 AOT 友好', 'Apache-2.0 开源'],
        start: '5 分钟快速开始',
        godot: '接入 Godot 4.8',
        ai: 'AI 接入 (llms.txt)',
        tabs: [
          {
            id: 'minimal' as TabId,
            label: '最小组合根',
            cmd: 'dotnet run --project Samples/MinimalApp -c Release',
            guide: '/getting-started/quick-start.html',
            guideLabel: '查看快速开始 →'
          },
          {
            id: 'cqrs' as TabId,
            label: 'CQRS 管道',
            cmd: 'dotnet run --project Samples/CqrsPipelineDemo -c Release',
            guide: '/core/cqrs.html',
            guideLabel: '查看 CQRS 指南 →'
          },
          {
            id: 'godot' as TabId,
            label: 'Godot 宿主与 UI',
            cmd: 'godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn',
            guide: '/tutorials/godot-integration.html',
            guideLabel: '查看 Godot 接入 →'
          },
          {
            id: 'config' as TabId,
            label: 'YAML + Schema 配置',
            cmd: 'dotnet add package GeWuYou.GFramework.Game.SourceGenerators',
            guide: '/game/config-system.html',
            guideLabel: '查看配置系统 →'
          }
        ],
        archTitle: '四层模块化架构',
        archDesc: '每一层保持单向依赖，可单独引用纯 C# 规则包或按需装配完整 Godot 运行时。',
        layers: [
          {
            kicker: 'Layer 4 · Host Adapters',
            title: '宿主与传输适配',
            nodes: [
              ['Godot 4.8', '场景 · UI · InputMap · 开屏', '/godot/'],
              ['Godot.Networking', 'ENet · LAN 发现', '/networking/'],
              ['Networking.Steam', 'Steam 传输与大厅', '/networking/#steam-transport'],
              ['Arch ECS', '原生实体系统', '/ecs/']
            ]
          },
          {
            kicker: 'Layer 3 · Game Systems',
            title: '游戏业务与规则包',
            nodes: [
              ['Game', '配置 · 存档 · 场景/UI · Mod', '/game/'],
              ['Gameplay.Stats', '零分配属性求值', '/game/gameplay-stats.html'],
              ['Gameplay.Timing / Grid / Common', '独立纯规则包', '/game/gameplay-packages.html'],
              ['Networking', '席位权威与重连协调', '/networking/']
            ]
          },
          {
            kicker: 'Layer 2 · Core Foundation',
            title: '引擎无关核心基座',
            nodes: [
              ['Core', '生命周期 · 事件 · 状态机 · 协程 · 资源租约', '/core/'],
              ['CQRS', '请求 · 通知 · 流与作用域管道', '/core/cqrs.html'],
              ['Abstractions', 'netstandard2.1 轻量契约', '/abstractions/']
            ]
          },
          {
            kicker: 'Layer 1 · Compile-Time & Tools',
            title: '编译期增强与开发工具',
            nodes: [
              ['Source Generators', '配置 · CQRS · Godot 节点/信号生成', '/source-generators/'],
              ['Analyzers', '文件规模 · 分层边界 · 租约安全', '/analyzers/'],
              ['Developer Tools', 'VS Code 插件 · gframework-game-tools', '/tools/']
            ]
          }
        ],
        pathsTitle: '选择你的起点',
        pathsDesc: '无论你是初次接触的开发者，还是正在为 AI 编程助手配置文档索引，都能直接定位入口。',
        paths: [
          {
            tag: '路线 A · 纯 C# 规则与模拟',
            title: '从最小 C# 应用理解架构',
            desc: '零引擎依赖，先用 5 分钟跑通标准 DI、组合根与生命周期，再沿着 7 步教程掌握领域建模。',
            links: [
              ['架构与概念', '/getting-started/architecture-overview.html'],
              ['7 步基础教程', '/tutorials/basic/']
            ]
          },
          {
            tag: '路线 B · Godot 4.8 游戏开发',
            title: '完整接入原生场景、UI 与存档',
            desc: '基于 Godot 4.8 .NET（net10.0），从最小页面与确认对话框进阶到完整小游戏与分层工程。',
            links: [
              ['Godot 最小示例', '/tutorials/godot-integration.html'],
              ['完整小游戏', '/tutorials/godot-complete-project.html']
            ]
          },
          {
            tag: '路线 C · AI Agent 与高效检索',
            title: '为编码助手提供纯净上下文',
            desc: '支持双语隔离 llms.txt、6 份按领域切分的低 Token 模块包、单页 .md 镜像与 Context7 规则。',
            links: [
              ['AI 接入指南', '/ai-docs.html'],
              ['zh-CN/llms.txt', '/zh-CN/llms.txt']
            ]
          }
        ],
        tasksTitle: '按高频任务直达',
        tasksDesc: '直接进入目标功能的源码级指南与可编译示例。',
        tasks: [
          ['NuGet', '选择 NuGet 包组合', '按纯 C# 或 Godot 4.8 项目快速核对目标框架与依赖关系。', '/getting-started/installation.html'],
          ['Core', '管理应用启停与所有权', '用标准 DI 与 AddComponent 实现确定性顺序启动和逆序释放。', '/core/architecture.html'],
          ['CQRS', '编排请求、通知与流管道', '配合源码生成注册表与 Scoped 行为处理业务用例。', '/core/cqrs.html'],
          ['Game', '定义类型化 YAML 游戏配置', '用 JSON Schema 校验并编译生成强类型配置表与热重载。', '/game/config-system.html'],
          ['Game', '实现版本化存档与迁移', '支持指纹校验、冲突防护、备份确认提交与跨版本迁移。', '/game/data.html'],
          ['Godot', '挂载强类型页面与对话框', '在主线程注册 Control 视图、传参获取结果并自动清理订阅。', '/godot/ui.html'],
          ['Networking', '接入 ENet / Steam 联机', '组合主机席位权威、零反射编解码、断线重连与局域网发现。', '/networking/'],
          ['Analyzers', '在编译期守卫架构边界', '用 .editorconfig 启用分层命名空间隔离与资源租约静态检查。', '/analyzers/'],
          ['Tools', '使用开发与本地化校验工具', '集成 VS Code 配置编辑器与 gframework-game-tools 1.2.0 工具箱。', '/tools/']
        ]
      }
    : {
        heading: 'Modular C# framework for games and Godot',
        description:
          'Start with engine-independent lifecycle and pure gameplay packages, then compose CQRS, typed YAML configuration, versioned saves, scene & UI routing, Arch ECS, and ENet / Steam networking as your project grows.',
        caps: ['.NET 8 / 9 / 10', 'Godot 4.8 .NET (net10.0)', 'Source-Generated & AOT-Friendly', 'Apache-2.0'],
        start: '5-Min Quickstart',
        godot: 'Integrate Godot 4.8',
        ai: 'AI Docs (llms.txt)',
        tabs: [
          {
            id: 'minimal' as TabId,
            label: 'Composition Root',
            cmd: 'dotnet run --project Samples/MinimalApp -c Release',
            guide: '/getting-started/quick-start.html',
            guideLabel: 'Read Quickstart →'
          },
          {
            id: 'cqrs' as TabId,
            label: 'CQRS Pipeline',
            cmd: 'dotnet run --project Samples/CqrsPipelineDemo -c Release',
            guide: '/core/cqrs.html',
            guideLabel: 'Read CQRS Guide →'
          },
          {
            id: 'godot' as TabId,
            label: 'Godot Host & UI',
            cmd: 'godot --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn',
            guide: '/tutorials/godot-integration.html',
            guideLabel: 'Read Godot Guide →'
          },
          {
            id: 'config' as TabId,
            label: 'YAML + Schema Config',
            cmd: 'dotnet add package GeWuYou.GFramework.Game.SourceGenerators',
            guide: '/game/config-system.html',
            guideLabel: 'Read Config Guide →'
          }
        ],
        archTitle: 'Four-Layer Modular Architecture',
        archDesc: 'Strict one-way dependencies let you adopt standalone C# rule packages or a full Godot runtime.',
        layers: [
          {
            kicker: 'Layer 4 · Host Adapters',
            title: 'Engine & Transport Hosts',
            nodes: [
              ['Godot 4.8', 'Scenes · UI · InputMap · Splash', '/godot/'],
              ['Godot.Networking', 'ENet · LAN Discovery', '/networking/'],
              ['Networking.Steam', 'Steam Transport & Lobbies', '/networking/#steam-transport'],
              ['Arch ECS', 'Native Entity Systems', '/ecs/']
            ]
          },
          {
            kicker: 'Layer 3 · Game Systems',
            title: 'Game & Gameplay Packages',
            nodes: [
              ['Game', 'Config · Saves · Scene/UI · Mods', '/game/'],
              ['Gameplay.Stats', 'Zero-Alloc Stat Evaluation', '/game/gameplay-stats.html'],
              ['Gameplay.Timing / Grid / Common', 'Standalone Rule Packages', '/game/gameplay-packages.html'],
              ['Networking', 'Seat Authority & Reconnect', '/networking/']
            ]
          },
          {
            kicker: 'Layer 2 · Core Foundation',
            title: 'Engine-Independent Core',
            nodes: [
              ['Core', 'Lifecycle · Events · StateMachine · Coroutines · Leases', '/core/'],
              ['CQRS', 'Requests · Notifications · Streams', '/core/cqrs.html'],
              ['Abstractions', 'netstandard2.1 Contracts', '/abstractions/']
            ]
          },
          {
            kicker: 'Layer 1 · Compile-Time & Tools',
            title: 'Generators, Analyzers & CLI',
            nodes: [
              ['Source Generators', 'Config · CQRS · Godot Bindings', '/source-generators/'],
              ['Analyzers', 'Size · Layering · Lease Safety', '/analyzers/'],
              ['Developer Tools', 'VS Code Extension · gframework-game-tools', '/tools/']
            ]
          }
        ],
        pathsTitle: 'Choose Your Starting Path',
        pathsDesc: 'Pick the learning track that matches your project or connect your AI coding assistant directly.',
        paths: [
          {
            tag: 'Track A · Pure C# Rules & Simulation',
            title: 'Learn Architecture with a Minimal C# App',
            desc: 'Zero engine dependencies. Run standard DI and Architecture lifecycle in 5 minutes, then walk through the 7-step series.',
            links: [
              ['Architecture & Concepts', '/getting-started/architecture-overview.html'],
              ['7-Step C# Tutorial', '/tutorials/basic/']
            ]
          },
          {
            tag: 'Track B · Godot 4.8 Game Development',
            title: 'Ship Native Scenes, UI & Versioned Saves',
            desc: 'Built for Godot 4.8 .NET (net10.0). Move from a minimal page & dialog host to a complete game and layered architecture.',
            links: [
              ['Godot Quickstart', '/tutorials/godot-integration.html'],
              ['Complete Godot Game', '/tutorials/godot-complete-project.html']
            ]
          },
          {
            tag: 'Track C · AI Agents & Fast Retrieval',
            title: 'Feed Clean Context to Coding Agents',
            desc: 'Locale-isolated llms.txt, 6 modular topic bundles, source-expanded .md mirrors for every page, and Context7 config.',
            links: [
              ['AI Docs Guide', '/ai-docs.html'],
              ['llms.txt', '/llms.txt']
            ]
          }
        ],
        tasksTitle: 'Browse by Task',
        tasksDesc: 'Jump straight into source-verified guides and runnable sample projects.',
        tasks: [
          ['NuGet', 'Choose NuGet Packages', 'Match target frameworks and packages for C# or Godot 4.8 projects.', '/getting-started/installation.html'],
          ['Core', 'Compose Lifecycle & Ownership', 'Order startup and reverse shutdown with standard DI and AddComponent.', '/core/architecture.html'],
          ['CQRS', 'Dispatch Requests & Streams', 'Wire generated handler registries and scoped pipeline behaviors.', '/core/cqrs.html'],
          ['Game', 'Load Typed YAML Config', 'Validate with JSON Schema, generate typed tables, and hot-reload.', '/game/config-system.html'],
          ['Game', 'Build Versioned Saves', 'Protect files with SHA-256 fingerprints, backups, and migrations.', '/game/data.html'],
          ['Godot', 'Mount Typed UI & Dialogs', 'Bind Control scenes on the main thread and clean up subscriptions safely.', '/godot/ui.html'],
          ['Networking', 'Integrate ENet & Steam', 'Combine host seat authority, zero-reflection codecs, and reconnect guards.', '/networking/'],
          ['Analyzers', 'Enforce Architecture Rules', 'Guard namespace layering, file size, and resource leases at compile time.', '/analyzers/'],
          ['Tools', 'Use Dev & Localization Tools', 'Adopt the VS Code config tool and gframework-game-tools 1.2.0.', '/tools/']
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
        <div class="docs-brand-row">
          <img class="docs-brand-logo" :src="withBase('/logo-icon.svg')" alt="GFramework" width="34" height="34" />
          <p class="docs-wordmark">GFramework</p>
        </div>
        <h1 id="home-heading">{{ copy.heading }}</h1>
        <p class="docs-lede">{{ copy.description }}</p>
        <ul class="docs-caps">
          <li v-for="cap in copy.caps" :key="cap">{{ cap }}</li>
        </ul>
        <div class="docs-actions">
          <a class="docs-primary" :href="href('/getting-started/quick-start.html')">{{ copy.start }}</a>
          <a class="docs-secondary" :href="href('/tutorials/godot-integration.html')">{{ copy.godot }}</a>
          <a class="docs-ghost" :href="href('/ai-docs.html')">{{ copy.ai }}</a>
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
          <div v-show="activeTab === 'cqrs'"><slot name="cqrs" /></div>
          <div v-show="activeTab === 'godot'"><slot name="godot" /></div>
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
