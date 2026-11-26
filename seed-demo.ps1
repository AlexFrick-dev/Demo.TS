# Заводит небольшой набор справочников DCA для демонстрации — через API модуля DCA.
# Запускать после datainit.ps1 при запущенном модуле DCA: методы расчёта сразу уходят в TS по шине.
# Повторный запуск безопасен: запись с тем же мнемокодом (или та же связь) не создаётся заново.
param(
    [string]$DcaUrl = "http://localhost:61777/Demo/DCA"
)

$ErrorActionPreference = "Stop"
$empty = "00000000-0000-0000-0000-000000000000"

function Get-List($controller) {
    @(Invoke-RestMethod "$DcaUrl/$controller/GetList")
}

function Save($controller, $dto) {
    $dto.UId = $empty
    $body = [System.Text.Encoding]::UTF8.GetBytes(($dto | ConvertTo-Json))
    $r = Invoke-RestMethod "$DcaUrl/$controller/Save" -Method Post -ContentType "application/json; charset=utf-8" -Body $body
    if (-not $r.IsSuccess) {
        throw "$controller/Save: $($r.Message) $($r.ValidationErrors | ConvertTo-Json -Compress)"
    }
    $r.UId
}

# Справочник с мнемокодом: найти по мнемокоду или создать. Возвращает UId.
function Ensure-Ref($controller, $dto) {
    $found = Get-List $controller | Where-Object { $_.MnemoCode -eq $dto.MnemoCode } | Select-Object -First 1
    if ($found) { Write-Host "  есть      $controller $($dto.MnemoCode)"; return $found.UId }
    $uid = Save $controller $dto
    Write-Host "  создан    $controller $($dto.MnemoCode)"
    $uid
}

# Связь: найти по набору полей или создать.
function Ensure-Link($controller, $dto, [string[]]$keys, $label) {
    $found = Get-List $controller | Where-Object { $x = $_; -not ($keys | Where-Object { $x.$_ -ne $dto.$_ }) } | Select-Object -First 1
    if ($found) { Write-Host "  есть      $controller $label"; return $found.UId }
    $uid = Save $controller $dto
    Write-Host "  создана   $controller $label"
    $uid
}

try {
    Invoke-RestMethod "$DcaUrl/UnitType/GetList" | Out-Null
} catch {
    throw "Модуль DCA не отвечает на $DcaUrl — запусти его лаунчером. $_"
}

Write-Host "Типы подразделений"
$tShop = Ensure-Ref "UnitType" @{ MnemoCode = "SHOP";   Name = "Цех";         UnitKind = "Department" }
$tAgg  = Ensure-Ref "UnitType" @{ MnemoCode = "AGGR";   Name = "Агрегат";     UnitKind = "Production" }

Write-Host "Подразделения"
$uShop    = Ensure-Ref "Unit" @{ MnemoCode = "RM";      Name = "Прокатный цех";        UnitTypeUId = $tShop; ParentUId = $null }
$uFurnace = Ensure-Ref "Unit" @{ MnemoCode = "RM.WBF";  Name = "Печь с шагающими балками"; UnitTypeUId = $tAgg; ParentUId = $uShop }
$uMill    = Ensure-Ref "Unit" @{ MnemoCode = "RM.MILL"; Name = "Прокатный стан";       UnitTypeUId = $tAgg;  ParentUId = $uShop }

Write-Host "Единицы измерения"
$mC   = Ensure-Ref "UnitMeasure" @{ Code = 280; MnemoCode = "CEL"; Name = "Градус Цельсия";   ShortName = "°C";  Precision = 0 }
$mMps = Ensure-Ref "UnitMeasure" @{ Code = 328; MnemoCode = "MPS"; Name = "Метр в секунду";   ShortName = "м/с"; Precision = 2 }
$mKn  = Ensure-Ref "UnitMeasure" @{ Code = 290; MnemoCode = "KN";  Name = "Килоньютон";       ShortName = "кН";  Precision = 0 }

Write-Host "Технологические параметры"
$pTemp  = Ensure-Ref "TechnologicalParameter" @{ MnemoCode = "TEMP";  Name = "Температура металла"; UnitMeasureUId = $mC }
$pSpeed = Ensure-Ref "TechnologicalParameter" @{ MnemoCode = "SPEED"; Name = "Скорость прокатки";   UnitMeasureUId = $mMps }
$pForce = Ensure-Ref "TechnologicalParameter" @{ MnemoCode = "FORCE"; Name = "Усилие прокатки";     UnitMeasureUId = $mKn }

Write-Host "Технологические операции"
$oHeat = Ensure-Ref "TechnologicalOperation" @{ MnemoCode = "HEAT"; Name = "Нагрев" }
$oRoll = Ensure-Ref "TechnologicalOperation" @{ MnemoCode = "ROLL"; Name = "Прокатка" }

Write-Host "Параметры операций"
$opKeys = "TechnologicalOperationUId", "TechnologicalParameterUId"
Ensure-Link "TechnologicalOperationParameter" @{ TechnologicalOperationUId = $oHeat; TechnologicalParameterUId = $pTemp }  $opKeys "HEAT/TEMP"  | Out-Null
Ensure-Link "TechnologicalOperationParameter" @{ TechnologicalOperationUId = $oRoll; TechnologicalParameterUId = $pTemp }  $opKeys "ROLL/TEMP"  | Out-Null
Ensure-Link "TechnologicalOperationParameter" @{ TechnologicalOperationUId = $oRoll; TechnologicalParameterUId = $pSpeed } $opKeys "ROLL/SPEED" | Out-Null
Ensure-Link "TechnologicalOperationParameter" @{ TechnologicalOperationUId = $oRoll; TechnologicalParameterUId = $pForce } $opKeys "ROLL/FORCE" | Out-Null

Write-Host "Операции на подразделениях"
$ouKeys = "UnitUId", "TechnologicalOperationUId"
Ensure-Link "TechnologicalOperationUnit" @{ UnitUId = $uFurnace; TechnologicalOperationUId = $oHeat; Type = 0 } $ouKeys "RM.WBF/HEAT"  | Out-Null
Ensure-Link "TechnologicalOperationUnit" @{ UnitUId = $uMill;    TechnologicalOperationUId = $oRoll; Type = 0 } $ouKeys "RM.MILL/ROLL" | Out-Null

Write-Host "Методы расчёта (измерения)"
$cmKeys = "UnitUId", "TechnologicalOperationUId", "TechnologicalParameterUId"
Ensure-Link "TechnologicalParameterCalcMethod" @{ UnitUId = $uFurnace; TechnologicalOperationUId = $oHeat; TechnologicalParameterUId = $pTemp;  CalculationMethod = "Last" } $cmKeys "RM.WBF/HEAT/TEMP — Last"   | Out-Null
Ensure-Link "TechnologicalParameterCalcMethod" @{ UnitUId = $uMill;    TechnologicalOperationUId = $oRoll; TechnologicalParameterUId = $pTemp;  CalculationMethod = "Avg"  } $cmKeys "RM.MILL/ROLL/TEMP — Avg"   | Out-Null
Ensure-Link "TechnologicalParameterCalcMethod" @{ UnitUId = $uMill;    TechnologicalOperationUId = $oRoll; TechnologicalParameterUId = $pSpeed; CalculationMethod = "Avg"  } $cmKeys "RM.MILL/ROLL/SPEED — Avg"  | Out-Null
Ensure-Link "TechnologicalParameterCalcMethod" @{ UnitUId = $uMill;    TechnologicalOperationUId = $oRoll; TechnologicalParameterUId = $pForce; CalculationMethod = "Max"  } $cmKeys "RM.MILL/ROLL/FORCE — Max"  | Out-Null

Write-Host ""
Write-Host "Готово. Измерения ушли в TS — свяжи их с сигналами в UI TS: http://localhost:61778/Demo/TS/ui/"
