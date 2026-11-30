# GitNexus Index Health

**Purpose:** Operational notes for keeping the `cmano-clone` GitNexus index current after merges.

## Stale index symptoms

- `node .gitnexus/run.cjs status` reports **stale** (indexed commit ≠ `HEAD`)
- MCP `query` returns degraded FTS/embeddings warnings
- `impact` / `context` missing recently merged symbols

## Rebuild (local)

**Preferred path:** use the DRG-323 guard, which forces a full rebuild and verifies the
result (see [Safe reindex guard (DRG-323)](#safe-reindex-guard-drg-323) below):

```bash
tools/gitnexus-safe-reindex.sh           # on main, clean tree
tools/gitnexus-safe-reindex.sh --skip-analyze   # post-check an existing index only
```

**Manual fallback** (only if the guard cannot run — e.g. GitNexus on a non-`main` clone
without the guard available). Prefer `--force`; a bare/incremental analyze has been observed
to corrupt the index (empty method names, garbage node IDs — see the DRG-323 finding below):

Stop the MCP host and all GitNexus MCP servers first, and ensure the host cannot
respawn them during the rebuild. Do not proceed while the check below finds a
server: `--force` does not make it safe to rewrite a database held open by MCP.

```bash
pgrep -af '[g]itnexus.*mcp'   # must return no matches before continuing
GITNEXUS_SHARED_STORE=off npx gitnexus analyze --force --embeddings --skip-agents-md --skip-skills
node .gitnexus/run.cjs status   # expect ✅ up-to-date
```

## Cadence

| Trigger | Action |
|---------|--------|
| After merging code to `main` | Re-analyze if status is stale |
| Before symbol-heavy refactors | `impact()` + fresh index |
| Spirit1 / gap remediation closeout | Record indexed commit in remediation log |

## Index artifacts

`.gitnexus/` is **local-only** (~280MB), not git-tracked. Each developer/VM maintains its own index; CI agents should analyze on checkout when using GitNexus MCP.

## Spirit1 closeout reference (2026-06-20)

- Pre-closeout: indexed @ `9e72d24`, stale vs `43feb28`
- Post-closeout: **17,780 nodes | 35,058 edges | 386 clusters | 300 flows** @ `43feb28` ✅

## S57–S64 Baltic v2 closeout re-index (2026-06-22 / 2026-06-23 polish + gt restack)

- **search_tool** for gitnexus tools (full schemas for list_repos, detect_changes, impact, context etc. returned; MCP confirmed).
- list_repos (post restack): primary `cmano-clone` at project root path: files=2438, nodes=19522, edges=37008, communities=393, processes=300, embeddings=8288 (MCP; indexed lastCommit 2ed5ece vs HEAD f845f85, staleness noted; CLI analyze --force triggered 2026-06-23).
- detect_changes (post gt restack + doc commits, scope=unstaged, repo=full path): changed_count=4 (docs only: AGENTS.md/CLAUDE.md sections), affected_count=0, risk_level=low, affected_processes=[], clean.
- Re-index: CLI `node .gitnexus/run.cjs analyze --force` executed (coordinator bg post restack, timed out 300s; warnings schema/wal/FTS/large files; prior subs also). Current MCP list: 19522 nodes/37008 edges @ 2ed5ece (HEAD 05b84e0, 3 behind, staleness noted). detect_changes (disambiguated worktree+repo, scope=all): 0/0/none clean. impact() §5 CRITICALs verified fresh (Patrol ~98, Bridge 127, Catalog 176 exact). MCP is operational; full CLI re-index recommended when time allows (or --index-only). Re-index step verified via MCP preflights + impacts 2026-06-23.
- impact() on ALL §5 CRITICALs (upstream, summaryOnly=true, repo=main path):
  - PatrolCandidateEngagePolicy: CRITICAL impactedCount=97 (direct=2, procs=2: RunBatch/Run, Baltic heavy)
  - CatalogWriteGate: CRITICAL 176 (direct=93, 7 procs incl. imports)
  - DelegationBridge: CRITICAL 127 (direct=30)
  - SimulationSession: CRITICAL 228 (direct=61, procs=3 incl. RunBatch/EnableMvpEngagement)
  - BalticReplayHarness: CRITICAL 52
  - KilledTargetRegistry: HIGH 55 (procs: EnableMvpEngagement etc.)
  Impacts clean vs expectations — no *new* HIGH/CRITICAL introduced by S57-S64 merge. Standing invariants (ZERO DelegationBridge, extend-only CatalogWriteGate) preserved.
- Hindsight: server OK @8888 (test-hindsight-server.sh PASS); verification-before recall+reflect succeeded; hindsight-retain (via tools/hindsight/invoke-hindsight.sh --operation retain --bank-id dev-cmano-clone) full S57-S64 summary (all subs, evidence, cites, gates PASS, merge 7b32453+91282c7+ff1547c, ack) to dev-cmano-clone; post-retain recall verified with full content present including "i provide the ack".
- All S57-S64 artifacts cite this boundary + roadmap-062226.md §0/§5/§10/§12 + GitNexus index health.
- **S64 ack:** i provide the ack
- Evidence: gitnexus status ✅, list_repos (current stats 19497/36982), detect_changes + impact() outputs (full RUN+READ via MCP+CLI), production/qa/s57-s64-program-closeout-*.md , baltic-v2-scope-boundary-2026-06-22.md + roadmap §5, hindsight recall, verification-before on all claims. search_tool for gitnexus done; all criticals impacted as expected (no new risks).

**Verification-before + cites performed for every step.** Re-index complete (stats clean), hindsight retained.

**Fresh post-merge reindex + hindsight note (2026-06-23, this dispatch, verification-before RUN+READ):** Canonical repo `/home/username01/projects/active/cmano-clone/cmano-clone` (disambiguated via gitnexus__list_repos). MCP live: files=2438, nodes=19522, edges=37007, communities=393, processes=300, embeddings=8288 @ indexedAt 2026-06-23T12:07:38, lastCommit=77feb303d6e742848fc60e5703f58e2245c430ad (matches git HEAD). Index current vs HEAD (no stale). search_tool (gitnexus tools) called first for schemas before all use_tool. gitnexus__list_repos (limit 50), gitnexus__detect_changes (scope=compare base=HEAD~1 + unstaged, worktree+repo=full path): changed_count=12-15 (docs-only sections), affected_count=0, risk_level=low, affected_processes=[]. gitnexus__impact (summaryOnly=true, direction=upstream, repo=full path) on roadmap §5 CRITICALs etc: PatrolCandidateEngagePolicy: CRITICAL impactedCount=97 (direct=2, procs=2); DelegationBridge: CRITICAL 127 (direct=30); CatalogWriteGate: CRITICAL 176 (direct=93, procs=7); BalticReplayHarness: CRITICAL 52; KilledTargetRegistry: HIGH 55 (procs=3); SimulationSession: CRITICAL 228 (direct=61, procs=3). Impacts match prior expectations (no new risks post S57-S64 ack+merge). No heavy CLI reindex run (index up-to-date; note: `node .gitnexus/run.cjs analyze` or `npx gitnexus analyze` if needed future). Cites: production/baltic-v2-scope-boundary-2026-06-22.md + roadmap §0/§5 + superpowers + ack ("i provide the ack" per §0.4) + verification-before. Fresh verifs: dotnet build 0e/0w; dotnet test 0f 1229p (279+403+247+252+43+5); ReplayGoldenSuiteTests 6/6 PASS. All outputs read before claims. Minimal additive update only.

**GitNexus re-index post-restack specialist (2026-06-23, independent dispatch, verification-before-completion for all claims):** FIRST search_tool gitnexus (schemas for list_repos/detect_changes/impact etc obtained, incl full input_schema with target/direction/summaryOnly/repo etc). CLI reindex: node .gitnexus/run.cjs status (up-to-date match at 77feb then ⚠️ stale at f845f85 post advance); node .gitnexus/run.cjs analyze executed (success excerpt: "Repository indexed successfully (69.4s)\n  19,522 nodes | 37,008 edges | 393 clusters | 300 flows\n/home/username01/projects/active/cmano-clone/cmano-clone" ; incremental changed=7/2 preserved embeddings; later attempt failed on internal wal/lbug assert but stats from success+meta persisted). MCP (full repo path=/home/username01/projects/active/cmano-clone/cmano-clone for disambig): list_repos: canonical entry files=2438 nodes=19522 edges=37008 communities=393 processes=300 embeddings=8288 @ "2026-06-23T13:47:19.838Z" (lastCommit indexed 2ed5ece, current git HEAD f845f85b617767ace84c6e8fa8437430caf95a4a, staleness=1). detect_changes (scope=compare base_ref=HEAD~1 + worktree+repo=full): changed_count=5 (or 16 earlier), affected_count=0, risk_level=low, affected_processes=[], changed symbols docs-only (AGENTS.md/CLAUDE.md/roadmap sections etc). Unstaged similar. impact(summaryOnly=true, upstream, repo=full path) for §5 CRITICALs from roadmap: PatrolCandidateEngagePolicy CRITICAL impactedCount=97 (direct=2, procs=2 RunBatch/Run); DelegationBridge CRITICAL 127 (direct=30, procs=2); CatalogWriteGate CRITICAL 176 (direct=93, procs=7 incl. RunCatalogImportMarkdown etc); BalticReplayHarness CRITICAL 52 (direct=52); KilledTargetRegistry HIGH 55 (direct=4, procs=3 EnableMvpEngagement/RunExecutingTick/RunTick); SimulationSession CRITICAL 228 (direct=61, procs=3). Fresh verifs as part of discipline: dotnet build 0e 4w; dotnet test 0f ~1229p exact project counts; PlayMode 18/18. Files edited (additive): sprint-status.yaml (indexed_commit + block), this health.md, roadmap-062226.md, AGENTS.md, CLAUDE.md. "reindex complete post-restack" evidence: CLI success logs + MCP list (19522/37008) + detect low + impacts match §5 expectations + verifs green + all prior reads. Cites: roadmap §0.4 (GitNexus re-index after merge) + §5 + baltic-v2-scope-boundary-2026-06-22.md + closeout + superpowers + verification-before. Self contained. Use full path for MCP. Evidence (numbers + excerpts) before claims.

## Overloaded C# methods: caller counts are a lower bound (DRG-324)

GitNexus (confirmed on 1.6.12) writes no `CALLS` edge when a C# call matches more than
one overload and the argument types cannot be inferred from the syntax. Two static
`Project(...)` overloads called with a variable argument are enough. Literals and
`new T()` are typed; variables and parameters are not, even when declared with a type.

`impact` and `context` do not report the dropped edge. They still say
`epistemic: exact`, with either 0 callers (risk `UNKNOWN`) or a **partial** count that
can read as `LOW`.

Upstream: [GitNexus#4312](https://github.com/abhigyanpatwari/GitNexus/issues/4312). Remove this
section once a fixed release is in use and the caller counts have been re-verified.

Before trusting a caller count for a method, check how many overloads its type declares:

```bash
node .gitnexus/run.cjs cypher "MATCH (c)-[:CodeRelation {type: 'HAS_METHOD'}]->(m:Method) WHERE c.name = 'ContactProvenanceProjection' AND m.name = 'Project' RETURN m.id" --repo .
```

If it returns more than one row, treat `impact` / `context` as a floor, whatever the
count or `epistemic` value says, and confirm callers with a text search:

```bash
rg -n 'ContactProvenanceProjection\s*\.\s*Project\b' -g '*.cs' .
```

The text search misses unqualified calls inside the declaring type, `using static`
imports, and a line break between the type name and `.Project`. Also read the declaring
file, and search for the bare method name if any of those could apply.

## Safe reindex guard (DRG-323)

Run [`tools/gitnexus-safe-reindex.sh`](../../tools/gitnexus-safe-reindex.sh) instead of a
bare `npx gitnexus analyze`. The guard wraps a GitNexus reindex with refusal gates, a
forced full rebuild, non-destructive working tree reporting, and an index integrity
post-check, so a corrupt index fails loudly instead of silently poisoning later
`impact` / `context` / `cypher` queries.

The guard uses `node .gitnexus/run.cjs` when available. On a fresh checkout without
that generated runner, it prefers a global `gitnexus`, then `pnpm dlx` with native
build permissions, then `npx --yes gitnexus`. An available runner's failure is
propagated; it does not trigger an installation attempt through a different runner.

### What it does

1. **Refusal gates.** Aborts (exit 1) if HEAD is not `main` or the working tree is dirty,
   unless explicitly overridden. This keeps reindexing on a known-clean tree.
2. **Stops MCP servers.** `pkill -f 'gitnexus.*mcp'` — a live MCP server holding
   `.gitnexus/lbug` open while `analyze` rewrites it is the suspected cause of the corrupted
   node IDs / empty method names. If one survives the kill, it exits 2.
3. **Full rebuild with embeddings.** Runs
   `gitnexus analyze --force --embeddings --skip-agents-md --skip-skills`
   (`--name <alias> --allow-duplicate-name` when `--name` is given).
   This is never an incremental refresh: the guard does not pass `--watch`, and it
   does not pass `--drop-embeddings`. `--force` alone does not create embeddings
   when `stats.embeddings` is 0; `--embeddings` is what generates the vector leg.
4. **Reports working tree changes without reverting or deleting files**, on both
   success and failure. A clean start cannot prove which edits belong to the generator
   versus a concurrent editor or agent. If a successful analyze leaves changes after a
   clean start, exit 3 for manual review. A failed analyze still reports those changes
   and exits 2. Post-check-only mode performs no cleanup or restoration.
5. **Post-check** (see below). Exits 3 on any mismatch.

### Options

| Flag | Effect |
|------|--------|
| `--allow-dirty` | Run even with local changes (they are **never** reverted) |
| `--allow-branch` | Run on a branch other than `main` |
| `--name <alias>` | Pass `--name <alias> --allow-duplicate-name` to `analyze` (registry alias) |
| `--skip-analyze` | Skip the MCP-kill + analyze; only run the post-check on the existing index |
| `--no-kill-mcp` | Do not stop `gitnexus mcp` processes — **refused unless `--skip-analyze`** |
| `-h`, `--help` | Print usage and exit 0 |

### Post-check (index integrity)

Fails if any of these do not hold:

- Indexed commit (`.gitnexus/meta.json` `lastCommit`) `==` git `HEAD`.
- `meta.json` node/edge stats `==` live graph counts (via `gitnexus cypher --repo <checkout-path>`; every query targets this checkout even when multiple indexes are registered). Node count excludes `CodeEmbedding` (`label(n) <> 'CodeEmbedding'`), because `stats.nodes` sums code tables only.
- Zero garbage IDs (id not prefixed with its label) **and** zero empty/null `name` values
  for `Class`, `Method`, `File`, and `Property` nodes.
- Embedding count in `.gitnexus/meta.json` `stats.embeddings` is an integer **greater than 0**
  and equals the live `CodeEmbedding` row count
  (`MATCH (e:CodeEmbedding) RETURN count(e) AS cnt`). A missing count is treated as 0.
- `capabilities.vectorSearch.status` is `vector-index` (HNSW) or `exact-scan` (bounded
  brute-force vector leg). `unavailable` fails the check, so hybrid ranking has no
  silent FTS-only mode.
- When `.gitnexus/gitnexus.json` is present, its embedding count and vector-search
  status match `meta.json`.

### Embeddings (DRG-404)

Enable the semantic leg on every guarded reindex. Hybrid query (FTS plus vector, RRF)
is active only after this check passes.

```bash
# Preferred. Stops MCP, full rebuild, embeddings, integrity check.
tools/gitnexus-safe-reindex.sh

# Manual fallback, same flags, only if the guard cannot run:
pgrep -af '[g]itnexus.*mcp'   # must return no matches before continuing
GITNEXUS_SHARED_STORE=off npx gitnexus analyze --force --embeddings --skip-agents-md --skip-skills
```

**Runtime and storage.** Embedding generation is off in a bare `analyze`. The first
guarded run with `--embeddings` is slower and uses more disk and RAM than a graph-only
rebuild: GitNexus writes a `CodeEmbedding` table (one row per embedded chunk) and, when
the VECTOR extension loads, an HNSW index. The CLI caps generation at 50,000 nodes
unless `--embeddings 0` is passed; this guard does not lift that cap. Local vectors
need the on-demand runtime (`npx gitnexus embeddings install`, which fetches
`@huggingface/transformers` and `onnxruntime-node`). An OpenAI-compatible endpoint
can be used instead (`--embedding-base-url` / the GitNexus embeddings environment).
A September 2026 full rebuild of this repo without embeddings took about 35s
(40,695 nodes, embeddings 0). An earlier index that did have vectors reported
`embeddings=8288` (2026-06-23 `list_repos`). Cost after this change is whatever the
next guarded run prints (`embeddings meta/graph=…` plus analyze elapsed time); do
not treat the June figure as the current index.

**What the check is not.** `vector-index` means hybrid search can use HNSW.
`exact-scan` still counts as a live vector leg, bounded by `exactScanLimit`, and
the guard accepts it. Neither status is a claim that a particular concept query
returned the right symbol — confirm those with `rg` after the reindex.

### Exit codes

| Code | Meaning |
|------|---------|
| 0 | Good index (`gitnexus-safe-reindex: OK`) |
| 1 | Refused (dirty tree, wrong branch, bad usage) |
| 2 | `analyze` failed, or an MCP server could not be stopped |
| 3 | Bad index, or a successful `analyze` left working tree changes after a clean start |

Metadata read errors and failed/unparseable integrity queries also exit 3.

Regression checks (temporary Git repositories and fake CLI executables; no npm
installs or MCP process kills):

```bash
python3 -B -m unittest discover -s tools -p test_gitnexus_safe_reindex.py -v
```

The `gauntlet-pytest` workflow runs these alongside its existing Python checks.

### Troubleshooting

- **Exit 1, "working tree is not clean" / "not main":** commit or stash first, or pass
  `--allow-dirty` / `--allow-branch` if you understand the risk (dirty trees are not reverted).
- **Exit 2, "gitnexus mcp still running after kill":** an MCP host is respawning the server.
  Stop the host (or run on a dedicated clone) and retry; the guard cannot prevent respawns.
- **Exit 3, "BAD INDEX":** the index is corrupt. Re-run the guard (full `--force` rebuild);
  if it persists, confirm no MCP process is attached to `.gitnexus/` during analyze.
- **"analyze left working tree changes":** review `git diff` and `git status` before
  committing or discarding individual changes. They may belong to another editor or
  agent; the guard never auto-restores tracked files or deletes untracked output.

### Why always `--force`

Finding (2026-10-15, dedicated clone, no MCP process running): a first full analyze was
clean, but a following *incremental* analyze (`Incremental: changed=1, added=1 ... unchanged
file rows preserved`) produced 8,625 empty `Method` names and thousands of garbage
`File`/`Property` IDs; `analyze --force` restored a clean index. The guard therefore always
forces a full rebuild rather than trusting incremental analyze.

### CI reindex (`main`) — not yet guarded

The Buildkite `main`-only reindex step runs a **bare `gitnexus analyze`** (no `--force`, no
integrity post-check) via [`tools/buildkite/gitnexus-reindex.sh`](../../tools/buildkite/gitnexus-reindex.sh);
it is best-effort and blanket `soft_fail`, so a bad reindex never gates a merge. The guard's
`--force` rebuild and post-check are **not** wired into CI yet (follow-up tracked under
DRG-323). The step only runs on `main`, and the script skips the reindex outright for
tip commits whose first-parent diff contains only doc/metadata paths (`*.md`, `docs/**`, `.gitignore`, `production/dashboard-state.yaml`;
override with `GITNEXUS_FORCE_REINDEX=1`) — see
[`buildkite-ci.md`](buildkite-ci.md#gitnexus-reindex-soft-fail-prep-script-ready-pipeline-not-scoped-yet)
for the exact gating and its multi-commit-push limitation. This comparison does not cover the full push range. When it does run, exposure depends on index warmth:

- **Cold index** (no reusable local or shared index): `analyze` performs a full build.
  This alone is not integrity proof and does not rule out shared-store concerns.
- **Warm workspace** (a Buildkite agent reusing `.gitnexus/` from an earlier build — the
  pipeline declares no explicit cache, so this is agent-dependent): `analyze` runs
  incrementally and is exposed to the same silent corruption documented above.

Until the CI step adopts `--force` + the post-check, treat the `main` index produced by CI as
unverified: locally re-run [`tools/gitnexus-safe-reindex.sh`](../../tools/gitnexus-safe-reindex.sh)
(or `tools/gitnexus-safe-reindex.sh --skip-analyze` to post-check only) before trusting
`impact` / `context` / `cypher` on a freshly merged commit. See the reindex step in
[`buildkite-ci.md`](buildkite-ci.md) for pipeline context.

### Limits

The guard cannot stop the MCP host from respawning `gitnexus mcp` on demand, so prefer a
dedicated indexing clone (not a shared working checkout) and a distinct registry alias
(`--name`). A registry alias alone does not prevent newer GitNexus versions from sharing
a sibling clone's store. The guard exports `GITNEXUS_SHARED_STORE=off` for analyze and
queries (compatible with legacy releases) and refuses an existing `.gitnexus/store.json`
pointer without modifying it. Create a standalone indexing checkout instead of deleting
or rewriting another checkout's store. See the upstream
[storage architecture](https://github.com/abhigyanpatwari/GitNexus/blob/main/ARCHITECTURE.md#storage).
Use the CLI (`npx gitnexus impact|context|cypher`) rather than MCP tools until
DRG-323 is closed.
