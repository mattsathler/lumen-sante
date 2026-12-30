param(
    [string]$DotNet = 'dotnet',
    [ValidateSet('Enhanced', 'Legacy')][string]$Edition = 'Enhanced',
    [string]$ApiReferencePath,
    [string]$OutputDir
)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($ApiReferencePath)) {
    $ApiReferencePath = Join-Path $workspace 'Dependencies\ScriptHookVDotNet3.dll'
}
if (-not (Test-Path -LiteralPath $ApiReferencePath -PathType Leaf)) {
    throw "Referência ScriptHookVDotNet3.dll não encontrada: $ApiReferencePath"
}
$apiVersion = [Reflection.AssemblyName]::GetAssemblyName((Resolve-Path -LiteralPath $ApiReferencePath).Path).Version
if ($apiVersion.Major -ne 3 -or $apiVersion.Minor -lt 9) {
    throw "API não qualificada: $apiVersion. Use ScriptHookVDotNet Enhanced API 3.9 ou superior na linha 3, distribuída com o ASI da mesma versão."
}
$env:DOTNET_CLI_HOME = Join-Path $workspace '.dotnet-cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:NUGET_PACKAGES = Join-Path $workspace '.nuget\packages'
$project = Join-Path $workspace 'src\LumenSante\LumenSante.csproj'
& $DotNet build $project -c Release "-p:ScriptHookVDotNetApiPath=$((Resolve-Path -LiteralPath $ApiReferencePath).Path)"
if ($LASTEXITCODE -ne 0) { throw "Build falhou: $LASTEXITCODE" }
$output = Join-Path $workspace 'src\LumenSante\bin\Release\net48'
$package = Join-Path $workspace "artifacts\$Edition"
$assetSource = Join-Path $output 'LumenSante\assets'
if (-not (Test-Path -LiteralPath (Join-Path $assetSource 'phone\cursor.png') -PathType Leaf)) {
    throw "Assets do pacote não foram produzidos pelo build: $assetSource"
}
New-Item -ItemType Directory -Path $package -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $output 'LumenSante.dll') -Destination $package -Force
$lemonUiAssembly = Join-Path $output 'LemonUI.SHVDN3.dll'
if (-not (Test-Path -LiteralPath $lemonUiAssembly -PathType Leaf)) {
    throw "Required runtime dependency was not produced: $lemonUiAssembly"
}
Copy-Item -LiteralPath $lemonUiAssembly -Destination $package -Force
Copy-Item -LiteralPath (Join-Path $workspace 'Dependencies\LemonUI.LICENSE.txt') -Destination $package -Force
Copy-Item -LiteralPath (Join-Path $workspace 'Assets\astra-os\PIXEL-ICONS.txt') -Destination $package -Force
$packageAssets = Join-Path $package 'LumenSante\assets'
New-Item -ItemType Directory -Path $packageAssets -Force | Out-Null
foreach ($folder in 'phone', 'lshp', 'material-icons', 'real-estate') {
    Copy-Item -LiteralPath (Join-Path $assetSource $folder) -Destination $packageAssets -Recurse -Force
}
# Incremental builds may still contain artwork from the previous HUD.
$legacyLogo = Join-Path $packageAssets 'logo.png'
if (Test-Path -LiteralPath $legacyLogo -PathType Leaf) { Remove-Item -LiteralPath $legacyLogo }
$phoneIcons = 'shopping_cart.png', 'directions_car.png', 'build.png', 'account_balance_wallet.png', 'LICENSE'
Get-ChildItem -LiteralPath (Join-Path $packageAssets 'material-icons') -File |
    Where-Object { $_.Name -notin $phoneIcons } |
    ForEach-Object { Remove-Item -LiteralPath $_.FullName }
# Retire only the two obsolete generated phone assets from incremental packages.
foreach ($obsolete in 'lsu_logo.png', 'lsu_logo_big.png') {
    $oldAsset = Join-Path $packageAssets "phone\$obsolete"
    if (Test-Path -LiteralPath $oldAsset -PathType Leaf) { Remove-Item -LiteralPath $oldAsset }
}
$pluginHash = (Get-FileHash -LiteralPath (Join-Path $package 'LumenSante.dll') -Algorithm SHA256).Hash
$manifest = @(
    "Edition=$Edition"
    "PluginAssemblyVersion=$((Get-Item -LiteralPath (Join-Path $package 'LumenSante.dll')).VersionInfo.FileVersion)"
    "ScriptHookVDotNetApiAssemblyVersion=$apiVersion"
    "ScriptHookVDotNetApiFile=$([IO.Path]::GetFileName($ApiReferencePath))"
    "ScriptHookVDotNetApiSha256=$((Get-FileHash -LiteralPath $ApiReferencePath -Algorithm SHA256).Hash)"
    "PluginSha256=$pluginHash"
    'LemonUIVersion=2.2.0'
    "LemonUIAssemblySha256=$((Get-FileHash -LiteralPath $lemonUiAssembly -Algorithm SHA256).Hash)"
    'ExternalApiIncluded=False'
    'RuntimeRequirement=SHVDNE 1.1.0.6+ (ASI 3.9.0.6+, API v3.9+, MinHook.x64.dll 1.3.4.0+); install all host files from the same archive.'
    'GameRuntimeNotValidated=True'
)
Set-Content -LiteralPath (Join-Path $package 'BUILD-MANIFEST.txt') -Value $manifest -Encoding UTF8
$install = @(
    "Lumen Sante package for GTA V $Edition (single-player)."
    'Copy LumenSante.dll, LemonUI.SHVDN3.dll, and the LumenSante/assets folder into the game scripts folder.'
    'LemonUI.SHVDN3.dll is required at runtime. Its MIT license is included as LemonUI.LICENSE.txt.'
    'ULSA requires assets/phone/ulsa_logo.png, ulsa_header.png and ulsa_campus.png. Back up the scripts/LumenSante/lsu folder with your profiles.'
    'Enroll on the phone. Find the ULSA backpack on the main map or minimap and walk to the door in Richman and press Context (E) on weekdays at 07:30-08:30 or 12:30-13:30.'
    'The afternoon class repeats the morning session. Attendance counts once per weekday.'
    'F7 displays player coordinates and heading. Copy the latest ULSA F7 line from LumenSante/startup.log.'
    'ULSA test only: with an active course and menus closed, Ctrl+Shift+F8 advances game time to the next reminder time (10 minutes before class or 30 before an exam), or to session start if the reminder time passed.'
    'Ctrl+Shift+F9 logs the entrance, clock and player position in LumenSante/startup.log. See characters.log for ULSA save errors.'
    'Preserve scripts/LumenSante data and logs. Back them up before copying between game installations.'
    'For a manual profile transfer, close the plugin/game and copy the data folder between installations; keep separate working copies afterward.'
    'Requires SHVDNE 1.1.0.6+ (ASI 3.9.0.6+, API v3.9+, MinHook.x64.dll 1.3.4.0+); ASI, API2, API3, INI, MinHook, and support files must come from one matching archive.'
    'Official SHVDNE project and installation notes: https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced'
    'This package does not contain ScriptHook, SHVDN/SHVDNE, or player data.'
    'Close the game before changing runtime files. Back up existing host files and follow the SHVDNE maintainer installation guide.'
    'Rollback: close the game, remove this plugin DLL/assets if newly added, and restore the exact host-file backup. Do not delete unrelated mods.'
    'The BUILD-MANIFEST records build inputs and hashes; it does not claim in-game validation.'
)
Set-Content -LiteralPath (Join-Path $package 'INSTALL.txt') -Value $install -Encoding UTF8
Write-Output (Join-Path $package 'LumenSante.dll')
if (-not [string]::IsNullOrWhiteSpace($OutputDir)) {
    if ([IO.Path]::IsPathRooted($OutputDir)) { throw 'OutputDir must be relative to the repository.' }
    $workspaceRoot = [IO.Path]::GetFullPath($workspace).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    $release = [IO.Path]::GetFullPath((Join-Path $workspace $OutputDir))
    if (-not $release.StartsWith($workspaceRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'OutputDir must stay inside the repository.'
    }
    New-Item -ItemType Directory -Path $release -Force | Out-Null
    Get-ChildItem -LiteralPath $package -Force | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $release -Recurse -Force
    }
    $archive = Join-Path $release 'LumenSante.zip'
    Compress-Archive -Path (Join-Path $package '*') -DestinationPath $archive -CompressionLevel Optimal -Force
    Write-Output (Join-Path $release 'LumenSante.dll')
    Write-Output $archive
}
