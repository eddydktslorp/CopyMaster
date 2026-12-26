import { formatShortcut } from '../../../shared/shortcut.js'
import { useClipStore } from '../../store/useClipStore'
import { useSettingsStore } from '../../store/useSettingsStore'
import ClipCard from '../ClipCard/ClipCard'
import MenuBar from '../MenuBar/MenuBar'
import ResizeHandle from './ResizeHandle'

export default function MainBar() {
  const clips = useClipStore((state) => state.clips)
  const isLoading = useClipStore((state) => state.isLoading)
  const isPasting = useClipStore((state) => state.isPasting)
  const isChooseMode = useClipStore((state) => state.isChooseMode)
  const selectedIds = useClipStore((state) => state.selectedIds)
  const setChooseMode = useClipStore((state) => state.setChooseMode)
  const clearSelection = useClipStore((state) => state.clearSelection)
  const pasteSelected = useClipStore((state) => state.pasteSelected)

  const isExpanded = useSettingsStore((state) => state.isExpanded)
  const isOverlayMode = useSettingsStore((state) => state.isOverlayMode)
  const shortcutToggle = useSettingsStore((state) => state.shortcutToggle)

  const selectedCount = selectedIds.length

  return (
    <div className="app-surface relative z-10 flex h-full w-full flex-col overflow-hidden rounded-2xl border border-[var(--border)] shadow-2xl">
      <MenuBar />

      {isExpanded ? (
        <>
          <div
            className="
              flex min-h-0 flex-1 flex-row gap-2 overflow-x-auto overflow-y-hidden
              px-3 py-2.5
            "
          >
            {isLoading ? (
              <div className="flex w-full items-center justify-center">
                <p className="text-xs text-[var(--text-secondary)]">Cargando historial…</p>
              </div>
            ) : clips.length === 0 ? (
              <EmptyState shortcut={shortcutToggle} />
            ) : (
              clips.map((clip) => <ClipCard key={clip.id} clip={clip} />)
            )}
          </div>

          <div className="flex h-10 shrink-0 items-center justify-between gap-3 border-t border-[var(--border)] px-3">
            {isChooseMode ? (
              <>
                <p className="min-w-0 truncate text-[10px] text-[var(--text-secondary)]">
                  {selectedCount === 0
                    ? 'Marca los fragmentos en el orden en que quieres pegarlos.'
                    : `${selectedCount} ${selectedCount === 1 ? 'fragmento elegido' : 'fragmentos elegidos'} · el número indica el orden.`}
                </p>
                <div className="flex shrink-0 items-center gap-1.5">
                  {selectedCount > 0 && (
                    <button
                      type="button"
                      onClick={clearSelection}
                      className="rounded-lg px-2 py-1.5 text-[10px] text-[var(--text-secondary)] transition-colors hover:bg-[var(--bg-card-hover)] hover:text-[var(--text-primary)]"
                    >
                      Limpiar
                    </button>
                  )}
                  <button
                    type="button"
                    onClick={() => setChooseMode(false)}
                    className="rounded-lg border border-[var(--border)] px-2.5 py-1.5 text-[10px] text-[var(--text-secondary)] transition-colors hover:text-[var(--text-primary)]"
                  >
                    Cancelar
                  </button>
                  <button
                    type="button"
                    disabled={selectedCount === 0 || isPasting}
                    onClick={pasteSelected}
                    className="rounded-lg bg-[var(--accent)] px-3 py-1.5 text-[10px] font-semibold text-[var(--accent-foreground)] transition-opacity hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-35"
                  >
                    {isPasting ? 'Pegando…' : `Pegar ${selectedCount || ''} →`}
                  </button>
                </div>
              </>
            ) : (
              <>
                <p className="min-w-0 truncate text-[10px] text-[var(--text-secondary)]">
                  {isOverlayMode
                    ? 'Haz clic en un fragmento para pegarlo en la aplicación de destino.'
                    : `Clic en un fragmento para copiarlo · ${clips.length} en el historial.`}
                </p>
                {clips.length > 0 && (
                  <button
                    type="button"
                    onClick={() => setChooseMode(true)}
                    className="shrink-0 rounded-lg border border-[var(--accent)]/40 px-2.5 py-1.5 text-[10px] font-medium text-[var(--accent)] transition-colors hover:bg-[var(--bg-selected)]"
                  >
                    Elegir varios
                  </button>
                )}
              </>
            )}
          </div>
        </>
      ) : (
        <CompactStatus
          count={clips.length}
          isLoading={isLoading}
          shortcut={shortcutToggle}
        />
      )}

      {!isExpanded && <ResizeHandle />}
    </div>
  )
}

function CompactStatus({ count, isLoading, shortcut }) {
  return (
    <div className="flex min-h-0 flex-1 items-center justify-between gap-3 px-3">
      <div className="flex items-center gap-2">
        <span className="h-1.5 w-1.5 rounded-full bg-[var(--accent)]" aria-hidden="true" />
        <span className="text-[10px] text-[var(--text-secondary)]">
          {isLoading
            ? 'Cargando historial…'
            : `${count} ${count === 1 ? 'fragmento guardado' : 'fragmentos guardados'}`}
        </span>
      </div>
      <span className="text-[10px] text-[var(--text-secondary)]">
        <kbd className="rounded border border-[var(--border)] bg-[var(--bg-card)] px-1.5 py-0.5 font-sans text-[9px] text-[var(--text-primary)]">
          {formatShortcut(shortcut)}
        </kbd>
        <span className="ml-1.5">abre el overlay</span>
      </span>
    </div>
  )
}

function EmptyState({ shortcut }) {
  return (
    <div className="flex h-full w-full flex-col items-center justify-center gap-1 text-center">
      <p className="text-xs font-medium text-[var(--text-primary)]">
        Tu portapapeles está listo
      </p>
      <p className="text-[10px] text-[var(--text-secondary)]">
        Copia texto o una imagen y aparecerá aquí.
      </p>
      <p className="mt-0.5 text-[10px] text-[var(--text-secondary)]">
        Pulsa <span className="font-medium text-[var(--text-primary)]">{formatShortcut(shortcut)}</span> desde cualquier aplicación para abrir el overlay.
      </p>
    </div>
  )
}
