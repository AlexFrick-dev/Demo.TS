# DCA — исходный код

Модуль DCA стенда: справочники модели производства и измерения для TS. .NET Framework 4.6.2, пакеты `Promatis.MES.DCA.*` 2.0.328, NHibernate 5.3, Npgsql 4.1.12.

Модель — [сущности DCA](../../../doc/domain/dca/README.md).

## Проекты

**`Promatis.Demo.MES.TS.DCA.Domain`**
- `TechnologicalParameter` — пакетный параметр со ссылкой на `UnitMeasure`;
- фабрика параметра.

**`Promatis.Demo.MES.TS.DCA.Data.NH`**
- маппинг `TechnologicalParameter`. Остальные сущности маппятся пакетами.

**`Promatis.Demo.MES.TS.DCA.Controllers`** — WebApi, CRUD справочников и связей:

| Контроллер | Сущность |
| ---------- | -------- |
| `UnitMeasure` | единица измерения |
| `UnitType` | тип подразделения |
| `Unit` | подразделение |
| `TechnologicalOperation` | технологическая операция |
| `TechnologicalParameter` | технологический параметр |
| `TechnologicalOperationParameter` | связь ТО + ТП |
| `TechnologicalOperationUnit` | связь Unit + ТО |
| `TechnologicalParameterCalcMethod` | метод расчёта: Unit + ТО + ТП — измерение |

Метод расчёта создаётся, только если существуют обе связи: Unit + ТО и ТО + ТП. Удаление связи с методами расчёта — `RemoveWithCalcMethods` у контроллеров связей.

**`Promatis.Demo.MES.TS.DCA.Configuration`**
- `ModuleConfiguration : ModuleConfigurationBase` (`MES.DCA.Configuration`);
- триггер на `TechnologicalParameterCalcMethod`: после коммита публикует `TS_Measurement` — `MeasurementMsgConverter` собирает коды и наименования из ссылок;
- при старте публикует все методы расчёта — начальная загрузка TS.

Контракт шины — проект `Promatis.Demo.MES.TS.TS.Integration.Interface` решения TS.

**`Promatis.Demo.MES.TS.DCA.DataInit`**
- миграции FluentMigrator;
- DataSeed без своих данных: справочники ведутся через API.

## Зависимости

```
Configuration ──► Controllers ──► Domain
      │                              ▲
      └────────► Data.NH ────────────┘
DataInit ──► Domain
```

## База

`config/orm.config` в Configuration и DataInit: база `dca` на `localhost:5433`, пользователь `dca`. Контейнер базы — [deploy](../../../deploy/README.md#база-dca--dca-db).

Миграции пишут в схему `dca`. Роль, базу и схему создаёт init-скрипт контейнера, таблицы — DataInit.

Новая миграция — `tools/add-migration.ps1 -Name <Имя>` после сборки решения. Скрипту нужна доступная база.

## UI

SPA справочников — `DCA/UI` (React, Vite). Сборка: `npm ci`, `npm run build` в `DCA/UI`. При сборке решения цель `CopySpa` проекта Configuration кладёт `DCA/UI/dist` в `wwwroot` модуля, модуль раздаёт его по пути `/ui`.

Путь модуля для SPA задан в `DCA/UI/vite.config.ts`: `http://localhost:61777/Demo/DCA`. При другом `/host` лаунчера SPA пересобирается.

## Запуск

`Promatis.ModuleLauncher.exe <папка> /host:<url> /name:DCA /rabbitHost:amqp://ts:ts@localhost:5672/`. Шина — [RabbitMQ стенда](../../../deploy/README.md#rabbitmq).
