# CopyMaster 1.0.0 — nativo

**Portapapeles multiposición para Windows.** Copia fragmentos de cualquier
cantidad de aplicaciones, elige en qué orden usarlos y pégalos uno tras otro
sin volver a las fuentes.

> Autor: **eddydktslorp** · Licencia PolyForm Noncommercial 1.0.0 (no comercial)

![Barra principal nativa con historial de textos e imágenes](docs/screenshots/main.png)

<sub>También puedes ver el [modo de selección ordenada](docs/screenshots/choose-mode.png).</sub>

## Por qué CopyMaster es nativo

Una base prototipo anterior construida con Electron se descartó porque en algunos
equipos Windows 11 el proceso de Chromium se cerraba antes de mostrar la ventana.
Esta primera versión pública, **CopyMaster 1.0.0**, elimina Electron, Node.js,
Chromium y WebView2 del tiempo de ejecución:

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
- Muestra una **paleta flotante siempre encima** con `Alt + V` (atajo configurable y persistente).
- **Interfaz compacta con lista vertical**: filas de 50 px con miniatura, vista previa y hora;
  ventana de 600×64 plegada / 600×300 desplegada.
- Al hacer clic en una tarjeta, **pega directamente** en la última aplicación externa
  (Word, navegador, editor, etc.). `Ctrl+clic` copia sin pegar.
- Incluye **Modo elegir** para seleccionar varios fragmentos en un orden concreto.
  Las tarjetas muestran el número de orden.
- **Pegado secuencial real:** enfoca la última aplicación externa, escribe cada
  fragmento con `Ctrl+V` global y respeta el orden de selección.
- Separación automática entre fragmentos: siempre hay al menos un salto de línea; puedes añadir un espacio o combinar ambos.
- **Buscador instantáneo** en el historial de textos.
- **Una sola fila de tarjetas visible**; el resto se recorre con la rueda del ratón en pasos
  cortos y suaves, sin barra visible y aprovechando todo el ancho.
- **Pausar captura** desde el menú Editar o la bandeja, para evitar guardar
  contenido temporal.
- Temas (Oscuro, Claro, Medianoche, Rosa), color de acento, opacidad y estilo de fondo.
- Se oculta en la bandeja del sistema y puede iniciarse con Windows.
- Todo funciona en local: no hay cuentas, nube ni telemetría.

## Uso rápido

1. Copia uno o varios textos o imágenes con normalidad.
2. Si la paleta no está visible, pulsa `Alt + V`. Haz clic en el campo de Word,
   el navegador o la aplicación donde quieras escribir para colocar el cursor.
3. **Un solo fragmento:** haz clic en la tarjeta y se pegará automáticamente en
   esa aplicación. La paleta sigue visible encima para el siguiente clic.
   **Varios fragmentos:** pulsa **Elegir varios**, selecciónalos en el orden final
   y pulsa **Pegar**.
4. CopyMaster oculta la paleta un instante para devolver el foco a la aplicación
   de destino y envía `Ctrl+V` por cada fragmento de la cola. La paleta vuelve a
   aparecer encima al terminar.
5. Vuelve a pulsar el atajo para ocultarla o mostrarla; `Esc` también la oculta.

La paleta permanece por encima de Word y de las demás ventanas mientras está
abierta. Puedes hacer clic libremente en el documento y después en una tarjeta.
Para **copiar sin pegar**, usa `Ctrl+clic` en la tarjeta. También puedes ocultarla
desde la bandeja o con `Alt+V`.

### Elegir varios y pegar en secuencia

- El orden de pegado es el orden en que haces clic en las tarjetas, no el orden
  cronológico del historial.
- Volver a hacer clic en una tarjeta seleccionada la quita de la cola.
- Si un fragmento ya no existe, se avisa y no se inicia el pegado.
- Los separadores se insertan **solo entre elementos**, nunca al final, y siempre hay al menos un salto de línea.
- La aplicación de destino es la última ventana externa enfocada. Si haces clic
  en Word antes de pulsar una tarjeta, Word es el destino; no hace falta activar
  ningún “modo overlay” aparte.
- Windows UIPI bloquea la entrada simulada desde procesos de integridad Baja o
  hacia ventanas ejecutadas como administrador. Ejecuta CopyMaster con permiso
  normal (integridad Media) y, si el destino es administrador, con el mismo nivel.

## Descargas y compatibilidad

Los artefactos de la versión actual se publican en la sección **Releases** del
repositorio. En esta copia local están en `release/`:

- **`CopyMaster-Portable-1.0.0-x64.exe`**: ejecutable portable de un solo archivo.
  No requiere instalación.
- **`CopyMaster-Setup-1.0.0-x64.exe`**: instalador NSIS por usuario.
- **`SHA256SUMS.txt`**: hashes SHA-256 de ambos ejecutables.

Requisitos: **Windows 10/11 x64** con **.NET Framework 4.8** (incluido de serie
en Windows 10 1903+ y Windows 11). No requiere Node.js, Electron, WebView2,
Visual Studio ni permisos de administrador.

El instalador detiene primero cualquier instancia anterior de `CopyMaster.exe`
con `taskkill`, por lo que no se queda bloqueado en el aviso “No se puede cerrar
CopyMaster”. Al desinstalar se conserva `CopyMasterData/` para no perder el
historial.

El empaquetador marca la carpeta `release` y ambos ejecutables con **integridad
Media**. Esto es necesario porque Windows bloquea `SendInput` (el `Ctrl+V` real)
cuando el ejecutable se ejecuta en integridad Baja, algo que puede heredarse de
una carpeta de trabajo restringida. Si mueves el portable a otra carpeta, esa
carpeta debe tener también integridad Media (las carpetas normales de Windows
la tienen por defecto).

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
powershell -ExecutionPolicy Bypass -File scripts\package-native.ps1 -Version 1.0.0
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
  PNG en `media/`. El formato sigue siendo compatible con versiones anteriores
  del historial de CopyMaster.
- El historial se limita a 100 elementos y elimina los archivos de imagen
  asociados cuando se borra o se supera el límite.
- La cola de pegado se construye antes de ocultar la paleta un instante; cada
  operación escribe el portapapeles y llama a `SendInput` con la estructura
  nativa `INPUT`.
- Al ocultarse la paleta, Windows reactiva la última ventana externa. Si no lo
  hace, se usa `AttachThreadInput` + `SetForegroundWindow` sin llamar a
  `SetFocus` sobre la ventana de nivel superior (eso rompía el foco interno de
  navegadores como Brave/Chrome).
- La paleta es una ventana `Topmost` que no se oculta al cambiar de aplicación.
  Tras pegar, el foco vuelve al destino y la paleta permanece disponible.
- La cuadrícula se desplaza con un `Canvas` y un `TranslateTransform`: el `Canvas`
  mide todas las filas (evitando el clip de layout de WPF), el viewport recorta y
  la rueda mueve unos 40 px por giro con una animación corta. No se usa un
  `ScrollViewer` cuyo hueco de barra oculta dejaba un margen vacío a la derecha.
- Las escrituras de CopyMaster se marcan en el observador para que no se
  recapturen como contenido nuevo.
- El inicio con Windows es por usuario y no requiere administrador.
- La UI es WPF con opacidad de ventana y fondos degradados; se prefiere una
  superficie opaca estable frente a efectos Acrylic que fallan en algunos equipos.

## Repositorio y releases

- Código y seguimiento: [github.com/eddydktslorp/CopyMaster](https://github.com/eddydktslorp/CopyMaster)
- Release pública: [CopyMaster 1.0.0](https://github.com/eddydktslorp/CopyMaster/releases/tag/v1.0.0)

El flujo `.github/workflows/build.yml` instala NSIS, ejecuta las pruebas nativas,
empaqueta ambos ejecutables y los publica como artefactos de la release.

## Autoría y licencia

CopyMaster fue desarrollado por **eddydktslorp** y su código original se distribuye bajo la [PolyForm Noncommercial License 1.0.0](LICENSE). Puedes usar, copiar, modificar y redistribuir el proyecto sin coste para fines no comerciales, siempre que conserves el aviso de autoría (`Required Notice`) y la licencia. El uso comercial no está permitido. Es una licencia de código disponible, no una licencia de código abierto aprobada por la OSI.

Las dependencias y recursos de terceros conservan sus propias licencias.
