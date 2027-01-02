param(
    [string]$OutputDirectory = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $root "build"
}
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

& (Join-Path $PSScriptRoot "build-rust.ps1") -OutputDirectory $OutputDirectory

$framework = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319"
$compiler = Join-Path $framework "csc.exe"
if (-not (Test-Path $compiler)) {
    throw "No se encontró el compilador de C# de .NET Framework 4.8 en $compiler"
}

$references = @(
    (Join-Path $framework "WPF\PresentationFramework.dll"),
    (Join-Path $framework "WPF\PresentationCore.dll"),
    (Join-Path $framework "WPF\WindowsBase.dll"),
    (Join-Path $framework "WPF\UIAutomationProvider.dll"),
    (Join-Path $framework "WPF\UIAutomationTypes.dll"),
    (Join-Path $framework "System.Xaml.dll"),
    (Join-Path $framework "System.dll"),
    (Join-Path $framework "System.Core.dll"),
    (Join-Path $framework "System.Drawing.dll"),
    (Join-Path $framework "System.Windows.Forms.dll"),
    (Join-Path $framework "System.Runtime.Serialization.dll"),
    (Join-Path $framework "System.Net.Http.dll")
)

$sources = @(Get-ChildItem (Join-Path $root "native") -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName })
$output = Join-Path $OutputDirectory "CopyMaster.exe"
$coreBinary = Join-Path $OutputDirectory "copymaster-core.exe"
$supportQr = Join-Path $root "resources\apoyo_qr.png"
$arguments = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/codepage:65001",
    ("/win32icon:" + (Join-Path $root "resources\icon.ico")),
    ("/win32manifest:" + (Join-Path $root "native\app.manifest")),
    ("/resource:" + $coreBinary + ",copymaster.core.exe"),
    ("/resource:" + $supportQr + ",copymaster.support.qr.png"),
    ("/out:" + $output)
)
$arguments += $sources
$arguments += @($references | ForEach-Object { "/r:" + $_ })

& $compiler @arguments
if ($LASTEXITCODE -ne 0) {
    throw "La compilación nativa falló con código $LASTEXITCODE."
}

Write-Host "Compilado: $output"
Get-Item $output | Select-Object Length, LastWriteTime
