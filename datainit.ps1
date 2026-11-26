# Накатывает миграции баз стенда: DataInit.exe модуля TS, затем DCA.
# Запускать после start.ps1 — базы должны быть подняты — на новой базе или после новой миграции.
# Перед запуском — собрать решения TS и DCA (Debug): exe берётся из DataInit\bin\Debug.
# Каждый DataInit в конце ждёт клавишу.

$ErrorActionPreference = "Stop"

$exes = @(
    @{ Name = "TS";  Path = Join-Path $PSScriptRoot "TS\App\Source\DataInit\bin\Debug\Promatis.Demo.MES.TS.TS.DataInit.exe" },
    @{ Name = "DCA"; Path = Join-Path $PSScriptRoot "DCA\App\Source\DataInit\bin\Debug\Promatis.Demo.MES.TS.DCA.DataInit.exe" }
)

foreach ($e in $exes) {
    if (-not (Test-Path $e.Path)) {
        throw "Не найден DataInit модуля $($e.Name): $($e.Path). Собери решение модуля."
    }
}

foreach ($e in $exes) {
    Write-Host ""
    Write-Host "=== DataInit модуля $($e.Name) ==="
    Push-Location (Split-Path $e.Path)
    try {
        & $e.Path
        if ($LASTEXITCODE -ne 0) {
            throw "DataInit модуля $($e.Name) завершился с кодом $LASTEXITCODE"
        }
    } finally {
        Pop-Location
    }
}

Write-Host ""
Write-Host "Миграции TS и DCA накатаны. Дальше — Launcher.exe модулей TS и DCA."
