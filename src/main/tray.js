import { Menu, Tray, nativeImage } from 'electron'
import { join } from 'node:path'
import { APP_NAME } from '../shared/appConfig.js'

let tray = null

function trayIcon() {
  const icon = nativeImage.createFromPath(join(__dirname, '../../resources/icon.png'))
  return icon.isEmpty() ? nativeImage.createEmpty() : icon.resize({ width: 16, height: 16 })
}

export function createTray({ onToggle, onShowHistory, onOpenSettings, onQuit }) {
  if (tray) return tray

  tray = new Tray(trayIcon())
  tray.setToolTip(`${APP_NAME} · portapapeles multiposición`)
  tray.setContextMenu(Menu.buildFromTemplate([
    { label: 'Mostrar CopyMaster', click: onShowHistory },
    { label: 'Ajustes', click: onOpenSettings },
    { type: 'separator' },
    { label: 'Salir de CopyMaster', click: onQuit }
  ]))
  tray.on('click', onToggle)
  tray.on('double-click', onShowHistory)

  return tray
}

export function destroyTray() {
  tray?.destroy()
  tray = null
}
