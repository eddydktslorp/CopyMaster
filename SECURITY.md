# Seguridad y privacidad

CopyMaster funciona completamente en local y no tiene funciones de red,
telemetría ni cuentas de usuario.

- Los textos se guardan en `data.json` y las imágenes en `media/`.
- En la edición portable esos archivos viven en `CopyMasterData/`, junto al
  ejecutable. En la instalada se usa el directorio de datos de usuario de
  Windows para `CopyMaster`.
- El historial no está cifrado. No guardes contraseñas, tokens ni información
  sensible que no quieras conservar en texto plano en tu equipo.
- El pegado automático escribe en el portapapeles y envía `Ctrl+V` a la última
  aplicación externa enfocada. Windows impide enviar entrada a ventanas
  elevadas desde un proceso que no lo está.

Para informar de una vulnerabilidad, usa el apartado **Security → Report a
vulnerability** del repositorio en lugar de abrir un asunto público.
