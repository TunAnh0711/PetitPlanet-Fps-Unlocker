$ErrorActionPreference = 'Stop'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "未找到 64 位 C# 编译器: $csc"
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$srcDir = Join-Path $repoRoot 'src'
$assetsDir = Join-Path $srcDir 'Assets'
$fontsDir = Join-Path $assetsDir 'Fonts'
$testDir = Join-Path $repoRoot 'tests'
$distDir = Join-Path $repoRoot 'dist'

if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir -Force | Out-Null
}

$testExe = Join-Path $distDir 'PetitPlanetFpsUnlocker.Tests.exe'

try {
    & $csc `
        /nologo `
        /warn:4 `
        /target:exe `
        /platform:x64 `
        /optimize+ `
        /utf8output `
        "/out:$testExe" `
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
        (Join-Path $testDir 'SelfTests.cs') `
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
        (Join-Path $srcDir 'AppConfig.cs') `
        (Join-Path $srcDir 'FpsUnlockerEngine.cs') `
        (Join-Path $srcDir 'SettingsForm.cs') `
        (Join-Path $srcDir 'MainForm.cs')

    if ($LASTEXITCODE -ne 0) {
        throw "测试程序编译失败，退出码: $LASTEXITCODE"
    }

    & $testExe
    if ($LASTEXITCODE -ne 0) {
        throw "自动化测试未通过，退出码: $LASTEXITCODE"
    }
}
finally {
    if (Test-Path $testExe) {
        Remove-Item $testExe -Force -ErrorAction SilentlyContinue
    }
}
