import { create } from 'zustand'
import { DEFAULT_SETTINGS } from '../../shared/appConfig.js'
import { useUiStore } from './useUiStore.js'

export const useSettingsStore = create((set, get) => ({
  ...DEFAULT_SETTINGS,
  isLoaded: false,
  isSettingsOpen: false,
  isOverlayMode: false,
  isExpanded: false,
  runtime: {
    version: '',
    autostart: { available: false, enabled: false }
  },

  loadSettings: async () => {
    if (!window.copyMaster) {
      set({ isLoaded: true })
      return
    }

    try {
      const response = await window.copyMaster.settings.get()
      set({ ...response.settings, runtime: response.runtime, isLoaded: true })
    } catch {
      set({ isLoaded: true })
      useUiStore.getState().notify('No se pudieron cargar los ajustes guardados.', 'error')
    }
  },

  updateSetting: async (key, value) => {
    const previous = get()[key]
    set({ [key]: value })

    try {
      const response = await window.copyMaster.settings.update({ [key]: value })
      if (!response.ok) {
        set({ [key]: previous })
        return response
      }
      set({ ...response.settings, runtime: response.runtime })
      return { ok: true }
    } catch {
      set({ [key]: previous })
      return { ok: false, error: 'No se pudo guardar el ajuste.' }
    }
  },

  // ── Ventana y estados que dirige el proceso principal ──────────────────────
  openSettings: () => set({
    isSettingsOpen: true,
    isOverlayMode: false,
    isExpanded: true
  }),

  closeSettings: () => set({ isSettingsOpen: false }),

  enterOverlay: () => set({
    isOverlayMode: true,
    isExpanded: true,
    isSettingsOpen: false
  }),

  enterHistory: () => set({
    isOverlayMode: false,
    isExpanded: true,
    isSettingsOpen: false
  }),

  enterSettings: () => set({
    isOverlayMode: false,
    isExpanded: true,
    isSettingsOpen: true
  }),

  resetWindowState: () => set({
    isOverlayMode: false,
    isExpanded: false,
    isSettingsOpen: false
  }),

  expandBar: () => set({ isExpanded: true }),

  collapseBar: () => {
    set({ isExpanded: false, isOverlayMode: false })
    window.copyMaster?.window.setOverlayMode(false)
  },

  toggleExpanded: () => {
    const { isExpanded, isOverlayMode } = get()
    if (isExpanded) {
      set({ isExpanded: false, isOverlayMode: false })
      if (isOverlayMode) window.copyMaster?.window.setOverlayMode(false)
    } else {
      set({ isExpanded: true })
    }
  },

  setOverlayMode: (enabled) => {
    const value = Boolean(enabled)
    set({ isOverlayMode: value, isExpanded: value ? true : get().isExpanded })
    window.copyMaster?.window.setOverlayMode(value)
  },

  closeOverlay: () => window.copyMaster?.window.exitOverlay()
}))
