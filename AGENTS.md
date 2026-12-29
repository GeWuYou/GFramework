# AGENTS.md

This document is the single source of truth for coding behavior in this repository.

All AI agents and contributors must follow these rules when writing, reviewing, or modifying code in `GFramework`.

## Environment Capability Inventory

- Before choosing runtimes or CLI tools, read `@.ai/environment/tools.ai.yaml`.
- Use `@.ai/environment/tools.raw.yaml` only when you need the full collected facts behind the AI-facing hints.
- Prefer the project-relevant tools listed there instead of assuming every installed system tool is fair game.
- If the real environment differs from the inventory, use the project-relevant installed tool and report the mismatch.
- When working in WSL against this repository's Windows-backed worktree, first prefer Linux `git` with an explicit
  `--git-dir=<repo>/.git/worktrees/<worktree-name>` and `--work-tree=<worktree-root>` binding for every repository
  command. Treat that explicit binding as higher priority than `git.exe`, because it avoids WSL worktree path
  translation mistakes and still works in sessions where Windows `.exe` execution is unavailable.
- If a plain Linux `git` command in WSL fails with a worktree-style “not a git repository” path translation error,
  rerun it with the explicit `--git-dir` / `--work-tree` binding before trying `git.exe`.
- Only prefer Windows Git from WSL (for example `git.exe`) when that executable is both resolvable and executable in the
  current session, and when the explicit Linux `git` binding is unavailable or has already failed.
- If the shell resolves `git.exe` but the current WSL session cannot execute it cleanly (for example `Exec format
  error`), keep using the explicit Linux `git` binding for the rest of the task instead of retrying Windows Git.
- If the shell does not currently resolve `git.exe` to the host Windows Git installation and you still need Windows Git
  as a fallback, prepend that installation's command directory to `PATH` and reset shell command hashing for the
  current session before continuing.
- After resolving either strategy, prefer a session-local binding or command wrapper for subsequent Git commands so the
  shell does not silently fall back to the wrong repository context later in the same WSL session.

## Git Workflow Rules

- Every completed task MUST pass at least one build validation before it is considered done.
- When the goal is to inspect or reduce warnings printed during project build, contributors MUST establish the warning
  baseline from a non-incremental repository-root build by running `dotnet clean` and then `dotnet build`.
- Contributors MUST NOT treat a repeated incremental `dotnet build` result as authoritative for warning inspection when
  a clean baseline has not been captured in the same round.
- If a direct `dotnet clean`, `dotnet build`, or `dotnet test` command fails inside the agent sandbox with missing
  diagnostics, `Permission denied`, MSBuild pipe/socket errors, or other environment-only noise that does not match a
  normal shell invocation, contributors MUST request permission and rerun the same direct command outside the sandbox
  before concluding that the repository or toolchain is broken.
- For repository truth, contributors MUST prefer the result of the original direct command executed outside the sandbox
  over sandbox-only failures, workaround-heavy variants, or speculative environment flags unless the user explicitly
  asks for a non-default command shape.
- If the task changes multiple projects or shared abstractions, prefer a solution-level or affected-project
  `dotnet build ... -c Release`; otherwise use the smallest build command that still proves the result compiles.
- When a task adds a feature or modifies code, contributors MUST run a Release build for every directly affected
  module/project instead of relying on an unrelated project or solution slice that does not actually compile the touched
  code.
- Warnings reported by those affected-module builds are part of the task scope. Contributors MUST resolve the touched
  module's build warnings in the same change, or stop and explicitly report the exact warning IDs and blocker instead of
  deferring them to a separate long-lived cleanup branch by default.
- If the required build passes and there are task-related staged or unstaged changes, contributors MUST create a Git
  commit automatically instead of leaving the task uncommitted, unless the user explicitly says not to commit.
- Commit messages MUST use Conventional Commits format: `<type>(<scope>): <summary>`.
- The commit `summary` MUST use simplified Chinese and briefly describe the main change.
- The commit `body` MUST use unordered list items, and each item MUST start with a verb such as `新增`、`修复`、`优化`、
  `更新`、`补充`、`重构`.
- Each commit body bullet MUST describe one independent change point; avoid repeated or redundant descriptions.
- Commit `type` MUST reflect release semantics instead of author intent:
  - Use `feat` only for user-facing or consumer-facing capability additions that should raise the next released version's
    `minor` segment.
  - Use `fix` for behavior corrections, `perf` for observable performance improvements, and `refactor` only for
    non-feature code restructuring; these should raise the next released version's `patch` segment.
  - Use `deps` for dependency version updates, dependency lockfile refreshes, and package maintenance that should raise
    the next released version's `patch` segment.
  - Use `security` for vulnerability fixes, dependency security mitigations, and security configuration corrections
    that should raise the next released version's `patch` segment.
  - Use `docs`、`test`、`chore`、`build`、`ci`、`style` for their literal categories; do not encode these changes as
    `feat` just because they feel important. These categories MUST NOT trigger a release.
  - Use `BREAKING CHANGE` in the commit footer or `!` after the type / scope header (for example `feat!:` or
    `feat(core)!:`) when the change should raise the next released version's `major` segment.
- Documentation-only changes MUST NOT use `feat`, including new guides, refreshed examples, navigation updates, and
  adoption notes for existing capabilities. If a commit changes both product behavior and related docs, either split the
  commit or use `feat` only when the code/package behavior is the primary released change.
- Contributors MUST avoid ambiguous scopes such as `feat(docs)` for documentation work. If the change only affects docs,
  prefer `docs(<module-or-area>)`; if it adds a real capability in a docs-related toolchain, use the scope of that
  actual subsystem instead of `docs`.
- Keep technical terms in English when they are established project terms, such as `API`、`Model`、`System`.
- When composing a multi-line commit body from shell commands, contributors MUST NOT rely on Bash `$"..."` quoting for
  newline escapes, because it passes literal `\n` sequences to Git. Use multiple `-m` flags or ANSI-C `$'...'`
  quoting so the commit body contains real line breaks.
- If a new task starts while the current branch is `main`, contributors MUST first try to update local `main` from the
  remote, then create and switch to a dedicated branch before making substantive changes.
- The branch naming rule for a new task branch is `<type>/<topic-or-scope>`, where `<type>` should match the intended
  Conventional Commit category as closely as practical.

## Framework Neutrality and Public Artifacts

- `GFramework` is a general-purpose, consumer-neutral game framework. Design APIs, abstractions, defaults, and fixes
  around reusable framework contracts rather than tailoring them to any specific game or private downstream project.
- Contributors and AI agents MUST NOT mention private, in-development, or specific downstream game titles, repository
  names, or project codenames in any durable or public artifact — including GitHub issues, pull request titles,
  descriptions, or comments, review replies, commit messages, source comments, XML documentation, tests, samples,
  `docs/**`, and `engineering/**`.
- When a bug report, design motivation, regression check, or verification note originates from a real consumer project,
  describe the technical scenario, engine/runtime version, and observable behavior in generic framework-neutral terms
  (for example, “a Godot .NET 4.8 consumer project” or “a dual-process ENet loopback smoke run”) without naming the
  specific downstream game.
- Only reference repository-owned samples under `Samples/**` or explicit read-only third-party reference snapshots under
  `ai-libs/**` when citing concrete repository paths.

## License Header Rules

- Repository-maintained source and configuration files that are supported by `scripts/license-header.py` MUST include an
  Apache-2.0 file header before the task is considered complete.
- When creating or modifying supported files, contributors MUST preserve an existing compliant header or add the SPDX
  header generated by `python3 scripts/license-header.py --fix`.
- Before committing changes that add or modify supported source/configuration files, contributors MUST run
  `python3 scripts/license-header.py --check` and resolve any missing or misplaced headers.
- For files with shebang lines, keep the shebang as the first line and place the license header immediately after it.
- For XML/MSBuild files with an XML declaration, keep the XML declaration as the first node and place the license header
  immediately after it.
- Do not add project license headers to excluded or third-party areas such as `.agents/**`, `ai-libs/**`,
  `third-party-licenses/**`, generated snapshots, binary assets, lock files, and generated build output. Treat
  `scripts/license-header.py` as the authoritative include/exclude policy for this check.
- If CI reports a license-header failure, either fix it locally with `python3 scripts/license-header.py --fix` or, for
  maintainer-owned cleanup, use the manual `License Header Fix` GitHub Actions workflow to create a reviewed repair PR.

## Task Startup and Continuation

- Read this document and `.ai/environment/tools.ai.yaml` before substantive work.
- Inspect the current branch, HEAD and working-tree changes; preserve unrelated work.
- Read `engineering/README.md` to locate the relevant architecture, development guidance and roadmap task.
  For continuation, reconstruct current source, diff and task status instead of inheriting historical PR or branch state.
- Ordinary tasks proceed directly under these rules; startup and continued execution do not require a separate skill.
- Multi-step work does not require a repository plan or recovery file. Use the current source and diff to continue;
  update an existing roadmap entry only when its durable scope, dependencies, acceptance or status changes.
- Do not create or revive `ai-plan/`, tracking/trace pairs, recovery documents or agent execution logs. This prohibition
  also applies to renamed task diaries under `engineering/` or elsewhere, even when a directory is ignored.
  Temporary raw probe output, command logs and short continuation notes are allowed only in ignored `.local/` when
  useful for the current task; they are optional, never committed, and must not become a maintained plan/trace system.

## Subagent Usage Rules

- Use one agent by default. Delegate only when the user requests parallel or delegated work.
- Before dispatch, agree on the interfaces and dependencies, concrete objective, disjoint file/subsystem ownership,
  required validation and expected output. Keep the immediate critical path local.
- Workers must preserve other contributors' changes and stay within their assigned scope. They do not stage or commit
  in a shared checkout; the main agent integrates the task-owned changes.
- The main agent owns validation, review of each result, final integration and necessary documentation updates.
  Worker reports alone do not establish acceptance. Stop adding slices when ownership overlaps or the combined change becomes hard to review.
- Use the models and agent capabilities available in the current session; do not require historical model names.

## Commenting Rules (MUST)

All generated or modified code MUST include clear and meaningful comments where required by the rules below.

### XML Documentation (Required)

- All public, protected, and internal types and members MUST include XML documentation comments (`///`).
- Use `<summary>`, `<param>`, `<returns>`, `<exception>`, and `<remarks>` where applicable.
- Comments must explain intent, contract, and usage constraints instead of restating syntax.
- If a member participates in lifecycle, threading, registration, or disposal behavior, document that behavior
  explicitly.

### Inline Comments

- Add inline comments for:
  - Non-trivial logic
  - Concurrency or threading behavior
  - Performance-sensitive paths
  - Workarounds, compatibility constraints, or edge cases
  - Registration order, lifecycle sequencing, or generated code assumptions
- Avoid obvious comments such as `// increment i`.

### Architecture-Level Comments

- Core framework components such as Architecture, Module, System, Context, Registry, Service Module, and Lifecycle types
  MUST include high-level explanations of:
  - Responsibilities
  - Lifecycle
  - Interaction with other components
  - Why the abstraction exists
  - When to use it instead of alternatives

### Source Generator Comments

- Generated logic and generator pipelines MUST explain:
  - What is generated
  - Why it is generated
  - The semantic assumptions the generator relies on
  - Any diagnostics or fallback behavior

### Complex Logic Requirement

- Methods with non-trivial logic MUST document:
  - The core idea
  - Key decisions
  - Edge case handling, if any

### Quality Rules

- Comments MUST NOT be trivial, redundant, or misleading.
- Prefer explaining `why` and `when`, not just `what`.
- Code should remain understandable without requiring external context.
- Prefer slightly more explanation over too little for framework code.

### Enforcement

- Missing required documentation is a coding standards violation.
- Code that does not meet the documentation rules is considered incomplete.

## Code Style

### Language and Project Settings

- Follow the repository defaults:
  - `ImplicitUsings` disabled
  - `Nullable` enabled
  - `GenerateDocumentationFile` enabled for shipped libraries
  - `LangVersion` is generally `preview` in the main libraries and abstractions
- Do not rely on implicit imports. Declare every required `using` explicitly.
- Write null-safe code that respects nullable annotations instead of suppressing warnings by default.

### Naming and Structure

- Use the namespace pattern `GFramework.{Module}.{Feature}` with PascalCase segments.
- Follow standard C# naming:
  - Types, methods, properties, events, and constants: PascalCase
  - Interfaces: `I` prefix
  - Parameters and locals: camelCase
  - Private fields: `_camelCase`
- Keep abstractions projects free of implementation details and engine-specific dependencies.
- Preserve existing module boundaries. Do not introduce new cross-module dependencies without clear architectural need.
- Framework runtime, abstractions, and meta-package projects MUST NOT reference `*.SourceGenerators*` projects or packages,
  and MUST NOT use source-generator attributes such as `GenerateEnumExtensions` or `ContextAware`. Those capabilities are
  reserved for consumer projects, generator projects, examples explicitly meant to demonstrate generator usage, and related tests.

### Formatting

- Use 4 spaces for indentation. Do not use tabs.
- Use Allman braces.
- Keep `using` directives at the top of the file and sort them consistently.
- Separate logical blocks with blank lines when it improves readability.
- Prefer one primary type per file unless the surrounding project already uses a different local pattern.
- Unless there is a clear and documented reason to keep a file large, keep a single source file under roughly 800-1000
  lines.
- If a file grows beyond that range, contributors MUST stop and check whether responsibilities should be split before
  continuing; treating oversized files as the default is considered a design smell.
- Keep line length readable. Around 120 characters is the preferred upper bound.

### C# Conventions

- Prefer explicit, readable code over clever shorthand in framework internals.
- Match existing async patterns and naming conventions (`Async` suffix for asynchronous methods).
- Avoid hidden side effects in property getters, constructors, and registration helpers.
- Preserve deterministic behavior in registries, lifecycle orchestration, and generated outputs.
- When adding analyzers or suppressions, keep them minimal and justify them in code comments if the reason is not
  obvious.

### Analyzer and Validation Expectations

- The repository uses `Meziantou.Analyzer`; treat analyzer feedback as part of the coding standard.
- Treat SonarQube maintainability rules as part of the coding standard as well, especially cognitive complexity and
  oversized parameter list findings.
- When a method approaches analyzer complexity limits, prefer extracting named helper methods by semantic phase
  (parsing, normalization, validation, diagnostics) instead of silencing the warning or doing cosmetic reshuffles.
- When a constructor or method exceeds parameter count limits, choose the refactor that matches the shape of the API:
  use domain-specific value objects or parameter objects for naturally grouped data, and prefer named factory methods
  when the call site is really selecting between different creation modes.
- Do not add suppressions for complexity or parameter-count findings unless the constraint is externally imposed and the
  reason is documented in code comments.
- Naming must remain compatible with `scripts/validate-csharp-naming.sh`.

## Testing Requirements

### Required Coverage

- Every non-trivial feature, bug fix, or behavior change MUST include tests or an explicit justification for why a test
  is not practical.
- Public API changes must be covered by unit or integration tests. Exercise the call through the owning module's
  test project (for example, [Core tests](GFramework.Core.Tests/)) and assert the result, state change or rejection
  visible to the caller.
- When a public API defines multiple contract branches, tests MUST cover the meaningful variants, including null,
  empty, default, and filtered inputs when those branches change behavior.
- During diagnosis, use a minimal reproduction. At commit preparation, run the same regression check against the
  affected revision and the fix. Confirm that the old revision fails for the reported defect and the fix passes.
  If reproduction depends on unavailable hardware or an intermittent condition, record what was observed and what
  remains unverified.
- Choose the lowest level that can expose the failure. Cover a rule's input variants there and add higher-level
  coverage for distinct risks such as module wiring or consumer compilation. Derive expected results from the
  documented contract or approved requirement.
- A new end-to-end test requires a maintainer-approved core workflow and a specific failure that lower levels miss.
  Start with one success path and add critical failures as needed. An existing sample or smoke test alone does
  not establish approval. If no approved workflow covers the case, ask a maintainer before adding the test.

### Test Organization

- Mirror the source structure in test projects whenever practical.
- Reuse existing architecture test infrastructure when relevant:
  - `ArchitectureTestsBase<T>`
  - `SyncTestArchitecture`
  - `AsyncTestArchitecture`
- Keep tests focused on observable behavior, not implementation trivia.
- Every NUnit test fixture (or its test assembly via `[assembly: Category("...")]`) MUST declare at least one canonical
  layer category validated by `scripts/validate-test-categories.py`:
  - `Unit`: fast, pure in-memory unit tests without filesystem or full DI/host wiring
  - `Integration`: multi-component DI wiring, real temporary filesystem I/O, Harmony patching, or runtime host composition
  - `Contract`: public API, packaging, or cross-boundary invariant checks
  - `Generator`: Roslyn incremental source generator, diagnostic, snapshot, and consumer compilation tests
  - `PerformanceContract`: deterministic allocation/performance regression guards
  - `NativeHost`: `[Explicit]` tests requiring a live native host executable such as Godot .NET

### Source Generator Tests

Source generator changes MUST include generator tests. Select the fixture for the observable contract:

- For a generator diagnostic, supply the triggering input and assert the expected diagnostic ID and severity,
  plus any specified effect on emitted code. See the [unsupported runtime cases](GFramework.SourceGenerators.Tests/Cqrs/CqrsHandlerRegistryGeneratorTests.RuntimeContract.cs).
- For generated source text, use the existing [snapshot fixtures](GFramework.SourceGenerators.Tests/Enums/EnumExtensionsGeneratorSnapshotTests.cs).
  Review the diff against the intended output contract. Agents must obtain explicit human approval before creating
  or refreshing a baseline from actual output, including a missing snapshot written by the test helper. When a
  requirement changes, report the affected expectation, its old and new values, and the requirement authorizing it.
- For consumer compilation, compile a minimal call site together with the generated sources and required references.
  Assert the expected compiler diagnostics for both the call site and generated code. The
  [CQRS generator fixture](GFramework.SourceGenerators.Tests/Cqrs/CqrsHandlerRegistryGeneratorTests.cs) captures both.
  Use a runtime assertion when the contract also specifies what happens after the call.

### Validation Commands

Run from the repository root with the SDK selected by [global.json](global.json) and the project's NuGet
dependencies available for restore. Use the owning test project below and narrow it to the affected fixture with
`--filter` when possible. For instance, run the rejection cases with
`dotnet test GFramework.SourceGenerators.Tests -c Release --filter "FullyQualifiedName~UnsupportedRuntimeIsRejectedWithoutPartialRegistry"`.
Confirm the intended cases actually ran. Expand the selection for cross-cutting changes.
If a sandboxed agent run reports environment-specific .NET failures, rerun the same direct command outside the sandbox
and treat that unsandboxed result as authoritative for validation and warning baselines.

```bash
# Check warnings from the default repository build entrypoint
dotnet clean
dotnet build

# Build the full solution
dotnet build GFramework.sln -c Release

# Run all tests
dotnet test GFramework.sln -c Release

# Run a single test project
dotnet test GFramework.Core.Tests -c Release
dotnet test GFramework.Game.Tests -c Release
dotnet test GFramework.SourceGenerators.Tests -c Release
dotnet test GFramework.Ecs.Arch.Tests -c Release

# Run a single NUnit test or test group
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~CommandExecutorTests.Execute"

# Run tests by canonical layer category
dotnet test GFramework.sln -c Release --filter "TestCategory=Unit"
dotnet test GFramework.sln -c Release --filter "TestCategory=PerformanceContract"

# Run BenchmarkDotNet suites and summarize Full JSON artifacts
dotnet run --project GFramework.Benchmarks -c Release -- --anyCategories Micro --job short
dotnet run --project GFramework.Cqrs.Benchmarks -c Release -- --anyCategories Micro --job short
dotnet run --project GFramework.SourceGenerators.Benchmarks -c Release -- --job short
python3 scripts/benchmark_compare.py BenchmarkDotNet.Artifacts

# Collect XPlat Cobertura coverage and render merged summary
dotnet test GFramework.sln -c Release --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory TestResults
python3 scripts/coverage_report.py TestResults

# Validate naming and test-layer category rules used by CI
bash scripts/validate-csharp-naming.sh
python3 scripts/validate-test-categories.py
```

### Test Execution Expectations

- Run targeted tests for the code you changed whenever possible.
- Run broader solution-level validation for changes that touch shared abstractions, lifecycle behavior, source
  generators, or dependency wiring.
- Do not claim completion if required tests were skipped; state what was not run and why.

## Security Rules

- Validate external or user-controlled input before it reaches file system, serialization, reflection, code generation,
  or process boundaries.
- Do not build command strings, file paths, type names, or generated code from untrusted input without strict validation
  or allow-listing.
- Avoid logging secrets, tokens, credentials, or machine-specific sensitive data.
- Keep source generators deterministic and free of hidden environment or network dependencies.
- Prefer least-privilege behavior for file, process, and environment access.
- Do not introduce unsafe deserialization, broad reflection-based activation, or dynamic code execution unless it is
  explicitly required and tightly constrained.
- When adding caching, pooling, or shared mutable state, document thread-safety assumptions and failure modes.
- Minimize new package dependencies. Add them only when necessary and keep scope narrow.

## Documentation Rules

### Code Documentation

- Any change to public API, lifecycle semantics, module behavior, or extension points MUST update the related XML docs.
- If a framework abstraction changes meaning or intended usage, update the explanatory comments in code as part of the
  same change.

### Documentation Source Of Truth

- Treat source code, `*.csproj`, tests, generated snapshots, and packaging metadata as the primary evidence for
  documentation updates.
- Treat verified reference implementations under `ai-libs/` as a secondary evidence source for real project adoption
  patterns, directory layouts, and end-to-end usage examples.
- Treat existing `README.md` files and `docs/zh-CN/` pages as editable outputs, not authoritative truth.
- If existing documentation conflicts with code or tests, update the documentation to match the implementation instead
  of preserving outdated wording.
- When code changes public behavior, APIs, dependencies, lifecycle, ownership or adoption paths, contributors MUST
  inspect affected references and examples in both `docs/**` and `engineering/**`, and update affected explanations
  and links in the same change. This requires no new document when existing documentation remains accurate, and does
  not authorize task plans, execution logs or recovery records.
- Do not publish example code, setup steps, or package guidance that cannot be traced back to code, tests, or a
  verified consumer project.

### Module README Requirements

- Every user-facing package or module directory that contains a `*.csproj` intended for direct consumption MUST have a
  sibling `README.md`.
- Use the canonical filename `README.md`. Do not introduce new `ReadMe.md` or other filename variants.
- Follow the 30-second package-card rule in `engineering/development/docs-style-guide.md`. A module README MUST stay
  concise and cover:
  - the module's purpose (what game-development problem it solves)
  - installation and relationship to adjacent runtime, abstractions, meta-packages (such as `GeWuYou.GFramework.Godot.All`),
    or generator packages
  - one minimal, verified code snippet showing the primary entry point
  - links to the corresponding full manuals in `docs/zh-CN/` (and `docs/`) and runnable samples
- Do NOT duplicate full manuals, sprawling configuration tables, or multi-chapter tutorials inside a module `README.md`;
  link to the single source of truth on the docs site instead.
- Adding a new top-level module directory without a `README.md` is considered incomplete work.
- If a module's responsibilities, setup, public API surface, generator inputs, or adoption path change, update that
  module's `README.md` in the same change.

### Repository Documentation

- Follow `engineering/development/docs-style-guide.md` for voice, visual rhythm, bilingual parity, game-first examples,
  and the 4-Pillar information architecture (`入门 / Getting Started` -> `教程 / Tutorials` -> `手册 / Manual` ->
  `参考 / Reference`, with `doc_type` taxonomy `landing`, `tutorial`, `manual`, `migration`, `reference`).
- **Authoring language policy**: `docs/zh-CN/**` is the primary authoring language written directly in natural
  Simplified Chinese (never stiff translationese). English (`docs/**`) is an idiomatic peer updated in the same change
  with identical heading hierarchy and explicit `{#...}` anchors.
- **Game-first & reader-centered voice**: Speak directly to game developers ("你 / you"), open guides with the real
  game problem before APIs, state honestly when to use vs when NOT to use a capability, include real-game pitfalls, and
  end with purposeful next-step links. Onboarding, tutorial, and manual examples MUST use real game concepts (HP, waves,
  combat states, input buffering, save slots, Godot scenes — backed by compiled samples such as `Samples/MinimalGameLoop`)
  rather than ERP/CRUD boilerplate (`OrderService`); keep `Samples/MinimalApp` strictly as an optional non-game DI
  reference.
- Update the relevant `README.md` or `docs/` page when behavior, setup steps, architecture guidance, or user-facing
  examples change.
- Public documentation under `README.md` and `docs/**` MUST stay reader-facing. Do not publish governance-only content
  such as inventory tables, coverage baselines, review queues, batch metrics, recovery points, trace summaries, or
  “this still needs a later audit wave” notes in those user-facing pages.
- Public documentation MUST use semantic section titles and link labels. Do not surface raw filenames or paths such as
  `README.md`、`game/index.md`、`../core/cqrs.md` as reader-facing navigation text when a meaningful destination label is
  available.
- Public documentation MUST avoid rhetorical, self-referential, or AI-sounding headings and prompts such as
  “你真正会用到的公开入口”、
  “先理解包关系”、
  “这个栏目应该回答什么” or “想看……转到……”. Prefer neutral labels such as
  “公开入口”、
  “模块与包关系”、
  “栏目覆盖范围” and “相关主题”.
- Public documentation MUST present limitations, suitability, and migration boundaries as adoption guidance for readers.
  Do not publish internal-governance or product-roadmap wording such as “当前阶段的结论”、
  “不建议立即启动”、
  “仓库当前的主要使用者” or similar maintainer-facing decision records in `README.md` or `docs/**`; that material
  belongs in `engineering/**` if it must be tracked.
- Governance-only material such as XML audit snapshots, documentation remediation baselines, backlog status, and
  durable development decisions belong in `engineering/**`; local recovery metadata belongs in ignored `.local/`.
- Treat `ai-libs/` as a read-only third-party source reference area.
- Code under `ai-libs/**` exists for comparison, tracing, design study, and behavior verification; do not modify it
  unless the user explicitly asks to sync or update that third-party snapshot.
- When a task, review or design note says “reference a third-party project”, prefer the
  repository-local path under `ai-libs/` instead of an unspecified upstream repository.
- If a task depends on observations from `ai-libs/**`, record the referenced path and conclusion in the relevant
  architecture or adoption document only when the conclusion is useful beyond the task, rather than editing the reference copy.
- The main documentation site lives under `docs/`, with `docs/zh-CN/` as the primary Simplified Chinese source and
  `docs/` root as its idiomatic English peer, organized under the 4-Pillar taxonomy (`入门 / Getting Started`,
  `教程 / Tutorials`, `手册 / Manual`, `参考 / Reference`).
- Keep code samples, package names, and command examples aligned with the current repository state. Prefer non-nested
  `#region` markers in compiled `Samples/**` files referenced via VitePress `<<<` includes.
- Prefer documenting behavior, real-game motivation, tradeoffs, and design intent, not only API surface.
- When a public page references XML docs or API coverage, convert that evidence into reader-facing guidance: explain
  which types, namespaces, or entry points readers should inspect and why, instead of exposing audit counts or
  governance terminology.
- When a feature is added, removed, renamed, or substantially refactored, contributors MUST update or create the
  corresponding user-facing integration documentation in both `docs/zh-CN/` (primary) and `docs/` (English parity with
  matching headings and `{#...}` anchors) in the same change.
- For integration-oriented features such as the AI-First config system, documentation MUST cover:
    - project directory layout and file conventions
    - required project or package wiring
    - minimal working usage example
    - migration or compatibility notes when behavior changes
- If an existing documentation page no longer reflects the current implementation, fixing the code without fixing the
  documentation is considered incomplete work.
- Do not rely on “the code is self-explanatory” for framework features that consumers need to adopt; write the
  adoption path down so future users do not need to rediscover it from source.
- The repository root `README.md` MUST mirror the current top-level documentation taxonomy used by the docs site.
  Do not maintain a second, differently named navigation system in the root README.
- Prefer linking the root `README.md` to section landing pages such as `index.md` instead of deep-linking to a single
  article when the target is intended to be a documentation category.
- If a docs category appears in VitePress navigation or sidebar, it MUST have a real landing page or be removed from
  navigation in the same change.
- When examples are rewritten, preserve only the parts that remain true. Delete or replace speculative examples instead
  of lightly editing them into another inaccurate form.

### Version-Synchronized Documentation & Release Freshness Gate

- Documentation MUST evolve synchronously with every version, target framework (TFM), public API, analyzer preset,
  CodeFix, package boundary, or developer tooling change—never defer release-wide doc updates until after tagging.
- Before tagging any `minor` or `major` release, contributors MUST audit and update all current-version entrypoints and
  references in the same release preparation cycle:
  - Repository entrypoints: root `README.md`, `README.zh-CN.md`, and `CLAUDE.md`
  - VitePress landing & navigation: `docs/index.md`, `docs/zh-CN/index.md`, `docs/.vitepress/theme/DocsHome.vue`, and
    `docs/.vitepress/navigation.mts`
  - Active onboarding, module & tooling guides: `docs/{,zh-CN/}getting-started/**`, `docs/{,zh-CN/}tools/**`, affected
    `docs/{,zh-CN/}**` manuals/tutorials, affected `GFramework.*/README.md` package cards, generated API package pages
    (`python3 scripts/generate-api-docs.py`), and `engineering/**`
- Historical migration records (`docs/{,zh-CN/}guides/migration-v*.md`) and `CHANGELOG.md` are preserved as historical
  upgrade references; all other public documentation MUST reflect only the active major version, active `.csproj` TFMs,
  and non-retired packages, APIs, and diagnostic IDs.
- Before merging or tagging, contributors MUST pass the automated version, TFM, and retired-symbol freshness gate
  enforced by `docs/scripts/validate-docs.mjs` (`cd docs && bun run test && bun run build && bun run check`).

### Project Development Documentation

- `engineering/README.md` is the contributor documentation index; `docs/` remains the user-facing documentation site.
- Keep current architecture and significant decisions in `engineering/architecture/`, development and documentation
  guidance in `engineering/development/`, and implementation sequence plus task status in `engineering/roadmap/`.
- Roadmaps describe significant goals, dependencies, acceptance criteria and concise current status. Reuse an existing
  entry; do not require a new tracked document for each task, stage or conversation.
- Never commit task plans, command transcripts, per-round validation inventories, agent handoffs, branch/PR recovery
  metadata or execution histories. Do not relocate these records into architecture reports or roadmaps.
- `ai-plan/` is retired and MUST NOT be recreated, maintained or force-added. Its ignore rule protects private remnants;
  it does not authorize new task records. Historical rules or remembered workflows cannot override these instructions.
- Mark planned APIs and target architecture explicitly. Source, project files and tests remain authoritative for
  current behavior; archived history is available through Git and is not a current task queue.
- Keep a roadmap status brief and retain only material acceptance conclusions or unresolved limits needed for future
  work. Report task-specific commands and validation results in the PR or conversation; Git records source and durable
  documentation changes, not a separately committed execution diary.
- When adding, moving or deleting development documents, update the engineering index and affected incoming links in
  the same change. See `engineering/development/documentation.md` for ownership and validation.
- Temporary probes, command logs and worktree-private handoff notes may use ignored `.local/` when needed; writing
  them is not a task prerequisite. Never force-add them. Preserve unrelated tasks and untracked private files; do not
  recursively delete a directory merely because tracked documentation was retired.
- Committed development documents must be safe to publish: no secrets, credentials, machine usernames, absolute
  filesystem paths, hostnames, IP addresses or proprietary URLs. Use repository-relative paths and stable identifiers.

### Documentation Preview

When documentation changes need local preview, use:

```bash
cd docs && bun install && bun run dev
```

## Review Standard

Before considering work complete, confirm:

- Required comments and XML docs are present
- Code follows repository style and naming rules
- Relevant tests were added or updated
- Sensitive or unsafe behavior was not introduced
- User-facing documentation is updated when needed
- Feature adoption docs under `docs/zh-CN/` were added or updated when functionality was added, removed, or refactored
- Public artifacts (issues, PRs, commits, comments, and docs) remain framework-neutral and do not reference specific downstream games

### PR AI Review

- Every PR implementation, CI repair and delivery continuation MUST inspect the available AI review content, including
  review bodies, inline comments and threads, discussion summaries and summaries embedded in the PR description.
  Retrieve all pages and bind the findings to the reviewed commit and current source head.
- Evaluate each finding against the current source, contracts and relevant consumers. Fix valid findings within the
  authorized scope and add or reuse regression coverage required by this repository. Explain findings that are already
  fixed, duplicated or inapplicable with concrete evidence. Respect explicit task limits when a finding needs broader work.
- Record each finding's disposition, supporting source or validation evidence and fixing commit in the existing PR
  description or delivery response. Keep this record with the PR or conversation under the documentation rules.
- Before delivery or handoff, reconcile the latest available review content with the source head. Report pending,
  skipped or unavailable reviews and the last reviewed commit. Follow the applicable waiting and handoff policy, and
  resume newly available findings on an authorized continuation.

See [the PR AI review workflow](engineering/development/workflow.md#pr-ai-review) for the review sequence.
