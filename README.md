# CopyMaster 2.0 — nativo

**Portapapeles multiposición para Windows.** Copia fragmentos de cualquier
cantidad de aplicaciones, elige en qué orden usarlos y pégalos uno tras otro
sin volver a las fuentes.

> Autor: **eddydktslorp** · Licencia MIT

![Barra principal nativa con historial de textos e imágenes](docs/screenshots/main.png)

<sub>También puedes ver el [modo de selección ordenada](docs/screenshots/choose-mode.png) y el [panel de ajustes](docs/screenshots/settings.png).</sub>

## Por qué la versión 2 es nativa

CopyMaster 1.0 estaba construido con Electron. En algunos equipos Windows 11
el proceso de Chromium se cerraba antes de mostrar la ventana y el instalador
podía quedarse intentando cerrar una instancia anterior. La versión 2 elimina
Electron, Node.js, Chromium y WebView2 del tiempo de ejecución:

- **Interfaz WPF** ejecutada directamente sobre .NET Framework 4.8, incluido en
  Windows 10 y Windows 11.
- **Núcleo de sistema en C#** que llama directamente a Win32 (`user32.dll`) para
  atajos globales, foco de ventanas y envío de `Ctrl+V`.
- **Un único `.exe` de ~0,5 MB**, sin instalador obligatorio ni descarga de
  navegadores.
- Arranque más rápido, mucho menos espacio en disco y una base mucho más sencilla
  de mantener que un proceso de Chromium embebido.

Rust/Tauri se evaluó como alternativa, pero este equipo no tenía toolchain de
compilación C++/Rust y Tauri habría añadido WebView2 y un proceso de build
descargable. WPF sobre .NET Framework 4.8 ya está presente en Windows y evita
esas dependencias, por lo que fue la opción más estable y compatible.

## Qué hace

- Captura texto e imágenes de forma automática mientras está abierto.
- Conserva los últimos **100 fragmentos** de forma persistente entre reinicios.
- Evita duplicados: volver a copiar algo lo mueve al inicio del historial.
- Abre un overlay con `Alt + V` (atajo configurable y persistente).
- Permite **copiar** un fragmento recuperado o **pegarlo** en la aplicación de destino.
- Incluye **Modo elegir** para seleccionar varios fragmentos en un orden concreto.
  Las tarjetas muestran el número de orden.
- **Pegado secuencial real:** enfoca la última aplicación externa, escribe cada
  fragmento con `Ctrl+V` global y respeta el orden de selección.
- Separadores opcionales de espacio, salto de línea o ambos entre fragmentos.
- **Buscador instantáneo** en el historial de textos.
- **Pausar captura** desde el menú Editar o la bandeja, para evitar guardar
  contenido temporal.
- Temas (Oscuro, Claro, Medianoche, Rosa), color de acento, opacidad y estilo de fondo.
- Se oculta en la bandeja del sistema y puede iniciarse con Windows.
- Todo funciona en local: no hay cuentas, nube ni telemetría.

## Uso rápido

1. Copia uno o varios textos o imágenes con normalidad.
2. Haz clic en el campo donde quieres escribir y pulsa `Alt + V`.
3. **Un solo fragmento:** con el overlay abierto, haz clic en la tarjeta y se
   pegará en la aplicación de destino.
   **Varios fragmentos:** pulsa **Elegir varios**, selecciónalos en el orden final
   y pulsa **Pegar**.
4. CopyMaster oculta el overlay, enfoca de nuevo la aplicación anterior y envía
   `Ctrl+V` por cada fragmento de la cola.
5. Vuelve a pulsar el atajo o `Esc` para cerrar el overlay.

Si abres la barra desde la bandeja, un clic normal **copia** el fragmento al
portapapeles; no lo pega en otra ventana. En el modo overlay el clic pega.

### Elegir varios y pegar en secuencia

- El orden de pegado es el orden en que haces clic en las tarjetas, no el orden
  cronológico del historial.
- Volver a hacer clic en una tarjeta seleccionada la quita de la cola.
- Si un fragmento ya no existe, se avisa y no se inicia el pegado.
- Los separadores se insertan **solo entre elementos**, nunca al final.
- Para pegar en otra ventana, la aplicación de destino debe ser la última
  ventana externa enfocada antes de abrir el overlay. La forma recomendada es
  pulsar el atajo global desde el campo de destino.
- Windows no permite que una aplicación normal envíe entrada a ventanas
  ejecutadas como administrador. En ese caso hay que ejecutar CopyMaster con el
  mismo nivel de permisos.

## Descargas y compatibilidad

Los artefactos de la versión actual se publican en la sección **Releases** del
repositorio. En esta copia local están en `release/`:

- **`CopyMaster-Portable-2.0.0-x64.exe`**: ejecutable portable de un solo archivo.
  No requiere instalación.
- **`CopyMaster-Setup-2.0.0-x64.exe`**: instalador NSIS por usuario.
- **`SHA256SUMS.txt`**: hashes SHA-256 de ambos ejecutables.

Requisitos: **Windows 10/11 x64** con **.NET Framework 4.8** (incluido de serie
en Windows 10 1903+ y Windows 11). No requiere Node.js, Electron, WebView2,
Visual Studio ni permisos de administrador.

El instalador detiene primero cualquier instancia anterior de `CopyMaster.exe`
con `taskkill`, por lo que no se queda bloqueado en el aviso “No se puede cerrar
CopyMaster”. Al desinstalar se conserva `CopyMasterData/` para no perder el
historial.

Los ejecutables no están firmados digitalmente con un certificado de pago.
Windows SmartScreen puede mostrar un aviso la primera vez; comprueba que el
archivo procede de este repositorio antes de ejecutarlo.

### Ubicación de los datos

CopyMaster guarda `data.json` y las imágenes PNG en `CopyMasterData/`, junto al
ejecutable, tanto en la edición portable como en la instalada. Si esa carpeta no
se puede escribir (por ejemplo, una instalación manual en `Program Files`),
utiliza `%APPDATA%\CopyMaster`.

El historial se guarda sin cifrar. No está pensado para almacenar contraseñas,
claves ni secretos.

### Inicio automático

La opción **Iniciar CopyMaster con Windows** escribe una entrada por usuario en
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Si una política del equipo
bloquea el Registro, intenta como alternativa un lanzador `CopyMaster.vbs` en la
carpeta Inicio del usuario. El programa se inicia con `--hidden` y queda en la
bandeja. Si Windows bloquea ambos mecanismos, la interfaz lo indica y no deja la
opción activada.

## Desarrollo y compilación

No hay `npm`, `node_modules` ni bundler. Se usa el compilador de C# incluido en
.NET Framework 4.8:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\test-native.ps1
powershell -ExecutionPolicy Bypass -File scripts\build-native.ps1
powershell -ExecutionPolicy Bypass -File scripts\package-native.ps1 -Version 2.0.0
```

`test-native.ps1` compila y ejecuta las pruebas de persistencia, migración y atajos.
`build-native.ps1` genera `build\CopyMaster.exe`. `package-native.ps1` genera el
portable y el instalador en `release\` y requiere NSIS 3 (`makensis.exe`).

### Estructura

```text
native/
├── Program.cs             Punto de entrada, instancia única y mensaje de reactivación
├── CopyMasterWindow.cs    Interfaz WPF, captura de ventana, bandeja y menús
├── SettingsView.cs        Panel de ajustes (apariencia, atajos, comportamiento)
├── AppController.cs       Estado, cola de pegado, búsqueda, portapapeles y bandeja
├── ClipboardService.cs    Sondeo cada 500 ms, texto/imagen y supresión de escrituras propias
├── DataStore.cs           Persistencia JSON + PNG, deduplicación y migración
├── PlatformService.cs     Win32, foco, Ctrl+V global e inicio automático
├── HotkeySpec.cs          Parseo, formato y captura de atajos
├── ThemeManager.cs        Paletas y recursos visuales
├── UiKit.cs / ClipCard.cs Controles y accesibilidad
└── Models.cs / AppPaths.cs
installer/CopyMaster.nsi   Instalador y desinstalador NSIS
scripts/                   Compilación, pruebas y empaquetado
tests-native/              Pruebas unitarias en C# sin dependencias externas
resources/                 Iconos SVG, PNG e ICO
docs/screenshots/          Capturas de la interfaz nativa
```

Decisiones importantes:

- El historial y los ajustes viven en `data.json`; las imágenes se guardan como
  PNG en `media/`. El formato sigue siendo compatible con los datos de CopyMaster 1.0.
- El historial se limita a 100 elementos y elimina los archivos de imagen
  asociados cuando se borra o se supera el límite.
- La cola de pegado se construye antes de ocultar la ventana; cada operación
  escribe el portapapeles y llama a `SendInput` con la estructura nativa `INPUT`.
- El foco se fuerza con `AttachThreadInput` + `SetForegroundWindow`, la técnica
  que Windows permite a un proceso de usuario para activar su ventana de destino.
- Las escrituras de CopyMaster se marcan en el observador para que no se
  recapturen como contenido nuevo.
- El inicio con Windows es por usuario y no requiere administrador.
- La UI es WPF con opacidad de ventana y fondos degradados; se prefiere una
  superficie opaca estable frente a efectos Acrylic que fallan en algunos equipos.

## Publicar en GitHub

El repositorio incluye `.gitignore`, licencia, instalador NSIS y el flujo de
trabajo `.github/workflows/build.yml`.

1. Crea un repositorio vacío llamado `copymaster` en la cuenta `eddydktslorp`.
2. Sube este directorio a la rama `main`:

   ```bash
   git remote add origin https://github.com/eddydktslorp/copymaster.git
   git push -u origin main
   ```

3. Para publicar una versión:

   ```bash
   git tag v2.0.0
   git push origin v2.0.0
   ```

El flujo instala NSIS, ejecuta las pruebas nativas, empaqueta ambos ejecutables,
los sube como artefactos y crea una release de GitHub con ellos y sus hashes.

## Autoría y licencia

CopyMaster fue desarrollado por **eddydktslorp** y se distribuye bajo la
[licencia MIT](LICENSE).
