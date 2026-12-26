import { create } from 'zustand'

let toastTimer = null

export const useUiStore = create((set) => ({
  toast: null,
  confirmDialog: null,

  notify: (message, tone = 'info') => {
    if (toastTimer) clearTimeout(toastTimer)
    set({ toast: { message, tone, id: Date.now() } })
    toastTimer = setTimeout(() => {
      toastTimer = null
      set({ toast: null })
    }, 3600)
  },

  dismissToast: () => {
    if (toastTimer) clearTimeout(toastTimer)
    toastTimer = null
    set({ toast: null })
  },

  requestConfirm: ({ title, message, confirmLabel = 'Confirmar', destructive = false, onConfirm }) => {
    set({ confirmDialog: { title, message, confirmLabel, destructive, onConfirm } })
  },

  closeConfirm: () => set({ confirmDialog: null })
}))
