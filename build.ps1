param(
    [switch]$SkipNpmInstall
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$srcBall = Join-Path $root 'src\Gemini悬浮球.cs'
$srcVoice = Join-Path $root 'src\实时语音.cs'
$srcSelection = Join-Path $root 'src\划词翻译体验版\Gemini划词翻译.cs'
$srcCaptions = Join-Path $root 'src\划词翻译体验版\实时字幕.cs'
$srcCaptionsJs = Join-Path $root 'src\划词翻译体验版\实时字幕.cjs'
$srcTranslateJs = Join-Path $root 'src\划词翻译体验版\翻译服务.cjs'
$srcVoiceWorker = Join-Path $root 'src\实时语音引擎\voice-worker.mjs'
$srcVoicePkg = Join-Path $root 'src\实时语音引擎\package.json'
$starAsset = Join-Path $root 'assets\gemini_star_body.png'
$vbsScript = Join-Path $root 'scripts\LaunchSilent.vbs'

$distDir = Join-Path $root 'dist'
$distSelectionDir = Join-Path $distDir '划词翻译体验版'
$distVoiceDir = Join-Path $distDir '实时语音引擎'

$fx64 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx64 'csc.exe'
$wpfDir = Join-Path $fx64 'WPF'

if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4.x 编译器：$csc"
}

New-Item -ItemType Directory -Force -Path $distSelectionDir, $distVoiceDir | Out-Null

Write-Host '[1/4] 正在编译 Gemini悬浮球.exe...' -ForegroundColor Cyan
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu `
    "/out:$(Join-Path $distDir 'Gemini悬浮球.exe')" `
    "/reference:$(Join-Path $wpfDir 'PresentationCore.dll')" `
    "/reference:$(Join-Path $wpfDir 'PresentationFramework.dll')" `
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')" `
    "/reference:$(Join-Path $fx64 'System.Xaml.dll')" `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Security.dll `
    /reference:System.Core.dll `
    "/resource:$starAsset,gemini_star_body.png" `
    $srcBall $srcVoice $srcCaptions

if ($LASTEXITCODE -ne 0) {
    throw "Gemini悬浮球.exe 编译失败（退出码 $LASTEXITCODE）"
}

Write-Host '[2/4] 正在编译 Gemini划词翻译体验版.exe...' -ForegroundColor Cyan
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu `
    "/out:$(Join-Path $distSelectionDir 'Gemini划词翻译体验版.exe')" `
    "/reference:$(Join-Path $wpfDir 'UIAutomationClient.dll')" `
    "/reference:$(Join-Path $wpfDir 'UIAutomationTypes.dll')" `
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')" `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Security.dll `
    /reference:System.Core.dll `
    $srcSelection $srcCaptions

if ($LASTEXITCODE -ne 0) {
    throw "Gemini划词翻译体验版.exe 编译失败（退出码 $LASTEXITCODE）"
}

Write-Host '[3/4] 正在复制运行时脚本与语音引擎清单...' -ForegroundColor Cyan
Copy-Item -Force $srcCaptionsJs (Join-Path $distSelectionDir '实时字幕.cjs')
Copy-Item -Force $srcTranslateJs (Join-Path $distSelectionDir '翻译服务.cjs')
Copy-Item -Force $srcVoiceWorker (Join-Path $distVoiceDir 'voice-worker.mjs')
Copy-Item -Force $srcVoicePkg (Join-Path $distVoiceDir 'package.json')
if (Test-Path $vbsScript) {
    Copy-Item -Force $vbsScript (Join-Path $distDir '启动Gemini悬浮球.vbs')
}

Write-Host '[4/4] 处理实时语音引擎依赖...' -ForegroundColor Cyan
if ($SkipNpmInstall) {
    Write-Host '已跳过 npm 依赖安装（如需启用 Duplex 1 实时语音，请在 dist\实时语音引擎 下执行 npm install --omit=dev）。' -ForegroundColor Yellow
} else {
    $npmCmd = Get-Command npm.cmd -ErrorAction SilentlyContinue
    if ($null -eq $npmCmd) {
        Write-Host '未检测到 npm.cmd，已跳过依赖安装。请先安装 Node.js 22+ 后再在 dist\实时语音引擎 下执行 npm install --omit=dev。' -ForegroundColor Yellow
    } else {
        Push-Location $distVoiceDir
        try {
            & $npmCmd.Source install --omit=dev
            if ($LASTEXITCODE -ne 0) {
                throw "npm 依赖安装失败（退出码 $LASTEXITCODE）"
            }
        } finally {
            Pop-Location
        }
    }
}

Write-Host "编译完成！输出目录：$distDir" -ForegroundColor Green
Write-Host "直接启动悬浮球：$(Join-Path $distDir 'Gemini悬浮球.exe')"
Write-Host "随 Gemini 客户端同步启停：$(Join-Path $distDir 'Gemini悬浮球.exe') --follow-gemini"
