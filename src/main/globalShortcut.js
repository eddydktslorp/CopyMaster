import { globalShortcut } from 'electron'
import { normalizeShortcut } from '../shared/shortcut.js'

export function registerToggleShortcut(accelerator, callback) {
  const normalized = normalizeShortcut(accelerator)
  if (!normalized) throw new Error('La combinación de teclas no es válida.')

  globalShortcut.unregisterAll()
  let registered = false
  try {
    registered = globalShortcut.register(normalized, callback)
  } catch {
    registered = false
  }

  if (!registered) {
    try {
      globalShortcut.unregister(normalized)
    } catch {
      // No hay nada más que liberar.
    }
    throw new Error(`No se pudo usar ${normalized}. Puede estar reservado por otra aplicación.`)
  }

  return normalized
}

export function unregisterGlobalShortcuts() {
  globalShortcut.unregisterAll()
}
