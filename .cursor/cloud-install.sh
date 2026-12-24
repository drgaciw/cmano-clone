#!/usr/bin/env bash
# Idempotent Cloud Agent setup: ensure an SDK that satisfies global.json
# (respecting rollForward), then restore.
set -euo pipefail

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:${PATH:-}"

if ! dotnet --version >/dev/null 2>&1; then
  curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --jsonfile global.json --install-dir "$DOTNET_ROOT"
  export PATH="$DOTNET_ROOT:${PATH:-}"
fi

dotnet --version
dotnet restore ProjectAegis.sln
