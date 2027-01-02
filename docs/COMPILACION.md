# Compilación de CopyMaster

## Requisitos

- Windows 10/11 x64.
- .NET Framework 4.8 con `csc.exe` de 64 bits (ruta
  `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).
- Rust estable con `cargo` (probado con Rust 1.101). Si instalas Rust con
  rustup y `cargo` no queda en el `PATH` de la sesión actual, `build-rust.ps1`
  busca también `%USERPROFILE%\.cargo\bin\cargo.exe`.
- NSIS 3 con `makensis.exe` en `Program Files`, `Program Files (x86)`,
  `%LOCALAPPDATA%\Programs\NSIS` o en `PATH` para generar el instalador.
- PowerShell 5.1 o posterior. No se necesita Node.js, npm, Electron, WebView2 ni
  Visual Studio.

## Comandos

Desde la raíz del repositorio:

```powershell
rustup toolchain install stable-x86_64-pc-windows-msvc
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test-native.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-native.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\package-native.ps1 -Version 1.1.0
```

`test-native.ps1` compila las pruebas contra `build\tests\NativeTests.exe` y
escribe y borra datos de prueba dentro de `build\tests\`. `build-native.ps1`
llama primero a `build-rust.ps1`: ejecuta `cargo test --locked`,
`cargo build --release --locked` y copia `copymaster-core.exe` a `build\`.
Después compila todos los `.cs` de `native\` con `csc.exe`, incrusta el núcleo
Rust (`copymaster.core.exe`) y `resources\apoyo_qr.png`
(`copymaster.support.qr.png`) como recursos del manifiesto.

`package-native.ps1` utiliza `-Version` para nombrar los activos, ejecutar NSIS
con esa versión y generar `release\update.json`. El manifiesto usa la URL
`https://github.com/eddydktslorp/CopyMaster/releases/download/v<versión>/...`.

## Resultado esperado

En `release\`:

- `CopyMaster-Portable-1.1.0-x64.exe`
- `CopyMaster-Setup-1.1.0-x64.exe`
- `CopyMaster-Core-1.1.0-x64.exe`
- `update.json`
- `SHA256SUMS.txt`

Comprueba los hashes con:

```powershell
Get-FileHash release\*.exe,release\update.json -Algorithm SHA256
Get-Content release\SHA256SUMS.txt
```

El empaquetado fija integridad Media en `release\` y en cada ejecutable. Si el
equipo bloquea `icacls`, el script avisa; ejecuta CopyMaster con integridad
Media para que Windows permita `SendInput`.

## Pruebas realizadas y límites

- Pruebas unitarias C#: atajos, temas, persistencia de texto e imagen, límite,
  migración del formato anterior, comparación/validación de manifiestos de
  actualización y exportación/importación de respaldo.
- Pruebas Rust: tamaño del layout `INPUT` de Win64 y construcción de la
  secuencia `Ctrl+V`; el envío real se comprobó con una ventana WinForms que
  recibió el texto pegado por `copymaster-core.exe send-ctrl-v`.
- La app empaquetada se abre y se revisan las pantallas principales en Windows 11
  x64. No se ha probado en todos los equipos, antivirus ni políticas de
  integridad; SmartScreen puede pedir confirmación porque los binarios no están
  firmados con un certificado comercial.
