# Развёртывание стенда

Все контейнеры стенда — базы TS и DCA, модуль TS.Net, симуляторы, Telegraf, RabbitMQ, Grafana — поднимаются одним `compose.yaml`. Работает и на Windows (Docker Desktop), и на Linux. Схема стенда — [архитектура](../doc/architecture/README.md).

Контейнеры видят друг друга по именам сервисов (`ts-db`, `simulator`) в сети проекта. Модуль DCA (.NET Framework) работает на Windows-хосте и ходит через опубликованные порты (`localhost`); на Linux стенд поднимается без DCA.

## Стенд TS — `compose.yaml`

Контейнеры поднимаются одним compose-проектом `ts-stand`:

```powershell
docker compose -f deploy/compose.yaml up -d --build
```

Остановить — `docker compose -f deploy/compose.yaml down`; данные баз остаются в томах `ts-stand-ts-db` и `ts-stand-dca-db`.

| Сервис | Контейнер | Порт на хосте | Что внутри |
| ------ | --------- | ------------- | ---------- |
| `ts-db` | `ts-stand-ts-db` | 5434 | TimescaleDB на PostgreSQL 17, база и схема `ts` |
| `dca-db` | `ts-stand-dca-db` | 5433 | PostgreSQL 17.11, база и схема `dca` |
| `ts-api` | `ts-stand-api` | 5080 | модуль TS.Net: API, UI, справочники, файл входов Telegraf, дашборды наборов; образ из `TS.Net/Ts.Api/Dockerfile` |
| `simulator` | `ts-stand-simulator` | 4841 | симулятор OPC UA, образ из `src/Demo.MES.TS.Simulator/Dockerfile` |
| `sandbox` | `ts-stand-sandbox` | 4842 | песочница OPC UA для шаблонов сигналов, образ из `src/Demo.MES.TS.Sandbox/Dockerfile`; endpoint `opc.tcp://sandbox:4842` |
| `telegraf` | `ts-stand-telegraf` | — | Telegraf 1.40.2, пишет ряды в `ts.signalvalue` |
| `rabbitmq` | `ts-stand-rabbitmq` | 5672, 15672 | RabbitMQ 4.1 с консолью управления, шина модулей DCA и TS |
| `grafana` | `ts-stand-grafana` | 3001 | Grafana 13.0.2, дашборд «Ряды сигналов» |

Адрес Grafana для браузера — `GRAFANA_PUBLIC_URL`. По умолчанию `:3001`: UI TS встраивает дашборды в iframe и берёт порт 3001 на том хосте, с которого открыт сам UI, — стенд работает и с localhost, и по адресу сервера. Полный адрес, например `http://grafana.local`, нужен, только если Grafana стоит за другим хостом или прокси. Переменные задаются в `deploy/.env`.

Пароли — переменные окружения `POSTGRES_PASSWORD`, `TS_PASSWORD`, `DCA_PASSWORD`, `TS_COLLECTOR_PASSWORD`, `TS_VIEWER_PASSWORD`; по умолчанию совпадают с именем роли (`postgres` — `postgres`).

### База TS — `ts-db/`

`init/01-ts.sh` — роли `ts` (владелец), `ts_collector` (Telegraf), `ts_viewer` (Grafana), база `ts`, схема `ts`, расширение `timescaledb`. Таблицы, гипертаблицу и права на них создают миграции TS.Net при старте `ts-api`.

Init выполняется только на пустом томе. Пересоздать базу с нуля:

```powershell
docker compose -f deploy/compose.yaml down; docker volume rm ts-stand-ts-db
docker compose -f deploy/compose.yaml up -d
```

Миграции накатит `ts-api` при старте.

### База DCA — `dca-db/`

- порт `5433`: 5432 оставлен другим стендам на этой машине;
- `init/01-dca.sh` — роль `dca` / `dca`, база `dca`, схема `dca`. Таблицы создаёт DataInit модуля DCA.

Init выполняется только на пустом томе. Пересоздать базу с нуля:

```powershell
docker compose -f deploy/compose.yaml rm -sf dca-db; docker volume rm ts-stand-dca-db
docker compose -f deploy/compose.yaml up -d dca-db
```

После пересоздания — накатить миграции: `DataInit.exe` модуля DCA.

### Симулятор OPC UA

Endpoint в сети стенда — `opc.tcp://simulator:4841`; так его и заводят в справочнике серверов TS. Сертификат сервера создаётся при первом старте контейнера.

### Telegraf — `telegraf/`

Папка монтируется целиком: `telegraf.conf` — статика, `conf.d/inputs.generated.conf` — входы, их пишет `ts-api`. Файл подменяется атомарно, поэтому монтируется папка, а не файл; Telegraf перечитывает его с `--watch-config poll`. Telegraf стартует после того, как `ts-api` записал файл (healthcheck `ts-api`). Недоступный сервер OPC UA агент не роняет: вход переподключается (`connect_fail_behavior = "retry"`).

### RabbitMQ

Шина модулей: `ts-api` ходит по адресу `amqp://ts:ts@rabbitmq:5672/`, лаунчер DCA запускается с `/rabbitHost:amqp://ts:ts@localhost:5672/`. Пользователь `ts` / `ts` — переменные `RABBITMQ_USER`, `RABBITMQ_PASSWORD`. Консоль — http://localhost:15672, тем же пользователем.

Обменники и очереди создают модули при подключении: `Promatis.Event.Exchange`, очередь событий модуля — `Promatis.Events.<имя модуля>`. Очереди событий durable, данные — в томе `ts-stand-rabbitmq`: события, отправленные без запущенного модуля, ждут его. Очередь модуля появляется при его первом запуске — до этого события для него не сохраняются.

### Grafana — `grafana/`

Источник — база TS под ролью `ts_viewer`. Дашборды: `dashboards/signals.json` — ряды по уровням мнемокода; `dashboards/measurements.json` — ряды сигналов, привязанных к измерениям DCA, с отбором по подразделению (вместе с вложенными), операции и параметру — переменные `unit`, `operation`, `parameter`, пусто — все. Просмотр без входа, правка — `admin` / `admin`; правки в UI не сохраняются. После правки `dashboards/*.json` — `docker restart ts-stand-grafana`: изменения файлов на томе из Windows Grafana сама не замечает. Порт 3001: 3000 оставлен другим стендам на этой машине.

## Порядок запуска

1. Контейнеры: Windows — `start.ps1` (`-Build` — пересобрать образы), Linux — `./start.sh` (`--build`). Остановка — `stop.ps1` / `./stop.sh` (`-Remove` / `--remove` — удалить контейнеры). TS.Net поднимается вместе с ними: UI — http://localhost:5080.
2. Только с DCA (Windows): `datainit.ps1` — `DataInit.exe` модуля DCA из `bin\Debug` — на новой базе или после новой миграции.
3. Только с DCA (Windows): модуль DCA с `/rabbitHost`. При старте DCA отправляет в TS все методы расчёта.
