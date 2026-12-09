$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$srcBall = Join-Path $root 'src\Gemini悬浮球.cs'
$srcI18n = Join-Path $root 'src\Core\Localization.cs'
$srcCaptions = Join-Path $root 'src\划词翻译体验版\实时字幕.cs'
$srcSelection = Join-Path $root 'src\划词翻译体验版\Gemini划词翻译.cs'
$srcCaptionsJs = Join-Path $root 'src\划词翻译体验版\实时字幕.cjs'
$starAsset = Join-Path $root 'assets\gemini_star_body.png'
$vbsScript = Join-Path $root 'scripts\启动Gemini悬浮球.vbs'

$distDir = Join-Path $root 'dist'
$distSubDir = Join-Path $distDir '划词翻译体验版'

$fx64 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx64 'csc.exe'
$wpfDir = Join-Path $fx64 'WPF'

if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4.x 编译器：$csc"
}

New-Item -ItemType Directory -Force -Path $distSubDir | Out-Null

Write-Host '[1/3] 正在编译桌面悬浮球主程序...' -ForegroundColor Cyan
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
    $srcBall $srcCaptions $srcI18n

if ($LASTEXITCODE -ne 0) {
    throw "Gemini悬浮球.exe 编译失败，退出码：$LASTEXITCODE"
}

Write-Host '[2/3] 正在编译静默划词翻译服务...' -ForegroundColor Cyan
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu `
    "/out:$(Join-Path $distSubDir 'Gemini划词翻译体验版.exe')" `
    "/reference:$(Join-Path $wpfDir 'UIAutomationClient.dll')" `
    "/reference:$(Join-Path $wpfDir 'UIAutomationTypes.dll')" `
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')" `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Security.dll `
    /reference:System.Core.dll `
    $srcSelection $srcCaptions $srcI18n

if ($LASTEXITCODE -ne 0) {
    throw "Gemini划词翻译体验版.exe 编译失败，退出码：$LASTEXITCODE"
}

Write-Host '[3/3] 正在复制运行时脚本...' -ForegroundColor Cyan
Copy-Item -Force $srcCaptionsJs (Join-Path $distSubDir '实时字幕.cjs')
if (Test-Path $vbsScript) {
    Copy-Item -Force $vbsScript (Join-Path $distDir '启动Gemini悬浮球.vbs')
}

Write-Host "编译完成！产物位于：$distDir" -ForegroundColor Green
Write-Host "直接运行：$(Join-Path $distDir 'Gemini悬浮球.exe')"
Write-Host "跟随官方 Gemini 启停：$(Join-Path $distDir 'Gemini悬浮球.exe') --follow-gemini"
