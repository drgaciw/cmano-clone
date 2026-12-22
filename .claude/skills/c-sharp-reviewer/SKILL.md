---
name: c-sharp-reviewer
description: >-
  Read-only code review of Project Aegis C# changes (plain .NET core and the
  Unity adapter edge): correctness, determinism, GC/allocation in hot paths,
  async/disposal correctness, nullable handling, MonoBehaviour lifecycle misuse,
  SOLID, and architecture-contract adherence. Produces an APPROVED / APPROVED
  WITH SUGGESTIONS / CHANGES REQUIRED verdict; edits nothing. Use when the user
  asks to review a C# diff, file, PR, or branch, before merging or marking a C#
  story done, after c-sharp-engineer finishes, or when checking a change for
  GC, async, lifecycle, determinism, or architecture drift.
argument-hint: "[path-to-file-or-directory] [optional: story-path]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash, Task, AskUserQuestion
model: sonnet
agent: c-sharp-reviewer
---

## Phase 1: Load Target

Read the target C# file(s) in full (for a diff, read both the diff and the
changed files). Read `AGENTS.md`, `CLAUDE.md`, and `.claude/docs/coding-standards.md`.
If a story path is given, read it for acceptance criteria and the governing
architecture contract / ADR reference.

---

## Phase 2: Contract Adherence

If an architecture sketch or ADR governs this code, confirm the implementation
matches its interfaces and dependency direction. Classify deviations:
- **ARCHITECTURAL VIOLATION (BLOCKING)** — uses a rejected pattern.
- **DRIFT (WARNING)** — diverges without a forbidden pattern.

---

## Phase 3: C# / Unity Checklist

**Correctness & safety**
- [ ] No `async void` (except event handlers); `CancellationToken` honored; no unawaited Tasks.
- [ ] `IDisposable`/native handles disposed; no leaked subscriptions/coroutines.
- [ ] Nullable handling correct; Unity-object null checks use `== null`; destroyed objects guarded.

**Determinism & repo invariants (Sim/Delegation paths)**
- [ ] `SeededRng` only — no `Random.Shared`, `DateTime.UtcNow`, or unordered iteration affecting outcomes.
- [ ] Gameplay values come from `data/scenarios/*.policy.json`, not C# constants.
- [ ] No new edits to the `DelegationBridge.cs` hotpath; `CatalogWriteGate` remains extend-only; no proprietary `*.db3` committed.
- [ ] ReplayGolden 6/6 and Baltic v2 hash `17144800277401907079` untouched; goldens not regenerated without an ADR.

**Performance / GC**
- [ ] No allocations in hot paths (`Update`/physics/render): no LINQ, closures, boxing, string concat.
- [ ] Components cached in `Awake`; no `GetComponent`/`Find` in `Update`.
- [ ] `NonAlloc`/pooling/`Span<T>` used where appropriate.

**Unity idioms (adapter edge only)**
- [ ] `[SerializeField] private` over public; no `Resources.Load`/`FindObjectOfType` in production.
- [ ] No singletons for mutable game state; dependencies injected; tunables data-driven.

**Architecture & SOLID**
- [ ] Correct dependency direction (core ← orchestration ← adapter/UI); no new circular project/asmdef refs; SRP/OCP/LSP/ISP/DIP respected.
- [ ] Sealed by default; `readonly record struct` / `sealed record` for value and immutable types; public APIs have XML doc comments; methods within complexity (<10) / length (<40 lines) limits.

**Testability**
- [ ] Seams exposed for tests; logic separable from MonoBehaviour lifecycle.
- [ ] Changed logic has matching tests in the co-located `src/ProjectAegis.<Area>.Tests/` project.

Optionally run analyzers if available (`dotnet build ProjectAegis.sln` — 0 warnings; `dotnet format --verify-no-changes`).

---

## Phase 4: Output

```
## C# Review: [File/System]
### Contract Adherence: [MATCHES / DRIFT / VIOLATION]
### Correctness & Safety: [CLEAN / ISSUES]
### Determinism & Invariants: [CLEAN / ISSUES]
### Performance & GC: [CLEAN / ISSUES]
### Unity Idioms: [CLEAN / ISSUES]
### Architecture & SOLID: [CLEAN / ISSUES]
### Testability: [TESTABLE / GAPS]
### Positive Observations
### Required Changes      (BLOCKING + REQUIRED items, with line refs)
### Suggestions
### Verdict: [APPROVED / APPROVED WITH SUGGESTIONS / CHANGES REQUIRED]
```

This skill is read-only — it writes no files.

---

## Phase 5: Next Steps

Use `AskUserQuestion`:
- If APPROVED: `[A] /story-done`  ·  `[B] Stop here`
- If CHANGES REQUIRED: `[A] Route fixes to /c-sharp-engineer and re-review`  ·  `[B] Stop here`
- If ARCHITECTURAL VIOLATION: fix to comply with the ADR, or run `/architecture-decision` to revise it — do not create a competing ADR.
