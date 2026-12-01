#!/usr/bin/env bash
# Поднимает контейнеры стенда: базы TS и DCA, модуль TS.Net, симуляторы OPC UA, Telegraf, RabbitMQ, Grafana.
# --build — пересобрать образы после правки кода.
# Модуля DCA на Linux нет: он на .NET Framework и запускается на Windows через лаунчер.
set -euo pipefail

compose="$(dirname "$0")/deploy/compose.yaml"

if [[ "${1:-}" == "--build" ]]; then
    docker compose -f "$compose" up -d --build --wait
else
    docker compose -f "$compose" up -d --wait
fi

echo
echo "UI модуля TS:                   http://localhost:5080"
echo "Grafana:                        http://localhost:3001"
echo "Симулятор OPC UA:               opc.tcp://localhost:4841"
echo "Песочница OPC UA:               opc.tcp://localhost:4842"
echo "Консоль RabbitMQ:               http://localhost:15672 (ts / ts)"
