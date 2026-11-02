# TS — исходный код

Модуль TS стенда: справочник сигналов OPC UA, конфигурация Telegraf, ряды в TimescaleDB. .NET Framework 4.6.2, пакеты платформы `Promatis.*` 2.3.81 без MES, NHibernate 5.3, Npgsql 4.1.12.

Модель — [сущности TS](../../../doc/domain/ts/README.md).

## Проекты

**`Promatis.Demo.MES.TS.TS.Domain`**
- `OpcServer` — сервер OPC UA: наименование, endpoint;
- `Signal` — сигнал: мнемокод, сервер, NodeId, период; `Code` — ключ ряда, выдаётся при создании;
- `Measurement` — измерение DCA: `UId` метода расчёта, коды и наименования, агрегат, ссылка на сигнал.

**`Promatis.Demo.MES.TS.TS.Integration.Interface`** — контракт шины, общий с DCA (DCA ссылается на проект по относительному пути):
- `EventNames.Measurement` (`TS_Measurement`) — событие `MeasurementMsg`: создание, изменение, удаление метода расчёта;
- `CalculationMethod` — агрегат; числа как у `Promatis.MES.Domain.Interface.CalculationMethod`, без MES-пакетов.

**`Promatis.Demo.MES.TS.TS.Data.NH`** — маппинги `OpcServer`, `Signal`, `MnemoLevel`, `Measurement`.

**`Promatis.Demo.MES.TS.TS.OpcUa`** — клиент OPC UA на OPC Foundation .NET Standard 1.4.371 (последняя ветка с net462):
- `OpcUaClient` — короткая сессия по запросу: `CheckConnectionAsync` читает `Server.ServerStatus`, `ReadValueAsync` — значение узла, `BrowseAsync` — дети узла (объекты и переменные, NodeId в форме `nsu=`);
- сертификат клиента создаётся при первом подключении в `%LocalAppData%\Promatis\Demo.MES.TS\pki`, сертификаты серверов принимаются без проверки.

**`Promatis.Demo.MES.TS.TS.Controllers`** — WebApi:

| Контроллер | Что делает |
| ---------- | ---------- |
| `OpcServer` | CRUD серверов OPC UA; `CheckConnection` — подключиться по адресу из формы, таймаут 5 с; `Browse` — дети узла сервера для выбора адреса сигнала; хост подменяется по `OpcUa.HostAliases` (`simulator=localhost`) |
| `Signal` | CRUD сигналов; проверяет мнемокод, NodeId, период; `CheckTag` — прочитать значение узла по серверу и адресу из формы |
| `Telegraf` | `GetConfig` — текст файла входов, `WriteConfig` — перезаписать файл |
| `Measurement` | `GetList` — измерения; `Save` — задать сигнал по мнемокоду или снять связь. Создания и удаления нет — это делает шина |

Сохранение и удаление сервера или сигнала перезаписывает файл входов Telegraf.

**`Promatis.Demo.MES.TS.TS.Configuration`**
- `ModuleConfiguration : BaseModuleConfiguration` (`Promatis.Configuration`) — без MES-пакетов: их маппинги попали бы в базу TS;
- при старте пишет файл входов Telegraf; путь — `Telegraf.InputsFile` в `app.config`;
- подписка `MeasurementEventHandler` на `TS_Measurement`: upsert по `UId`, удаление; ссылка на сигнал при изменении сохраняется, у метода `None` снимается.

**`Promatis.Demo.MES.TS.TS.DataInit`**
- `Initial` — таблицы по маппингам;
- `SignalValue` — гипертаблица `signalvalue`, уникальные индексы сигнала, права `ts_collector` и `ts_viewer`;
- `Measurement` — таблица измерений, уникальная тройка кодов;
- `MeasurementAccess` — чтение измерений для `ts_viewer` (Grafana).

## База

`config/orm.config` в Configuration и DataInit: база `ts` на `localhost:5434`, пользователь `ts`. Контейнер — [deploy](../../../deploy/README.md#база-ts--ts-db).

Новая миграция — `tools/add-migration.ps1 -Name <Имя>` после сборки решения.

## UI

SPA — `TS/UI` (React, Vite): серверы OPC UA, сигналы с деревом по мнемокоду, измерения DCA с выбором сигнала и группировкой по подразделению (дерево с вложенными), операции или параметру; у группы — счётчик «с сигналом / всего» и ссылка на дашборд «Измерения» Grafana. Сборка: `npm ci`, `npm run build` в `TS/UI`; цель `CopySpa` проекта Configuration кладёт `dist` в `wwwroot` модуля, путь — `/ui`.

## Запуск

`Promatis.ModuleLauncher.exe <папка> /host:http://localhost:61778/Demo/TS /name:TS /rabbitHost:amqp://ts:ts@localhost:5672/`. Шина — [RabbitMQ стенда](../../../deploy/README.md#rabbitmq). UI — http://localhost:61778/Demo/TS/ui/.
