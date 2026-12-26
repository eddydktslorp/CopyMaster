import fs from 'node:fs'
import { join } from 'node:path'
import { app, shell } from 'electron'

function executablePath() {
  // En el portable, process.execPath apunta a la carpeta temporal extraída.
  return process.env.PORTABLE_EXECUTABLE_FILE || process.execPath
}

function startupShortcutPath() {
  return join(
    app.getPath('appData'),
    'Microsoft',
    'Windows',
    'Start Menu',
    'Programs',
    'Startup',
    'CopyMaster.lnk'
  )
}

/**
 * Usa un acceso directo en la carpeta Inicio del usuario. Es una alternativa
 * nativa y fiable para instalación y modo portable, sin tocar el Registro ni
 * depender de que process.execPath sea permanente.
 */
export function applyAutostart(enabled) {
  if (!app.isPackaged) {
    return { available: false, enabled: false }
  }

  const shortcut = startupShortcutPath()
  try {
    if (enabled) {
      const created = shell.writeShortcutLink(shortcut, 'create', {
        target: executablePath(),
        args: '--hidden',
        description: 'Abrir CopyMaster en segundo plano',
        icon: executablePath(),
        iconIndex: 0,
        appUserModelId: 'com.eddydktslorp.copymaster'
      })
      return { available: true, enabled: created && fs.existsSync(shortcut) }
    }

    fs.rmSync(shortcut, { force: true })
    return { available: true, enabled: false }
  } catch (error) {
    return { available: true, enabled: fs.existsSync(shortcut), error: error.message }
  }
}

export function getAutostartState() {
  if (!app.isPackaged) return { available: false, enabled: false }
  return { available: true, enabled: fs.existsSync(startupShortcutPath()) }
}
