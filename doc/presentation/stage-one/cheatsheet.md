# Шпаргалка докладчика

Личная, команде не показывать.

## До начала (за 15 минут)

1. Остановить модули TS и DCA, если запущены.
2. Переключить базы на пустой набор demo:

   ```powershell
   cd C:\Users\akfri\Project\ATISSA\Demo.MES.TS
   .\switch-data.ps1 -Set demo -Reset
   ```

3. Поднять контейнеры:

   ```powershell
   .\start.ps1
   ```

4. Накатить миграции TS, затем DCA (каждый DataInit в конце ждёт клавишу):

   ```powershell
   .\datainit.ps1
   ```
5. Запустить `Launcher.exe` модулей TS и DCA. <!-- TODO: путь к Launcher.exe -->
6. Открыть вкладки браузера:
   - UI TS — http://localhost:61778/Demo/TS/ui/
   - UI DCA — http://localhost:61777/Demo/DCA/ui/
   - Grafana — http://localhost:3001
   - RabbitMQ — http://localhost:15672 (ts / ts)
7. VS Code: открыть `doc/presentation/00-index.md`, включить Preview (`Ctrl+Shift+V`), шрифт крупнее (`Ctrl+=`).
8. Терминал PowerShell в VS Code, папка стенда.

## Доклад

1. Показать страницу плана — `00-index.md`.
2. [Постановка задачи](01-task.md).
3. [Временные ряды](02-timeseries.md). Подробности на вопросы — [База TS](../infrastructure/tsdb.md).
4. [Структура](03-structure.md) — схема `structure.svg`.
5. [База TS](04-tsdb.md).
6. [Связь с DCA](05-dca-link.md).
7. [Telegraf](06-telegraf.md). Подробности на вопросы — [Telegraf](../infrastructure/telegraf.md).
8. [Grafana](07-grafana.md). Подробности на вопросы — [Grafana](../infrastructure/grafana.md).

## Живой показ

1. UI TS: завести сервер `opc.tcp://simulator:4841`.
2. UI TS: завести сигнал — адрес тега, период, мнемокод.
3. Показать сгенерированный файл входов Telegraf:

   ```powershell
   code deploy\telegraf\conf.d\inputs.generated.conf
   ```

4. Grafana: сигнал виден в навигации, ряд рисуется.
5. UI DCA: создать технологический параметр. RabbitMQ — сообщение прошло.
6. UI TS: связать измерение с сигналом.
7. Вернуть рабочие данные — стенд на 10 000 сигналов:
   - остановить модули TS и DCA;
   - переключить базы:

     ```powershell
     .\switch-data.ps1 -Set main
     ```

   - запустить `Launcher.exe` модулей TS и DCA — TS перепишет входы Telegraf из своей базы;
   - показать конфигурацию на 10 000 сигналов:

     ```powershell
     code deploy\telegraf\conf.d\inputs.generated.conf
     ```

   - Grafana: переключиться на дашборд, показать ряды.

## Финал

1. Вопросы.
