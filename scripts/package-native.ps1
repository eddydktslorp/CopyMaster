param(
    [string]$Version = "2.3.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$buildDirectory = Join-Path $root "build"
$releaseDirectory = Join-Path $root "release"

& (Join-Path $PSScriptRoot "build-native.ps1") -OutputDirectory $buildDirectory
New-Item -ItemType Directory -Force -Path $releaseDirectory | Out-Null

# Windows UIPI impide que un proceso de integridad Baja envíe Ctrl+V a Word,
# navegadores u otras apps normales. La carpeta de trabajo de algunos entornos
# puede heredar una etiqueta Baja: los artefactos deben salir siempre como Media.
& icacls.exe $releaseDirectory /setintegritylevel "(OI)(CI)Medium" | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Warning "No se pudo fijar la integridad Media en la carpeta release; los ejecutables pueden heredar una etiqueta Baja."
}

$sourceExe = Join-Path $buildDirectory "CopyMaster.exe"
$portable = Join-Path $releaseDirectory "CopyMaster-Portable-$Version-x64.exe"
$setup = Join-Path $releaseDirectory "CopyMaster-Setup-$Version-x64.exe"
Copy-Item -LiteralPath $sourceExe -Destination $portable -Force

$makensisCandidates = @(
    (Join-Path $env:ProgramFiles "NSIS\makensis.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "NSIS\makensis.exe"),
    (Join-Path $env:LOCALAPPDATA "Programs\NSIS\makensis.exe")
)
$makensis = $null
foreach ($candidate in $makensisCandidates) {
    if (Test-Path $candidate) { $makensis = $candidate; break }
}
if (-not $makensis) {
    $command = Get-Command makensis.exe -ErrorAction SilentlyContinue
    if ($command) { $makensis = $command.Source }
}
if (-not $makensis) {
    $cache = Join-Path $env:LOCALAPPDATA "electron-builder\Cache"
    $found = Get-ChildItem $cache -Recurse -Filter "makensis.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { $makensis = $found.FullName }
}
if (-not $makensis) {
    throw "No se encontró makensis.exe. Instala NSIS 3 o define su ruta en PATH para generar el instalador."
}

$versionParts = @($Version.Split(".") | ForEach-Object { if ($_ -match '^\d+$') { $_ } else { "0" } })
while ($versionParts.Count -lt 4) { $versionParts += "0" }
$quad = ($versionParts[0..3] -join ".")
$icon = Join-Path $root "resources\icon.ico"
$script = Join-Path $root "installer\CopyMaster.nsi"

& $makensis /V2 /INPUTCHARSET UTF8 "/DAPP_VERSION=$Version" "/DAPP_VERSION_QUAD=$quad" "/DSOURCE_EXE=$sourceExe" "/DOUTPUT_SETUP=$setup" "/DICON_PATH=$icon" $script
if ($LASTEXITCODE -ne 0) {
    throw "NSIS falló con código $LASTEXITCODE."
}

$hashLines = @()
foreach ($artifact in @($portable, $setup)) {
    & icacls.exe $artifact /setintegritylevel Medium | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Warning ("No se pudo fijar la integridad Media en {0}." -f [IO.Path]::GetFileName($artifact))
    }
    $hash = (Get-FileHash -LiteralPath $artifact -Algorithm SHA256).Hash.ToLowerInvariant()
    $hashLines += "$hash *$([IO.Path]::GetFileName($artifact))"
    Write-Host ("{0} ({1:N1} MB)" -f [IO.Path]::GetFileName($artifact), ((Get-Item $artifact).Length / 1MB))
}
$hashLines | Set-Content -Encoding ascii (Join-Path $releaseDirectory "SHA256SUMS.txt")
Write-Host "Artefactos listos en $releaseDirectory"
