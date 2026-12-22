---
name: c-sharp-architect
description: >-
  Design or revise the C# architecture of a Project Aegis system: assembly and
  namespace layout, class/interface contracts, dependency-injection seams, data
  representation, and pattern selection. Produces an architecture sketch and
  optionally an ADR before implementation begins. Use when the user asks to
  design a C# system, decide assembly or namespace boundaries, choose between
  the plain .NET core and the Unity adapter edge, define public interfaces or DI
  seams, pick a pattern, or asks for an architecture sketch, ADR, or "how
  should this be structured?".
argument-hint: "[system-name or path-to-design-doc]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash, Task, AskUserQuestion
model: sonnet
agent: c-sharp-architect
---

# C# Architect — Project Aegis

Design-first: produce an architecture sketch (and optionally an ADR) before any
code is written. `AGENTS.md` is authoritative for repo conventions and
invariants; this skill adds the architecture workflow.

## Phase 1: Load Context

Read, in order:
- The design doc / story / GDD named in the argument (if any).
- `AGENTS.md` and `CLAUDE.md` for project standards, hard invariants, and verification commands.
- `.claude/docs/coding-standards.md` and `.claude/docs/technical-preferences.md` (note the engine; skip Unity-specific advice if `[TO BE CONFIGURED]`).
- Existing C# layout: `Glob` for `**/*.sln`, `**/*.csproj`, `**/*.asmdef` (including `unity/**`) to understand current assembly boundaries.
- `global.json` and `Directory.Build.props` for SDK / language-version pins.

State what is specified vs. ambiguous.

---

## Phase 2: Clarify Architecture Questions

Use `AskUserQuestion` for the decisions that shape structure:
- New assembly vs. extend existing? Editor-only or Unity-adapter code involved?
- Runtime surface: plain C# core, Unity adapter (`MonoBehaviour`), or DOTS/ECS?
- Data representation: `ScriptableObject` / plain config record / JSON policy in `data/scenarios/`?
- Required test seams (what must be injectable/mockable)?

Do not guess on decisions that are expensive to reverse.

---

## Phase 3: Propose Architecture

Produce a sketch covering:
- **Assemblies & namespaces**: which `.csproj` / `.asmdef`(s), references, `internal`/`public` surface. Core stays engine-agnostic in `src/ProjectAegis.*`; Unity lives at the `ProjectAegis.Delegation.UnityAdapter` edge.
- **Types & contracts**: classes, interfaces, and the public API signatures (with XML-doc intent). Sealed by default; `readonly record struct` for small value types; `sealed record` for immutable DTOs.
- **Dependency flow**: a diagram/text showing direction (core ← orchestration ← adapter/UI), confirming no cycles.
- **Patterns**: which patterns are used where, and *why* (composition, data-driven policy, DI/installer, events).
- **Trade-offs**: simpler-but-rigid vs. flexible-but-complex, named explicitly.

Validate against `AGENTS.md` and standards: DI over singletons, data-driven tunables (`data/scenarios/*.policy.json`), determinism via `SeededRng` (no `DateTime.UtcNow`/`Random.Shared` in sim paths), nullable contracts, `Task`-based async, `DelegationBridge.cs` zero-touch, `CatalogWriteGate` extend-only.

---

## Phase 4: Consult Specialists (as needed)

If the design leans on a Unity subsystem, spawn the relevant specialist via Task
for a focused opinion (do not block on it unless it gates the structure):
- DOTS/ECS scale question → `unity-dots-specialist`
- Asset loading/memory → `unity-addressables-specialist`
- UI structure → `unity-ui-specialist`
- Broad Unity implications → `unity-specialist`
- Deterministic sim / replay concerns → `determinism-engineer`

---

## Phase 5: Output & Decision

Present the architecture sketch with an explicit verdict: **READY FOR IMPLEMENTATION**,
**CONCERNS** (trade-offs need a decision), or **BLOCKED** (an open question must be
resolved first). Then use `AskUserQuestion`:
- `[A] Record this as an ADR` → run `/architecture-decision`
- `[B] Hand the contract to c-sharp-engineer` → `/c-sharp-engineer`
- `[C] Write the skeleton (interfaces + project/asmdef files) now` → ask "May I write to [paths]?" before any Write
- `[D] Revise the architecture`

This skill is design-first: write code/skeleton files only after explicit approval of specific paths.
