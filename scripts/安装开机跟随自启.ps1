param(
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$startupDir = [Environment]::GetFolderPath('Startup')
$shortcutPath = Join-Path $startupDir 'Gemini悬浮球跟随启动.lnk'

if ($Uninstall) {
    if (Test-Path $shortcutPath) {
        Remove-Item -Force $shortcutPath
        Write-Host "已移除开机跟随自启快捷方式：$shortcutPath" -ForegroundColor Green
    } else {
        Write-Host '未发现已安装的开机跟随自启快捷方式。' -ForegroundColor Yellow
    }
    exit 0
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $repoRoot 'dist\Gemini悬浮球.exe'
if (-not (Test-Path $exePath)) {
    throw "未找到已编译的程序：$exePath。请先在仓库根目录运行 build.ps1。"
}

$wsh = New-Object -ComObject WScript.Shell
$sc = $wsh.CreateShortcut($shortcutPath)
$sc.TargetPath = $exePath
$sc.Arguments = '--follow-gemini'
$sc.WorkingDirectory = Split-Path -Parent $exePath
$sc.Description = '跟随官方 Gemini 客户端同步启停悬浮球与静默划词服务'
$sc.Save()

Write-Host "已创建开机跟随自启快捷方式：$shortcutPath" -ForegroundColor Green
