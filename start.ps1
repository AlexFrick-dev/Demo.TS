# Поднимает контейнеры стенда: базы TS и DCA, модуль TS.Net, симуляторы OPC UA, Telegraf, RabbitMQ, Grafana.
# -Build — пересобрать образы после правки кода.
# Модуль DCA запускается отдельно, через лаунчер. На Linux — start.sh.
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
Write-Host "UI модуля TS:                          http://localhost:5080"
Write-Host "UI модуля DCA (после запуска лаунчера): http://localhost:61777/Demo/DCA/ui/"
Write-Host "Grafana:                               http://localhost:3001"
Write-Host "Симулятор OPC UA:                      opc.tcp://localhost:4841"
Write-Host "RabbitMQ (/rabbitHost модулей):        amqp://ts:ts@localhost:5672/"
Write-Host "Консоль RabbitMQ:                      http://localhost:15672 (ts / ts)"
