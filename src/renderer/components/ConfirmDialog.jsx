import { useUiStore } from '../store/useUiStore'

export default function ConfirmDialog() {
  const dialog = useUiStore((state) => state.confirmDialog)
  const closeConfirm = useUiStore((state) => state.closeConfirm)

  if (!dialog) return null

  const accept = () => {
    const action = dialog.onConfirm
    closeConfirm()
    action?.()
  }

  return (
    <div
      role="presentation"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) closeConfirm()
      }}
      className="no-drag fixed inset-0 z-[90] flex items-center justify-center bg-black/50 p-5 backdrop-blur-sm"
    >
      <div
        role="alertdialog"
        aria-modal="true"
        aria-labelledby="confirm-title"
        className="app-surface w-full max-w-sm rounded-2xl border border-[var(--border)] p-5 shadow-2xl"
      >
        <h2 id="confirm-title" className="text-sm font-semibold text-[var(--text-primary)]">
          {dialog.title}
        </h2>
        <p className="mt-2 text-xs leading-relaxed text-[var(--text-secondary)]">
          {dialog.message}
        </p>
        <div className="mt-5 flex justify-end gap-2">
          <button
            type="button"
            onClick={closeConfirm}
            className="rounded-lg border border-[var(--border)] px-3 py-1.5 text-xs text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
          >
            Cancelar
          </button>
          <button
            type="button"
            onClick={accept}
            className={`
              rounded-lg px-3 py-1.5 text-xs font-medium
              ${dialog.destructive
                ? 'bg-red-500 text-white hover:bg-red-400'
                : 'bg-[var(--accent)] text-[var(--accent-foreground)] hover:opacity-90'}
            `}
          >
            {dialog.confirmLabel}
          </button>
        </div>
      </div>
    </div>
  )
}
