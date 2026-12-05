param(
    [string]$OutputPath = "",
    # Screenshot builds omit the UAC manifest: `--shot` must run without an elevation prompt.
    [switch]$ScreenshotBuild
)

$ErrorActionPreference = 'Stop'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "未找到 64 位 C# 编译器: $csc"
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$srcDir = Join-Path $repoRoot 'src'
$assetsDir = Join-Path $srcDir 'Assets'
$fontsDir = Join-Path $assetsDir 'Fonts'
$distDir = Join-Path $repoRoot 'dist'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $distDir 'PetitPlanetFpsUnlocker.exe'
}

$outputDir = Split-Path -Parent $OutputPath
if (-not [string]::IsNullOrWhiteSpace($outputDir) -and -not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

$manifestArg = @()
if (-not $ScreenshotBuild) {
    $manifestArg = @("/win32manifest:$(Join-Path $srcDir 'app.manifest')")
}

& $csc `
    /nologo `
    /warn:4 `
    /target:winexe `
    /platform:x64 `
    /optimize+ `
    /utf8output `
    $manifestArg `
    "/out:$OutputPath" `
    "/resource:$(Join-Path $fontsDir 'iCielPony.ttf'),iCielPony.ttf" `
    "/resource:$(Join-Path $assetsDir 'logo_petit.png'),logo_petit.png" `
    "/resource:$(Join-Path $assetsDir 'hero_card.png'),hero_card.png" `
    "/resource:$(Join-Path $assetsDir 'aqibao.png'),aqibao.png" `
    "/resource:$(Join-Path $assetsDir 'star_gold.png'),star_gold.png" `
    "/resource:$(Join-Path $assetsDir 'star_mint.png'),star_mint.png" `
    "/resource:$(Join-Path $assetsDir 'tab_home.png'),tab_home.png" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    (Join-Path $srcDir 'AssemblyInfo.cs') `
    (Join-Path $srcDir 'L10n.cs') `
    (Join-Path $srcDir 'Hotkeys.cs') `
    (Join-Path $srcDir 'DiagLogger.cs') `
    (Join-Path $srcDir 'NativeMethods.cs') `
    (Join-Path $srcDir 'GameLocator.cs') `
    (Join-Path $srcDir 'GameDisplayService.cs') `
    (Join-Path $srcDir 'VSyncController.cs') `
    (Join-Path $srcDir 'EtwFpsMonitor.cs') `
    (Join-Path $srcDir 'CozyTheme.cs') `
    (Join-Path $srcDir 'CozyControls.cs') `
    (Join-Path $srcDir 'FpsOverlayForm.cs') `
    (Join-Path $srcDir 'LanguageForm.cs') `
    (Join-Path $srcDir 'ShortcutService.cs') `
    (Join-Path $srcDir 'Program.cs') `
    (Join-Path $srcDir 'AppConfig.cs') `
    (Join-Path $srcDir 'FpsUnlockerEngine.cs') `
    (Join-Path $srcDir 'SettingsForm.cs') `
    (Join-Path $srcDir 'MainForm.cs')

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

Write-Host "编译成功: $OutputPath" -ForegroundColor Green
