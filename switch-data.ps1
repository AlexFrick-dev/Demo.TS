# Переключает базы TS и DCA между набором данных main (тома ts-stand-ts-db, ts-stand-dca-db)
# и пустым набором demo (тома с суффиксом -demo).
# -Reset — с -Set demo: удалить тома demo, база снова пустая. Тома main не удаляются никогда.
# Перед запуском — остановить модули TS и DCA.
# На новом томе роли, базы и схемы создают init-скрипты; после — DataInit.exe модулей TS и DCA.
# Входы Telegraf очищаются: модуль TS перепишет их из своей базы при старте.
param(
    [Parameter(Mandatory = $true)][ValidateSet('main', 'demo')][string]$Set,
    [switch]$Reset
)

$ErrorActionPreference = 'Stop'

$deploy = Join-Path $PSScriptRoot 'deploy'
$compose = Join-Path $deploy 'compose.yaml'
$envFile = Join-Path $deploy '.env'
$inputs = Join-Path $deploy 'telegraf\conf.d\inputs.generated.conf'

if ($Reset -and $Set -ne 'demo') { throw '-Reset допустим только с -Set demo' }

$suffix = if ($Set -eq 'demo') { '-demo' } else { '' }

docker compose -f $compose rm -sf ts-db dca-db telegraf grafana
if ($LASTEXITCODE -ne 0) { throw 'Не удалось остановить контейнеры' }

if ($Reset) {
    foreach ($volume in 'ts-stand-ts-db-demo', 'ts-stand-dca-db-demo') {
        docker volume inspect $volume *> $null
        if ($LASTEXITCODE -eq 0) { docker volume rm $volume }
    }
}

# compose читает .env из папки compose.yaml — start.ps1 и stop.ps1 видят выбранный набор
[IO.File]::WriteAllText($envFile, "STAND_DATA=$suffix`n")

$header = "# Входы агента сбора. Генерирует модуль TS из справочника сигналов.`n" +
          "# Очищено switch-data.ps1 ($Set): модуль TS перепишет файл при старте.`n"
[IO.File]::WriteAllText($inputs, $header)

docker compose -f $compose up -d --wait ts-db dca-db
if ($LASTEXITCODE -ne 0) { throw 'Базы не поднялись' }
docker compose -f $compose up -d
if ($LASTEXITCODE -ne 0) { throw 'Контейнеры не поднялись' }

Write-Host ""
Write-Host "Набор данных: $Set (тома ts-stand-ts-db$suffix, ts-stand-dca-db$suffix)"
Write-Host "Дальше: DataInit.exe модулей TS и DCA (на новом томе), затем модули TS и DCA."
