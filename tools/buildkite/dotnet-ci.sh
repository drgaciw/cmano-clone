#!/usr/bin/env bash
# Mirrors .github/workflows/dotnet-reusable.yml and tools/verify-ci-local.ps1
# Current solution test floor and standing invariants are governed by AGENTS.md §Hard Invariants (baseline floor >=1638 / 0 failures).
# ReplayGolden 6/6; PlayModeSmoke >=20/20; hash 17144800277401907079 preserved
# PowerShell parity: pwsh -File tools/verify-ci-local.ps1
# verification-before: RUN+READ pattern logged; cite boundary on every gate run
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$repo_root"

floor_file="$repo_root/production/test-floor.json"
if [[ -f "$floor_file" ]]; then
  floor_min="$(sed -n 's/.*"solutionMinPass"[[:space:]]*:[[:space:]]*\([0-9][0-9]*\).*/\1/p' "$floor_file" | head -n 1)"
  echo "=== test floor solutionMinPass=${floor_min:-missing} source=$floor_file ==="
fi

# Re-apply bootstrap PATH so test hosts that spawn `dotnet`/`node` subprocesses inherit the SDK.
# shellcheck source=agent-bootstrap-dotnet.sh
source "$repo_root/tools/buildkite/agent-bootstrap-dotnet.sh"

echo "=== Buildkite .NET CI (Release) [S67 preflight gates aligned] ==="
echo "=== verification-before RUN+READ (release-train-scope-boundary-2026-06-24.md S67 §7 + S66 closeout) ==="
echo "=== CI toolchain: dotnet=$(command -v dotnet 2>/dev/null || echo missing) node=$(command -v node 2>/dev/null || echo missing) arch=$(uname -m) ==="
if command -v dotnet >/dev/null 2>&1; then
  echo "=== dotnet --version: $(dotnet --version 2>/dev/null || echo broken) ==="
fi
if command -v node >/dev/null 2>&1; then
  echo "=== node version: $(node --version 2>/dev/null || echo broken) ==="
fi

dotnet restore ProjectAegis.sln

# Catalog policy gate: no tracked *.db3 + CmoMarkdown import tests (bash parity with scripts/verify-catalog-import.ps1)
echo "=== verify-catalog-import ==="
tracked_db3="$(git ls-files '*.db3')"
if [[ -n "$tracked_db3" ]]; then
  echo "FAIL: tracked *.db3 files (CMO game DB policy violation):"
  echo "$tracked_db3" | sed 's/^/  /'
  exit 1
fi
echo "OK: no *.db3 in git ls-files"
echo "Running CmoMarkdown Import tests..."
dotnet test \
  src/ProjectAegis.Data.Tests/ProjectAegis.Data.Tests.csproj \
  -v minimal \
  --filter 'FullyQualifiedName~CmoMarkdown'

dotnet build ProjectAegis.sln -c Release --no-restore
# READ build 0e/0w expected

# Stage the netstandard2.1 Unity plugin DLLs before tests.
# UnityPluginEpicATypesTests (added in 30a274d) asserts these exist, but
# unity/ProjectAegis/Assets/Plugins/**/*.dll is gitignored (.gitignore:33) — only the
# .meta files are tracked. A clean CI checkout therefore has no DLLs and the test fails
# with "Missing plugin DLL — run tools/copy-delegation-assemblies.ps1", while the same
# test passes on any developer machine that has run the copy locally. Wiring the copy
# into the gate removes that local-vs-CI divergence.
bash "$repo_root/tools/copy-delegation-assemblies.sh"

set +e
# Keep wall-clock UI budgets from competing with other test assemblies for CPU.
# All projects and assertions still run; only project scheduling is serialized.
dotnet test ProjectAegis.sln -c Release --no-build -v minimal -m:1
test_exit=$?
set -e
if [[ $test_exit -ne 0 ]]; then
  echo "ERROR: dotnet test failed with exit $test_exit"
  exit "$test_exit"
fi

# replay 6/6
dotnet test \
  src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj \
  -c Release --no-build -v minimal \
  --filter 'FullyQualifiedName~ReplayGoldenSuiteTests'

# C2 18/18
dotnet test \
  src/ProjectAegis.Delegation.UnityAdapter.Tests/ProjectAegis.Delegation.UnityAdapter.Tests.csproj \
  -c Release --no-build -v minimal \
  --filter 'FullyQualifiedName~PlayModeSmokeHarnessTests'

# Fail-closed hash + DelegationBridge / protected-hub guards (ADR-037).
echo "=== verification-before hash + bridge (ADR-037 fail-closed) ==="
if ! grep -R --include='*.txt' -F -q '17144800277401907079' tests/regression; then
  echo "FAIL: pinned Baltic hash 17144800277401907079 missing from tests/regression"
  exit 1
fi
if ! command -v python3 >/dev/null 2>&1; then
  echo "FAIL: python3 is required for ADR-037 mechanical safety checks"
  exit 1
fi
python3 -B "$repo_root/.github/scripts/mechanical_safety_check.py" hash --repo "$repo_root"
# Approval-dependent hub checks run only on PRs. Push-to-main must not false-fail
# after an owner merges a signed-off protected-file change.
if [[ "${GITHUB_EVENT_NAME:-}" == "pull_request" || ( -n "${BUILDKITE_PULL_REQUEST:-}" && "${BUILDKITE_PULL_REQUEST:-}" != "false" ) ]]; then
  python3 -B "$repo_root/.github/scripts/mechanical_safety_check.py" all --repo "$repo_root"
fi
echo "CITE: ADR-037 / release-train-scope-boundary-2026-06-24.md (hash immutable, ZERO DelegationBridge, full gates)"
echo "=== verification-before END (S67 §7 gates + GitNexus pre required before PR) ==="

echo "=== PASS ==="
