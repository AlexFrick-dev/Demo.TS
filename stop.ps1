# Останавливает контейнеры стенда TS.
# -Remove — удалить контейнеры; данные баз остаются в томах ts-stand-ts-db и ts-stand-dca-db.
param(
    [switch]$Remove
)

$compose = Join-Path $PSScriptRoot "deploy\compose.yaml"

if ($Remove) {
    docker compose -f $compose down
} else {
    docker compose -f $compose stop
}
