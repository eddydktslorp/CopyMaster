import { useUiStore } from '../store/useUiStore'

const TONES = {
  success: 'bg-emerald-500/95 text-white',
  error: 'bg-red-500/95 text-white',
  info: 'bg-[var(--accent)] text-[var(--accent-foreground)]'
}

export default function Toast() {
  const toast = useUiStore((state) => state.toast)
  const dismissToast = useUiStore((state) => state.dismissToast)

  if (!toast) return null

  return (
    <div
      key={toast.id}
      role="status"
      aria-live="polite"
      className={`
        pointer-events-auto fixed bottom-3 left-1/2 z-[80]
        flex max-w-[90%] -translate-x-1/2 items-center gap-3
        rounded-full px-3.5 py-2 text-[11px] font-medium shadow-2xl
        ${TONES[toast.tone] ?? TONES.info}
      `}
    >
      <span className="line-clamp-2">{toast.message}</span>
      <button
        type="button"
        aria-label="Cerrar aviso"
        onClick={dismissToast}
        className="rounded-full px-1 text-sm leading-none opacity-70 hover:opacity-100"
      >
        ×
      </button>
    </div>
  )
}
