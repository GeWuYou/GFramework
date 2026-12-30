# GFramework 文档技能补充规范

本文件仅保留 `gframework-doc-refresh` 技能专用的取证顺序与脚本入口；写作风格、双语对等、四支柱结构、公开边界与发版门禁统一遵循 [文档维护](../../../engineering/development/documentation.md)、[文档写作风格指南](../../../engineering/development/docs-style-guide.md) 与 [docs/AGENTS.md](../../../docs/AGENTS.md)。

## 模块映射与证据顺序

模块到源码、测试、README、`docs/zh-CN` 栏目与 `ai-libs/` 入口的映射以 `.agents/skills/_shared/module-map.json` 为唯一来源。更新文档按以下优先级取证（绝不互相抄写旧文档）：

1. 源码、公开 XML docs、`*.csproj`
2. 对应测试与生成器快照
3. 模块 `README.md`（30 秒包卡片）
4. 当前 `docs/zh-CN/**` 页面
5. 只读 `ai-libs/` 消费样例（仅参考接入布局，不得覆盖当前源码契约）
6. Git 历史（仅当前述证据无法解释现状时回看）

## 产出顺序与技能校验

按「模块 README / landing page → 失真专题页 → API reference → 教程」顺序刷新，代码块外泛型与 XML 标签按需转义（如 `List&lt;T&gt;`）。

```bash
bash .agents/skills/gframework-doc-refresh/scripts/validate-all.sh docs/zh-CN/core/index.md
cd docs && bun run test && bun run build && bun run check
```
