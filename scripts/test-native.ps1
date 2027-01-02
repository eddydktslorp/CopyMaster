$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$framework = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319"
$compiler = Join-Path $framework "csc.exe"
$testsDirectory = Join-Path $root "build\tests"
New-Item -ItemType Directory -Force -Path $testsDirectory | Out-Null

$sources = @(
    (Join-Path $root "native\Models.cs"),
    (Join-Path $root "native\AppPaths.cs"),
    (Join-Path $root "native\DataStore.cs"),
    (Join-Path $root "native\HotkeySpec.cs"),
    (Join-Path $root "native\ThemeManager.cs"),
    (Join-Path $root "native\StudioProvider.cs"),
    (Join-Path $root "native\AppInfo.cs"),
    (Join-Path $root "native\Updater.cs"),
    (Join-Path $root "native\BackupService.cs"),
    (Join-Path $root "tests-native\Program.cs")
)
$references = @(
    (Join-Path $framework "WPF\PresentationFramework.dll"),
    (Join-Path $framework "WPF\PresentationCore.dll"),
    (Join-Path $framework "WPF\WindowsBase.dll"),
    (Join-Path $framework "System.Xaml.dll"),
    (Join-Path $framework "System.dll"),
    (Join-Path $framework "System.Core.dll"),
    (Join-Path $framework "System.Runtime.Serialization.dll"),
    (Join-Path $framework "System.Net.Http.dll")
)
$testExe = Join-Path $testsDirectory "NativeTests.exe"
$arguments = @("/nologo", "/target:exe", "/platform:x64", "/codepage:65001", ("/out:" + $testExe),
    ("/resource:" + (Join-Path $root "resources\apoyo_qr.png") + ",copymaster.support.qr.png"))
$arguments += $sources
$arguments += @($references | ForEach-Object { "/r:" + $_ })

& $compiler @arguments
if ($LASTEXITCODE -ne 0) {
    throw "No se pudieron compilar las pruebas nativas."
}

& $testExe
$testExit = $LASTEXITCODE
$testData = Join-Path $testsDirectory "CopyMasterData"
if (Test-Path $testData) { Remove-Item -LiteralPath $testData -Recurse -Force -ErrorAction SilentlyContinue }
if ($testExit -ne 0) {
    throw "Las pruebas nativas fallaron con código $testExit."
}
Write-Host "Pruebas nativas superadas."
