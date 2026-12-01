#!/usr/bin/env bash
# Останавливает контейнеры стенда TS.
# --remove — удалить контейнеры; данные баз остаются в томах ts-stand-ts-db и ts-stand-dca-db.
set -euo pipefail

compose="$(dirname "$0")/deploy/compose.yaml"

if [[ "${1:-}" == "--remove" ]]; then
    docker compose -f "$compose" down
else
    docker compose -f "$compose" stop
fi
