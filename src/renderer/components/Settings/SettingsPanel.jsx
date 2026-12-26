import { useState } from 'react'
import { AUTHOR } from '../../../shared/appConfig.js'
import { useSettingsStore } from '../../store/useSettingsStore'
import ThemeSettings from './ThemeSettings'
import HotkeySettings from './HotkeySettings'
import BehaviorSettings from './BehaviorSettings'

const TABS = [
  { id: 'appearance', label: 'Apariencia' },
  { id: 'shortcuts', label: 'Atajos' },
  { id: 'behavior', label: 'Comportamiento' }
]

export default function SettingsPanel() {
  const [tab, setTab] = useState('appearance')
  const closeSettings = useSettingsStore((state) => state.closeSettings)
  const version = useSettingsStore((state) => state.runtime.version)

  return (
    <div
      role="presentation"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) closeSettings()
      }}
      className="no-drag fixed inset-0 z-50 flex items-center justify-center bg-black/45 p-3 backdrop-blur-sm"
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="settings-title"
        className="app-surface flex max-h-full w-full max-w-[560px] flex-col overflow-hidden rounded-2xl border border-[var(--border)] shadow-2xl"
      >
        <div className="flex shrink-0 items-center justify-between border-b border-[var(--border)] px-5 pb-3 pt-4">
          <div>
            <h2 id="settings-title" className="text-sm font-semibold text-[var(--text-primary)]">
              Ajustes de CopyMaster
            </h2>
            <p className="mt-0.5 text-[10px] text-[var(--text-secondary)]">
              Personaliza la barra y decide cómo se pegan tus fragmentos.
            </p>
          </div>
          <button
            type="button"
            onClick={closeSettings}
            aria-label="Cerrar ajustes"
            title="Cerrar"
            className="flex h-7 w-7 items-center justify-center rounded-full text-sm text-[var(--text-secondary)] transition-colors hover:bg-[var(--bg-card-hover)] hover:text-[var(--text-primary)]"
          >
            ✕
          </button>
        </div>

        <div role="tablist" aria-label="Secciones de ajustes" className="flex shrink-0 gap-1 px-5 pt-3">
          {TABS.map((entry) => (
            <button
              key={entry.id}
              type="button"
              role="tab"
              aria-selected={tab === entry.id}
              onClick={() => setTab(entry.id)}
              className={`
                rounded-lg px-3 py-1.5 text-[11px] font-medium transition-colors duration-150
                ${tab === entry.id
                  ? 'bg-[var(--accent)] text-[var(--accent-foreground)]'
                  : 'text-[var(--text-secondary)] hover:bg-[var(--bg-card)] hover:text-[var(--text-primary)]'}
              `}
            >
              {entry.label}
            </button>
          ))}
        </div>

        <div className="min-h-0 flex-1 overflow-y-auto px-5 py-4">
          {tab === 'appearance' && <ThemeSettings />}
          {tab === 'shortcuts' && <HotkeySettings />}
          {tab === 'behavior' && <BehaviorSettings />}
        </div>

        <div className="flex shrink-0 items-center justify-between border-t border-[var(--border)] px-5 py-2.5 text-[9px] text-[var(--text-secondary)]">
          <span>El historial y los ajustes se guardan solo en este equipo.</span>
          <span className="font-medium">CopyMaster {version} · por {AUTHOR}</span>
        </div>
      </div>
    </div>
  )
}
