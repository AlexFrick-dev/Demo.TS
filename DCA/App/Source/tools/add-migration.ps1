# Добавляет скрипт миграции — то же, что Add-Migration пакета Promatis.Migration,
# но без Visual Studio (Add-Migration работает только в консоли диспетчера пакетов).
# Сравнивает NH-маппинги собранного DataInit с последним снимком модели (.cdbm)
# и кладёт <версия>_<Name>.cs и .cdbm в DataInit/Migrations.
# Без изменений модели — пустой скрипт: туда пишут ручной SQL (Execute.Sql).
#
# Перед запуском — собрать решение. После — добавить файлы в csproj DataInit:
#   <Compile Include="Migrations\<версия>_<Name>.cs" />
#   <EmbeddedResource Include="Migrations\<версия>_<Name>.cdbm">
#     <DependentUpon><версия>_<Name>.cs</DependentUpon>
#   </EmbeddedResource>
# Накатить — запустить DataInit.exe из bin\Debug (в конце ждёт клавишу).
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [string]$Source = (Split-Path $PSScriptRoot -Parent)
)

$package = Join-Path $Source '.packages\Promatis.Migration.2.1.11'
$work = Join-Path $package 'tmp'
$output = Join-Path $Source 'DataInit\bin\Debug'
$exe = 'Promatis.Demo.MES.TS.DCA.DataInit.exe'

if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item $work -ItemType Directory | Out-Null
Copy-Item (Join-Path $output '*') $work -Recurse

$setup = New-Object System.AppDomainSetup -Property @{
    ShadowCopyFiles = 'true'
    ApplicationBase = $package
    PrivateBinPath = 'tmp;tools;lib\net461'
    ConfigurationFile = (Join-Path $work ($exe + '.config'))
}
$domain = [AppDomain]::CreateDomain('Migrations', $null, $setup)
try {
    $runnerDll = Join-Path $package 'lib\net461\Promatis.Migration.Runner.dll'
    $executor = $domain.CreateInstanceFromAndUnwrap($runnerDll, 'Promatis.Migration.Runner.CommandExecutor', $false, 0, $null,
        @([string](Join-Path $work $exe), [string]$work), $null, $null)
    [void][System.Reflection.Assembly]::LoadFrom($runnerDll)

    $result = $executor.AddMigrationScript($Name)
    $result | Format-List * | Out-String -Width 300 | Write-Output

    if ($result.ScriptFileName) {
        $target = Join-Path $Source 'DataInit\Migrations'
        Copy-Item (Join-Path $work $result.ScriptFileName) $target
        Copy-Item (Join-Path $work $result.ModelFileName) $target
        Write-Output "Добавлено: $($result.ScriptFileName), $($result.ModelFileName)"
    }
}
finally {
    [AppDomain]::Unload($domain)
}
