param([string]$DotNet = 'dotnet')
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
if (-not (Test-Path -LiteralPath (Join-Path $workspace 'Dependencies\ScriptHookVDotNet3.dll'))) {
    throw 'Adicione Dependencies/ScriptHookVDotNet3.dll da distribuicao Enhanced instalada no jogo.'
}
$env:DOTNET_CLI_HOME = Join-Path $workspace '.dotnet-cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
& $DotNet build (Join-Path $workspace 'src\LumenSante\LumenSante.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw "Build falhou: $LASTEXITCODE" }
Write-Output (Join-Path $workspace 'src\LumenSante\bin\Release\net48\LumenSante.dll')
