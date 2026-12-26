# CopyMaster

**Portapapeles multiposición para Windows.** Copia fragmentos de cualquier
cantidad de aplicaciones, elige en qué orden usarlos y pégalos uno tras otro
sin volver a las fuentes.

> Autor: **eddydktslorp** · Licencia MIT

![Barra principal con historial de textos e imágenes](docs/screenshots/main.png)

<sub>También puedes ver el [modo de selección ordenada](docs/screenshots/choose-mode.png) y el [panel de ajustes](docs/screenshots/settings.png).</sub>

## Qué hace

- Captura texto e imágenes de forma automática mientras está abierto.
- Conserva los últimos **100 fragmentos** de forma persistente entre reinicios.
- Evita duplicados: volver a copiar algo lo mueve al inicio del historial.
- Abre un overlay siempre disponible con `Alt + V` (atajo configurable).
- Permite **copiar** un fragmento recuperado o **pegarlo** en la aplicación de destino.
- Incluye **Modo elegir** para seleccionar varios fragmentos en un orden concreto.
  Las tarjetas muestran el número de orden y el pegado respeta la selección.
- Permite añadir un espacio, un salto de línea o ambos **entre fragmentos**.
- Personaliza tema, opacidad, desenfoque, color de acento y estilo de fondo.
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
   `Ctrl + V` por cada fragmento de la cola.
5. Vuelve a pulsar el atajo o `Esc` para cerrar el overlay.

Si abres la barra desde la bandeja o el icono de la aplicación, un clic normal
**copia** el fragmento al portapapeles; no lo pega en otra ventana.

### Elegir varios y pegar en secuencia

- El orden de pegado es el orden en que haces clic en las tarjetas, no el orden
  cronológico del historial.
- Volver a hacer clic en una tarjeta seleccionada la quita de la cola.
- Si un fragmento ya no existe, se avisa y no se inicia el pegado.
- Los separadores se insertan **solo entre elementos**, nunca al final.
- Para pegar en otra ventana, la aplicación de destino debe haber sido la última
  ventana externa enfocada antes de abrir el overlay. La forma recomendada es
  pulsar el atajo global desde el campo de destino.
- Windows no permite que una aplicación normal envíe entrada a ventanas
  ejecutadas como administrador. En ese caso hay que ejecutar CopyMaster con el
  mismo nivel de permisos.

## Instalación y versiones

Las versiones publicadas incluyen:

- **`CopyMaster-Portable-<versión>-x64.exe`**: un único ejecutable que no se
  instala. Guarda sus datos en `CopyMasterData/`, junto al archivo.
- **`CopyMaster-Setup-<versión>-x64.exe`**: instalador con acceso directo en
  escritorio y menú Inicio. Los datos se guardan en el directorio de usuario de
  Windows de la aplicación.

Los ejecutables no están firmados digitalmente con un certificado de pago.
Windows SmartScreen puede mostrar un aviso la primera vez; comprueba que el
archivo procede de este repositorio antes de ejecutarlo.

### Ubicación de los datos

| Edición | Datos |
| --- | --- |
| Portable | `CopyMasterData/data.json` y `CopyMasterData/media/` junto al `.exe` |
| Instalada | Directorio `userData` de Electron para CopyMaster |

El historial se guarda sin cifrar. No está pensado para almacenar contraseñas,
claves ni secretos.

## Desarrollo

Requisitos: Windows 10/11 x64, Node.js `^20.19.0` o `>=22.12.0` y npm.

```bash
npm ci
npm run dev
```

Comandos disponibles:

| Comando | Resultado |
| --- | --- |
| `npm run dev` | Aplicación con recarga en caliente |
| `npm run build` | Compila `out/main`, `out/preload` y `out/renderer` |
| `npm start` | Ejecuta la compilación de producción |
| `npm test` | Pruebas unitarias con el runner de Node.js |
| `npm run icons` | Regenera `resources/icon.png` e `icon.ico` desde el SVG |
| `npm run dist:portable` | Genera solo el `.exe` portable |
| `npm run dist:installer` | Genera solo el instalador NSIS |
| `npm run dist` | Genera ambas variantes en `dist/` |

`npm run build` no descarga dependencias. La primera instalación de Electron
puede tardar hasta unos minutos. El empaquetado se realiza con
`electron-builder`; no requiere Visual Studio porque Koffi usa binarios N-API
precompilados.

## Arquitectura

```text
src/
├── shared/               Constantes, atajos y planificación del pegado
├── main/
│   ├── index.js          Ventana, IPC, cola de pegado y ciclo de vida
│   ├── store.js          Persistencia JSON + imágenes sin Electron (testeable)
│   ├── clipboardWatcher.js
│   ├── systemInput.js    Foco y Ctrl + V globales mediante Win32/Koffi
│   ├── globalShortcut.js
│   ├── snapManager.js
│   ├── autostart.js
│   └── tray.js
├── preload/index.js      Puente limitado y tipado para el renderer
└── renderer/
    ├── store/            Zustand: clips, ajustes y avisos
    ├── components/       Barra, tarjetas, ajustes, confirmaciones y avisos
    └── styles/           Temas y variables CSS
```

Decisiones importantes:

- El proceso principal es la fuente de verdad de ajustes e historial; el
  renderer no tiene acceso a Node ni a IPC arbitrario.
- La cola de pegado se calcula con una función pura:
  `buildPastePlan(clips, ajustes)`.
- Los textos viven en `data.json`; las imágenes se guardan como PNG y se sirven
  al renderer mediante el protocolo interno `copymaster-media://`.
- Koffi permite llamar a `user32.dll` para recuperar el foco de la última
  ventana externa y enviar `Ctrl + V` sin un ejecutable auxiliar.
- Las escrituras propias de CopyMaster se marcan para que el observador no las
  capture como contenido nuevo del usuario.
- Las ventanas acopladas usan `workArea`, que ya excluye la barra de tareas.
- El historial se limita a 100 elementos y elimina los archivos de imagen
  asociados cuando se borra o se supera el límite.
- El inicio con Windows se gestiona con un acceso directo en la carpeta Inicio
  del usuario, por lo que funciona igual en la edición instalada y en la
  portable sin escribir en el Registro.

## Publicar en GitHub

El repositorio ya incluye `.gitignore`, licencia, configuración de
`electron-builder` y un flujo de trabajo en `.github/workflows/build.yml`.

1. Crea un repositorio vacío llamado `copymaster` en la cuenta `eddydktslorp`.
2. Sube este directorio a la rama `main`:

   ```bash
   git remote add origin https://github.com/eddydktslorp/copymaster.git
   git push -u origin main
   ```

3. Para publicar una versión, crea y sube una etiqueta:

   ```bash
   git tag v1.0.0
   git push origin v1.0.0
   ```

El flujo de trabajo ejecuta las pruebas, compila la aplicación, sube los dos
ejecutables como artefactos y crea una release de GitHub con ellos.

## Autoría y licencia

CopyMaster fue desarrollado por **eddydktslorp** y se distribuye bajo la
[licencia MIT](LICENSE).
