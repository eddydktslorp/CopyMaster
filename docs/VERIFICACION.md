# Verificación de la entrega 1.1.0

Registro de las comprobaciones hechas sobre CopyMaster 1.1.0 en Windows 11 x64.
No sustituye una prueba en cada equipo ni con otro antivirus.

## Pruebas automáticas

- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\test-native.ps1`
  ejecuta la suite nativa. Cubre atajos, validación hexadecimal del selector de
  color y su paleta, persistencia de textos e imágenes, límite y migración del
  historial, versiones del actualizador, validación del hash de una descarga,
  respaldo local y obtención del QR de apoyo.
- `scripts\build-native.ps1` ejecuta las pruebas de Rust, compila el núcleo y
  compila la aplicación WPF. La entrega se compiló sin errores.
- El flujo [`.github/workflows/build.yml`](../.github/workflows/build.yml) repite
  las pruebas, empaqueta y publica los cinco activos de la etiqueta `v1.1.0`.
  La ejecución de GitHub Actions terminó con éxito.

## Comprobaciones manuales

- El portable oficial descargado de la release se abrió con `--settings`.
  La ventana respondió y Ajustes → Sistema mostró **«Versión instalada: 1.1.0 ·
  Windows x64»**, el botón **Descargar QR**, el enlace de autoría y la sección
  Sistema Studio. La prueba se hizo sin portapapeles ni datos reales.
- El selector de color se probó en la interfaz: un hexadecimal válido cambió el
  acento, uno inválido mostró el aviso correspondiente y la paleta personalizada
  conservó su color. La suite automatizada comprueba además la validación y el
  límite de doce colores.
- El actualizador consultó el `update.json` publicado de `v1.1.0`, eligió el
  portable y validó el SHA-256 del archivo descargado.
- Se descargaron los activos publicados y se compararon su nombre, tamaño y
  SHA-256 con la API de GitHub y con `SHA256SUMS.txt`. `update.json` apunta a
  los mismos portable y setup publicados.

## Fuera de esta verificación

- No se reinstaló el Setup 1.1.0 desde cero en otro equipo. Los archivos y el
  desinstalador se probaron en una compilación nativa anterior.
- No se probó en otros equipos, antivirus, navegadores ni políticas de
  integridad. Los ejecutables no están firmados con un certificado comercial.
