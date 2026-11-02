# Сущности DCA

Модель DCA на сущностях пакетов `Promatis.MES.Domain` / `Promatis.MES.DCA.Domain` 2.x и своих расширениях.

```mermaid
erDiagram
    UnitType ||--o{ Unit : "тип"
    Unit |o--o{ Unit : "Parent"

    Unit ||--o{ TechnologicalOperationUnit : ""
    TechnologicalOperation ||--o{ TechnologicalOperationUnit : ""

    TechnologicalOperation ||--o{ TechnologicalOperationParameter : ""
    TechnologicalParameter ||--o{ TechnologicalOperationParameter : ""

    UnitMeasure ||--o{ TechnologicalParameter : "ед. изм."

    Unit ||--o{ TechnologicalParameterCalcMethod : ""
    TechnologicalOperation ||--o{ TechnologicalParameterCalcMethod : ""
    TechnologicalParameter ||--o{ TechnologicalParameterCalcMethod : ""

    TraceableItemType ||--o{ TraceableItem : "тип"

    TechnologicalOperation ||--o{ Operation : ""
    Unit ||--o{ Operation : ""
    TraceableItem ||--o{ Operation : ""

    Operation ||--o{ OperationValue : ""
    TechnologicalParameter ||--o{ OperationValue : ""

    TechnologicalOperationUnit {
        enum Type "Period / Fact"
    }
    TechnologicalOperationParameter {
        bool IsChange
        string ChangeFieldName
    }
    TechnologicalParameter {
        ref UnitMeasure
    }
    TechnologicalParameterCalcMethod {
        ref Unit "измерение"
        ref TechnologicalOperation "измерение"
        ref TechnologicalParameter "измерение"
        enum CalculationMethod "None / Max / Min / Avg / First / Last"
    }
    Operation {
        datetime DateStart
        datetime DateFinish
    }
    OperationValue {
        string Value
        datetime DateValue
    }
```

## Группы сущностей

| Группа | Сущности | Назначение |
| ------ | -------- | ---------- |
| Структура производства | `UnitType`, `Unit` | цех, участки, склады; иерархия через `Parent` |
| Технология | `TechnologicalOperation`, `TechnologicalOperationParameter`, `TechnologicalOperationUnit` | какие параметры у операции; какие операции на каком подразделении |
| Параметры | `UnitMeasure`, `TechnologicalParameter`, `TechnologicalParameterCalcMethod` | что считаем по операции на подразделении и каким агрегатом |
| Факт | `TraceableItemType`, `TraceableItem`, `Operation`, `OperationValue` | заготовка, операция над ней, посчитанные значения |

## Порядок заведения связей

Справочники и связи заводятся по шагам, каждая связь — отдельная запись:

| # | Сущность | Состав | Смысл |
| - | -------- | ------ | ----- |
| 1 | `TechnologicalParameter` | справочник | величина |
| 2 | `TechnologicalOperation` | справочник | операция |
| 3 | `TechnologicalOperationParameter` | ТО + ТП | какие параметры есть у операции |
| 4 | `TechnologicalOperationUnit` | Unit + ТО + `Type` | какие операции выполняются на подразделении |
| 5 | `TechnologicalParameterCalcMethod` | Unit + ТО + ТП + `CalculationMethod` | как считать параметр операции на подразделении |

Метод расчёта — пересечение связей 3 и 4 на конкретном подразделении. При этом он ссылается не на записи связей, а напрямую на три справочника: `Unit`, `TechnologicalOperation`, `TechnologicalParameter`. Согласованность с записями 3 и 4 обеспечивает контроллер, а не схема базы.

## Измерение

Измерение — запись `TechnologicalParameterCalcMethod`: тройка «подразделение + ТО + параметр» и агрегат `CalculationMethod`. Все три ссылки — собственные ManyToOne записи.

- DCA отправляет в TS все записи метода расчёта. С записями с методом `None` TS сигнал связать не даёт.
- TS связывает каждую запись с сигналом из своего справочника. Сигналы и их опрос ведёт TS, DCA о них не знает.
- Значения измерений DCA у TS не запрашивает: измерения нужны, чтобы смотреть ряды сигналов в разрезе модели DCA — по подразделению, операции и параметру.

Отдельной сущности тега и привязки тега в DCA нет: их роль переходит к сигналу в TS — см. [модель TS](../ts/README.md).

## Передача измерений в TS

Справочники DCA в TS не дублируются. В TS одна плоская сущность «Измерение»: ключ, наименования для отображения и признаки расчёта. Модель производства TS не нужна — ему нужно знать только, какие измерения есть и как их показать.

### Сообщение

DCA публикует событие при создании, изменении и удалении `TechnologicalParameterCalcMethod`. Сообщение самодостаточное: конвертер на стороне DCA берёт запись метода расчёта и проходит по её ссылкам, поэтому в сообщение попадают готовые коды и наименования.

| Поле | Откуда в DCA | Зачем TS |
| ---- | ------------ | -------- |
| `UId` | `TechnologicalParameterCalcMethod.UId` | идентичность измерения |
| `ChangeType` | вид изменения | создать, обновить или удалить измерение |
| `UnitCode`, `UnitName` | `Unit.MnemoCode`, `Unit.Name` | ключ и отображение |
| `OperationCode`, `OperationName` | `TechnologicalOperation.MnemoCode`, `.Name` | ключ и отображение |
| `ParameterCode`, `ParameterName` | `TechnologicalParameter.MnemoCode`, `.Name` | ключ и отображение |
| `UnitMeasure` | `TechnologicalParameter.UnitMeasure` | подпись значения |
| `CalculationMethod` | `TechnologicalParameterCalcMethod.CalculationMethod` | агрегат — признак измерения; `None` — сигнал не нужен |

`CalculationMethod` — enum пакета `Promatis.MES.Domain`, в JSON шины уходит числом.

Идентичность измерения — `UId` записи метода расчёта. Тройка мнемокодов «подразделение + ТО + параметр» — атрибуты для отображения и имени ряда: TS проверяет её уникальность, но не ищет по ней.

Ссылки записи метода расчёта в DCA можно изменить. По `UId` TS находит то же измерение и обновляет коды и наименования. Привязка к сигналу OPC UA при этом сохраняется: за смысл правки отвечает тот, кто правит.

### Порядок создания справочников

1. В DCA заводят справочники и связи — шаги 1–4 [порядка заведения связей](#порядок-заведения-связей). В шину ничего не уходит — TS о них не знает.
2. В DCA создают `TechnologicalParameterCalcMethod` — шаг 5.
3. Триггер DCA публикует сообщение с кодами и наименованиями из ссылок.
4. TS создаёт измерение по готовым данным — ссылки ему разрешать не нужно.

Порядок создания справочников для TS не важен: событие возникает только при сохранении метода расчёта, а к этому моменту все его ссылки в DCA уже существуют.

### Обработка в TS

Описана в [модели TS](../ts/README.md#приём-измерений-от-dca).

### Начальная загрузка

Триггер ловит только изменения. Чтобы TS получил уже существующие записи, DCA при старте публикует все методы расчёта, а TS обрабатывает их идемпотентным upsert.

### Упрощения

- Переименование `Unit`, ТО или параметра отдельным событием не передаётся. Наименования в TS обновятся при следующем изменении записи метода расчёта или при перезапуске DCA.
- Удаление `Unit`, ТО или параметра доходит до TS через удаление зависимых методов расчёта.
