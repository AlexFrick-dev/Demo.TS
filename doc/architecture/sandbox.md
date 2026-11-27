# Песочница OPC UA

Небольшой сервер OPC UA для обкатки шаблонов сигналов модуля TS. Значения генерирует сам; дерево разной формы и меняется на лету.

- Проект — `src/Demo.MES.TS.Sandbox`, контейнер `ts-stand-sandbox`, порт 4842.
- Endpoint в справочнике серверов TS — `opc.tcp://sandbox:4842`; модуль подключается через `localhost` (`OpcUa.HostAliases`).
- Пространство имён — `urn:atissa:demo:ts:sandbox`, NodeId — путь через точку: `Sandbox.Line1.Furnace.Zone1.Burner1.Temp`.

## Дерево

```
Objects/Sandbox
├── Line1                       глубокая иерархия
│   ├── Furnace
│   │   ├── DoorOpen            Boolean 500 мс
│   │   └── Zone1..Zone3
│   │       ├── Temp, Pressure  Double 1 с
│   │       ├── Temp_Diag       Int32 10 с — для исключений
│   │       └── Burner1..N      Temp (1 с), GasFlow (500 мс), Flame (Boolean 500 мс)
│   ├── Mill/Stand01..Stand04   Speed (100 мс), Current, Force (500 мс), Running (Boolean 1 с)
│   └── Status                  Mode (Int32 10 с), Alarm (Boolean 1 с),
│                               Ambient (период 0 — не сообщён), Humidity (2000 мс — нестандартный)
└── Line2                       плоская иерархия: номер в имени экземпляра
    └── Mill_Stand01, Mill_Stand02   Speed, Current (Double), Profile (String — не число)
```

**Горелки меняются.** Раз в `SANDBOX_GROW_SECONDS` (по умолчанию 60, 0 — выключено) в зоне с наименьшим числом горелок появляется новая, до 4 в зоне. Когда все зоны полны, горелки по одной пропадают до 2, и цикл повторяется. Так проверяются заведение новых сигналов и отвязка пропавших.

## Шаблоны для проверки

| Что проверить | Путь | Маска мнемокода |
| --- | --- | --- |
| Захваты, рост и пропажа узлов, описания уровней | `Sandbox/Line{line}/Furnace/Zone{zone}/Burner{burner}/{sig:Flame}` | `Furnace.Line{line}.Zone{zone}.Burner{burner}.{sig}`, описание `Печь / Линия {line} / Зона {zone} / Горелка {burner} / Факел` |
| Исключения | `Sandbox/Line1/Furnace/Zone{zone}/{sig}`, исключить `*_Diag` | `SBX.FURNACE.Z{zone}.{sig}` |
| Захват внутри имени уровня | `Sandbox/Line2/Mill_Stand{stand}/{sig}` | `SBX.L2.STAND{stand}.{sig}` |
| Фильтр захвата | `Sandbox/Line1/Mill/Stand{stand}/{sig:Speed|Current}` | `SBX.MILL.S{stand}.{sig}` |
| Пересечение шаблонов и порядок | `Sandbox/*/*/*/{sig}` вместе с шаблонами выше | — |
| Период из узла | `Sandbox/Line1/Status/{sig}` | — (Ambient — запасной период, Humidity — 10 с) |
| Фильтр типов | `Sandbox/Line2/*/{sig}` | — (Profile не попадёт) |
