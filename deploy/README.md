# Развёртывание стенда

Все контейнеры стенда — базы TS и DCA, симулятор, Telegraf, RabbitMQ, Grafana — поднимаются одним `compose.yaml`. Схема стенда — [архитектура](../doc/architecture/README.md).

Контейнеры видят друг друга по именам сервисов (`ts-db`, `simulator`) в сети проекта. Модули ATISSA работают на хосте и ходят через опубликованные порты (`localhost`).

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
| `simulator` | `ts-stand-simulator` | 4841 | симулятор OPC UA, образ из `src/Demo.MES.TS.Simulator/Dockerfile` |
| `sandbox` | `ts-stand-sandbox` | 4842 | песочница OPC UA для шаблонов сигналов, образ из `src/Demo.MES.TS.Sandbox/Dockerfile`; endpoint `opc.tcp://sandbox:4842` |
| `telegraf` | `ts-stand-telegraf` | — | Telegraf 1.40.2, пишет ряды в `ts.signalvalue` |
| `rabbitmq` | `ts-stand-rabbitmq` | 5672, 15672 | RabbitMQ 4.1 с консолью управления, шина модулей DCA и TS |
| `grafana` | `ts-stand-grafana` | 3001 | Grafana 13.0.2, дашборд «Ряды сигналов» |

Пароли — переменные окружения `POSTGRES_PASSWORD`, `TS_PASSWORD`, `DCA_PASSWORD`, `TS_COLLECTOR_PASSWORD`, `TS_VIEWER_PASSWORD`; по умолчанию совпадают с именем роли (`postgres` — `postgres`).

### База TS — `ts-db/`

`init/01-ts.sh` — роли `ts` (владелец), `ts_collector` (Telegraf), `ts_viewer` (Grafana), база `ts`, схема `ts`, расширение `timescaledb`. Таблицы, гипертаблицу и права на них создаёт DataInit модуля TS.

Init выполняется только на пустом томе. Пересоздать базу с нуля:

```powershell
docker compose -f deploy/compose.yaml down; docker volume rm ts-stand-ts-db
docker compose -f deploy/compose.yaml up -d
```

После пересоздания — накатить миграции: `DataInit.exe` модуля TS.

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

Папка монтируется целиком: `telegraf.conf` — статика, `conf.d/inputs.generated.conf` — входы, их пишет модуль TS. Файл подменяется атомарно, поэтому монтируется папка, а не файл; Telegraf перечитывает его с `--watch-config poll`.

### RabbitMQ

Шина модулей: лаунчер DCA и TS запускается с `/rabbitHost:amqp://ts:ts@localhost:5672/`. Пользователь `ts` / `ts` — переменные `RABBITMQ_USER`, `RABBITMQ_PASSWORD`. Консоль — http://localhost:15672, тем же пользователем.

Обменники и очереди создают модули при подключении: `Promatis.Event.Exchange`, очередь событий модуля — `Promatis.Events.<имя модуля>`. Очереди событий durable, данные — в томе `ts-stand-rabbitmq`: события, отправленные без запущенного модуля, ждут его. Очередь модуля появляется при его первом запуске — до этого события для него не сохраняются.

### Grafana — `grafana/`

Источник — база TS под ролью `ts_viewer`. Дашборды: `dashboards/signals.json` — ряды по уровням мнемокода; `dashboards/measurements.json` — ряды сигналов, привязанных к измерениям DCA, с отбором по подразделению (вместе с вложенными), операции и параметру — переменные `unit`, `operation`, `parameter`, пусто — все. Просмотр без входа, правка — `admin` / `admin`; правки в UI не сохраняются. После правки `dashboards/*.json` — `docker restart ts-stand-grafana`: изменения файлов на томе из Windows Grafana сама не замечает. Порт 3001: 3000 оставлен другим стендам на этой машине.

## Порядок запуска

1. `start.ps1` в корне стенда (`-Build` — пересобрать симулятор); остановка — `stop.ps1` (`-Remove` — удалить контейнеры).
2. `datainit.ps1` в корне стенда — `DataInit.exe` модулей TS и DCA из `bin\Debug` — на новой базе или после новой миграции.
3. Модуль TS, затем DCA — оба с `/rabbitHost`. При старте DCA отправляет в TS все методы расчёта.

Telegraf стартует и без модуля TS — по последнему записанному файлу входов.
