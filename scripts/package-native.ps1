param(
    [string]$Version = "1.1.0"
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
$coreAsset = Join-Path $releaseDirectory "CopyMaster-Core-$Version-x64.exe"
Copy-Item -LiteralPath $sourceExe -Destination $portable -Force
Copy-Item -LiteralPath (Join-Path $buildDirectory "copymaster-core.exe") -Destination $coreAsset -Force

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

foreach ($artifact in @($portable, $setup, $coreAsset)) {
    & icacls.exe $artifact /setintegritylevel Medium | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Warning ("No se pudo fijar la integridad Media en {0}." -f [IO.Path]::GetFileName($artifact))
    }
    Write-Host ("{0} ({1:N1} MB)" -f [IO.Path]::GetFileName($artifact), ((Get-Item $artifact).Length / 1MB))
}

function Get-Sha256([string]$file) {
    return (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
}
$baseUrl = "https://github.com/eddydktslorp/CopyMaster/releases/download/v$Version"
$portableSha = Get-Sha256 $portable
$setupSha = Get-Sha256 $setup
$coreSha = Get-Sha256 $coreAsset
$updatePath = Join-Path $releaseDirectory "update.json"
$manifest = [ordered]@{
    version = $Version
    tag = "v$Version"
    publishedAt = [DateTime]::UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
    notes = "CopyMaster $Version incluye nucleo Rust, actualizador integrado, apoyo en la app, sistema Studio y mejoras de persistencia."
    portable = [ordered]@{
        name = [IO.Path]::GetFileName($portable)
        url = "$baseUrl/$([IO.Path]::GetFileName($portable))"
        size = (Get-Item $portable).Length
        sha256 = $portableSha
    }
    setup = [ordered]@{
        name = [IO.Path]::GetFileName($setup)
        url = "$baseUrl/$([IO.Path]::GetFileName($setup))"
        size = (Get-Item $setup).Length
        sha256 = $setupSha
    }
}
$manifestJson = $manifest | ConvertTo-Json -Depth 5
[IO.File]::WriteAllText($updatePath, $manifestJson, (New-Object System.Text.UTF8Encoding($false)))

$hashLines = @()
foreach ($artifact in @($portable, $setup, $coreAsset, $updatePath)) {
    $hashLines += "$(Get-Sha256 $artifact) *$([IO.Path]::GetFileName($artifact))"
}
$hashLines | Set-Content -Encoding ascii (Join-Path $releaseDirectory "SHA256SUMS.txt")
Write-Host "Artefactos listos en $releaseDirectory"
