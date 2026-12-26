import { create } from 'zustand'
import { MAX_CLIPS } from '../../shared/appConfig.js'
import { useUiStore } from './useUiStore.js'

const notify = (message, tone) => useUiStore.getState().notify(message, tone)

export const useClipStore = create((set, get) => ({
  clips: [],
  selectedIds: [],
  isChooseMode: false,
  isLoading: true,
  isPasting: false,

  loadClips: async () => {
    try {
      const clips = await window.copyMaster.clips.list()
      set({ clips: Array.isArray(clips) ? clips : [], isLoading: false })
    } catch {
      set({ isLoading: false })
      notify('No se pudo cargar el historial guardado.', 'error')
    }
  },

  addClip: (clip) => {
    set((state) => {
      const withoutDuplicate = state.clips.filter(
        (existing) => existing.id !== clip.id
          && !(existing.type === clip.type && existing.content === clip.content)
      )
      return { clips: [clip, ...withoutDuplicate].slice(0, MAX_CLIPS) }
    })
  },

  removeClip: async (id) => {
    if (get().isPasting) return false
    try {
      const removed = await window.copyMaster.clips.remove(id)
      if (!removed) return false
      set((state) => ({
        clips: state.clips.filter((clip) => clip.id !== id),
        selectedIds: state.selectedIds.filter((selectedId) => selectedId !== id)
      }))
      return true
    } catch {
      notify('No se pudo eliminar el fragmento.', 'error')
      return false
    }
  },

  clearAll: async () => {
    if (get().isPasting) return false
    try {
      await window.copyMaster.clips.clear()
      set({ clips: [], selectedIds: [] })
      notify('Historial borrado.', 'success')
      return true
    } catch {
      notify('No se pudo borrar el historial.', 'error')
      return false
    }
  },

  setChooseMode: (value) => set((state) => ({
    isChooseMode: value,
    selectedIds: value ? state.selectedIds : []
  })),

  toggleSelected: (id) => {
    if (!get().isChooseMode || get().isPasting) return
    set((state) => ({
      selectedIds: state.selectedIds.includes(id)
        ? state.selectedIds.filter((selectedId) => selectedId !== id)
        : [...state.selectedIds, id]
    }))
  },

  clearSelection: () => set({ selectedIds: [] }),

  copyClip: async (id) => {
    const response = await window.copyMaster.clips.copy(id)
    if (response.ok) notify('Fragmento copiado al portapapeles.', 'success')
    else notify(response.error, 'error')
    return response
  },

  pasteOne: async (id) => {
    if (get().isPasting) return { ok: false }
    set({ isPasting: true })
    try {
      const response = await window.copyMaster.clips.paste([id])
      if (!response.ok) notify(response.error, 'error')
      return response
    } catch {
      notify('No se pudo iniciar el pegado.', 'error')
      return { ok: false }
    } finally {
      set({ isPasting: false })
    }
  },

  pasteSelected: async () => {
    const ids = get().selectedIds
    if (ids.length === 0) {
      notify('Selecciona al menos un fragmento.', 'info')
      return { ok: false }
    }
    if (get().isPasting) return { ok: false }

    set({ isPasting: true })
    try {
      const response = await window.copyMaster.clips.paste(ids)
      if (response.ok) {
        set({ selectedIds: [], isChooseMode: false })
      } else {
        notify(response.error, 'error')
      }
      return response
    } catch {
      notify('No se pudo iniciar el pegado.', 'error')
      return { ok: false }
    } finally {
      set({ isPasting: false })
    }
  }
}))
