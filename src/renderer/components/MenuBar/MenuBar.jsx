import { useEffect, useRef, useState } from 'react'
import { useClipStore } from '../../store/useClipStore'
import { useSettingsStore } from '../../store/useSettingsStore'
import { useUiStore } from '../../store/useUiStore'

export default function MenuBar() {
  const [openMenu, setOpenMenu] = useState(null)
  const menuRef = useRef(null)

  const clips = useClipStore((state) => state.clips)
  const clearAll = useClipStore((state) => state.clearAll)
  const setChooseMode = useClipStore((state) => state.setChooseMode)
  const isChooseMode = useClipStore((state) => state.isChooseMode)

  const openSettings = useSettingsStore((state) => state.openSettings)
  const isExpanded = useSettingsStore((state) => state.isExpanded)
  const isOverlayMode = useSettingsStore((state) => state.isOverlayMode)
  const setOverlayMode = useSettingsStore((state) => state.setOverlayMode)
  const toggleExpanded = useSettingsStore((state) => state.toggleExpanded)
  const expandBar = useSettingsStore((state) => state.expandBar)
  const requestConfirm = useUiStore((state) => state.requestConfirm)

  useEffect(() => {
    const closeOnOutsideClick = (event) => {
      if (menuRef.current && !menuRef.current.contains(event.target)) setOpenMenu(null)
    }
    document.addEventListener('mousedown', closeOnOutsideClick)
    return () => document.removeEventListener('mousedown', closeOnOutsideClick)
  }, [])

  const run = (action) => {
    setOpenMenu(null)
    action()
  }

  const requestClearHistory = () => {
    requestConfirm({
      title: '¿Borrar todo el historial?',
      message: 'Se eliminarán los textos e imágenes guardados en este equipo. Esta acción no se puede deshacer.',
      confirmLabel: 'Borrar historial',
      destructive: true,
      onConfirm: () => clearAll()
    })
  }

  const menus = {
    Archivo: [
      { label: 'Ajustes…', action: () => openSettings() },
      { label: 'Ocultar ventana', action: () => window.copyMaster.window.hide() },
      { separator: true },
      { label: 'Salir', action: () => window.copyMaster.window.quit() }
    ],
    Editar: [
      {
        label: isChooseMode ? '✓ Terminar de elegir' : 'Elegir varios…',
        disabled: clips.length === 0,
        action: () => {
          if (!isExpanded) expandBar()
          setChooseMode(!isChooseMode)
        }
      },
      {
        label: 'Borrar todo…',
        disabled: clips.length === 0,
        action: requestClearHistory
      }
    ],
    Vista: [
      {
        label: isExpanded ? 'Contraer barra' : 'Expandir barra',
        action: toggleExpanded
      },
      {
        label: `${isOverlayMode ? '✓ ' : ''}Modo overlay`,
        action: () => setOverlayMode(!isOverlayMode)
      }
    ]
  }

  return (
    <div
      ref={menuRef}
      className="drag-region flex h-9 shrink-0 items-center gap-0.5 border-b border-[var(--border)] px-3"
    >
      <div className="no-drag mr-2 flex select-none items-center gap-1.5" aria-label="CopyMaster">
        <span className="relative block h-4 w-4" aria-hidden="true">
          <span className="absolute left-0 top-0 h-3 w-3 rounded-[4px] border border-[var(--accent)] opacity-60" />
          <span className="absolute bottom-0 right-0 h-3 w-3 rounded-[4px] bg-[var(--accent)]" />
        </span>
        <span className="text-[11px] font-semibold tracking-tight text-[var(--text-primary)]">
          CopyMaster
        </span>
      </div>

      {Object.entries(menus).map(([name, items]) => (
        <div key={name} className="no-drag relative">
          <button
            type="button"
            aria-haspopup="menu"
            aria-expanded={openMenu === name}
            onClick={() => setOpenMenu(openMenu === name ? null : name)}
            className={`
              rounded-md px-2 py-1 text-[11px] transition-colors duration-100
              ${openMenu === name
                ? 'bg-[var(--accent)] text-[var(--accent-foreground)]'
                : 'text-[var(--text-secondary)] hover:bg-[var(--bg-card-hover)] hover:text-[var(--text-primary)]'}
            `}
          >
            {name}
          </button>

          {openMenu === name && (
            <div
              role="menu"
              className="app-surface absolute left-0 top-full z-50 mt-1.5 min-w-[174px] overflow-hidden rounded-xl border border-[var(--border)] py-1 shadow-2xl"
            >
              {items.map((item, index) => item.separator ? (
                <div key={`separator-${index}`} className="my-1 h-px bg-[var(--border)]" />
              ) : (
                <button
                  key={item.label.replace('✓ ', '')}
                  type="button"
                  role="menuitem"
                  disabled={item.disabled}
                  onClick={() => run(item.action)}
                  className="
                    block w-full px-3 py-1.5 text-left text-[11px]
                    text-[var(--text-primary)] transition-colors duration-100
                    hover:bg-[var(--bg-card-hover)] disabled:cursor-not-allowed disabled:opacity-35
                  "
                >
                  {item.label}
                </button>
              ))}
            </div>
          )}
        </div>
      ))}

      <div className="flex-1" />

      {isChooseMode && (
        <span className="no-drag rounded-full bg-[var(--accent)] px-2 py-0.5 text-[9px] font-medium text-[var(--accent-foreground)]">
          Modo elegir
        </span>
      )}

      <div className="no-drag ml-2 flex items-center gap-1.5">
        <button
          type="button"
          title="Minimizar"
          aria-label="Minimizar"
          onClick={() => window.copyMaster.window.minimize()}
          className="h-2.5 w-2.5 rounded-full bg-amber-400 transition-transform hover:scale-110"
        />
        <button
          type="button"
          title="Ocultar en la bandeja"
          aria-label="Ocultar en la bandeja"
          onClick={() => window.copyMaster.window.hide()}
          className="h-2.5 w-2.5 rounded-full bg-red-400 transition-transform hover:scale-110"
        />
      </div>
    </div>
  )
}
