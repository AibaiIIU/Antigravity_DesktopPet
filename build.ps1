param(
    [switch]$Launch,
    [switch]$SkipTask
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$AppDir = Join-Path $Root "app"
$AssetsDir = Join-Path $Root "assets"
$IcoPath = Join-Path $AssetsDir "antigravity.ico"
$ExePath = Join-Path $AppDir "AntigravityPet.exe"
$CsPath = Join-Path $AppDir "AntigravityPet.cs"

New-Item -ItemType Directory -Path $AssetsDir -Force | Out-Null

Write-Host "[1/4] Checking existing AntigravityPet processes..." -ForegroundColor Cyan
if ($Launch) {
    try {
        Invoke-RestMethod -Uri "http://127.0.0.1:47821/control" -Method Post -Body '{"action":"quit"}' -ContentType "application/json" -TimeoutSec 1 | Out-Null
        Start-Sleep -Milliseconds 350
    } catch {}
    Get-Process -Name "AibaiIIUPet" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}
Get-Process -Name "AntigravityPet" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

# Generate Antigravity 4-color levitating arch .ico (64x64 32-bit PNG-in-ICO)
Write-Host "[2/4] Generating Antigravity levitating arch icon (antigravity.ico)..." -ForegroundColor Cyan
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap(64, 64, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::Transparent)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

$bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 14
$bgPath.AddArc(3, 3, $r * 2, $r * 2, 180, 90)
$bgPath.AddArc(61 - $r * 2, 3, $r * 2, $r * 2, 270, 90)
$bgPath.AddArc(61 - $r * 2, 61 - $r * 2, $r * 2, $r * 2, 0, 90)
$bgPath.AddArc(3, 61 - $r * 2, $r * 2, $r * 2, 90, 90)
$bgPath.CloseFigure()

$bBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(250, 20, 25, 35))
$pRim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(190, 56, 189, 248), 2.0)
$g.FillPath($bBg, $bgPath)
$g.DrawPath($pRim, $bgPath)

$archPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$archPath.AddBezier(13, 50, 20, 42, 24, 15, 32, 15)
$archPath.AddBezier(32, 15, 40, 15, 44, 42, 51, 50)
$archPath.AddBezier(51, 50, 43, 52, 39, 34, 32, 34)
$archPath.AddBezier(32, 34, 25, 34, 21, 52, 13, 50)
$archPath.CloseFigure()

$g.SetClip($archPath)
$bGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(14, 14)),
    (New-Object System.Drawing.Point(52, 52)),
    [System.Drawing.Color]::FromArgb(255, 52, 168, 83),
    [System.Drawing.Color]::FromArgb(255, 66, 133, 244)
)
$bGrad.WrapMode = [System.Drawing.Drawing2D.WrapMode]::TileFlipXY
$cb = New-Object System.Drawing.Drawing2D.ColorBlend
$cb.Positions = [float[]]@(0.0, 0.24, 0.44, 0.72, 1.0)
$cb.Colors = [System.Drawing.Color[]]@(
    [System.Drawing.Color]::FromArgb(255, 52, 168, 83),
    [System.Drawing.Color]::FromArgb(255, 251, 188, 5),
    [System.Drawing.Color]::FromArgb(255, 234, 67, 53),
    [System.Drawing.Color]::FromArgb(255, 66, 133, 244),
    [System.Drawing.Color]::FromArgb(255, 56, 189, 248)
)
$bGrad.InterpolationColors = $cb
$g.FillPath($bGrad, $archPath)
$g.ResetClip()

$bGlow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(75, 56, 189, 248))
$g.FillEllipse($bGlow, 22, 45, 20, 6)

foreach ($obj in @($bBg, $pRim, $bGlow, $bGrad, $archPath, $bgPath, $g)) {
    $obj.Dispose()
}

$msPng = New-Object System.IO.MemoryStream
$bmp.Save($msPng, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $msPng.ToArray()
$msPng.Dispose()
$bmp.Dispose()

$fs = New-Object System.IO.FileStream($IcoPath, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]1)
$bw.Write([byte]64)
$bw.Write([byte]64)
$bw.Write([byte]0)
$bw.Write([byte]0)
$bw.Write([uint16]1)
$bw.Write([uint16]32)
$bw.Write([uint32]$pngBytes.Length)
$bw.Write([uint32]22)
$bw.Write($pngBytes)
$bw.Close()
$fs.Close()

Write-Host "[3/4] Compiling AntigravityPet.exe via .NET Framework csc.exe..." -ForegroundColor Cyan
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
if (-not (Test-Path "$fw\csc.exe")) {
    throw ".NET Framework csc.exe not found at: $fw\csc.exe"
}

& "$fw\csc.exe" /nologo /target:winexe /optimize+ /utf8output /win32icon:"$IcoPath" /out:"$ExePath" `
    /r:"$fw\System.dll" `
    /r:"$fw\System.Core.dll" `
    /r:"$fw\System.Drawing.dll" `
    /r:"$fw\System.Web.Extensions.dll" `
    /r:"$fw\System.Xaml.dll" `
    /r:"$wpf\WindowsBase.dll" `
    /r:"$wpf\PresentationCore.dll" `
    /r:"$wpf\PresentationFramework.dll" `
    "$CsPath"

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code: $LASTEXITCODE"
}

if (-not $SkipTask) {
    Write-Host "[4/4] Registering on-demand Scheduled Task AntigravityPetLauncher (battery-safe)..." -ForegroundColor Cyan
    $Action = New-ScheduledTaskAction -Execute $ExePath
    $Principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Limited
    $Settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
    Register-ScheduledTask -TaskName "AntigravityPetLauncher" -Action $Action -Principal $Principal -Settings $Settings -Force | Out-Null

    if ($Launch) {
        Write-Host "Launching Antigravity Desktop Pet..." -ForegroundColor Green
        schtasks /Run /TN "AntigravityPetLauncher" | Out-Null
    }
}

Write-Host "Build succeeded: $ExePath" -ForegroundColor Green
