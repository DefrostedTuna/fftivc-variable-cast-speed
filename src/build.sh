#!/bin/bash

# Resolve the directory this script lives in (`src/`).
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# The mod root is one level up from `src/`.
MOD_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

# Use an ephemeral Docker container to build the core files.
# This ensures a consistent build environment and does not
# require dependencies to be installed on a local machine.
docker run --rm \
  -v "$MOD_ROOT:/work" \
  -w /work/src \
  mcr.microsoft.com/dotnet/sdk:9.0 \
  dotnet build -c Release
