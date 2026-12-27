# Seguridad y privacidad

CopyMaster 2.0 funciona completamente en local y no tiene funciones de red,
telemetría ni cuentas de usuario.

- Los textos se guardan en `CopyMasterData/data.json` y las imágenes en
  `CopyMasterData/media/`, junto al ejecutable. Si esa carpeta no es escribible,
  se usa `%APPDATA%\CopyMaster`.
- El historial no está cifrado. No guardes contraseñas, tokens ni información
  sensible que no quieras conservar en texto plano en tu equipo.
- El pegado automático escribe en el portapapeles y envía `Ctrl+V` a la última
  aplicación externa enfocada. Windows impide enviar entrada a ventanas
  elevadas desde un proceso que no está elevado.
- El instalador detiene una instancia anterior de `CopyMaster.exe` antes de
  reemplazar archivos y no borra el historial al desinstalar.
- El inicio automático solo escribe en el perfil del usuario: primero en
  `HKCU\...\Run` y, si una política lo bloquea, mediante `CopyMaster.vbs` en la
  carpeta Inicio.

Para informar de una vulnerabilidad, usa el apartado **Security → Report a
vulnerability** del repositorio en lugar de abrir un asunto público.
