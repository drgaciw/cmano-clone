---
name: c-sharp-devops-engineer
description: >-
  Set up or maintain the build and CI/CD pipeline for Project Aegis .NET 11 and
  Unity-adapter C#: dotnet/MSBuild configuration, solution/project/assembly
  management, Buildkite and GitHub Actions workflow changes, Unity batchmode /
  game-ci jobs, package management, and test automation as a blocking gate.
  Writes pipeline files only after approval. Use when the user asks to change CI
  or build configuration, fix a failing build or test workflow, add or adjust a
  pipeline gate, update .csproj/.sln/Directory.Build.props/workflows, or verify
  local CI parity.
argument-hint: "[build | ci | package | <area>]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash, Edit, Write, Task, AskUserQuestion
model: sonnet
agent: c-sharp-devops-engineer
---

## Phase 1: Inspect the Project

Discover the build surface:
- `Glob` for `**/*.sln`, `**/*.csproj`, `**/*.asmdef`, `Directory.Build.props`, `global.json`, `Packages/manifest.json`, and existing `.github/workflows/*.yml`, `.buildkite/*`, `tools/buildkite/*`.
- Note target framework(s) (`net11.0`; `Sim` also `netstandard2.1`), `LangVersion` (12.0, pinned per csproj), `Nullable` (enable), analyzers, and any plugin-copy steps (e.g., `tools/copy-delegation-assemblies.ps1`). `Directory.Build.props` pins `ProduceReferenceAssembly=false` — do not override it or the per-csproj `LangVersion` pins.
- Read `.gitignore` for what's already excluded (e.g., `Library/`, generated DLLs, `*.db3`).

---

## Phase 2: Establish Canonical Commands

Before automating, define and (where possible) verify the local commands (`AGENTS.md` verification block is authoritative):
- Plain .NET: `dotnet restore ProjectAegis.sln` → `dotnet build ProjectAegis.sln` (0 errors, 0 warnings) → `dotnet test ProjectAegis.sln -v minimal` (floor ≥ 4361 passed / 0 failed).
- Gates: PlayModeSmokeHarnessTests ≥ 20/20; ReplayGolden 6/6.
- Local CI parity: `bash tools/buildkite/dotnet-ci.sh` (bash) or `tools/verify-ci-local.ps1` (PowerShell).
- Unity: `-batchmode -quit -projectPath unity/ProjectAegis -runTests -testPlatform EditMode|PlayMode` (manual `.github/workflows/unity-ci.yml`, needs a Unity license secret).

Report what runs in this environment vs. what requires a Unity license/runner.

---

## Phase 3: Propose the Pipeline Change

Show the workflow YAML or script with each stage explained:
- **Primary CI**: Buildkite `.buildkite/pipeline.yml` runs the blocking gate via `tools/buildkite/agent-dotnet-ci.sh`; `tools/buildkite/dotnet-ci.sh` is the single definition of the gate.
- **GitHub Actions mirror**: `.github/workflows/dotnet-ci.yml` invokes the same `bash tools/buildkite/dotnet-ci.sh` (with LFS checkout) — keep steps in the shared script, not duplicated in YAML.
- **.NET gate**: restore → build → `dotnet test` (blocking) → ReplayGolden + PlayModeSmoke filters.
- **Unity** (manual/optional): `unity-ci.yml` with the Unity license secret — never commit licenses or signing keys.
- **Caching**: `Library/`, NuGet, build artifacts.
- **Triggers**: every push to main and every PR; tests are a **blocking** gate.
- **Test floor**: read `production/test-floor.json`; the floor is monotonic — never lower it.

---

## Phase 4: Approval Gate

Ask **"May I write this to `.buildkite/...` / `.github/workflows/...` / `tools/buildkite/...` / `Directory.Build.props`?"**
List every file. Use Write/Edit only after "yes".

---

## Phase 5: Verify & Report

Run what can run headlessly here (`dotnet build`/`dotnet test`, or `bash tools/buildkite/dotnet-ci.sh`) and report
results honestly with actual counts. Verdict: **PASS** (all gates green) or **BLOCKED** (name the failing step and output).
For Unity steps that need a runner, document the expected CI behavior and how to validate. Never weaken or skip the test gate to make things pass.

Offer next step: wire test coverage with `c-sharp-test-engineer`, or coordinate
release builds with `release-manager`.
