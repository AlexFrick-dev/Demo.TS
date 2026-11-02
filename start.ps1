# Поднимает контейнеры стенда: базы TS и DCA, симулятор OPC UA, Telegraf, RabbitMQ, Grafana.
# -Build — пересобрать образ симулятора после правки его кода.
# Модуль TS запускается отдельно, через лаунчер.
param(
    [switch]$Build
)

$compose = Join-Path $PSScriptRoot "deploy\compose.yaml"

if ($Build) {
    docker compose -f $compose up -d --build --wait
} else {
    docker compose -f $compose up -d --wait
}

Write-Host ""
Write-Host "UI модуля TS и DCA(после запуска лаунчера): http://localhost:61778/Demo/TS/ui/" "http://localhost:61777/Demo/DCA/ui/"
Write-Host "Grafana:                               http://localhost:3001"
Write-Host "Симулятор OPC UA:                      opc.tcp://localhost:4841"
Write-Host "RabbitMQ (/rabbitHost модулей):        amqp://ts:ts@localhost:5672/"
Write-Host "Консоль RabbitMQ:                      http://localhost:15672 (ts / ts)"
