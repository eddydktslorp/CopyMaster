import { describeSeparator } from '../../../shared/pastePlan.js'
import { useClipStore } from '../../store/useClipStore'
import { useSettingsStore } from '../../store/useSettingsStore'
import { useUiStore } from '../../store/useUiStore'

export default function BehaviorSettings() {
  const pasteSpacing = useSettingsStore((state) => state.pasteSpacing)
  const pasteNewline = useSettingsStore((state) => state.pasteNewline)
  const autostart = useSettingsStore((state) => state.autostart)
  const runtime = useSettingsStore((state) => state.runtime)
  const updateSetting = useSettingsStore((state) => state.updateSetting)

  const clipsCount = useClipStore((state) => state.clips.length)
  const clearAll = useClipStore((state) => state.clearAll)
  const notify = useUiStore((state) => state.notify)
  const requestConfirm = useUiStore((state) => state.requestConfirm)

  const saveToggle = async (key, value) => {
    const response = await updateSetting(key, value)
    if (!response.ok) notify(response.error, 'error')
    return response
  }

  const requestClear = () => {
    requestConfirm({
      title: '¿Borrar todo el historial?',
      message: 'Se eliminarán los textos e imágenes guardados en este equipo. Esta acción no se puede deshacer.',
      confirmLabel: 'Borrar historial',
      destructive: true,
      onConfirm: () => clearAll()
    })
  }

  const separatorPreview = `Fragmento 1${pasteSpacing ? ' ' : ''}${pasteNewline ? '\n' : ''}Fragmento 2`

  return (
    <div className="flex flex-col gap-5">
      <section className="rounded-xl border border-[var(--border)] bg-[var(--bg-card)] p-3.5">
        <h3 className="text-[11px] font-semibold text-[var(--text-primary)]">
          Pegado en secuencia
        </h3>
        <p className="mt-1.5 text-[10px] leading-relaxed text-[var(--text-secondary)]">
          En <strong className="font-medium text-[var(--text-primary)]">Editar → Elegir varios…</strong> marca los fragmentos en el orden deseado y pulsa <strong className="font-medium text-[var(--text-primary)]">Pegar</strong>.
          CopyMaster enfoca la última aplicación que usaste, escribe cada fragmento y avanza al siguiente.
        </p>
        <p className="mt-1.5 text-[10px] leading-relaxed text-[var(--text-secondary)]">
          Para mejores resultados, haz clic en el campo de destino y abre el overlay con el atajo global.
        </p>
      </section>

      <section className="flex flex-col gap-3">
        <h3 className="text-[10px] font-medium uppercase tracking-wider text-[var(--text-secondary)]">
          Separación entre fragmentos
        </h3>
        <Toggle
          label="Agregar un espacio"
          description="Se inserta entre un fragmento y el siguiente."
          checked={pasteSpacing}
          onChange={(value) => saveToggle('pasteSpacing', value)}
        />
        <Toggle
          label="Agregar un salto de línea"
          description="Puede combinarse con el espacio."
          checked={pasteNewline}
          onChange={(value) => saveToggle('pasteNewline', value)}
        />
        <div className="rounded-lg border border-dashed border-[var(--border)] bg-[var(--bg-card)] px-3 py-2">
          <p className="mb-1 text-[9px] uppercase tracking-wider text-[var(--text-secondary)]">
            Resultado · {describeSeparator({ pasteSpacing, pasteNewline })}
          </p>
          <p className="whitespace-pre-wrap break-words text-[10px] leading-relaxed text-[var(--text-primary)]">
            {separatorPreview}
          </p>
          <p className="mt-1 text-[9px] text-[var(--text-secondary)]">
            El separador nunca se añade después del último fragmento.
          </p>
        </div>
      </section>

      <section className="flex flex-col gap-3">
        <h3 className="text-[10px] font-medium uppercase tracking-wider text-[var(--text-secondary)]">
          Sistema
        </h3>
        <Toggle
          label="Iniciar CopyMaster con Windows"
          description={runtime.autostart.available
            ? 'Se abrirá oculto en la bandeja al iniciar sesión.'
            : 'Disponible al ejecutar la versión instalada o portable empaquetada.'}
          checked={runtime.autostart.available ? runtime.autostart.enabled : autostart}
          disabled={!runtime.autostart.available}
          onChange={(value) => saveToggle('autostart', value)}
        />
      </section>

      <section className="flex flex-col gap-2">
        <h3 className="text-[10px] font-medium uppercase tracking-wider text-[var(--text-secondary)]">
          Datos locales
        </h3>
        <div className="flex items-center justify-between gap-3 rounded-xl border border-[var(--border)] bg-[var(--bg-card)] px-3 py-2.5">
          <div>
            <p className="text-[11px] text-[var(--text-primary)]">
              {clipsCount} {clipsCount === 1 ? 'fragmento guardado' : 'fragmentos guardados'}
            </p>
            <p className="mt-0.5 text-[9px] text-[var(--text-secondary)]">
              Nada se envía a servidores externos.
            </p>
          </div>
          <button
            type="button"
            disabled={clipsCount === 0}
            onClick={requestClear}
            className="shrink-0 rounded-lg border border-red-400/35 px-2.5 py-1.5 text-[10px] text-red-400 transition-colors hover:bg-red-500/10 disabled:cursor-not-allowed disabled:opacity-35"
          >
            Borrar historial
          </button>
        </div>
      </section>
    </div>
  )
}

function Toggle({ label, description, checked, disabled = false, onChange }) {
  return (
    <div className="flex items-center justify-between gap-4">
      <div className="min-w-0">
        <p className={`text-[11px] ${disabled ? 'text-[var(--text-secondary)]' : 'text-[var(--text-primary)]'}`}>
          {label}
        </p>
        {description && (
          <p className="mt-0.5 text-[10px] leading-relaxed text-[var(--text-secondary)]">
            {description}
          </p>
        )}
      </div>
      <button
        type="button"
        role="switch"
        aria-checked={checked}
        aria-label={label}
        disabled={disabled}
        onClick={() => onChange(!checked)}
        className={`
          relative h-5 w-9 shrink-0 rounded-full transition-colors duration-200
          disabled:cursor-not-allowed disabled:opacity-35
          ${checked ? 'bg-[var(--accent)]' : 'bg-[var(--border)]'}
        `}
      >
        <span
          className={`
            absolute left-0.5 top-0.5 h-4 w-4 rounded-full bg-white shadow
            transition-transform duration-200
            ${checked ? 'translate-x-4' : 'translate-x-0'}
          `}
        />
      </button>
    </div>
  )
}
