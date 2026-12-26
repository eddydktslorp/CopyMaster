import { createHash, randomUUID } from 'node:crypto'
import fs from 'node:fs'
import path from 'node:path'
import {
  BACKGROUND_STYLES,
  DEFAULT_SETTINGS,
  MAX_CLIPS,
  PREVIEW_LENGTH,
  THEME_IDS,
  WINDOW_DEFAULTS,
  WINDOW_LIMITS
} from '../shared/appConfig.js'
import { normalizeShortcut } from '../shared/shortcut.js'

const STORE_VERSION = 1
const ACCENT_PATTERN = /^#[0-9a-f]{6}$/i

function clamp(value, min, max) {
  return Math.min(max, Math.max(min, value))
}

function numberOr(value, fallback) {
  return typeof value === 'number' && Number.isFinite(value) ? value : fallback
}

function cloneDefaults() {
  return {
    version: STORE_VERSION,
    settings: { ...DEFAULT_SETTINGS },
    windowBounds: { ...WINDOW_DEFAULTS },
    clips: []
  }
}

export function sanitizeSettings(input = {}) {
  const source = input && typeof input === 'object' ? input : {}
  const settings = { ...DEFAULT_SETTINGS }

  if (THEME_IDS.includes(source.theme)) settings.theme = source.theme
  if (typeof source.transparency === 'number' && Number.isFinite(source.transparency)) {
    settings.transparency = clamp(source.transparency, 0.35, 1)
  }
  if (typeof source.blur === 'number' && Number.isFinite(source.blur)) {
    settings.blur = Math.round(clamp(source.blur, 0, 40))
  }
  if (typeof source.accentColor === 'string' && ACCENT_PATTERN.test(source.accentColor)) {
    settings.accentColor = source.accentColor.toLowerCase()
  }
  if (BACKGROUND_STYLES.includes(source.backgroundStyle)) {
    settings.backgroundStyle = source.backgroundStyle
  }

  for (const key of ['pasteSpacing', 'pasteNewline', 'autostart']) {
    if (typeof source[key] === 'boolean') settings[key] = source[key]
  }

  const shortcut = normalizeShortcut(source.shortcutToggle)
  if (shortcut) settings.shortcutToggle = shortcut

  return settings
}

export function sanitizeWindowBounds(input = {}) {
  const source = input && typeof input === 'object' ? input : {}
  const bounds = { ...WINDOW_DEFAULTS }

  if (typeof source.x === 'number' && Number.isFinite(source.x)) bounds.x = Math.round(source.x)
  if (typeof source.y === 'number' && Number.isFinite(source.y)) bounds.y = Math.round(source.y)
  if (typeof source.width === 'number' && Number.isFinite(source.width)) {
    bounds.width = Math.round(clamp(source.width, WINDOW_LIMITS.minWidth, 1600))
  }
  if (typeof source.height === 'number' && Number.isFinite(source.height)) {
    bounds.height = Math.round(clamp(source.height, WINDOW_LIMITS.minHeight, WINDOW_LIMITS.maxBaseHeight))
  }

  return bounds
}

function previewFor(text) {
  return text.length > PREVIEW_LENGTH ? `${text.slice(0, PREVIEW_LENGTH)}…` : text
}

function safeMediaName(id) {
  return `${id}.png`
}

/**
 * Almacén local y sin dependencias de Electron para facilitar las pruebas.
 * Los textos viven en data.json; las imágenes se guardan como PNG en media/.
 */
export function createDataStore(directory) {
  const root = path.resolve(directory)
  const dataFile = path.join(root, 'data.json')
  const mediaDirectory = path.join(root, 'media')
  fs.mkdirSync(mediaDirectory, { recursive: true })

  function writeState(state) {
    const temporary = `${dataFile}.${process.pid}.tmp`
    fs.writeFileSync(temporary, JSON.stringify(state, null, 2), 'utf8')
    try {
      fs.renameSync(temporary, dataFile)
    } catch {
      fs.copyFileSync(temporary, dataFile)
      fs.rmSync(temporary, { force: true })
    }
  }

  function publicClip(clip) {
    if (clip.type === 'image') {
      return {
        id: clip.id,
        type: 'image',
        content: `copymaster-media://clip/${clip.id}`,
        preview: '',
        timestamp: clip.timestamp,
        width: clip.width,
        height: clip.height
      }
    }
    return {
      id: clip.id,
      type: 'text',
      content: clip.content,
      preview: clip.preview,
      timestamp: clip.timestamp
    }
  }

  function validStoredClip(clip) {
    if (!clip || typeof clip.id !== 'string' || typeof clip.type !== 'string') return false
    if (typeof clip.timestamp !== 'number' || !Number.isFinite(clip.timestamp)) return false

    if (clip.type === 'text') {
      return typeof clip.content === 'string' && clip.content.length > 0
    }
    if (clip.type === 'image') {
      return clip.mediaFile === safeMediaName(clip.id)
        && fs.existsSync(path.join(mediaDirectory, clip.mediaFile))
    }
    return false
  }

  function normalizeLoadedState(raw) {
    const migratedShortcut = raw?.shortcuts?.toggle ?? raw?.settings?.shortcutToggle
    const settings = sanitizeSettings({
      ...(raw?.settings && typeof raw.settings === 'object' ? raw.settings : {}),
      ...(migratedShortcut ? { shortcutToggle: migratedShortcut } : {})
    })
    const windowBounds = sanitizeWindowBounds(raw?.windowBounds)

    const clips = Array.isArray(raw?.clips)
      ? raw.clips.filter(validStoredClip).slice(0, MAX_CLIPS).map((clip) => {
          if (clip.type === 'text') {
            return {
              id: clip.id,
              type: 'text',
              content: clip.content,
              preview: previewFor(clip.content),
              timestamp: clip.timestamp
            }
          }
          return {
            id: clip.id,
            type: 'image',
            mediaFile: clip.mediaFile,
            timestamp: clip.timestamp,
            width: numberOr(clip.width, 0),
            height: numberOr(clip.height, 0),
            hash: typeof clip.hash === 'string' ? clip.hash : null
          }
        })
      : []

    return { version: STORE_VERSION, settings, windowBounds, clips }
  }

  function load() {
    if (!fs.existsSync(dataFile)) return cloneDefaults()
    try {
      const raw = JSON.parse(fs.readFileSync(dataFile, 'utf8'))
      return normalizeLoadedState(raw)
    } catch {
      try {
        fs.renameSync(dataFile, `${dataFile}.corrupt-${Date.now()}`)
      } catch {
        // Si no se puede conservar una copia, seguimos con un almacén limpio.
      }
      return cloneDefaults()
    }
  }

  let state = load()
  let boundsWriteTimer = null

  function persist() {
    writeState(state)
  }

  function removeMedia(clip) {
    if (clip?.type !== 'image' || !clip.mediaFile) return
    try {
      fs.rmSync(path.join(mediaDirectory, clip.mediaFile), { force: true })
    } catch {
      // Un archivo bloqueado no debe impedir que el historial siga funcionando.
    }
  }

  function cleanupOrphanMedia() {
    const referenced = new Set(state.clips.map((clip) => clip.mediaFile).filter(Boolean))
    try {
      for (const entry of fs.readdirSync(mediaDirectory)) {
        if (entry.endsWith('.png') && !referenced.has(entry)) {
          fs.rmSync(path.join(mediaDirectory, entry), { force: true })
        }
      }
    } catch {
      // La limpieza es oportunista.
    }
  }

  function trimToLimit() {
    while (state.clips.length > MAX_CLIPS) removeMedia(state.clips.pop())
  }

  cleanupOrphanMedia()

  return {
    getSettings() {
      return { ...state.settings }
    },

    updateSettings(patch) {
      state.settings = sanitizeSettings({ ...state.settings, ...patch })
      persist()
      return { ...state.settings }
    },

    getWindowBounds() {
      return { ...state.windowBounds }
    },

    updateWindowBounds(patch) {
      state.windowBounds = sanitizeWindowBounds({ ...state.windowBounds, ...patch })
      if (boundsWriteTimer) {
        clearTimeout(boundsWriteTimer)
        boundsWriteTimer = null
      }
      persist()
      return { ...state.windowBounds }
    },

    scheduleWindowBounds(patch, delay = 180) {
      state.windowBounds = sanitizeWindowBounds({ ...state.windowBounds, ...patch })
      if (boundsWriteTimer) clearTimeout(boundsWriteTimer)
      boundsWriteTimer = setTimeout(() => {
        boundsWriteTimer = null
        try {
          persist()
        } catch {
          // Los cambios de posición no deben cerrar la aplicación.
        }
      }, delay)
    },

    getClips() {
      return state.clips.map(publicClip)
    },

    getMediaPath(id) {
      const clip = state.clips.find((candidate) => candidate.id === id && candidate.type === 'image')
      return clip ? path.join(mediaDirectory, clip.mediaFile) : null
    },

    addTextClip(text) {
      if (typeof text !== 'string' || text.length === 0) return null
      const timestamp = Date.now()
      const existingIndex = state.clips.findIndex(
        (clip) => clip.type === 'text' && clip.content === text
      )

      if (existingIndex !== -1) {
        const [existing] = state.clips.splice(existingIndex, 1)
        existing.timestamp = timestamp
        state.clips.unshift(existing)
        persist()
        return publicClip(existing)
      }

      const clip = {
        id: randomUUID(),
        type: 'text',
        content: text,
        preview: previewFor(text),
        timestamp
      }
      state.clips.unshift(clip)
      trimToLimit()
      persist()
      return publicClip(clip)
    },

    addImageClip(pngBuffer, metadata = {}) {
      if (!Buffer.isBuffer(pngBuffer) || pngBuffer.length === 0) return null
      const hash = createHash('sha256').update(pngBuffer).digest('hex')
      const timestamp = Date.now()
      const existingIndex = state.clips.findIndex(
        (clip) => clip.type === 'image' && clip.hash === hash
      )

      if (existingIndex !== -1) {
        const [existing] = state.clips.splice(existingIndex, 1)
        existing.timestamp = timestamp
        state.clips.unshift(existing)
        persist()
        return publicClip(existing)
      }

      const id = randomUUID()
      const mediaFile = safeMediaName(id)
      const clip = {
        id,
        type: 'image',
        mediaFile,
        timestamp,
        width: numberOr(metadata.width, 0),
        height: numberOr(metadata.height, 0),
        hash
      }

      fs.writeFileSync(path.join(mediaDirectory, mediaFile), pngBuffer)
      state.clips.unshift(clip)
      trimToLimit()
      persist()
      return publicClip(clip)
    },

    removeClip(id) {
      const index = state.clips.findIndex((clip) => clip.id === id)
      if (index === -1) return false
      const [removed] = state.clips.splice(index, 1)
      removeMedia(removed)
      persist()
      return true
    },

    clearClips() {
      for (const clip of state.clips) removeMedia(clip)
      state.clips = []
      persist()
      return true
    },

    flush() {
      if (boundsWriteTimer) {
        clearTimeout(boundsWriteTimer)
        boundsWriteTimer = null
      }
      persist()
    }
  }
}
