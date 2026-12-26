import { useClipStore } from '../../store/useClipStore'
import { useSettingsStore } from '../../store/useSettingsStore'

function formatTime(timestamp) {
  const date = new Date(timestamp)
  const now = new Date()
  const time = date.toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit' })
  if (date.toDateString() === now.toDateString()) return time
  return `${date.toLocaleDateString('es', { day: '2-digit', month: '2-digit' })} · ${time}`
}

export default function ClipCard({ clip }) {
  const isChooseMode = useClipStore((state) => state.isChooseMode)
  const selectedIds = useClipStore((state) => state.selectedIds)
  const isPasting = useClipStore((state) => state.isPasting)
  const toggleSelected = useClipStore((state) => state.toggleSelected)
  const removeClip = useClipStore((state) => state.removeClip)
  const copyClip = useClipStore((state) => state.copyClip)
  const pasteOne = useClipStore((state) => state.pasteOne)
  const isOverlayMode = useSettingsStore((state) => state.isOverlayMode)

  const selectionIndex = selectedIds.indexOf(clip.id)
  const isSelected = selectionIndex !== -1
  const isImage = clip.type === 'image'

  const activate = async () => {
    if (isPasting) return
    if (isChooseMode) {
      toggleSelected(clip.id)
    } else if (isOverlayMode) {
      await pasteOne(clip.id)
    } else {
      await copyClip(clip.id)
    }
  }

  const handleKeyDown = (event) => {
    if (event.key !== 'Enter' && event.key !== ' ') return
    event.preventDefault()
    activate()
  }

  const remove = async (event) => {
    event.stopPropagation()
    if (!isPasting) await removeClip(clip.id)
  }

  const actionLabel = isChooseMode
    ? (isSelected ? 'Quitar del orden de pegado' : 'Añadir al orden de pegado')
    : (isOverlayMode ? 'Pegar este fragmento' : 'Copiar este fragmento al portapapeles')

  return (
    <div
      role="button"
      tabIndex={isPasting ? -1 : 0}
      aria-label={`${isImage ? 'Imagen' : 'Texto'}: ${isImage ? 'captura de pantalla' : clip.preview}. ${actionLabel}`}
      aria-pressed={isChooseMode ? isSelected : undefined}
      onClick={activate}
      onKeyDown={handleKeyDown}
      title={actionLabel}
      className={`
        group relative flex h-full w-36 shrink-0 select-none flex-col overflow-hidden
        rounded-xl border transition-all duration-150
        ${isPasting ? 'cursor-wait opacity-60' : 'cursor-pointer hover:-translate-y-0.5'}
        ${isSelected
          ? 'border-[var(--border-selected)] bg-[var(--bg-selected)] shadow-lg'
          : 'border-[var(--border)] bg-[var(--bg-card)] hover:border-[var(--accent)]/35 hover:bg-[var(--bg-card-hover)] hover:shadow-lg'}
        ${(isChooseMode || isOverlayMode) && !isPasting ? 'hover:scale-[1.015]' : ''}
      `}
    >
      <div className={`relative min-h-0 flex-1 overflow-hidden p-2 ${isChooseMode ? 'pt-7' : ''} ${isImage ? 'bg-black/15' : ''}`}>
        {isImage ? (
          <img
            src={clip.content}
            alt="Imagen copiada"
            draggable={false}
            className="h-full w-full rounded-lg object-contain"
          />
        ) : (
          <p className="line-clamp-5 whitespace-pre-wrap break-words text-[11px] leading-relaxed text-[var(--text-primary)]">
            {clip.preview}
          </p>
        )}
      </div>

      <div className="flex shrink-0 items-center justify-between border-t border-[var(--border)] px-2 py-1">
        <span className="text-[9px] tabular-nums text-[var(--text-secondary)]">
          {formatTime(clip.timestamp)}
        </span>
        <span className="rounded-full bg-[var(--accent)] px-1.5 py-0.5 text-[8px] font-semibold text-[var(--accent-foreground)] opacity-80">
          {isImage ? 'IMG' : 'TXT'}
        </span>
      </div>

      {isChooseMode && (
        <span
          aria-hidden="true"
          className={`
            absolute left-1.5 top-1.5 flex h-5 w-5 items-center justify-center rounded-full
            border text-[10px] font-bold shadow-md transition-colors
            ${isSelected
              ? 'border-[var(--accent)] bg-[var(--accent)] text-[var(--accent-foreground)]'
              : 'border-white/35 bg-black/40 text-white/85'}
          `}
        >
          {isSelected ? selectionIndex + 1 : '+'}
        </span>
      )}

      <button
        type="button"
        aria-label="Eliminar fragmento"
        title="Eliminar fragmento"
        disabled={isPasting}
        onClick={remove}
        className="
          absolute right-1 top-1 flex h-4 w-4 items-center justify-center rounded-full
          bg-red-500/85 text-[11px] font-bold leading-none text-white opacity-0 shadow
          transition-opacity hover:bg-red-500 focus-visible:opacity-100 group-hover:opacity-100
          disabled:cursor-wait
        "
      >
        ×
      </button>
    </div>
  )
}
