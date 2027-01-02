# CopyMaster 1.1.0 — portapapeles multiposición para Windows

**Para personas que copian muchos fragmentos en Windows y quieren pegarlos en
otro orden sin volver a cada aplicación.** CopyMaster guarda textos e imágenes,
muestra una paleta flotante con `Alt + V` y pega el fragmento elegido en la
última ventana externa que usaste. Funciona en Windows 10/11 x64.

> Autor: **eddydktslorp** · Licencia [PolyForm Noncommercial 1.0.0](LICENSE) · Aviso de copyright 2027

## Qué hace

- Captura texto e imágenes cada 500 ms mientras está abierto. Conserva los
  últimos **100 fragmentos** y evita duplicados: volver a copiar algo lo mueve
  al inicio del historial.
- La paleta flotante permanece encima y se abre o cierra con `Alt + V`. El
  atajo se cambia desde Ajustes y se conserva entre reinicios.
- **Clic en una tarjeta:** enfoca la última ventana externa y pega el fragmento
  con `Ctrl + V` global. La paleta no se oculta después de pegar.
- **`Ctrl + clic` en una tarjeta:** copia el fragmento sin pegarlo.
- **Elegir varios:** marca tarjetas en el orden que quieras y pégalas en
  secuencia. Entre fragmentos hay siempre al menos un salto de línea; puedes
  combinar espacio y salto de línea. Nunca añade separador después del último.
- **Buscador instantáneo** para el historial de textos y opción para ocultarlo.
- **Una sola fila visible**: la cuadrícula usa todo el ancho, cambia de dos a
  cuatro columnas según el ancho y desplaza el resto de filas con la rueda en
  pasos suaves. No hay barra de desplazamiento visible ni hueco lateral.
- **Pausar captura** desde Editar o la bandeja. La paleta también se controla
  desde la bandeja del sistema.
- **Apariencia**: temas Oscuro, Claro, Medianoche y Rosa; color de acento con
  selector de rueda cromática, campo hexadecimal validado (`#RRGGBB`) y paleta
  personalizada persistente; transparencia y estilo de fondo. La interfaz sigue
  el sistema de diseño [Studio](docs/studio.md).
- **Datos locales**: historial, imágenes y ajustes en el equipo. No hay cuentas,
  nube ni telemetría.

## Inicio rápido

Descarga el portable oficial y ábrelo, o instala la versión con instalador:

```powershell
Invoke-WebRequest "https://github.com/eddydktslorp/CopyMaster/releases/download/v1.1.0/CopyMaster-Portable-1.1.0-x64.exe" -OutFile "CopyMaster-Portable-1.1.0-x64.exe"
.\CopyMaster-Portable-1.1.0-x64.exe
```

1. Copia fragmentos normalmente (texto o imagen).
2. Pulsa `Alt + V` para mostrar la paleta si no está visible. Haz clic en el
   campo donde quieras escribir.
3. Haz clic en una tarjeta para pegar ese fragmento. Para pegar varios, pulsa
   **Elegir varios**, selecciónalos en el orden final y pulsa **Pegar**.
4. CopyMaster enfoca la última ventana externa y envía `Ctrl + V` por cada
   fragmento. La paleta vuelve a quedar disponible encima.
5. `Alt + V` o `Esc` oculta la paleta. En la bandeja están **Mostrar historial**,
   **Pausar captura** y **Salir**.

## Requisitos reales

- Windows 10/11 x64 con .NET Framework 4.8 (incluido de serie en Windows 10
  1903+ y Windows 11).
- No requiere Node.js, Electron, WebView2, Visual Studio ni permisos de
  administrador. El instalador y la app son x64.
- Windows UIPI bloquea la entrada simulada desde procesos de integridad Baja o
  hacia ventanas ejecutadas como administrador. Ejecuta CopyMaster con permiso
  normal (integridad Media) y, si el destino es administrador, con el mismo
  nivel. El empaquetador fija integridad Media en los ejecutables porque puede
  heredarse una etiqueta Baja de la carpeta de trabajo.
- Los ejecutables no están firmados con un certificado de pago. Windows
  SmartScreen puede mostrar un aviso la primera vez.

El instalador detiene primero cualquier instancia anterior con `taskkill` para
evitar el bloqueo “No se puede cerrar CopyMaster”. Al desinstalar conserva
`CopyMasterData/` para no perder el historial.

## Guía de compilación

La guía detallada está en [docs/COMPILACION.md](docs/COMPILACION.md). Necesitas
Windows con .NET Framework 4.8, Rust estable con `cargo` y NSIS 3 para el
instalador. Desde la raíz:

```powershell
rustup toolchain install stable-x86_64-pc-windows-msvc
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test-native.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-native.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\package-native.ps1 -Version 1.1.0
```

`rust-core/` contiene `Cargo.toml`, `Cargo.lock` y `src/main.rs`; su binario se
incluye dentro de `CopyMaster.exe`. `build-native.ps1` ejecuta las pruebas Rust,
compila `copymaster-core.exe` y compila la app WPF con `csc.exe`.
`package-native.ps1` genera portable, instalador, núcleo auditable, `update.json`
y `SHA256SUMS.txt`. El flujo `.github/workflows/build.yml` instala Rust y NSIS,
prueba, empaqueta y publica en cada tag `v*`. Los archivos de `build/`,
`rust-core/target/` y los respaldos `.cmbackup.json` están ignorados por Git.
El registro de las comprobaciones de la entrega está en
[docs/VERIFICACION.md](docs/VERIFICACION.md).

## Capturas

Paleta principal con una fila de fragmentos y la cuadrícula a ancho completo:

![Paleta principal de CopyMaster con una fila de fragmentos y la cuadrícula a ancho completo](docs/screenshots/main.png)

Modo de selección ordenada, con los números de orden de pegado:

![Modo de selección ordenada con dos fragmentos numerados](docs/screenshots/choose-mode.png)

Ajustes → Sistema: actualizaciones, apoyo, respaldo local y diseño Studio:

![Ajustes de CopyMaster en la pestaña Sistema con actualizaciones, Ko-fi, QR y respaldo](docs/screenshots/settings.png)

## Límites y comportamiento

- **Cuándo no pega:** hace falta haber enfocado el campo de destino. Si una
  ventana emergente cambia el foco, CopyMaster muestra un aviso en lugar de
  escribir a ciegas. El foco se restaura con `SetForegroundWindow` y
  `AttachThreadInput`; no se llama a `SetFocus` sobre la ventana de nivel
  superior porque eso rompía el foco interno de Chrome o Brave.
- **Datos:** `data.json` y las imágenes PNG viven en `CopyMasterData/` junto al
  ejecutable, o en `%APPDATA%\CopyMaster` si esa carpeta no se puede escribir.
  Guardar es atómico (`File.Replace`). El historial no está cifrado: no guardes
  contraseñas, claves ni secretos. **Exportar respaldo** e **Importar respaldo**
  (archivo `.cmbackup.json` local, sin cifrar) están en Ajustes → Sistema.
- **Inicio automático:** está desactivado por defecto y se activa en Ajustes →
  Comportamiento. Escribe `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`;
  si una política bloquea el Registro, intenta un `CopyMaster.vbs` en la carpeta
  Inicio. Se inicia con `--hidden` y queda en la bandeja. Si Windows bloquea
  ambos mecanismos, la interfaz lo indica y la opción no queda activada. Una
  política del equipo puede bloquear el arranque.
- **Actualizaciones (solo Windows x64, manuales):** se consultan solo al pulsar
  **Buscar actualizaciones** en Ajustes → Sistema; no hay sondeo en segundo
  plano. Si hay una versión nueva,
  se muestran notas y se habilita **Descargar actualización**; la descarga exige
  coincidencia con el SHA-256 de `update.json`. La instalación solo ocurre al
  pulsar el botón correspondiente. El portable se descarga junto al actual,
  arranca la versión nueva y la anterior se cierra. El instalado descarga el
  Setup, lo ejecuta en silencio y cierra CopyMaster; hay que volver a abrirla
  desde Inicio. Si falla la red o el archivo publicado, se muestra el error y no
  se instala nada. Ninguna plataforma se actualiza sola ni en segundo plano.
- **Sin sincronización:** no hay cuentas, nube, dispositivos emparejados,
  conflictos remotos ni cambios entrantes; los criterios de sincronización no
  aplican a este proyecto por diseño.
- **Otras plataformas:** no hay versión Android, iOS, macOS ni Linux. No hay
  peticiones a la red salvo las dos acciones de actualización anteriores
  (HTTPS a GitHub). El núcleo Rust se extrae a
  `%LOCALAPPDATA%\CopyMaster\Core\copymaster-core.exe`; las actualizaciones se
  guardan en `%LOCALAPPDATA%\CopyMaster\Updates` o junto al portable.
- **Alcance de las pruebas:** las pruebas unitarias y de integración se
  ejecutaron en este equipo Windows 11 x64. No se ha probado en todos los
  equipos, antivirus, navegadores ni políticas de integridad. SmartScreen puede
  pedir confirmación porque los binarios no están firmados con un certificado
  comercial. La prueba de humo de las pantallas se hizo con el portable oficial
  1.1.0; el Setup 1.1.0 no se reinstaló en una instalación limpia durante esa
  pasada.

## Novedades de 1.1.0

- **Núcleo Rust** (`rust-core/`): envía la secuencia `Ctrl + V` con `SendInput`
  de Win32. Se ejecuta en cada pegado; el respaldo C# solo entra si la
  extracción o el proceso fallan.
- **Actualizador integrado** en Ajustes → Sistema, con consulta manual, notas
  de versión, descarga solo tras confirmación, verificación SHA-256 e
  instalación/reinicio como acción explícita.
- **Apoyo en Ajustes → Sistema:** Ko-fi, QR de Yape y botón **Descargar QR**
  como PNG. No se muestran teléfonos ni datos personales del autor (el QR es el
  recurso público de eddydktslorp).
- **Autoría visible y clicable:** el pie de Ajustes y la sección Diseño enlazan a
  [github.com/eddydktslorp](https://github.com/eddydktslorp).
- **Sistema Studio explícito:** `StudioProvider` y tokens reales
  `Studio.Color.*`, `Studio.Radius.*`, `Studio.Spacing.*` y
  `Studio.Typography.*` usados por la interfaz.
- **Respaldo local** del historial y escritura atómica de `data.json`.
- **Color de acento personalizado:** rueda cromática arrastrable, hex editable
  con validación y hasta 12 colores guardados en la paleta.

## Repositorio y releases

- Código: [github.com/eddydktslorp/CopyMaster](https://github.com/eddydktslorp/CopyMaster)
- Última release: [CopyMaster 1.1.0](https://github.com/eddydktslorp/CopyMaster/releases/tag/v1.1.0)
- Metadatos del actualizador: [update.json de v1.1.0](https://github.com/eddydktslorp/CopyMaster/releases/download/v1.1.0/update.json)

Activos publicados en la release: `CopyMaster-Portable-1.1.0-x64.exe`,
`CopyMaster-Setup-1.1.0-x64.exe`, `CopyMaster-Core-1.1.0-x64.exe` (copia
auditable del núcleo Rust; la app ya lleva su propia copia dentro),
`update.json` y `SHA256SUMS.txt`.

## Autoría y licencia

CopyMaster fue desarrollado por **eddydktslorp**. El código original y los
recursos propios se distribuyen bajo la [PolyForm Noncommercial License 1.0.0](LICENSE)
con el aviso de copyright **2027**. Puedes usar, copiar, modificar y redistribuir
el proyecto sin coste para fines no comerciales, conservando el `Required Notice`
y la licencia. El uso comercial no está permitido. Es una licencia de código
disponible, no una licencia de código abierto aprobada por la OSI. Las
dependencias y recursos de terceros conservan sus licencias; el QR de apoyo es
el recurso público de Yape de eddydktslorp en el repositorio SOLES.

## Apoyo

Este proyecto es libre y no comercial. Si te sirve, puedes apoyar su desarrollo en [Ko-fi](https://ko-fi.com/eddydktslorp) o con [Yape (QR)](https://raw.githubusercontent.com/eddydktslorp/SOLES/main/brand/apoyo_qr.png).

<a href="https://raw.githubusercontent.com/eddydktslorp/SOLES/main/brand/apoyo_qr.png">
  <img src="https://raw.githubusercontent.com/eddydktslorp/SOLES/main/brand/apoyo_qr.png" alt="QR de apoyo de eddydktslorp (Yape)" width="180">
</a>
