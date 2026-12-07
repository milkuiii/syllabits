#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
dotnet_dir="$root_dir/.dotnet"

if [[ ! -x "$dotnet_dir/dotnet" ]]; then
  curl --fail --silent --show-error --location \
    https://dot.net/v1/dotnet-install.sh --output "$root_dir/dotnet-install.sh"
  bash "$root_dir/dotnet-install.sh" --version 10.0.401 --install-dir "$dotnet_dir"
fi

export PATH="$dotnet_dir:$PATH"
cd "$root_dir"
ONNXRUNTIME_NODE_INSTALL_CUDA=skip npm ci
npm run css:build
dotnet publish Syllabits.csproj -c Release -o output
node scripts/apply-csp-hash.mjs
