import { useEffect, useState } from 'react'
import { formatShortcut, normalizeShortcut, shortcutFromKeyboardEvent } from '../../../shared/shortcut.js'
import { useSettingsStore } from '../../store/useSettingsStore'
import { useUiStore } from '../../store/useUiStore'

export default function HotkeySettings() {
  const shortcutToggle = useSettingsStore((state) => state.shortcutToggle)
  const updateSetting = useSettingsStore((state) => state.updateSetting)
  const notify = useUiStore((state) => state.notify)
  const [recording, setRecording] = useState(false)
  const [captured, setCaptured] = useState('')
  const [hint, setHint] = useState('')
  const [saving, setSaving] = useState(false)

  const stopRecording = () => {
    setRecording(false)
    setCaptured('')
    setHint('')
  }

  useEffect(() => {
    if (!recording) return undefined

    const onKeyDown = (event) => {
      event.preventDefault()
      event.stopPropagation()
      if (event.repeat) return

      if (event.key === 'Escape' && !event.ctrlKey && !event.altKey && !event.shiftKey && !event.metaKey) {
        stopRecording()
        return
      }

      const { modifiers, key } = shortcutFromKeyboardEvent(event)
      if (!key) {
        setCaptured('')
        setHint(modifiers.length > 0 ? `${modifiers.join(' + ')} + …` : 'Pulsa una combinación…')
        return
      }
      if (modifiers.length === 0) {
        setCaptured('')
        setHint('Añade Ctrl, Alt, Shift o Super.')
        return
      }

      const combination = normalizeShortcut([...modifiers, key].join('+'))
      if (!combination) {
        setCaptured('')
        setHint('Esa tecla no se puede usar. Prueba con una letra, un número o una tecla de función.')
        return
      }
      setCaptured(combination)
      setHint(formatShortcut(combination))
    }

    window.addEventListener('keydown', onKeyDown, true)
    return () => window.removeEventListener('keydown', onKeyDown, true)
  }, [recording])

  const startRecording = () => {
    setCaptured('')
    setHint('Pulsa una combinación…')
    setRecording(true)
  }

  const saveShortcut = async () => {
    if (!captured) return
    setSaving(true)
    const response = await updateSetting('shortcutToggle', captured)
    setSaving(false)
    if (response.ok) {
      stopRecording()
      notify('Atajo actualizado y guardado.', 'success')
    } else {
      setHint(response.error)
    }
  }

  return (
    <div className="flex flex-col gap-5">
      <p className="text-[11px] leading-relaxed text-[var(--text-secondary)]">
        Configura las teclas que abren el overlay desde cualquier aplicación.
        El atajo se guarda y vuelve a registrarse al iniciar CopyMaster.
      </p>

      <section className="flex flex-col gap-2">
        <h3 className="text-[10px] font-medium uppercase tracking-wider text-[var(--text-secondary)]">
          Abrir / cerrar overlay
        </h3>

        <div className="flex items-center gap-2">
          <div
            aria-live="polite"
            className={`
              flex min-h-10 flex-1 items-center rounded-xl border px-3 py-2
              font-mono text-[11px] text-[var(--text-primary)]
              ${recording
                ? 'border-[var(--border-selected)] bg-[var(--bg-selected)]'
                : 'border-[var(--border)] bg-[var(--bg-card)]'}
            `}
          >
            {recording ? (
              <span className={captured ? '' : 'text-[var(--text-secondary)]'}>
                {hint}
              </span>
            ) : (
              <span className="flex items-center gap-2">
                <kbd className="font-sans text-[11px]">{formatShortcut(shortcutToggle)}</kbd>
                <span className="rounded-full bg-[var(--accent)]/15 px-1.5 py-0.5 font-sans text-[8px] text-[var(--accent)]">
                  activo
                </span>
              </span>
            )}
          </div>

          {!recording ? (
            <button
              type="button"
              onClick={startRecording}
              className="rounded-lg border border-[var(--accent)]/50 px-3 py-2 text-[11px] text-[var(--accent)] transition-colors hover:bg-[var(--bg-selected)]"
            >
              Cambiar
            </button>
          ) : (
            <div className="flex gap-1.5">
              <button
                type="button"
                disabled={!captured || saving}
                onClick={saveShortcut}
                className="rounded-lg bg-[var(--accent)] px-3 py-2 text-[11px] font-medium text-[var(--accent-foreground)] transition-opacity hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-35"
              >
                {saving ? 'Guardando…' : 'Guardar'}
              </button>
              <button
                type="button"
                onClick={stopRecording}
                className="rounded-lg border border-[var(--border)] px-3 py-2 text-[11px] text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
              >
                Cancelar
              </button>
            </div>
          )}
        </div>

        <p className="text-[10px] leading-relaxed text-[var(--text-secondary)]">
          {recording
            ? 'Pulsa un modificador (Ctrl, Alt, Shift o Super) y luego una tecla. Esc cancela la grabación.'
            : 'Si Windows u otra aplicación ya usa la combinación, CopyMaster te lo indicará y conservará el atajo anterior.'}
        </p>
      </section>
    </div>
  )
}
