#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
docker compose up --build --detach --wait
docker compose ps
printf 'LendCore is ready at http://localhost:4200\n'
