import { useEffect } from 'react'
import MainBar from './components/Bar/MainBar'
import ConfirmDialog from './components/ConfirmDialog'
import SettingsPanel from './components/Settings/SettingsPanel'
import Toast from './components/Toast'
import { useClipStore } from './store/useClipStore'
import { useSettingsStore } from './store/useSettingsStore'
import { useUiStore } from './store/useUiStore'
import { applyTheme } from './styles/themes'

export default function App() {
  const theme = useSettingsStore((state) => state.theme)
  const accentColor = useSettingsStore((state) => state.accentColor)
  const transparency = useSettingsStore((state) => state.transparency)
  const blur = useSettingsStore((state) => state.blur)
  const backgroundStyle = useSettingsStore((state) => state.backgroundStyle)
  const isLoaded = useSettingsStore((state) => state.isLoaded)
  const isSettingsOpen = useSettingsStore((state) => state.isSettingsOpen)
  const isOverlayMode = useSettingsStore((state) => state.isOverlayMode)
  const isExpanded = useSettingsStore((state) => state.isExpanded)

  useEffect(() => {
    if (!window.copyMaster) return
    useSettingsStore.getState().loadSettings()
    useClipStore.getState().loadClips()
  }, [])

  useEffect(() => {
    applyTheme({ theme, accentColor, transparency, blur, backgroundStyle })
  }, [theme, accentColor, transparency, blur, backgroundStyle])

  useEffect(() => {
    if (!window.copyMaster || !isLoaded) return
    const mode = isSettingsOpen ? 'settings' : (isExpanded || isOverlayMode ? 'expanded' : 'collapsed')
    window.copyMaster.window.setLayout(mode)
  }, [isLoaded, isSettingsOpen, isExpanded, isOverlayMode])

  useEffect(() => {
    const api = window.copyMaster
    if (!api) return undefined

    const unsubscribers = [
      api.onClipAdded((clip) => useClipStore.getState().addClip(clip)),
      api.onOverlayOpened(() => useSettingsStore.getState().enterOverlay()),
      api.onHistoryOpened(() => useSettingsStore.getState().enterHistory()),
      api.onSettingsOpened(() => useSettingsStore.getState().enterSettings()),
      api.onWindowClosed(() => useSettingsStore.getState().resetWindowState()),
      api.onNotice(({ message, tone }) => useUiStore.getState().notify(message, tone))
    ]

    return () => {
      unsubscribers.forEach((unsubscribe) => unsubscribe?.())
    }
  }, [])

  useEffect(() => {
    const onKeyDown = (event) => {
      if (event.key !== 'Escape' || event.defaultPrevented) return

      const ui = useUiStore.getState()
      if (ui.confirmDialog) {
        ui.closeConfirm()
        return
      }

      const settings = useSettingsStore.getState()
      if (settings.isSettingsOpen) {
        settings.closeSettings()
        return
      }

      const clips = useClipStore.getState()
      if (clips.isChooseMode) {
        clips.setChooseMode(false)
        return
      }

      if (settings.isOverlayMode) {
        settings.closeOverlay()
      } else if (settings.isExpanded) {
        settings.collapseBar()
      }
    }

    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  return (
    <div className="h-full w-full bg-transparent">
      <MainBar />
      {isSettingsOpen && <SettingsPanel />}
      <Toast />
      <ConfirmDialog />
    </div>
  )
}
