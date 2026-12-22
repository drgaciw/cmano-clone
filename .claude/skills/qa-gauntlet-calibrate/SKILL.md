---
name: qa-gauntlet-calibrate
description: >-
  QA Gauntlet oracle-sensitivity calibration via the saboteur mutant catalog —
  deliberately broken sim builds in throwaway worktrees must turn the ladder red
  (kill rate = caught defects / catchable defects). Use when the user runs
  /qa-gauntlet-calibrate or /team-qa-gauntlet --mode calibrate; asks to "calibrate
  the gauntlet", "run the saboteur", "check oracle kill rate", "mutation-test the
  gauntlet", or "find oracle blind spots"; or after oracle/expect/golden changes,
  sim refactors, or monthly.
argument-hint: "[--mutants <id[,id...]>] [--keep-worktrees]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Bash, Task
---

# QA Gauntlet Calibrate — Oracle Sensitivity (Saboteur)

Measures P(detect | defect): applies each curated mutant patch in a disposable git
worktree, builds, runs the anchor ladder subset (tiers 1/3/5 × anchor seeds 42,7,123)
plus the ReplayGolden test filter, and reports which oracles fired.

**Team:** Prefer `/team-qa-gauntlet --mode calibrate` when coordinating with ladder/forge.
Presentation-only (UnityAdapter bridge) changes do **not** require calibrate — use
`/qa-gauntlet-remediation` + unity-csharp-architect instead.

## Run

```bash
pip install -r tools/qa-gauntlet/requirements.txt              # once (PyYAML + pytest)
python3 tools/qa-gauntlet/saboteur.py                          # full catalog
python3 tools/qa-gauntlet/saboteur.py --mutants 01-pd-weakened # one mutant
```

Preconditions (tool enforces): no uncommitted changes under `src/`, `data/`,
`tools/qa-gauntlet/` (worktrees build from HEAD — dirty calibration-relevant paths
would NOT be calibrated); dotnet resolvable. Baseline ladder must be green at HEAD —
run `tools/qa-gauntlet/run-gauntlet.sh` first if in doubt; calibrating oracles against
a broken baseline is meaningless.

## Catalog `role` (required)

Every mutant in `tools/qa-gauntlet/mutants/catalog.yaml` declares:

```yaml
role: control | expected-miss | defect
```

| role | Meaning |
|------|---------|
| `control` | Behavior-neutral no-op (e.g. `00-noop-comment`). Must survive. |
| `expected-miss` | Documented uncatchable today (e.g. `06-emcon-engage-bypass` until EMCON retrofit). Survival is OK; excluded from kill-rate. When catchable, flip role to `defect`. |
| `defect` | Real oracle-sensitivity target. Survival is a blind spot and fails the run. |

`load_catalog` rejects missing or unknown `role`. Locked-eval targets are still refused.

## Kill rate

```
killRate = caught_defects / (caught_defects + survived_defects)
```

`control` and `expected-miss` are excluded from numerator and denominator.
Invalid mutants are also excluded. Cite the formula (and the latest report's
computed fraction) in AARs — do not invent a frozen wrong ratio.

## Exit code matrix

| Outcome | `control` | `expected-miss` | `defect` |
|---------|-----------|-----------------|----------|
| survived | exit 0 | exit 0 | exit 1 |
| caught | exit 1 (false positive) | exit 1 (flip role to defect when intentional) | exit 0 |
| invalid-mutant | exit 1 | exit 1 | exit 1 |

Exit 0 means: no invalid mutants, no caught controls, no caught expected-misses,
and no survived defects.

## Read the report

**Latest live calibration (cite in every `/qa-gauntlet` AAR):**
`production/qa/gauntlet/calibration-2026-12-21-full/`
— kill rate **15/15**; exit 0 (all 15 `defect` mutants caught, `00-noop-comment`
control survived; patches 01/02/04/14 refreshed 2026-12-21 for HEAD code drift).

Priors: calibration-2026-07-31 7/7; live-unity-replay 5/6; role-refresh 4/6;
`calibration-2026-07-28*`.

`production/qa/gauntlet/calibration-<date>/report.md` (+ `report.json`):

- `00-noop-comment` (`role: control`) must SURVIVE. A *caught* control is a
  pipeline bug and fails the run.
- Every SURVIVED `defect` row is a named oracle blind spot: file
  `production/qa/bugs/BUG-oracle-blindspot-<mutant-id>.md` via the `bug-report`
  skill, quoting the report row. Do not delete the mutant.
- `06-emcon-engage-bypass` is now catchable (`gauntlet-t3-emcon-engage-block`) and
  flipped to `role: defect` — caught as of 2026-12-21. `expected-miss` remains
  valid for documented uncatchable defects: survival is tracked (exit OK, excluded
  from kill-rate), not re-filed; flip `role` to `defect` once catchable.
- `INVALID-MUTANT` (build failure) proves nothing: fix or remove the patch.

## Rules

- Mutants never touch locked-eval files (`saboteur.py` refuses to load such a catalog).
- Never commit from a saboteur worktree; the tool removes worktrees when done
  (`--keep-worktrees` for debugging only).
- Adding a mutant: generate the patch in a temp worktree (edit → `git diff` →
  discard), set `role`, record a GitNexus `impact()` result in `catalog.yaml`,
  and verify the mutant is caught before committing — procedure in
  `docs/superpowers/plans/2026-07-28-qa-gauntlet-effectiveness.md` Task 11.
- Cite the latest kill rate (formula above) in every `/qa-gauntlet` AAR.

## Verdict

- **PASS** — exit 0: no survived `defect` mutants, no caught `control` /
  `expected-miss` mutants, no invalid mutants.
- **FAIL** — exit 1: a `defect` survived (oracle blind spot), a `control` or
  `expected-miss` was caught, or a mutant is invalid.
- **BLOCKED** — calibration-relevant paths are dirty or the baseline ladder is not
  green at HEAD.

Artifacts and reports stay under `production/qa/gauntlet/`; ask before writing
outside that tree.

## See also

- `/team-qa-gauntlet` — multi-agent entry
- `/qa-gauntlet` — ladder owner
- `/qa-gauntlet-agentic-resilience` — dirty-tree / CRITICAL stop (not saboteur)
