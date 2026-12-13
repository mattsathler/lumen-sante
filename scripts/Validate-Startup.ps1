param([string]$DotNet = 'dotnet')
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
$env:DOTNET_CLI_HOME = Join-Path $workspace '.dotnet-cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
& $DotNet build (Join-Path $workspace 'tests\LumenSante.StartupChecks\LumenSante.StartupChecks.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw "Build das verificacoes falhou: $LASTEXITCODE" }
& (Join-Path $workspace 'tests\LumenSante.StartupChecks\bin\Release\net48\LumenSante.StartupChecks.exe')
if ($LASTEXITCODE -ne 0) { throw "Validacao de startup falhou: $LASTEXITCODE" }
