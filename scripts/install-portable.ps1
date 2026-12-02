param(
    [switch]$Silent,
    [ValidateSet("zh", "en")]
    [string]$Language = ""
)

$ErrorActionPreference = "Stop"
# Script location: <BaseDir>\Antigravity_DesktopPet\scripts\install-portable.ps1
$ScriptsDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$PetRoot    = Split-Path -Parent $ScriptsDir
$BaseDir    = Split-Path -Parent $PetRoot
$EnvName    = (Split-Path -Leaf $PetRoot) + "_Env"
$EnvRoot    = Join-Path $BaseDir $EnvName

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  Antigravity_DesktopPet v1.0.1 - Portable Setup / 便携一键安装" -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "Install Root / 安装目录: $PetRoot" -ForegroundColor Gray
Write-Host "Data Env     / 数据环境: $EnvRoot" -ForegroundColor Gray

# 1. Initialize isolated sibling data directory (zero C:\ AppData clutter)
foreach ($sub in @("appdata\bridge", "appdata\memory", "appdata\skins", "tmp")) {
    New-Item -ItemType Directory -Path (Join-Path $EnvRoot $sub) -Force | Out-Null
}

# Optionally preset UI language in config.json if requested
$cfgFile = Join-Path $EnvRoot "appdata\config.json"
if ($Language -and -not (Test-Path $cfgFile)) {
    $utf8NoBomTmp = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($cfgFile, (@{ Language = $Language; ActiveSkin = "antigravity" } | ConvertTo-Json), $utf8NoBomTmp)
}

# 2. Detect system Node.js or bootstrap portable Node.js v22 LTS inside EnvRoot
$PortableNode = Join-Path $EnvRoot "nodejs\node.exe"
$ResolvedNode = $null

if (Test-Path $PortableNode) {
    $ResolvedNode = $PortableNode
    Write-Host "[1/5] Found portable Node.js: $ResolvedNode" -ForegroundColor Green
} else {
    $sysNode = Get-Command node.exe -ErrorAction SilentlyContinue
    if ($sysNode -and (Test-Path $sysNode.Source)) {
        $ResolvedNode = $sysNode.Source
        Write-Host "[1/5] Found system Node.js: $ResolvedNode" -ForegroundColor Green
    } else {
        Write-Host "[1/5] Node.js not found on PATH. Downloading portable Node.js v22 LTS to $EnvRoot\nodejs ..." -ForegroundColor Yellow
        $index = Invoke-RestMethod -Uri "https://nodejs.org/dist/index.json" -TimeoutSec 20
        $lts = $index | Where-Object { $_.lts -ne $false -and $_.version -like "v22.*" } | Select-Object -First 1
        if (-not $lts) { $lts = $index | Where-Object { $_.lts -ne $false } | Select-Object -First 1 }
        $ver = $lts.version
        $zipUrl = "https://nodejs.org/dist/$ver/node-$ver-win-x64.zip"
        $zipPath = Join-Path $EnvRoot "tmp\node-$ver-win-x64.zip"
        Invoke-WebRequest -Uri $zipUrl -OutFile $zipPath -TimeoutSec 120
        $extractTmp = Join-Path $EnvRoot "tmp\_node_extract"
        if (Test-Path $extractTmp) { Remove-Item $extractTmp -Recurse -Force }
        Expand-Archive -LiteralPath $zipPath -DestinationPath $extractTmp -Force
        Remove-Item $zipPath -Force
        $inner = Get-ChildItem $extractTmp | Select-Object -First 1
        $nodeDest = Join-Path $EnvRoot "nodejs"
        if (Test-Path $nodeDest) { Remove-Item $nodeDest -Recurse -Force }
        Move-Item $inner.FullName $nodeDest
        Remove-Item $extractTmp -Recurse -Force
        $ResolvedNode = $PortableNode
        Write-Host "      Portable Node.js ($ver) ready!" -ForegroundColor Green
    }
}

# 3. Generate hooks.json & mcp_config.json with absolute/resolved Node path
Write-Host "[2/5] Generating hooks.json and mcp_config.json..." -ForegroundColor Cyan
$hookCmd = "`"$ResolvedNode`" ./scripts/hook-bridge.mjs"
$hooksObj = [ordered]@{
    "antigravity-pet-sync" = [ordered]@{
        "SessionStart"   = @(@{ type = "command"; command = $hookCmd; timeout = 4 })
        "PreInvocation"  = @(@{ type = "command"; command = $hookCmd; timeout = 3 })
        "PostToolUse"    = @(@{ matcher = "*"; hooks = @(@{ type = "command"; command = $hookCmd; timeout = 3 }) })
        "PostInvocation" = @(@{ type = "command"; command = $hookCmd; timeout = 3 })
        "Stop"           = @(@{ type = "command"; command = $hookCmd; timeout = 3 })
    }
}
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $PetRoot "hooks.json"), ($hooksObj | ConvertTo-Json -Depth 6), $utf8NoBom)

$mcpObj = [ordered]@{
    "mcpServers" = [ordered]@{
        "antigravity-pet" = [ordered]@{
            "command" = $ResolvedNode
            "args"    = @("`${PLUGIN_ROOT}/scripts/aibai-mcp-server.mjs")
        }
    }
}
[System.IO.File]::WriteAllText((Join-Path $PetRoot "mcp_config.json"), ($mcpObj | ConvertTo-Json -Depth 6), $utf8NoBom)

# 4. Register plugin directory in ~/.gemini/config/plugins.json
Write-Host "[3/5] Registering plugin in $env:USERPROFILE\.gemini\config\plugins.json..." -ForegroundColor Cyan
$geminiCfgDir = Join-Path $env:USERPROFILE ".gemini\config"
$pluginsJsonPath = Join-Path $geminiCfgDir "plugins.json"
New-Item -ItemType Directory -Path $geminiCfgDir -Force | Out-Null

$pluginFolderName = Split-Path -Leaf $PetRoot
$baseDirFwd = $BaseDir.Replace('\', '/')
$entriesList = New-Object System.Collections.ArrayList
if (Test-Path $pluginsJsonPath) {
    try {
        $existing = Get-Content $pluginsJsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($existing -and $existing.entries) {
            foreach ($e in $existing.entries) {
                if (-not ($e.include_only -contains $pluginFolderName)) {
                    [void]$entriesList.Add($e)
                }
            }
        }
    } catch {}
}
[void]$entriesList.Add([ordered]@{
    path = $baseDirFwd
    include_only = @($pluginFolderName)
})
$pluginsRootObj = [ordered]@{ entries = @($entriesList) }
[System.IO.File]::WriteAllText($pluginsJsonPath, ($pluginsRootObj | ConvertTo-Json -Depth 6), $utf8NoBom)

# 5. Build & launch AntigravityPet.exe
Write-Host "[4/5] Building & launching AntigravityPet.exe..." -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PetRoot "build.ps1") -Launch

Write-Host "[5/5] Setup Complete! / 安装与启动完成！" -ForegroundColor Green
Write-Host "  - Toggle Hotkey / 全局显隐热键: Win + Alt + P" -ForegroundColor Yellow
Write-Host "  - Right-click pet or click Settings icon to switch EN/ZH or upload custom PNG skins!" -ForegroundColor Yellow
