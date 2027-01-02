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

$cargo = Get-Command cargo.exe -ErrorAction SilentlyContinue
if (-not $cargo) {
    $fallback = Join-Path $env:USERPROFILE ".cargo\bin\cargo.exe"
    if (Test-Path -LiteralPath $fallback) { $cargo = Get-Item -LiteralPath $fallback }
}
if (-not $cargo) {
    throw "No se encontró cargo.exe. Instala Rust estable (https://rustup.rs) y abre una terminal nueva."
}

$manifest = Join-Path $root "rust-core\Cargo.toml"
& $cargo.Source test --locked --manifest-path $manifest
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de rust-core fallaron." }
& $cargo.Source build --release --locked --manifest-path $manifest
if ($LASTEXITCODE -ne 0) { throw "La compilación de rust-core falló." }

$binary = Join-Path $root "rust-core\target\release\copymaster-core.exe"
if (-not (Test-Path -LiteralPath $binary)) {
    throw "No se generó el binario de rust-core."
}
$destination = Join-Path $OutputDirectory "copymaster-core.exe"
Copy-Item -LiteralPath $binary -Destination $destination -Force
Write-Host "Compilado: $destination"
Get-Item $destination | Select-Object Length, LastWriteTime
