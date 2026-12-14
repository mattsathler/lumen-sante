param([string]$Browser = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe')
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
$page = (Resolve-Path (Join-Path $workspace 'assets\phone\index.html')).Path
$assets = Join-Path $workspace 'assets\phone'
$profile = Join-Path $workspace '.dotnet-cli\phone-export-browser'
if (-not (Test-Path -LiteralPath $Browser)) { throw "Navegador não encontrado: $Browser" }
Add-Type -AssemblyName System.Drawing

$bitmap = [Drawing.Bitmap]::new(24, 34, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
$points = [Drawing.Point[]]@([Drawing.Point]::new(2, 1), [Drawing.Point]::new(2, 27), [Drawing.Point]::new(8, 21), [Drawing.Point]::new(13, 32), [Drawing.Point]::new(18, 29), [Drawing.Point]::new(13, 18), [Drawing.Point]::new(22, 18))
$graphics.FillPolygon([Drawing.Brushes]::Black, $points)
$inner = [Drawing.Point[]]@([Drawing.Point]::new(4, 4), [Drawing.Point]::new(4, 23), [Drawing.Point]::new(9, 18), [Drawing.Point]::new(14, 29), [Drawing.Point]::new(16, 28), [Drawing.Point]::new(11, 17), [Drawing.Point]::new(19, 17))
$graphics.FillPolygon([Drawing.Brushes]::White, $inner)
$bitmap.Save((Join-Path $assets 'cursor.png'), [Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose()
$bitmap.Dispose()

function Export-Mode([string]$Mode, [string]$FileName) {
    $output = Join-Path $assets $FileName
    $url = ([Uri]$page).AbsoluteUri + '?export=' + $Mode
    $arguments = @('--headless', '--disable-gpu', '--hide-scrollbars', '--no-first-run', '--default-background-color=00000000', '--force-device-scale-factor=1', '--window-size=360,700', '--virtual-time-budget=1000', "--user-data-dir=`"$profile`"", "--screenshot=`"$output`"", "`"$url`"")
    $process = Start-Process -FilePath $Browser -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $output)) {
        throw "Falha ao exportar a arte '$Mode' (código $($process.ExitCode))."
    }
}

function Export-WallpaperOverlay([string]$FileName) {
    $sourcePath = Join-Path $assets 'wallpaper.png'
    if (-not (Test-Path -LiteralPath $sourcePath)) { throw "Wallpaper do usuário não encontrado: $sourcePath" }
    $source = [Drawing.Bitmap]::new($sourcePath)
    $bitmap = [Drawing.Bitmap]::new(360, 700, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.DrawImage($source, [Drawing.Rectangle]::new(0, 0, 360, 700))
    $graphics.Dispose()
    $source.Dispose()

    $bitmap.Save((Join-Path $assets $FileName), [Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

Export-Mode 'home' 'home-apps.png'
Export-Mode 'dock' 'dock.png'
Export-Mode 'status' 'status-icons.png'
Export-WallpaperOverlay 'wallpaper-home-overlay.png'
Export-WallpaperOverlay 'wallpaper-app-overlay.png'
Write-Output "Camadas de interface exportadas em 360 x 700: $assets"
