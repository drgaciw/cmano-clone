# Project Aegis — Agent Reference

## What This Is

**Project Aegis** is a near-future hardcore military simulation inspired by Command: Modern Air/Naval Operations. The player commands theater-level forces and delegates tactical decisions to autonomous AI agents. The codebase is a **.NET 11 C# solution** (`ProjectAegis.sln`) — engine-agnostic at the core, with Unity 6.3 LTS as the optional rendering layer.

Production stage: **Release** (S48 gate PASS; S73–S80 Baltic v3 content COMPLETE as of 2026-06-26).

---

## Build & Test Commands

> **Prerequisite**: .NET SDK **11.0.100** (enforced by `global.json`, `rollForward: latestFeature`). If `dotnet` is missing or too old:
> ```bash
> curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --version 11.0.100
> export PATH="$HOME/.dotnet:$PATH"
> ```

Run from repo root (`cmano-clone/`):

| Task | Command |
|------|---------|
| Restore | `dotnet restore ProjectAegis.sln` |
| Build | `dotnet build ProjectAegis.sln` |
| Full test suite (≥4361) | `dotnet test ProjectAegis.sln -v minimal` |
| Play Mode smoke (C2 proxy) | `dotnet test src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj --filter PlayModeSmokeHarnessTests` |
| Console demo | `dotnet run --project src/ProjectAegis.Delegation.Demo` |
| Format check | `dotnet format --verify-no-changes` |

**Required verification before marking any work complete (RUN+READ all):**

```bash
dotnet build ProjectAegis.sln                   # 0 errors, 0 warnings
dotnet test ProjectAegis.sln -v minimal          # ≥4361 / 0 failures (DRG-724/725 baseline; prior floor ≥1638)
dotnet test src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj --filter PlayModeSmokeHarnessTests   # ≥20/20
```

Run `.\tools\verify-ci-local.ps1` (PowerShell) for full CI parity including replay golden and secret scan steps.

---

## Unity / C# architecture skill (required)

When the task or diff touches **UnityAdapter**, **MonoBehaviour**, **C2 / UI chrome**, **EditorWindow**, **asmdef**, **snapshot / projection bind**, or **presentation bridges**:

1. Load skill: `production/agentic/skills/unity-csharp-architect/` (`SKILL.md`)
2. Before claiming Done, run [`checklists/pr-finish.md`](production/agentic/skills/unity-csharp-architect/checklists/pr-finish.md)
   Project Definition of Done (PR, Sprint, Release): [`docs/engineering/definition-of-done.md`](docs/engineering/definition-of-done.md).
3. Paste the **PASS / FAIL / BLOCKED** verdict block into the PR body
4. Presentation boundary cites **ADR-010 §2–3**, **ADR-007**, **ADR-001** — **never** Git **ADR-018** (sensor side-picture / datalink)
5. Prefer headless `dotnet test` proof before Play Mode; UI is a **client**, not sim authority

Optional advisory patterns: [`checklists/soft-ci-rg.md`](production/agentic/skills/unity-csharp-architect/checklists/soft-ci-rg.md) — **not** a product-suite floor.

Implementation under contract → `/c-sharp-engineer`. Reviewer prompts → [`checklists/review-gates.md`](production/agentic/skills/unity-csharp-architect/checklists/review-gates.md).

### Unity-MCP session start (Editor work only)

When the task needs scenes, prefabs, UXML layout, Play Mode visuals, Console, or screenshots — load `/team-unity` and:

1. Pin if this clone has not: `./tools/pin-unity-mcp-8080.sh`
2. Probe: `curl -sS -o /dev/null -w "%{http_code}\n" --max-time 3 http://localhost:8080`
3. **HTTP 2xx** → Editor MCP is live. Use `ping` / `unity-tool-list`. Do not hand-edit `.unity` / `.prefab` / `.meta` YAML.
4. **Connection failed** → stay headless (`dotnet test`, PlayModeSmokeHarness). Say `:8080` is down. Do not invent Editor tools.
5. Close the loop: MCP mutate → `scene-save` / prefab save → Play Mode (if visual) → `console-get-logs` + Game View screenshot.
6. Never mutate `DelegationBridge` via Unity-MCP `script-execute` or reflection.

Headless sim/delegation work skips this block. Grok MCP: `.grok/config.toml` + `.mcp.json` → `ai-game-developer` at `http://localhost:8080` (refresh `/mcps` after clone; project servers need a trusted folder). Editor pin: **6000.3.22f1**, package **0.90.0**. Stack choice (Ivan Murzak Unity-MCP, not CoplayDev MCP for Unity): [ADR-027](docs/architecture/adr-027-unity-editor-mcp-stack.md).

---

## Architecture: Project Map

```
ProjectAegis.sln
├── ProjectAegis.Delegation          # Agent delegation framework (CORE — engine-agnostic)
│   ├── Orchestration/               #   DelegationOrchestrator.Tick() — main entry point
│   ├── Decision/                    #   Trait-weighted stochastic DecisionPipeline
│   ├── Core/                        #   AutonomyLevel, Order, SimulationMode, Identifiers
│   ├── Mission/                     #   MissionRuntime, MissionContactTriggerRuntime
│   ├── Policy/                      #   IPolicy, PatrolCandidateEngagePolicy
│   ├── Roe/                         #   ROE filter + RoePolicyAdapter
│   ├── Traits/                      #   TraitVector (Aggression, Decisiveness, etc.)
│   ├── Attention/                   #   Bandwidth model + graceful overload degradation
│   ├── Controllers/                 #   HumanController, AgentController
│   ├── Groups/                      #   DetachRejoinService, group override semantics
│   └── Hindsight/                   #   Optional sidecar for session memory
│
├── ProjectAegis.Sim                 # Simulation internals
│   ├── Engage/                      #   MvpEngagementResolver, engagement outcomes
│   ├── Policy/                      #   IPolicyEvaluator, EffectivePolicy, PolicyContext
│   ├── Scenario/                    #   ScenarioPolicyProfile, speculative settings
│   ├── Catalog/                     #   CatalogEngageEnvelope
│   └── Sensors/                     #   Sensor classify FSM
│
├── ProjectAegis.Data                # Data / catalog layer
│   ├── Catalog/                     #   CatalogPlatformEntry, sensors, mounts, weapons
│   ├── WriteGate/                   #   CatalogWriteGate — EXTEND-ONLY, SQLite-backed
│   ├── Scenario/                    #   ScenarioPackage, ScenarioPolicyJsonCatalog
│   ├── Import/                      #   JSON/markdown importers
│   └── Snapshots/                   #   DB snapshot management
│
├── ProjectAegis.MissionEditor.Cli   # CLI tools (MCP-exposed): catalog browse, import,
│                                    #   kill-chain report, mission plan suggest, write-gate
│
├── ProjectAegis.Delegation.UnityAdapter  # Bridge to Unity / DOTS
│   ├── Bridge/                      #   DelegationBridge (facade) + ISimWorldSnapshot
│   ├── Baltic/                      #   BalticBatchRunner, BalticReplayHarness
│   └── Presentation/                #   C2PresentationController (UI Toolkit)
│
├── ProjectAegis.Delegation.Demo     # Console demo / quick smoke
└── [*.Tests]                        # Co-located per-project test assemblies
```

### Data & Control Flow

```
[Unity ECS / sim systems]
   implements ISimWorldSnapshot (contacts, engagements, member alive)
        │
        ▼
DelegationBridge.Tick(snapshot, orderSink)
   ObservedStateBuilder → DelegationOrchestrator.Tick()
        │
        ▼
   DecisionPipeline.Choose(candidates, traits, attention, rng)
   (trait-weighted softmax; deterministic given same seed)
        │
        ▼
   AutonomyGate  →  RoePolicyAdapter  →  IPolicyEvaluator (EffectivePolicy)
        │
        ▼
IOrderSink.ApplyOrder(entityKey, order)  →  movement / weapons / EW systems
```

`SimulationSession` optionally wraps the orchestrator with `MvpEngagementResolver` for headless engagement resolution (used by `BalticReplayHarness` and CI replay golden tests).

---

## Hard Invariants — Never Break These

| Invariant | Rule |
|-----------|------|
| **Replay golden hash** | `17144800277401907079` must be preserved in Baltic v2 replay golden files. Grep to verify: `grep -r "17144800277401907079" tests/ data/` |
| **Test baseline** | ≥4361 solution tests, 0 failures (DRG-724/725 baseline; prior ≥1638; monotonic — never regress). Single source: [`production/test-floor.json`](production/test-floor.json) |
| **ReplayGolden** | 6/6 (Baltic v2 replay suite) |
| **PlayModeSmokeHarness** | ≥20/20 (C2 proxy tests) |
| **DelegationBridge.cs** | Zero-touch hotpath — no hotpath changes. The stale "through Release v1" end-date is retired 2026-12-24; the invariant stays until an accepted ADR replaces it |
| **CatalogWriteGate** | Extend-only (add new `Propose*` / `Approve*` overloads; never alter existing write paths) |
| **No proprietary CMO `.db3`** | Never commit or mount Command: Modern Operations product `*.db3` files; feed catalog via markdown/fixtures/workbook/OSINT only ([dual-track doc](docs/engineering/dual-track-cmo-analysis-and-catalog.md), [ADR-013](docs/architecture/adr-013-cmo-scenario-import-policy.md)) |
| **DelegationBridge hotpath** | ZERO — grep `DelegationBridge` in `src/` hotpath methods must stay 0 new |
| **Baltic v3 isolation** | `baltic-v3-*` policies/goldens are independent; never touch v2 goldens |

Before any `gt submit`, run the full verification block above AND grep the hash AND confirm ZERO DelegationBridge hotpath changes.

---

## Catalog migration SDLC (dual-track)

Catalog population follows the **dual-track firewall**: Track A (`cmo_db_inspector`, local licensed `*.db3` analysis only) → public citations → Track B (this repo, fixtures/workbook → write gate). Never commit proprietary CMO `.db3` files. Full policy: [dual-track-cmo-analysis-and-catalog.md](docs/engineering/dual-track-cmo-analysis-and-catalog.md).

**Parent orchestration:** For multi-entity fixture waves, use the global **`dispatching-parallel-agents`** skill to fan out independent **Importer** tasks (one fixture/entity per subagent). After propose, dispatch **Curator** + **Quality** in parallel (review `*-propose.json` vs run `verify-catalog-import.ps1`). **Importer** changes use **two-stage review**: (1) fixture diff, (2) re-propose + quality gate before approve. **Write Gate** approve stays human-gated for production DBs.

| Role | Task prompt template |
|------|----------------------|
| Curator | [`.cursor/agents/catalog-curator-agent.md`](.cursor/agents/catalog-curator-agent.md) |
| Importer | [`.cursor/agents/catalog-importer-agent.md`](.cursor/agents/catalog-importer-agent.md) |
| Write Gate | [`.cursor/agents/catalog-write-gate-agent.md`](.cursor/agents/catalog-write-gate-agent.md) |
| Quality | [`.cursor/agents/catalog-quality-agent.md`](.cursor/agents/catalog-quality-agent.md) |
| Workbook | [`.cursor/agents/catalog-workbook-agent.md`](.cursor/agents/catalog-workbook-agent.md) |
| Inspector (Track A) | [`.cursor/agents/cmo-inspector-analysis-agent.md`](.cursor/agents/cmo-inspector-analysis-agent.md) → runs in `cmo_db_inspector` |

Local skills: `.cursor/skills/aegis-catalog-curator`, `aegis-markdown-fixture-author`, `aegis-write-gate-approve`, `aegis-catalog-quality-gate`. Orchestration map: [aegis-catalog-sdlc-orchestration.md](docs/engineering/aegis-catalog-sdlc-orchestration.md).

---

## C# Conventions & Code Patterns

- **Namespaces**: `ProjectAegis.<Assembly>[.<Subfolder>]` — e.g. `ProjectAegis.Delegation.Orchestration`
- **Sealed classes by default** for domain objects (see `DelegationOrchestrator`, `CatalogWriteGate`, etc.)
- **`readonly record struct`** for small value types (e.g. `EffectivePolicy`, `TraitVector`)
- **`sealed record`** for immutable DTOs (e.g. `SimulationModeProfile`)
- **Dependency injection over singletons** — all public methods are testable; no `static` state in domain logic
- **Determinism is sacred**: everything in the delegation/sim pipeline uses `SeededRng` (never `Random.Shared` or `DateTime.UtcNow` in sim paths)
- **Doc comments on all public APIs** (`/// <summary>…</summary>`)
- **Conventional Commits**: `feat:`, `fix:`, `chore:`, `docs:`, `test:`, `refactor:` — reference story ID in body
- **Gameplay values are data-driven**: ROE levels, trait vectors, personality presets, and engagement parameters live in `data/scenarios/*.policy.json`, not in C# constants
- **`Directory.Build.props`** sets `ProduceReferenceAssembly=false` globally (prevents CS0006 on parallel builds — do not override per-project)

Naming specifics:
- Test classes: `[SystemUnderTest]Tests.cs`, test methods: `[Scenario]_[Expected]` (snake\_case within xUnit `[Fact]`)
- Scenario policies: kebab-case JSON, e.g. `baltic-patrol-combat-domains.policy.json`
- Catalog entries: `CatalogPlatformEntry`, `CatalogSensorBinding`, `CatalogMount` (always `Catalog` prefix)

---

## Test Layout

**Hybrid layout — do not migrate to flat.** This is an explicit architectural decision (S39-04 signed):

- `src/ProjectAegis.*.Tests/` — co-located xUnit test projects per source assembly (6 projects)
- `tests/regression/` — golden fixture files for replay/determinism tests

Test assembly breakdown at baseline:
- `ProjectAegis.Sim.Tests`: ~279 tests
- `ProjectAegis.MissionEditor.Cli.Tests`: ~43 tests
- `ProjectAegis.Delegation.Tests`: ~247 tests
- `ProjectAegis.Data.Excel.Tests`: ~5 tests
- `ProjectAegis.Delegation.UnityAdapter.Tests`: ~252 tests (includes 18 PlayModeSmoke + 6 ReplayGolden)
- `ProjectAegis.Data.Tests`: ~406 tests

---

## Scenario / Policy System

- **`data/scenarios/`**: JSON policy files (`*.policy.json`). Baltic Patrol has ~20+ policies covering patrol, BDA lifecycle, comms, EMCON, damage, ROE, near-future archetypes, etc.
- **`ScenarioPolicyRepository`**: loads JSON from `data/scenarios/` at startup; `DelegationBridge` passes `scenarioPolicyId` to look up a `ScenarioPolicyProfile`
- **`EffectivePolicy`**: `(RoeLevel, MaxSalvo)` — resolved per unit at evaluation time via `IPolicyEvaluator`
- **Baltic v3 policies** use `mission.triggers` + `MissionContactTriggerRuntime` for contact-triggered ROE escalation (ASuW/AAA → WeaponsFree on recon detection)
- **Autonomy levels**: `Manual(1)` → `Assisted(2)` → `SemiAutonomous(3)` → `FullAutonomous(4)`

---

## Workflow & Collaboration Rules

**Collaboration protocol (from `CLAUDE.md`):** User-driven — ask before writing files, show drafts first, get approval for multi-file changesets. No commits without user instruction.

**Parallel-agent / worktree pattern:**
- Sprint worktrees live under `/home/username01/cmano-clone/.worktrees/` (gitignored)
- One agent per track, isolated context; dispatch via `dispatching-parallel-agents` skill
- Serial prereqs (baseline + QA plan) always before parallel waves

**Files to NEVER commit:**
- `.cursor/hooks/` — local hook config
- `.pi/settings.json` — local agent config
- `.polly/` — local agent/tooling config

**Roadmap / sprint references:**
- Active sprint plans: `production/sprints/sprint-*.md`
- QA plans: `production/qa/qa-plan-sprint-*.md`
- Smoke closeouts: `production/qa/smoke-sprint-*-closeout-*.md`
- Forward roadmap: `docs/reports/future-sprint-roadmap.md` (stable alias → latest dated file)
- Scope boundaries: `production/release-train-scope-boundary-2026-06-24.md`, `production/baltic-v3-scope-boundary-2026-06-25.md`

---

<!-- gitnexus:start -->
# GitNexus — Code Intelligence

This project is indexed by GitNexus as **cmano-clone** (40296 symbols, 82300 relationships, 300 execution flows). Use the GitNexus MCP tools to understand code, assess impact, and navigate safely.

> Index stale? Prefer `tools/gitnexus-safe-reindex.sh` (clean `main` checkout): it forces a full rebuild and checks integrity because incremental analyze can silently corrupt the index (DRG-323). If the guard is unavailable, stop the MCP host and verify no GitNexus MCP servers remain before following the manual forced-rebuild procedure in `docs/engineering/gitnexus-index-health.md`; `--force` alone does not protect a database held open by MCP.

## Always Do

- **MUST run impact analysis before editing any symbol.** Before modifying a function, class, or method, run `impact({target: "symbolName", direction: "upstream"})` and report the blast radius (direct callers, affected processes, risk level) to the user.
- **MUST run `detect_changes()` before committing** to verify your changes only affect expected symbols and execution flows. For regression review, compare against the default branch: `detect_changes({scope: "compare", base_ref: "main"})`.
- **MUST warn the user** if impact analysis returns HIGH or CRITICAL risk before proceeding with edits.
- When exploring unfamiliar code, use `query({search_query: "concept"})` to find execution flows instead of grepping. It returns process-grouped results ranked by relevance.
- When you need full context on a specific symbol — callers, callees, which execution flows it participates in — use `context({name: "symbolName"})`.
- For security review, `explain({target: "fileOrSymbol"})` lists taint findings (source→sink flows; needs `analyze --pdg`).

## Never Do

- NEVER edit a function, class, or method without first running `impact` on it.
- NEVER ignore HIGH or CRITICAL risk warnings from impact analysis.
- NEVER rename symbols with find-and-replace — use `rename` which understands the call graph.
- NEVER commit changes without running `detect_changes()` to check affected scope.

## Resources

| Resource | Use for |
|----------|---------|
| `gitnexus://repo/cmano-clone/context` | Codebase overview, check index freshness |
| `gitnexus://repo/cmano-clone/clusters` | All functional areas |
| `gitnexus://repo/cmano-clone/processes` | All execution flows |
| `gitnexus://repo/cmano-clone/process/{name}` | Step-by-step execution trace |

## CLI

| Task | Read this skill file |
|------|---------------------|
| Understand architecture / "How does X work?" | `.claude/skills/gitnexus/gitnexus-exploring/SKILL.md` |
| Blast radius / "What breaks if I change X?" | `.claude/skills/gitnexus/gitnexus-impact-analysis/SKILL.md` |
| Trace bugs / "Why is X failing?" | `.claude/skills/gitnexus/gitnexus-debugging/SKILL.md` |
| Rename / extract / split / refactor | `.claude/skills/gitnexus/gitnexus-refactoring/SKILL.md` |
| Tools, resources, schema reference | `.claude/skills/gitnexus/gitnexus-guide/SKILL.md` |
| Index, status, clean, wiki CLI commands | `.claude/skills/gitnexus/gitnexus-cli/SKILL.md` |

<!-- gitnexus:end -->

<!-- hindsight:start -->
# Hindsight — Session Memory (local)

Episodic memory on **localhost:8888** complements GitNexus: GitNexus answers *what the code is*; Hindsight answers *what we already tried and decided* across agent sessions.

> Health check: `.\tools\hindsight\Test-HindsightServer.ps1` — if down, use GitNexus only.

## Recommended loop (with GitNexus)

1. `gitnexus://repo/cmano-clone/context` + `gitnexus_impact` before editing symbols.
2. `.\tools\hindsight\Invoke-Hindsight.ps1 -Operation recall -BankId dev-cmano-clone -Query "…"`.
3. Implement (user-approved paths).
4. `retain` summary with `[OUTCOME:]` and symbol names; `FAILED:` for dead ends.
5. `gitnexus_detect_changes()` before commit.

Read **`.claude/skills/hindsight/hindsight-gitnexus/SKILL.md`** for the full checklist.

## Dev memory banks

| Bank | Use |
|------|-----|
| `dev-cmano-clone` | Default repo-wide agent memory |
| `dev-story-{slug}` | Active production story |
| `dev-pr-{number}` | PR / review cycle |
| `balance-tuning` | Trait and attention experiments |

Simulation runtime banks (`agent-*`, `aar-*`, `agent-xp-*`) are populated by `HindsightIntegration` when enabled — see `src/ProjectAegis.Delegation/Hindsight/README.md`.

## Local agents

| Agent | Role |
|-------|------|
| `hindsight-dev-memory-lead` | GitNexus + Hindsight implementation loop |
| `hindsight-aar-analyst` | Post-run AAR over simulation banks |
| `balance-tuning-memory-agent` | Cross-session trait tuning memory |

## Skills

| Task | Skill file |
|------|------------|
| GitNexus + Hindsight together | `.claude/skills/hindsight/hindsight-gitnexus/SKILL.md` |
| Retain / recall / reflect | `.claude/skills/hindsight/hindsight-{retain,recall,reflect}/SKILL.md` |
| Dev bank conventions | `.claude/skills/hindsight/hindsight-dev-memory/SKILL.md` |
| Simulation AAR | `.claude/skills/hindsight/hindsight-aar/SKILL.md` |
| Local server setup | `.claude/skills/hindsight/hindsight-local-setup/SKILL.md` |
| Hub / bank reference | `.claude/skills/hindsight/hindsight-guide/SKILL.md` |
| Team orchestration | `.claude/skills/team-hindsight-dev/SKILL.md` |

## Never

- Do not use Hindsight **recall/reflect** inside simulation `Tick()` or policy code (determinism).
- Do not skip GitNexus impact because Hindsight recalled a prior attempt.
- Do not retain secrets or credentials.

<!-- hindsight:end -->

## Buildkite CI agents (local)

Official [Buildkite skills](https://github.com/buildkite/skills) are vendored under `.claude/skills/buildkite-*` and `.cursor/skills/buildkite-*`.

| Agent | Use for |
|-------|---------|
| `buildkite-ci-lead` | Default for Buildkite CI; owns `.buildkite/` and `tools/buildkite/` |
| `buildkite-pipelines-engineer` | Pipeline YAML, plugins, step design |
| `buildkite-migration-engineer` | CI migration from GitHub Actions or other providers |
| `buildkite-operations-engineer` | `bk`, API, preflight, build triage |

Refresh: `bash tools/buildkite/install-buildkite-skills.sh` — see [`docs/engineering/buildkite-agent-skills.md`](docs/engineering/buildkite-agent-skills.md).

MCP: `buildkite` → `https://mcp.buildkite.com/mcp` in `.cursor/mcp.json`.

## Superpowers (global methodology)

[obra/superpowers](https://github.com/obra/superpowers) v5.1.0 is installed for **all agents** on this machine (Cursor, Grok, Claude Code). Install/refresh: `.\tools\install-superpowers.ps1` — see `docs/engineering/superpowers-setup.md`.

**Skill priority:** user instructions → GitNexus rules → Hindsight rules (above) → Project Aegis `.claude/skills/` → Superpowers global skills → defaults.

**Invoke before coding:** `brainstorming` (new work), `systematic-debugging` (bugs), `test-driven-development` (implementation), `writing-plans` + `subagent-driven-development` (multi-step plans). Project specs/plans live in `docs/superpowers/` (local docs, not the plugin).

## Graphite-first PR workflow

This repo is Graphite-initialized (trunk `main`, [`.graphite_repo_config`](.graphite_repo_config)). **Minimize direct GitHub PR operations.**

| Do | Do not (without explicit user fallback approval) |
|----|---------------------------------------------------|
| `gt create`, `gt submit`, `gt submit --stack --no-interactive` | `gh pr create`, `gh pr merge` |
| `gt sync`, `gt restack` for trunk integration | Raw `git push origin <stack-branch>` on tracked stacks |
| Review queue at [app.graphite.com](https://app.graphite.com) | Manual stacked PRs via GitHub UI |

Full guide: [`docs/engineering/graphite-github-substitute-plan.md`](docs/engineering/graphite-github-substitute-plan.md). Read-only `gh pr checks` / `gh pr diff` is fine for CI triage.

**verification-before note for trunk resolution (e.g. "trunk out of date" block):** Before gt sync / restack / submit when blocked: (1) GitNexus pre (search_tool then list_repos + detect_changes(scope=staged) + impact(CatalogWriteGate upstream summaryOnly)); (2) full gates RUN+READ: dotnet build, dotnet test full (0f ≥4361, DRG-724/725 baseline; prior ≥1638), ReplayGolden 6/6, PlayModeSmoke ≥20/20, hash grep `17144800277401907079`, ZERO DelegationBridge grep, gt status; (3) stage ONLY sprint-scoped payload files per active closeout; (4) re-verif post each gt step. Cite active scope boundary + this AGENTS + graphite plan. All RUN outputs READ before proceed.

### Hermes Agent skills

When running under Hermes Agent, load these skills for Graphite/PR workflows:

| Skill | When to use |
|-------|-------------|
| `graphite-pr-review` | Review/audit Graphite draft PR queues via GitHub CLI/API when browser auth blocks the web loop |
| `github-workflows` | GitHub CLI operations — PRs, issues, code review, CI/CD |
| `reviewer-checklist` | Adversarial review of engineering output |

Load with: `/skill graphite-pr-review` or `hermes -s graphite-pr-review`

## Cursor Cloud specific instructions

Headless **.NET 11** development is the supported Cloud Agent path. Unity Editor 6.3 LTS (`unity/ProjectAegis`) is optional and usually not installed in the VM; use the headless Play Mode harness instead of opening the Editor. Unity projects stay on the Editor runtime.

**Unity Editor invariants** (legacy Input Manager, Built-in RP, Unity-MCP Custom `:8080`, headless-vs-Editor routing): [`unity/ProjectAegis/.claude/README.md`](unity/ProjectAegis/.claude/README.md). Editor pin **6000.3.22f1**.

Cloud VMs run `.cursor/cloud-install.sh` on startup via `.cursor/environment.json` (installs .NET SDK 11.0.100 when `global.json` is not satisfied, then `dotnet restore`). See [Cloud agent setup](https://cursor.com/docs/cloud-agent/setup).

### Prerequisites

- **.NET SDK 11.0.100** (see `global.json`). If `dotnet` is missing or older than the pin, install to `~/.dotnet` and add it to `PATH` in your shell profile (no root symlink required):

  ```bash
  curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --version 11.0.100
  export PATH="$HOME/.dotnet:$PATH"
  # Persist: append the export line to ~/.bashrc (or ~/.zshrc)
  ```

- **Node.js** is only needed for `tools/cmano-db-crawler/` (reference data), not for build/test.

### Common commands (repo root)

| Task | Command |
|------|---------|
| Restore | `dotnet restore ProjectAegis.sln` |
| Build | `dotnet build ProjectAegis.sln` |
| Test (full suite, ≥4361 tests, DRG-724/725 baseline; hybrid layout retained) | `dotnet test ProjectAegis.sln -v minimal` |
| Play Mode smoke (headless) | `dotnet test src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj --filter PlayModeSmokeHarnessTests` |
| Run delegation demo | `dotnet run --project src/ProjectAegis.Delegation.Demo` |
| Format check | `dotnet format --verify-no-changes` (may report pre-existing whitespace in `ProjectAegis.Delegation.Demo/Program.cs`) |

See `README.md` and `unity/ProjectAegis/PLAYMODE-SMOKE.md` for Unity Editor setup (`./tools/init-unity-project.ps1` requires PowerShell).

### Recommended verification (after code changes)

Run from repo root before marking work complete:

```bash
dotnet build ProjectAegis.sln
dotnet test ProjectAegis.sln -v minimal
dotnet test src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj --filter PlayModeSmokeHarnessTests
```

### Troubleshooting

| Symptom | Fix |
|---------|-----|
| `dotnet: command not found` | Run the install block under Prerequisites; confirm `dotnet --version` prints `11.0.100` (or a newer 11.0.x SDK selected by `rollForward: latestFeature`). |
| Missing `Microsoft.NETCore.App` runtime | Install SDK 11.0.100 (not runtime-only); `dotnet --list-sdks` should include `11.0.100`. |
| Play Mode smoke not found | Use the full project path in the table above; filter name is `PlayModeSmokeHarnessTests`. |
| Branch protection API 403 | Private repo on free plan — enable required checks manually; see `docs/engineering/ci-and-branch-protection.md` |
| `dotnet format` fails on `Program.cs` | Known pre-existing whitespace in `ProjectAegis.Delegation.Demo/Program.cs`; unrelated to most PRs. |
| Environment install fails immediately | Confirm `.cursor/cloud-install.sh` is executable; run `bash .cursor/cloud-install.sh` manually from repo root. |

### Services

No Docker compose or long-running servers. The "application" is in-process: `dotnet test` or the console demo. Unity-MCP (`http://localhost:8080`) and GitNexus MCP are agent tooling only, not required for CI-style verification.

## Learned User Preferences

- Use project-local skill `.cursor/skills/git-commit/SKILL.md` when asked to commit, push to `main`, merge branches, or clean worktrees on this repo; when the user says **include active worktrees**, commit the main repo and all dirty sprint stack worktrees under `.worktrees/` on their respective branches.
- Release v1.0 completion means the shippable Baltic vertical slice, not MVP-done on all 21 requirement tracker rows.
- Prefer detailed sprint planning through Release; post–Release trains use numbered sprints (S49+) with locked roadmap snapshots in `docs/reports/archive/roadmaps/future-sprint-roadmap-*.md` (current snapshot `docs/reports/future-sprint-roadmap-09302026.md`).
- Do not edit attached `.cursor/plans/` files when implementing plans — treat them as read-only reference.
- Run in-sprint parallel agent tracks via isolated git worktrees and `production/agentic/local-cloud-agent-routing.md` (local: Editor evidence/coordinator; cloud: code/tests/hygiene); when implementing multi-sprint roadmaps, prefer parallel-safe wave plans over purely serial execution.
- When subagent API limits block full-sprint orchestrators, split into per-task parallel workers instead of retrying one large orchestrator.
- Maintain stable alias `docs/reports/future-sprint-roadmap.md` pointing at the latest dated roadmap snapshot (edit dated files, not the alias body).
- Treat v1.0 / Spirit 1 vertical slice as a closed milestone — no ongoing gap-remediation program.
- Internal engineering trains (RC1, S49–S56, Baltic v2) exclude E7 commercial launch scope unless explicitly scoped.
- When updating agile/roadmap or forward-program planning, cross-reference and refresh related `docs/reports/*roadmap*` artifacts and dashboard snapshots together.
- For editor UI/UX productization reviews, generate HTML previews (under `docs/superpowers/reviews/` when applicable) and open them in the Cursor browser.
- Short program-gate acks ("i acknowledge", "acknowledged") count as formal exit confirmation when the gate package is ready; do not require the long template verbatim.

## Learned Workspace Facts

- Production stage is **Release** (`production/stage.txt`; S48 gate PASS 2026-06-20; RC1 cut); Launch / commercial execution remains deferred pending an explicit separate decision.
- **S39–S80** programs COMPLETE through Baltic v3 content expansion (RC1 S48, MVP exit S56, Baltic v2 S64, release train S68, launch prep S72, Baltic v3 S73–S80).
- Headless test baseline floor is **≥4361** solution tests (DRG-724/725 baseline; prior floor ≥1638; ReplayGolden 6/6, C2 proxy ≥20/20; monotonic). UA engage filter (`BalticReplayHarnessPolicyEngageTests`) **3/3 green** @ post-PE gate 2026-07-09 — see [`production/qa/ua-engage-triage-2026-07-09.md`](production/qa/ua-engage-triage-2026-07-09.md).
- Canonical forward roadmap uses dated snapshots in `docs/reports/archive/roadmaps/future-sprint-roadmap-*.md` (current snapshot `docs/reports/future-sprint-roadmap-09302026.md`) with stable alias `docs/reports/future-sprint-roadmap.md`; **S73–S80 Baltic v3** COMPLETE; **S81–S88 + ME Phase 2 + PE** COMPLETE (2026-07-09); **S89–S92 post-editor hygiene** COMPLETE (human ack 2026-07-09); **S93 + post-S93 remediation** COMPLETE; forward snapshot includes `docs/reports/archive/roadmaps/future-sprint-roadmap-07142026.md` (S94+ Release Continuity); Platform/Mission Editor UI/UX productization (2026-07-23) is active Unity chrome polish with Excel-primary PE authoring (ADR-011).
- Production Baltic v2 replay hash **`17144800277401907079`** must stay preserved unless an ADR explicitly changes it.
- Baltic v3 uses isolated **`baltic-v3-*`** scenario policies and replay goldens; v2 hash invariant unchanged.
- Baltic v3 baseline OOB: **u1, hostile-1, ucav-blue, ucav-red** (surface + UCAV only; no subs/air beyond UCAV).
- Path A asset promotions require the explicit human phrase `asset approved: ASSET-XXX` before flipping manifest entries to Approved.
- Sprint stack worktrees use `.worktrees/` under the parent repo path (`/home/username01/cmano-clone/.worktrees/`).
- Exclude from commits: `.cursor/hooks/`, `.pi/settings.json`, `.polly/` (local agent/tooling config).
- Baltic v3 policies use contact-triggered dual-side ASuW/AAA (`mission.triggers`, `MissionContactTriggerRuntime`) with ROE escalation to Weapons Free on recon contact detection.
- `DelegationBridge.cs` remains zero-touch on the hotpath (stale "through Release v1" end-date retired 2026-12-24); Platform Editor UI/UX waves must not edit CatalogWriteGate write paths.
