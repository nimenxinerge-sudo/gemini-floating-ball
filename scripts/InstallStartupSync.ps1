param(
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$startupDir = [Environment]::GetFolderPath('Startup')
$shortcutPath = Join-Path $startupDir 'GeminiFloatingBallZhSync.lnk'

if ($Uninstall) {
    if (Test-Path $shortcutPath) {
        Remove-Item -Force $shortcutPath
        Write-Host "已移除开机跟随自启快捷方式：$shortcutPath" -ForegroundColor Green
    } else {
        Write-Host '未检测到对应的开机快捷方式。' -ForegroundColor Yellow
    }
    exit 0
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $repoRoot 'dist\GeminiFloatingBall.exe'
if (-not (Test-Path $exePath)) {
    throw "未找到编译后的主程序：$exePath，请先运行 build.ps1。"
}

$wsh = New-Object -ComObject WScript.Shell
$sc = $wsh.CreateShortcut($shortcutPath)
$sc.TargetPath = $exePath
$sc.Arguments = '--follow-gemini'
$sc.WorkingDirectory = Split-Path -Parent $exePath
$sc.Description = '随官方 Gemini 桌面客户端同步启停 Gemini 悬浮球'
$sc.Save()

Write-Host "已安装开机跟随自启快捷方式：$shortcutPath" -ForegroundColor Green
