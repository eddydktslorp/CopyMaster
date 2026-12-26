import { contextBridge, ipcRenderer } from 'electron'

function subscribe(channel, callback) {
  if (typeof callback !== 'function') return () => {}
  const handler = (_, payload) => callback(payload)
  ipcRenderer.on(channel, handler)
  return () => ipcRenderer.removeListener(channel, handler)
}

const api = {
  settings: {
    get: () => ipcRenderer.invoke('settings:get'),
    update: (patch) => ipcRenderer.invoke('settings:update', patch)
  },

  clips: {
    list: () => ipcRenderer.invoke('clips:list'),
    remove: (id) => ipcRenderer.invoke('clips:remove', id),
    clear: () => ipcRenderer.invoke('clips:clear'),
    copy: (id) => ipcRenderer.invoke('clips:copy', id),
    paste: (ids) => ipcRenderer.invoke('clips:paste', ids)
  },

  window: {
    minimize: () => ipcRenderer.send('window:minimize'),
    hide: () => ipcRenderer.send('window:hide'),
    setLayout: (mode) => ipcRenderer.send('window:set-layout', mode),
    setOverlayMode: (enabled) => ipcRenderer.send('window:set-overlay-mode', Boolean(enabled)),
    exitOverlay: () => ipcRenderer.send('window:exit-overlay'),
    setBaseHeight: (height) => ipcRenderer.invoke('window:set-base-height', height),
    quit: () => ipcRenderer.send('app:quit')
  },

  onClipAdded: (callback) => subscribe('clips:added', callback),
  onOverlayOpened: (callback) => subscribe('overlay:opened', callback),
  onHistoryOpened: (callback) => subscribe('history:opened', callback),
  onSettingsOpened: (callback) => subscribe('settings:opened', callback),
  onWindowClosed: (callback) => subscribe('ui:closed', callback),
  onNotice: (callback) => subscribe('ui:notice', callback)
}

contextBridge.exposeInMainWorld('copyMaster', Object.freeze(api))
