import {
  app,
  BrowserWindow,
  clipboard,
  ipcMain,
  nativeImage,
  protocol,
  screen
} from 'electron'
import fs from 'node:fs'
import { join } from 'node:path'
import {
  APP_ID,
  APP_NAME,
  MAX_IMAGE_DIMENSION,
  SETTING_KEYS,
  WINDOW_LIMITS
} from '../shared/appConfig.js'
import { buildPastePlan } from '../shared/pastePlan.js'
import { normalizeShortcut } from '../shared/shortcut.js'
import { applyAutostart, getAutostartState } from './autostart.js'
import { startClipboardWatcher } from './clipboardWatcher.js'
import { registerToggleShortcut, unregisterGlobalShortcuts } from './globalShortcut.js'
import { setupSnapBehavior } from './snapManager.js'
import { createDataStore } from './store.js'
import { createSystemInput, windowHandleNumber } from './systemInput.js'
import { createTray, destroyTray } from './tray.js'

const PASTE_GAP_MS = 150
const isDevelopment = !app.isPackaged

let mainWindow = null
let dataStore = null
let clipboardWatcher = null
let systemInput = null
let isQuitting = false
let isPasting = false
let overlayActive = false
let currentLayout = 'collapsed'
let targetWindow = null
let suppressBoundsUntil = 0
let geometryTimer = null
let disposeSnap = null
let pendingNotice = null

protocol.registerSchemesAsPrivileged([
  {
    scheme: 'copymaster-media',
    privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true }
  }
])

function configurePortableDataDirectory() {
  const portableDirectory = process.env.PORTABLE_EXECUTABLE_DIR
  if (!portableDirectory) return

  try {
    const directory = join(portableDirectory, 'CopyMasterData')
    fs.mkdirSync(directory, { recursive: true })
    app.setPath('userData', directory)
  } catch {
    // Si la carpeta del portable es de solo lectura, se usa la ubicación normal.
  }
}

configurePortableDataDirectory()

try {
  const runtimeDirectory = join(app.getPath('userData'), 'runtime')
  fs.mkdirSync(runtimeDirectory, { recursive: true })
  app.setPath('sessionData', runtimeDirectory)
} catch {
  // Electron usará su ubicación de sesión predeterminada.
}

function wait(milliseconds) {
  return new Promise((resolve) => setTimeout(resolve, milliseconds))
}

function clamp(value, minimum, maximum) {
  return Math.min(maximum, Math.max(minimum, value))
}

function sendToRenderer(channel, ...args) {
  if (!mainWindow || mainWindow.isDestroyed() || mainWindow.webContents.isDestroyed()) return
  mainWindow.webContents.send(channel, ...args)
}

function sendNotice(message, tone = 'error') {
  if (!mainWindow || mainWindow.webContents.isLoading()) {
    pendingNotice = { message, tone }
    return
  }
  sendToRenderer('ui:notice', { message, tone })
}

function updateTargetFromForeground() {
  if (!systemInput || !mainWindow || mainWindow.isDestroyed()) return
  const foreground = systemInput.getForegroundWindow()
  const ownHandle = windowHandleNumber(mainWindow)
  if (foreground && foreground !== ownHandle && systemInput.isWindow(foreground)) {
    targetWindow = foreground
  }
}

function applyLayout(mode, { force = false } = {}) {
  if (!mainWindow || mainWindow.isDestroyed()) return
  if (!force && mode === currentLayout) return
  if (!['collapsed', 'expanded', 'settings'].includes(mode)) return

  const base = dataStore.getWindowBounds()
  const current = mainWindow.getBounds()
  const display = screen.getDisplayNearestPoint({
    x: Math.round(current.x + current.width / 2),
    y: Math.round(current.y + current.height / 2)
  })
  const workArea = display.workArea

  let width = Math.min(base.width, workArea.width)
  let height = Math.min(base.height, workArea.height)

  if (mode === 'expanded') {
    height = Math.min(Math.max(base.height, WINDOW_LIMITS.expandedHeight), workArea.height)
  } else if (mode === 'settings') {
    width = Math.min(Math.max(base.width, WINDOW_LIMITS.settingsWidth), workArea.width)
    const availableHeight = Math.max(WINDOW_LIMITS.minHeight, workArea.height - 24)
    height = Math.min(Math.max(base.height, WINDOW_LIMITS.settingsHeight), availableHeight)
  }

  const x = clamp(
    base.x ?? Math.round(workArea.x + (workArea.width - width) / 2),
    workArea.x,
    workArea.x + Math.max(0, workArea.width - width)
  )
  const y = clamp(
    base.y ?? workArea.y + 20,
    workArea.y,
    workArea.y + Math.max(0, workArea.height - height)
  )

  currentLayout = mode
  suppressBoundsUntil = Date.now() + 320
  mainWindow.setBounds({ x, y, width, height }, true)
}

function scheduleGeometrySave() {
  if (!mainWindow || mainWindow.isDestroyed()) return
  if (Date.now() < suppressBoundsUntil) return
  if (geometryTimer) clearTimeout(geometryTimer)
  geometryTimer = setTimeout(() => {
    geometryTimer = null
    if (!mainWindow || mainWindow.isDestroyed() || Date.now() < suppressBoundsUntil) return
    const actual = mainWindow.getBounds()
    const patch = { x: actual.x, y: actual.y }

    if (currentLayout === 'collapsed') {
      patch.width = actual.width
      patch.height = actual.height
    } else if (currentLayout === 'expanded') {
      patch.width = actual.width
    }

    dataStore.scheduleWindowBounds(patch)
  }, 160)
}

function hideWindow() {
  if (!mainWindow || mainWindow.isDestroyed()) return
  overlayActive = false
  mainWindow.setAlwaysOnTop(false)
  mainWindow.hide()
  sendToRenderer('ui:closed')
}

function showHistory() {
  if (!mainWindow || mainWindow.isDestroyed()) return
  overlayActive = false
  mainWindow.setAlwaysOnTop(false)
  if (!mainWindow.isVisible()) mainWindow.show()
  applyLayout('expanded')
  mainWindow.focus()
  sendToRenderer('history:opened')
}

function showOverlayFromShortcut() {
  if (!mainWindow || mainWindow.isDestroyed()) return

  updateTargetFromForeground()

  if (mainWindow.isVisible() && overlayActive) {
    hideWindow()
    return
  }

  overlayActive = true
  mainWindow.setAlwaysOnTop(true, 'screen-saver')
  if (!mainWindow.isVisible()) mainWindow.show()
  applyLayout('expanded')
  mainWindow.focus()
  sendToRenderer('overlay:opened')
}

function restoreOverlay() {
  if (!mainWindow || mainWindow.isDestroyed()) return
  if (!mainWindow.isVisible()) mainWindow.show()
  overlayActive = true
  mainWindow.setAlwaysOnTop(true, 'screen-saver')
  applyLayout('expanded')
  mainWindow.focus()
  sendToRenderer('overlay:opened')
}

function showSettings() {
  if (!mainWindow || mainWindow.isDestroyed()) return
  overlayActive = false
  mainWindow.setAlwaysOnTop(false)
  if (!mainWindow.isVisible()) mainWindow.show()
  applyLayout('settings')
  mainWindow.focus()
  sendToRenderer('settings:opened')
}

function toggleTrayWindow() {
  if (!mainWindow || mainWindow.isDestroyed()) return
  if (mainWindow.isVisible()) hideWindow()
  else showHistory()
}

function quitApplication() {
  isQuitting = true
  app.quit()
}

function createWindow() {
  const stored = dataStore.getWindowBounds()
  const workArea = screen.getPrimaryDisplay().workArea
  const width = Math.min(stored.width, workArea.width)
  const height = Math.min(stored.height, workArea.height)
  const x = clamp(
    stored.x ?? Math.round(workArea.x + (workArea.width - width) / 2),
    workArea.x,
    workArea.x + Math.max(0, workArea.width - width)
  )
  const y = clamp(
    stored.y ?? workArea.y + 20,
    workArea.y,
    workArea.y + Math.max(0, workArea.height - height)
  )

  dataStore.updateWindowBounds({ x, y, width, height })

  mainWindow = new BrowserWindow({
    width,
    height,
    x,
    y,
    minWidth: Math.min(WINDOW_LIMITS.minWidth, workArea.width),
    minHeight: WINDOW_LIMITS.minHeight,
    frame: false,
    transparent: true,
    backgroundColor: '#00000000',
    resizable: true,
    maximizable: false,
    fullscreenable: false,
    alwaysOnTop: false,
    skipTaskbar: false,
    hasShadow: true,
    roundedCorners: true,
    backgroundMaterial: 'acrylic',
    show: false,
    title: APP_NAME,
    icon: join(__dirname, '../../resources/icon.png'),
    webPreferences: {
      preload: join(__dirname, '../preload/index.mjs'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: false,
      spellcheck: false,
      devTools: isDevelopment
    }
  })

  currentLayout = 'collapsed'
  suppressBoundsUntil = Date.now() + 250

  if (isDevelopment && process.env.ELECTRON_RENDERER_URL) {
    mainWindow.loadURL(process.env.ELECTRON_RENDERER_URL)
  } else {
    mainWindow.loadFile(join(__dirname, '../renderer/index.html'))
  }

  mainWindow.on('move', scheduleGeometrySave)
  mainWindow.on('resize', scheduleGeometrySave)
  mainWindow.on('blur', () => {
    setTimeout(updateTargetFromForeground, 70)
  })
  mainWindow.on('close', (event) => {
    if (isQuitting) return
    event.preventDefault()
    hideWindow()
  })
  mainWindow.on('closed', () => {
    mainWindow = null
  })

  mainWindow.webContents.setWindowOpenHandler(() => ({ action: 'deny' }))
  mainWindow.webContents.on('will-navigate', (event) => event.preventDefault())

  mainWindow.once('ready-to-show', () => {
    if (process.argv.includes('--hidden')) return
    mainWindow.show()
    mainWindow.focus()
  })

  mainWindow.webContents.on('did-finish-load', () => {
    if (pendingNotice) {
      sendToRenderer('ui:notice', pendingNotice)
      pendingNotice = null
    }
    startWatcherIfNeeded()
  })

  disposeSnap = setupSnapBehavior(mainWindow, {
    getWorkArea: (bounds) => screen.getDisplayNearestPoint({ x: bounds.x, y: bounds.y }).workArea,
    isPaused: () => Date.now() < suppressBoundsUntil,
    onSnapped: (bounds) => dataStore.scheduleWindowBounds({ x: bounds.x, y: bounds.y })
  })
}

function startWatcherIfNeeded() {
  if (clipboardWatcher) return

  clipboardWatcher = startClipboardWatcher({
    onText(text) {
      try {
        const clip = dataStore.addTextClip(text)
        if (clip) sendToRenderer('clips:added', clip)
      } catch {
        sendNotice('No se pudo guardar el texto copiado.')
      }
    },
    onImage(image, png) {
      try {
        const prepared = prepareImage(image, png)
        if (!prepared) return
        const clip = dataStore.addImageClip(prepared.png, prepared)
        if (clip) sendToRenderer('clips:added', clip)
      } catch {
        sendNotice('No se pudo guardar la imagen copiada.')
      }
    }
  })
}

function prepareImage(image, png) {
  const size = image.getSize()
  if (!size.width || !size.height) return null

  if (Math.max(size.width, size.height) <= MAX_IMAGE_DIMENSION) {
    return { png, width: size.width, height: size.height }
  }

  const scale = MAX_IMAGE_DIMENSION / Math.max(size.width, size.height)
  const resized = image.resize({
    width: Math.max(1, Math.round(size.width * scale)),
    height: Math.max(1, Math.round(size.height * scale)),
    quality: 'good'
  })
  const resizedSize = resized.getSize()
  return { png: resized.toPNG(), width: resizedSize.width, height: resizedSize.height }
}

function clipImage(clip) {
  const mediaPath = dataStore.getMediaPath(clip.id)
  if (!mediaPath) return null
  const image = nativeImage.createFromPath(mediaPath)
  return image.isEmpty() ? null : image
}

function copyClipToClipboard(id) {
  const clip = dataStore.getClips().find((candidate) => candidate.id === id)
  if (!clip) return { ok: false, error: 'El fragmento ya no existe.' }

  try {
    if (clip.type === 'image') {
      const image = clipImage(clip)
      if (!image) return { ok: false, error: 'No se pudo leer la imagen guardada.' }
      clipboard.writeImage(image)
      clipboardWatcher?.ignoreWrittenImage()
    } else {
      clipboard.writeText(clip.content)
      clipboardWatcher?.ignoreWrittenText(clip.content)
    }
    return { ok: true }
  } catch {
    return { ok: false, error: 'No se pudo escribir en el portapapeles.' }
  }
}

async function pasteClips(ids) {
  if (isPasting) return { ok: false, error: 'Ya se está pegando una selección.' }
  if (!Array.isArray(ids) || ids.length === 0) {
    return { ok: false, error: 'Selecciona al menos un fragmento.' }
  }
  if (!systemInput?.available) {
    return { ok: false, error: 'El pegado automático solo está disponible en Windows.' }
  }

  const byId = new Map(dataStore.getClips().map((clip) => [clip.id, clip]))
  const ordered = ids.map((id) => byId.get(id))
  if (ordered.some((clip) => !clip)) {
    return { ok: false, error: 'Alguno de los fragmentos seleccionados ya no está disponible.' }
  }

  if (!systemInput.isWindow(targetWindow)) {
    return {
      ok: false,
      error: 'Abre CopyMaster con el atajo desde la aplicación de destino y vuelve a intentarlo.'
    }
  }

  isPasting = true
  const currentSettings = dataStore.getSettings()
  const plan = buildPastePlan(ordered, currentSettings)
  let pastedClips = 0

  try {
    hideWindow()
    await wait(130)

    const focused = await systemInput.focusWindow(targetWindow)
    if (!focused) {
      restoreOverlay()
      return {
        ok: false,
        error: 'Windows no permitió enfocar la aplicación de destino. Haz clic en ella y vuelve a abrir CopyMaster con el atajo.'
      }
    }

    for (const operation of plan) {
      if (isQuitting) break

      if (operation.type === 'image') {
        const image = clipImage(operation.clip)
        if (!image) throw new Error('No se pudo leer una de las imágenes seleccionadas.')
        clipboard.writeImage(image)
        clipboardWatcher?.ignoreWrittenImage()
        await wait(70)
        await systemInput.sendCtrlV()
        await wait(PASTE_GAP_MS)
        pastedClips += 1
      } else {
        clipboard.writeText(operation.text)
        clipboardWatcher?.ignoreWrittenText(operation.text)
        await wait(50)
        await systemInput.sendCtrlV()
        await wait(PASTE_GAP_MS)
        if (!operation.separator) pastedClips += 1
      }
    }

    if (isQuitting) return { ok: false, error: 'Pegado interrumpido.' }
    return { ok: true, count: pastedClips }
  } catch (error) {
    try {
      restoreOverlay()
    } catch {
      // La ventana pudo haberse cerrado durante el proceso.
    }
    return {
      ok: false,
      error: `No se completó el pegado (${pastedClips} de ${ordered.length}): ${error.message}`
    }
  } finally {
    isPasting = false
  }
}

function settingsResponse() {
  return {
    settings: dataStore.getSettings(),
    runtime: {
      version: app.getVersion(),
      autostart: getAutostartState()
    }
  }
}

function updateSettingsFromRenderer(patch) {
  if (!patch || typeof patch !== 'object' || Array.isArray(patch)) {
    return { ok: false, error: 'Solicitud de ajustes no válida.' }
  }

  const allowedPatch = Object.fromEntries(
    Object.entries(patch).filter(([key]) => SETTING_KEYS.includes(key))
  )
  const previous = dataStore.getSettings()
  let shortcutChanged = false
  let autostartChanged = false

  if ('shortcutToggle' in allowedPatch) {
    const normalized = normalizeShortcut(allowedPatch.shortcutToggle)
    if (!normalized) {
      return { ok: false, error: 'La combinación debe incluir al menos un modificador y una tecla.' }
    }
    allowedPatch.shortcutToggle = normalized

    if (normalized !== previous.shortcutToggle) {
      try {
        registerToggleShortcut(normalized, showOverlayFromShortcut)
        shortcutChanged = true
      } catch (error) {
        try {
          registerToggleShortcut(previous.shortcutToggle, showOverlayFromShortcut)
        } catch {
          // El atajo anterior tampoco pudo recuperarse; se avisará al usuario.
        }
        return { ok: false, error: error.message }
      }
    }
  }

  if ('autostart' in allowedPatch) {
    const state = applyAutostart(Boolean(allowedPatch.autostart))
    if (!state.available) {
      allowedPatch.autostart = false
    } else {
      allowedPatch.autostart = state.enabled
      autostartChanged = state.enabled !== previous.autostart
      if (Boolean(patch.autostart) !== state.enabled) {
        return {
          ok: false,
          error: state.error
            ? `Windows no confirmó el inicio automático: ${state.error}`
            : 'Windows no confirmó el cambio de inicio automático.'
        }
      }
    }
  }

  try {
    dataStore.updateSettings(allowedPatch)
  } catch {
    if (shortcutChanged) {
      try {
        registerToggleShortcut(previous.shortcutToggle, showOverlayFromShortcut)
      } catch {
        sendNotice('No se pudo restaurar el atajo anterior.')
      }
    }
    if (autostartChanged) applyAutostart(previous.autostart)
    return { ok: false, error: 'No se pudieron guardar los ajustes.' }
  }

  return { ok: true, ...settingsResponse() }
}

function registerIPC() {
  ipcMain.handle('settings:get', () => settingsResponse())
  ipcMain.handle('settings:update', (_, patch) => updateSettingsFromRenderer(patch))

  ipcMain.handle('clips:list', () => dataStore.getClips())
  ipcMain.handle('clips:remove', (_, id) => {
    if (typeof id !== 'string') return false
    return dataStore.removeClip(id)
  })
  ipcMain.handle('clips:clear', () => dataStore.clearClips())
  ipcMain.handle('clips:copy', (_, id) => copyClipToClipboard(id))
  ipcMain.handle('clips:paste', (_, ids) => pasteClips(ids))

  ipcMain.on('window:minimize', () => mainWindow?.minimize())
  ipcMain.on('window:hide', () => hideWindow())
  ipcMain.on('window:set-layout', (_, mode) => {
    if (!['collapsed', 'expanded', 'settings'].includes(mode)) return
    if (mode === 'settings' || mode === 'collapsed') {
      overlayActive = false
      mainWindow?.setAlwaysOnTop(false)
    }
    applyLayout(mode)
  })
  ipcMain.on('window:set-overlay-mode', (_, enabled) => {
    overlayActive = Boolean(enabled)
    mainWindow?.setAlwaysOnTop(overlayActive, 'screen-saver')
  })
  ipcMain.on('window:exit-overlay', () => hideWindow())
  ipcMain.handle('window:set-base-height', (_, height) => {
    if (!Number.isFinite(height)) return null
    const next = Math.round(clamp(height, WINDOW_LIMITS.minHeight, WINDOW_LIMITS.maxBaseHeight))
    dataStore.scheduleWindowBounds({ height: next }, 120)
    if (currentLayout === 'collapsed') applyLayout('collapsed', { force: true })
    return next
  })
  ipcMain.on('app:quit', quitApplication)
}

async function boot() {
  app.setAppUserModelId(APP_ID)
  dataStore = createDataStore(app.getPath('userData'))
  systemInput = await createSystemInput()

  const initialSettings = dataStore.getSettings()
  if (app.isPackaged) {
    const actual = applyAutostart(initialSettings.autostart)
    if (actual.enabled !== initialSettings.autostart) {
      dataStore.updateSettings({ autostart: actual.enabled })
    }
  }

  registerIPC()
  createWindow()

  protocol.handle('copymaster-media', async (request) => {
    try {
      const url = new URL(request.url)
      const id = decodeURIComponent(url.pathname.replace(/^\/+/, ''))
      const mediaPath = dataStore.getMediaPath(id)
      if (!mediaPath) return new Response('No encontrado', { status: 404 })
      const image = await fs.promises.readFile(mediaPath)
      return new Response(image, {
        status: 200,
        headers: { 'content-type': 'image/png', 'cache-control': 'no-store' }
      })
    } catch {
      return new Response('No encontrado', { status: 404 })
    }
  })

  createTray({
    onToggle: toggleTrayWindow,
    onShowHistory: showHistory,
    onOpenSettings: showSettings,
    onQuit: quitApplication
  })

  try {
    registerToggleShortcut(dataStore.getSettings().shortcutToggle, showOverlayFromShortcut)
  } catch (error) {
    sendNotice(`${error.message} Puedes elegir otro atajo en Ajustes.`)
  }
}

if (!app.requestSingleInstanceLock()) {
  app.quit()
} else {
  app.on('second-instance', () => showHistory())
  app.whenReady().then(boot)

  app.on('activate', () => showHistory())

  app.on('window-all-closed', () => {
    if (process.platform !== 'darwin') app.quit()
  })

  app.on('before-quit', () => {
    isQuitting = true
    if (geometryTimer) clearTimeout(geometryTimer)
    disposeSnap?.()
    disposeSnap = null
    clipboardWatcher?.stop()
    clipboardWatcher = null
    unregisterGlobalShortcuts()
    destroyTray()
    try {
      dataStore?.flush()
    } catch {
      // La aplicación ya está terminando.
    }
  })
}
