# Architecture fitness-function gates

Developer runbook for the automated **architecture gates** under
[`src/ProjectAegis.Data.Tests/Architecture/`](../../src/ProjectAegis.Data.Tests/Architecture).
These are plain NUnit tests that run inside the normal `dotnet test` suite, but instead of
exercising behavior they pin *structural* invariants — assembly reference edges, namespace
dependency cycles, forbidden package/API surface, and projection-boundary imports — so that an
ADR promise ("Sim never calls the network", "no new namespace cycles") fails CI the moment it
drifts, rather than decaying into a stated-only rule.

> **Scope.** This doc covers the six boundary/structure gates listed below (including
> `DerivedOnlyInvariantTests`, which enforces the `editorState` code-boundary invariant). The
> same folder also holds requirements-honesty pins (`RequirementsHubContractTests`,
> `Wave3/Wave4*`) that assert documentation/requirement fidelity rather than code structure;
> those are out of scope here.

Most gates scan source or project files. Build the product assemblies before running the suite.
`NamespaceSccBaselineTests` reads metadata from the compiled DLLs. The gates leave product code unchanged.

---

## The gate suite

| Gate (test class) | Enforces | Decision | How it reads the repo |
|-------------------|----------|----------|-----------------------|
| [`NamespaceSccBaselineTests`](../../src/ProjectAegis.Data.Tests/Architecture/NamespaceSccBaselineTests.cs) | No **new** intra-assembly namespace dependency cycle vs a frozen baseline | DRG-771 Lane C / CMA-30 | PE metadata of the **built** product DLLs |
| [`CsprojReferenceGraphPinTests`](../../src/ProjectAegis.Data.Tests/Architecture/CsprojReferenceGraphPinTests.cs) | Exact `ProjectReference` set per headless csproj; no `UnityEngine`/`UnityEditor` on headless projects; `Ai.Contracts` has zero packages; MissionEditor.Cli holds no in-process `Ai.Host` reference | ADR-001 / ADR-006 / ADR-010 / ADR-030 (DRG-772) | `.csproj` XML scan |
| [`AiHostBoundaryGateTests`](../../src/ProjectAegis.Data.Tests/Architecture/AiHostBoundaryGateTests.cs) | No AI/provider package on Unity-bound `netstandard2.1` projects; no AI DLL staged into Unity `Plugins/ProjectAegis`; no `HttpClient`/`Socket` in Sim or Delegation C# files outside `Hindsight`, `bin` and `obj`; no .NET 11 process-helpers on the authoring path | ADR-030 (DRG-733) | `.csproj` XML + source/DLL scan |
| [`NoDynamicExecutionGateTests`](../../src/ProjectAegis.Data.Tests/Architecture/NoDynamicExecutionGateTests.cs) | No Lua interpreter package; no dynamic code execution (`System.Reflection.Emit`, Roslyn `CSharpScript`, `Process.Start`, `eval(`) on the validation/authoring/export path | ADR-014 / req doc 11 NFR #19 | `.csproj` XML + source scan |
| [`UnitySimImportForbidTests`](../../src/ProjectAegis.Data.Tests/Architecture/UnitySimImportForbidTests.cs) | No **new** `using ProjectAegis.Sim…` in Unity Runtime scripts; only a frozen allowlist may import Sim directly | ADR-010 projection boundary (DRG-771 Lane C / CMA-30) | Regex scan of `unity/…/Assets/Scripts/Runtime` |
| [`DerivedOnlyInvariantTests`](../../src/ProjectAegis.Data.Tests/Architecture/DerivedOnlyInvariantTests.cs) | EditorStateLint checks for `editorState` reads in the three files listed in `KnownValidationEntryFiles` | AME-2.4 / AC-9 | Source scan of known entry files |

All gates resolve repo paths by walking up from the test assembly's output directory, so they
run identically from the IDE, `dotnet test`, and CI.

---

## The namespace-cycle gate (`NamespaceSccBaselineTests`)

This is the gate most often hit during refactors, and the one the proposed
[ADR-033 / P2-13](../architecture/adr-033-large-file-split-and-delegation-namespace-cycles.md)
plan (PR #918) is built around, so it gets the deep treatment.

### What it checks

[`NamespaceSccAnalyzer`](../../src/ProjectAegis.Data.Tests/Architecture/NamespaceSccAnalyzer.cs)
opens each built product DLL with `System.Reflection.Metadata`, builds a directed graph of
**namespace → namespace** edges, finds the strongly connected components (Tarjan's SCC), and
keeps only multi-node components (a real cycle of two or more namespaces). The test then
compares that set against the committed baseline and fails **only if a new multi-node SCC
appears** that is not covered by the baseline.

Two properties make this gate predictable:

- **Edges come from type *signatures* only** — base types, implemented interfaces, field types,
  method parameter/return types, and property types (including generic arguments, e.g.
  `IReadOnlyList<WeaponRecommendation>` yields an edge to `WeaponRecommendation`'s namespace).
  **Method bodies, locals, and attributes are not edges.** Moving a type or narrowing a
  signature can break a cycle; changing what a method *does* internally cannot.
- **Only `ProjectAegis.*` namespaces, within a single assembly, count.** Framework and
  cross-assembly references are filtered out, so this measures cohesion *inside* each assembly.

### What passes and what fails

| Change to the graph | Result |
|---------------------|--------|
| A brand-new multi-node SCC | **FAIL** — the gate's whole purpose |
| A namespace newly *joining* an existing baseline SCC | **FAIL** — not covered by the baseline component |
| An SCC that stays identical to a baseline entry | pass |
| An SCC that **shrinks** to a subset of a baseline entry (a cycle broken) | pass — shrinking is always allowed |
| A cycle fully removed | pass |

So you may break cycles freely; you may not add them. The baseline is a one-way ratchet.

### Pinned assemblies and current baseline

Four assemblies are pinned (`AssemblyProjectDirs`): `ProjectAegis.Data`, `ProjectAegis.Sim`,
`ProjectAegis.Delegation`, `ProjectAegis.Delegation.UnityAdapter`. The committed graph lives in
[`Architecture/Baselines/namespace-scc-baseline.json`](../../src/ProjectAegis.Data.Tests/Architecture/Baselines/namespace-scc-baseline.json)
and currently pins:

- **`ProjectAegis.Delegation`** — 3 multi-node SCCs over 16 namespaces (the decision kernel,
  the read-model lattice, and the command kernel). These are the cycles ADR-033 proposes to
  break one thin back-edge at a time.
- **`ProjectAegis.Data`** — 1 SCC over 7 namespaces.
- **`ProjectAegis.Sim`** — 1 SCC over 7 namespaces.
- **`ProjectAegis.Delegation.UnityAdapter`** — 1 SCC over 2 namespaces.

A second test, `Baseline_covers_all_pinned_assemblies`, fails if the JSON is missing a key for
any pinned assembly.

### Running it locally

The gate inspects **built** product DLLs, so build them first (a bare `dotnet test` of just the
test project is not enough — the other three product assemblies must exist on disk for the
active configuration/TFM):

```bash
# From repo root, with dotnet 11.0.100 on PATH.
# Building the UnityAdapter test-side project transitively builds Data, Sim and Delegation too:
dotnet build src/ProjectAegis.Delegation.UnityAdapter/ProjectAegis.Delegation.UnityAdapter.csproj -c Debug
dotnet build src/ProjectAegis.Data.Tests/ProjectAegis.Data.Tests.csproj -c Debug

dotnet test src/ProjectAegis.Data.Tests/ProjectAegis.Data.Tests.csproj \
  --no-build -c Debug \
  --filter "FullyQualifiedName~NamespaceSccBaselineTests"
# Expected: Passed!  - Failed: 0, Passed: 2
```

`dotnet build ProjectAegis.sln` (or the full `dotnet test ProjectAegis.sln`) also works and is
what CI runs; the targeted commands above are just faster for an inner loop.

### Troubleshooting

| Symptom | Cause / fix |
|---------|-------------|
| `New intra-assembly namespace cycle(s) detected vs frozen PE-metadata baseline` | Your change added a signature edge that closes a loop. **Don't just edit the baseline to make it pass.** Find the thin back-edge and remove it — move the small type into a leaf namespace, or narrow one method/field type so it no longer names the other namespace. See the worked cuts in [p2-13…](../architecture/p2-13-large-file-split-and-delegation-namespace-cycles.md). |
| `Missing built assembly for '<project>'` | The product DLL for the active config/TFM isn't on disk. Build the solution (or that project) before running the gate. A `Release` verify after a `Debug` build inspects the active config's output, so build the config you intend to test. |
| `Baseline JSON missing assembly key '<project>'` | The baseline file lost a top-level key. Restore it; every pinned assembly needs an entry (even if its SCC list is empty). |
| Gate fails only in CI (Release) but passes locally (Debug) | You built `Debug` locally but CI runs `Release`; a multi-targeted library may publish only `netstandard2.1` for a config. Build the matching configuration locally to reproduce. |

### Updating the baseline (deliberately)

- **Shrinking a cycle** (the normal case): the gate already passes, but refresh
  `namespace-scc-baseline.json` in the *same* PR so the pin stops listing dead cycles. Re-run
  the gate to confirm the new graph is still a subset.
- **Adding a cycle**: not a routine change. A new multi-node SCC needs an explicit architecture
  decision — do not widen the baseline to silence the gate. Record the rationale in an ADR.

---

## The other gates in one line each

- **`CsprojReferenceGraphPinTests`** — the headless `ProjectReference` graph is an allowlist per
  project (`AllowedProjectReferenceBasenames`). Add or remove a `<ProjectReference>` and this
  fails until the allowlist and the governing ADR agree. Also forbids `UnityEngine`/`UnityEditor`
  on headless projects and any `Ai.Host` in-process reference from the CLI (ADR-030 / DRG-772).
- **`AiHostBoundaryGateTests`** — keeps AI/LLM surface off the engine-bound code: no AI provider
  package on the four Unity-bound `netstandard2.1` projects, no AI DLL in `Plugins/ProjectAegis`,
  and **no `System.Net.Http`/`HttpClient`/`Socket` in Sim or Delegation C# files**.
  The scan includes helpers outside the tick path and excludes `Hindsight`, `bin` and `obj` directories.
- **`NoDynamicExecutionGateTests`** — operationalizes "no arbitrary code execution in play mode":
  no Lua-interpreter package, and no `Reflection.Emit` / Roslyn scripting / `Process.Start` /
  `eval(` in the scenario validation, authoring, and export sources.
- **`UnitySimImportForbidTests`** — enforces the ADR-010 projection boundary: Unity Runtime
  scripts must consume projections/adapters, not `using ProjectAegis.Sim` directly. Exactly two
  hosts are a frozen allowlist (`MapPlaceholderPanelHost`, `DelegationBridgeHost`); any *new*
  Runtime script that imports Sim fails the gate.
- **`DerivedOnlyInvariantTests`** — EditorStateLint: the derived-only `editorState` must never be
  read by validation or headless sim entry points (AME-2.4 / AC-9). The test scans only the three
  paths in `KnownValidationEntryFiles`. Add new entry files to that list to cover them.

---

## Related references

- [ADR-033 / P2-13 plan](../architecture/adr-033-large-file-split-and-delegation-namespace-cycles.md)
  (proposed, PR #918) — the worked plan that breaks the three Delegation namespace cycles using
  this gate as its acceptance check.
- ADRs enforced here: [ADR-001](../architecture/adr-001-sim-assembly-boundary.md) (assembly/namespace boundaries),
  [ADR-006](../architecture/adr-006-data-layer-boundary.md),
  [ADR-010](../architecture/adr-010-headless-first-command-driven-ui.md) (projection boundary),
  [ADR-014](../architecture/adr-014-lua-compatibility-scope.md),
  [ADR-030](../architecture/adr-030-ai-host-boundary.md).
- [local-ci-verification.md](local-ci-verification.md) — how the full blocking gate runs locally.
- [determinism-and-replay.md](determinism-and-replay.md) — the behavior-preserving invariants
  (replay hash, golden fixtures) a structural refactor must also keep.
