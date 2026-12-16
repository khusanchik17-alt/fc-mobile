#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if ! command -v dotnet >/dev/null 2>&1; then
  if [ -x "$HOME/dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
  else
    echo "dotnet SDK not found. Install .NET 8 SDK first." >&2
    exit 1
  fi
fi

echo "Running Unity semantic compilation check..."
dotnet build "$ROOT/Tools/UnityCompilationCheck/UnityCompilationCheck.csproj" -t:Rebuild -v:minimal
echo "Unity semantic compilation check passed."
