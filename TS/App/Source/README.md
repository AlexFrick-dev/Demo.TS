# TS — исходный код

Модуль TS стенда: справочник сигналов OPC UA, конфигурация Telegraf, ряды в TimescaleDB. .NET Framework 4.6.2, пакеты платформы `Promatis.*` 2.3.81 без MES, NHibernate 5.3, Npgsql 4.1.12.

Модель — [сущности TS](../../../doc/domain/ts/README.md).

## Проекты

**`Promatis.Demo.MES.TS.TS.Domain`**
- `OpcServer` — сервер OPC UA: наименование, endpoint;
- `Signal` — сигнал: мнемокод, сервер, NodeId, период; `Code` — ключ ряда, выдаётся при создании; `Template` — шаблон, которым заведён, пусто — вручную;
- `Measurement` — измерение DCA: `UId` метода расчёта, коды и наименования, агрегат, ссылка на сигнал;
- `SignalTemplate` — шаблон сигналов: путь BrowseName с масками и захватами, маски мнемокода и описания, фильтр типов и исключения; `SignalSettings` — настройки создаваемых сигналов (период фиксированный или из `MinimumSamplingInterval` узла); `OpcServerTemplate` — шаблон, применённый к серверу, с порядком;
- `SignalSet` — набор сигналов; `SignalSetPanel` — панель набора: вид, ширина и высота в сетке Grafana, порядок; `SignalSetItem` — сигнал набора: один раз в наборе, на одной панели или без неё.

**`Promatis.Demo.MES.TS.TS.Integration.Interface`** — контракт шины, общий с DCA (DCA ссылается на проект по относительному пути):
- `EventNames.Measurement` (`TS_Measurement`) — событие `MeasurementMsg`: создание, изменение, удаление метода расчёта;
- `CalculationMethod` — агрегат; числа как у `Promatis.MES.Domain.Interface.CalculationMethod`, без MES-пакетов.

**`Promatis.Demo.MES.TS.TS.Data.NH`** — маппинги `OpcServer`, `Signal`, `MnemoLevel`, `Measurement`, `SignalSet`, `SignalSetPanel`, `SignalSetItem`, `SignalTemplate` (настройки — столбцы той же таблицы), `OpcServerTemplate`.

**`Promatis.Demo.MES.TS.TS.OpcUa`** — клиент OPC UA на OPC Foundation .NET Standard 1.4.371 (последняя ветка с net462):
- `OpcUaClient` — короткая сессия по запросу: `CheckConnectionAsync` читает `Server.ServerStatus`, `ReadValueAsync` — значение узла, `BrowseAsync` — дети узла (объекты и переменные, NodeId в форме `nsu=`); `FindAsync` — спуск от Objects по фильтрам уровней в одной сессии, отвергнутые ветки не обходятся;
- сертификат клиента создаётся при первом подключении в `%LocalAppData%\Promatis\Demo.MES.TS\pki`, сертификаты серверов принимаются без проверки.

**`Promatis.Demo.MES.TS.TS.Controllers`** — WebApi:

| Контроллер | Что делает |
| ---------- | ---------- |
| `OpcServer` | CRUD серверов OPC UA; `CheckConnection` — подключиться по адресу из формы, таймаут 5 с; `Browse` — дети узла сервера для выбора адреса сигнала; хост подменяется по `OpcUa.HostAliases` (`simulator=localhost`) |
| `Signal` | CRUD сигналов; проверяет мнемокод, NodeId, период; `CheckTag` — прочитать значение узла по серверу и адресу из формы |
| `Telegraf` | `GetConfig` — текст файла входов, `WriteConfig` — перезаписать файл |
| `Measurement` | `GetList` — измерения; `Save` — задать сигнал по мнемокоду или снять связь. Создания и удаления нет — это делает шина |
| `SignalTemplate` | `GetList`, `Save` (со списком серверов), `Remove` — сигналы шаблона становятся ручными; `GetOrder`, `Reorder` — порядок шаблонов сервера; `Preview` — план шаблона из формы на сервере, ничего не пишет; `Scan` — обход шаблонов сервера, `apply=true` — записать; `Adopt` — привязать ручные сигналы |
| `SignalSet` | `GetList` — наборы: ключи сигналов и панели с раскладкой; `Save` — набор целиком: панели пересоздаются, сигналы правятся на месте; `Remove` — набор с сигналами и панелями |

Сохранение и удаление сервера или сигнала перезаписывает файл входов Telegraf.

Обход шаблонов (`SignalTemplateScan`) — по таймеру (`SignalTemplates.ScanMinutes` в `app.config`, на стенде 1 мин, без ключа — 5 мин, 0 — выключен), после сохранения шаблона и из UI. Новый узел заводит первый по порядку шаблон сервера; сигнал шаблона получает мнемокод, описание и период по шаблону, а если шаблон его больше не ловит — отвязывается и становится ручным. Ручные сигналы и сигналы других шаблонов не трогаются, узел с занятым мнемокодом пропускается. Маска описания размечена по уровням мнемокода через `/`: последний сегмент — описание сигнала, остальные — описания уровней; уровень получает описание при заведении или если его описание всё ещё сегмент (не переименован вручную). Ручная правка сигнала шаблона отвязывает его. После изменений перезаписываются файл входов Telegraf и дашборды наборов. Сохранение и удаление набора или сигнала перезаписывает дашборды наборов (`SignalSetDashboards`) в `Grafana.SetsDir` и просит Grafana перечитать provisioning — см. [Grafana](../../../doc/infrastructure/grafana.md#дашборды-наборов-сигналов).

**`Promatis.Demo.MES.TS.TS.Configuration`**
- `ModuleConfiguration : BaseModuleConfiguration` (`Promatis.Configuration`) — без MES-пакетов: их маппинги попали бы в базу TS;
- при старте пишет файл входов Telegraf и дашборды наборов сигналов; пути — `Telegraf.InputsFile` и `Grafana.SetsDir` в `app.config`;
- подписка `MeasurementEventHandler` на `TS_Measurement`: upsert по `UId`, удаление; ссылка на сигнал при изменении сохраняется, у метода `None` снимается.

**`Promatis.Demo.MES.TS.TS.DataInit`**
- `Initial` — таблицы по маппингам;
- `SignalValue` — гипертаблица `signalvalue`, уникальные индексы сигнала, права `ts_collector` и `ts_viewer`;
- `Measurement` — таблица измерений, уникальная тройка кодов;
- `MeasurementAccess` — чтение измерений для `ts_viewer` (Grafana);
- `SignalSet` — наборы, панели и сигналы панелей; внешние ключи с каскадным удалением, чтение для `ts_viewer`;
- `SignalSetPool` — сигнал принадлежит набору, панель необязательна; сигнал в наборе уникален;
- `SignalTemplate` — шаблоны, привязки к серверам (каскад, шаблон на сервере один раз), ссылка сигнала на шаблон (удаление шаблона обнуляет).

## База

`config/orm.config` в Configuration и DataInit: база `ts` на `localhost:5434`, пользователь `ts`. Контейнер — [deploy](../../../deploy/README.md#база-ts--ts-db).

Новая миграция — `tools/add-migration.ps1 -Name <Имя>` после сборки решения.

## UI

SPA — `TS/UI` (React, Vite): серверы OPC UA, сигналы с деревом по мнемокоду, шаблоны сигналов — форма с превью на сервере и путём из примера, порядок шаблонов сервера и ручной обход, измерения DCA с выбором сигнала и группировкой по подразделению (дерево с вложенными), операции или параметру; у группы — счётчик «с сигналом / всего» и ссылка на дашборд «Измерения» Grafana; наборы сигналов — редактор панелей с превью раскладки. Дашборды Grafana открываются в окне поверх UI. Сборка: `npm ci`, `npm run build` в `TS/UI`; цель `CopySpa` проекта Configuration кладёт `dist` в `wwwroot` модуля, путь — `/ui`.

## Запуск

`Promatis.ModuleLauncher.exe <папка> /host:http://localhost:61778/Demo/TS /name:TS /rabbitHost:amqp://ts:ts@localhost:5672/`. Шина — [RabbitMQ стенда](../../../deploy/README.md#rabbitmq). UI — http://localhost:61778/Demo/TS/ui/.
