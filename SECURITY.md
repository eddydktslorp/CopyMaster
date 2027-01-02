# Seguridad y privacidad

CopyMaster 1.1.0 funciona en local y solo usa la red cuando el usuario pulsa
**Buscar actualizaciones** o **Descargar actualización** en Ajustes → Sistema.
No hay telemetría, cuentas de usuario ni consultas en segundo plano.

- Los textos se guardan en `CopyMasterData/data.json` y las imágenes en
  `CopyMasterData/media/`, junto al ejecutable. Si esa carpeta no es escribible,
  se usa `%APPDATA%\CopyMaster`.
- El historial no está cifrado. No guardes contraseñas, tokens ni información
  sensible que no quieras conservar en texto plano en tu equipo.
- El pegado automático escribe en el portapapeles y envía `Ctrl+V` a la última
  aplicación externa enfocada. Windows impide enviar entrada a ventanas
  elevadas desde un proceso que no está elevado.
- El núcleo Rust `copymaster-core.exe` se incluye dentro de `CopyMaster.exe` y
  se extrae a `%LOCALAPPDATA%\CopyMaster\Core\`; solo acepta los comandos
  `send-ctrl-v` y `--version`. La comprobación de actualizaciones descarga
  únicamente los activos HTTPS del repositorio y exige el SHA-256 de
  `update.json`.
- El QR de apoyo es el recurso público de Yape de eddydktslorp. La app no
  incluye números de teléfono ni datos personales del autor.
- Las exportaciones de respaldo `.cmbackup.json` son texto local sin cifrar y
  contienen el historial y las imágenes en base64. Guárdalas en un lugar
  privado; la app no las envía a la red.
- El instalador detiene instancias anteriores de `CopyMaster.exe` y de los
  portables conocidos antes de
  reemplazar archivos y no borra el historial al desinstalar.
- El inicio automático solo escribe en el perfil del usuario: primero en
  `HKCU\...\Run` y, si una política lo bloquea, mediante `CopyMaster.vbs` en la
  carpeta Inicio.

Para informar de una vulnerabilidad, usa el apartado **Security → Report a
vulnerability** del repositorio en lugar de abrir un asunto público.
