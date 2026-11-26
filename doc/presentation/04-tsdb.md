# База TS

## Схема

```mermaid
erDiagram
    opcserver ||--o{ signal : "opcserver_id"
    signal |o--o{ measurement : "signal_id"
    signal ||..o{ signalvalue : "signal = code"

    opcserver {
        uuid id PK
        bigint code
        varchar name
        varchar mnemocode
        varchar endpoint "адрес сервера OPC UA"
    }
    signal {
        uuid id PK
        bigint code "ключ ряда в signalvalue"
        varchar name
        varchar mnemocode "участок.агрегат.узел.сигнал"
        uuid opcserver_id FK
        varchar address "адрес тега"
        int period "период, мс"
    }
    measurement {
        uuid id PK "UId измерения DCA"
        varchar unitcode "подразделение"
        varchar operationcode "операция"
        varchar parametercode "техпараметр"
        varchar unitmeasure
        int calculationmethod
        uuid signal_id FK "задаётся в UI TS"
    }
    signalvalue {
        timestamptz time
        bigint signal
        float8 value
        smallint quality
    }
```

Сплошная линия — внешний ключ, пунктир — логическая связь без FK. У справочников есть общие поля ATISSA (`shortname`, `datefrom`/`dateto`, `externalid`, `isimmutable`) и наименования к кодам измерения — на схеме опущены. Служебные таблицы платформы (`generator`, `objecttype`, `propertyset*`) — тоже.

## Таблица `signalvalue`

Гипертаблица точек всех рядов. Пишет Telegraf, читает Grafana.

| Колонка | Тип | Что хранит |
| ------- | --- | ---------- |
| `time` | `timestamptz` | время значения |
| `signal` | `bigint` | код сигнала = `signal.code` |
| `value` | `double precision` | значение |
| `quality` | `smallint` | качество OPC UA: 0 Good, 1 Uncertain, 2 Bad |

Чанк — 1 час, сжатие — через 2 часа. Создаётся миграцией DataInit, SQL-скриптом: NHibernate её не знает.

## TimescaleDB

Расширение PostgreSQL для временных рядов: гипертаблицы, сжатие, хранение, агрегаты.

## Почему не InfluxDB

- **Один PostgreSQL** — справочники и ряды в одной базе, ATISSA уже работает с PostgreSQL.
- **SQL** — ряды соединяются со справочниками `JOIN`, без второго языка запросов.
- **Миграции** — схема рядов в DataInit, как остальная база модуля.
- **Одна СУБД в эксплуатации** — бэкапы, права, мониторинг как у остальных баз.
