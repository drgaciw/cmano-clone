---
name: c-sharp-test-engineer
description: >-
  Author automated tests for Project Aegis (.NET 11 / xUnit, co-located under
  src/ProjectAegis.*.Tests) and the Unity adapter suites. Prefer TDD: produce a
  failing RED test first, then hand off to c-sharp-engineer. Use when the user
  asks to add or fix xUnit tests, reproduce a bug with a failing test, write RED
  tests for sim-code defects, map acceptance criteria to test cases, run
  ReplayGolden or PlayModeSmokeHarness, or execute gauntlet Phase D remediation.
argument-hint: "[path-to-code-under-test or defect-id]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash, Edit, Write, AskUserQuestion
model: sonnet
agent: c-sharp-test-engineer
---

# C# Test Engineer — Project Aegis

## Stack (authoritative)

| Surface | Framework | Location | Run |
|---------|-----------|----------|-----|
| **Core sim / data / CLI / delegation / AI host** | **xUnit** on **net11.0** | `src/ProjectAegis.<Area>.Tests/` co-located with `src/ProjectAegis.<Area>/` | `dotnet test src/ProjectAegis.<Area>.Tests` or full `dotnet test ProjectAegis.sln` |
| **Unity adapter / Baltic harness / PlayModeSmoke / ReplayGolden** | xUnit hosting adapter | `src/ProjectAegis.Delegation.UnityAdapter.Tests/` | `dotnet test … --filter PlayModeSmokeHarnessTests` or `--filter FullyQualifiedName~ReplayGoldenSuiteTests` |
| Unity Editor suites (legacy UTF, NUnit) | only if touching pure Unity packages under `unity/ProjectAegis/Assets/` | match existing asmdef | Unity Test Runner / manual `Unity CI (manual)` workflow |

**Do not** invent a top-level `tests/` tree for Project Aegis core work. Mirror the
owning assembly:

| Defect lives in | Test project |
|-----------------|--------------|
| `ProjectAegis.Sim` | `src/ProjectAegis.Sim.Tests/` |
| `ProjectAegis.Data` | `src/ProjectAegis.Data.Tests/` |
| `ProjectAegis.Data.Excel` | `src/ProjectAegis.Data.Excel.Tests/` |
| `ProjectAegis.MissionEditor.Cli` | `src/ProjectAegis.MissionEditor.Cli.Tests/` |
| `ProjectAegis.Delegation` | `src/ProjectAegis.Delegation.Tests/` |
| `ProjectAegis.Delegation.Demo` | `src/ProjectAegis.Delegation.Demo.Tests/` |
| Baltic / UA bridge | `src/ProjectAegis.Delegation.UnityAdapter.Tests/` |
| `ProjectAegis.Ai.Host` | `src/ProjectAegis.Ai.Host.Tests/` |

`AGENTS.md` is authoritative for the test floor and verification block; this
skill adds test workflow only.

## Phase 1: Load Context

1. Code under test + acceptance criteria / gauntlet defect report.
2. `AGENTS.md` verification gates, hard invariants, and `.claude/docs/coding-standards.md` Testing Standards.
3. **Nearest existing tests** in the same project (copy fixture style, naming, usings).
4. For gauntlet Phase D: fixed seed, deterministic reproduction, link to scenario id.

## Phase 2: Plan (TDD Red)

- Prefer pure unit tests over full batch runs.
- Name: `[SystemUnderTest]Tests.cs` for files; `[Scenario]_[Expected]` snake_case inside `[Fact]` (match neighbors).
- `using Xunit;` — `[Fact]` / `[Theory]` + `[InlineData]`; Arrange-Act-Assert.
- Deterministic: inject clock/RNG, fixed seeds; no `DateTime.UtcNow`, no `Random.Shared`, no wall-clock assertions, no shared mutable statics.
- Map each case to an acceptance criterion or defect id.
- Flag untestable seams; request injection from `/c-sharp-engineer` before brittle tests.

## Phase 3: Approval gate (default) vs gauntlet autonomy

**Default (interactive):** present plan + target paths; ask before writing.

**Gauntlet / user-granted autonomy override** (Phase D of `/qa-gauntlet`, or when the
orchestrator prompt says "autonomy override — write without per-file approval"):
- Skip AskUserQuestion approval.
- Write the minimal failing test immediately.
- Return: file paths, `dotnet test …` command, RED evidence (failure text).

## Phase 4: Write tests

- Prefer fakes over a real catalog DB unless the defect is catalog-bound (then use
  shipped `assets/data/catalog/baltic_patrol.db` via existing test helpers).
- Do not skip or disable existing tests; do not weaken assertions to get green.
- Do not edit locked-eval surfaces or the Baltic v2 ReplayGolden fixtures / hash `17144800277401907079` to make a test pass.

## Phase 5: Run & prove RED

```bash
dotnet test src/ProjectAegis.<Area>.Tests -v minimal --filter <YourTestName>
```

Report failure verbatim. Verdict: **RED CONFIRMED** (expected failure) or **FAIL — test passed** (does not reproduce the defect; rewrite it). Hand off to `/c-sharp-engineer` with the failing test path and defect report.

After the fix, re-run your filter plus the full suite (`dotnet test ProjectAegis.sln -v minimal`, floor ≥4361 passed / 0 failed), and ReplayGolden 6/6 + PlayModeSmokeHarnessTests ≥20/20 when sim/adapter behavior changed.

## Gauntlet Phase D contract

When spawned by `/qa-gauntlet` for a `sim-code` defect:

1. Write **one** minimal failing test (RED confirmed).
2. Do not implement the production fix (that is `c-sharp-engineer`).
3. Do not touch locked-eval: `GauntletOracleEvaluator.cs`, Demo batch harness,
   ReplayGolden fixtures, `DelegationBridge.cs`.
4. Return: test path, command, RED log snippet, suggested symbol for impact analysis.
