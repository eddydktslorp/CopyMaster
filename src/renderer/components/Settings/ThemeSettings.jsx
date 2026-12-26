import { THEMES } from '../../styles/themes'
import { useSettingsStore } from '../../store/useSettingsStore'
import { useUiStore } from '../../store/useUiStore'

const BACKGROUND_OPTIONS = [
  { value: 'frosted', label: 'Vidrio esmerilado' },
  { value: 'hud', label: 'HUD oscuro' },
  { value: 'solid', label: 'Sólido' }
]

const ACCENT_PRESETS = ['#6366f1', '#ec4899', '#10b981', '#f59e0b', '#3b82f6']

export default function ThemeSettings() {
  const theme = useSettingsStore((state) => state.theme)
  const transparency = useSettingsStore((state) => state.transparency)
  const blur = useSettingsStore((state) => state.blur)
  const accentColor = useSettingsStore((state) => state.accentColor)
  const backgroundStyle = useSettingsStore((state) => state.backgroundStyle)
  const updateSetting = useSettingsStore((state) => state.updateSetting)
  const notify = useUiStore((state) => state.notify)

  const save = async (key, value) => {
    const response = await updateSetting(key, value)
    if (!response.ok) notify(response.error, 'error')
  }

  return (
    <div className="flex flex-col gap-5">
      <Section title="Tema">
        <div className="grid grid-cols-2 gap-2">
          {Object.entries(THEMES).map(([key, preset]) => (
            <button
              key={key}
              type="button"
              onClick={() => save('theme', key)}
              aria-pressed={theme === key}
              className={`
                rounded-xl border px-3 py-2.5 text-left text-[11px] transition-all duration-150
                ${theme === key
                  ? 'border-[var(--border-selected)] bg-[var(--bg-selected)] font-medium text-[var(--text-primary)]'
                  : 'border-[var(--border)] bg-[var(--bg-card)] text-[var(--text-secondary)] hover:border-[var(--accent)]/40'}
              `}
            >
              {preset.label}
            </button>
          ))}
        </div>
      </Section>

      <Section title="Estilo de fondo">
        <div className="flex gap-2">
          {BACKGROUND_OPTIONS.map((option) => (
            <button
              key={option.value}
              type="button"
              onClick={() => save('backgroundStyle', option.value)}
              aria-pressed={backgroundStyle === option.value}
              className={`
                flex-1 rounded-lg border px-2 py-2 text-[10px] transition-colors duration-150
                ${backgroundStyle === option.value
                  ? 'border-[var(--border-selected)] bg-[var(--bg-selected)] font-medium text-[var(--text-primary)]'
                  : 'border-[var(--border)] bg-[var(--bg-card)] text-[var(--text-secondary)]'}
              `}
            >
              {option.label}
            </button>
          ))}
        </div>
      </Section>

      <Section title={`Opacidad del fondo — ${Math.round(transparency * 100)}%`}>
        <input
          type="range"
          min={35}
          max={100}
          step={1}
          value={Math.round(transparency * 100)}
          onChange={(event) => save('transparency', Number(event.target.value) / 100)}
          aria-label="Opacidad del fondo"
          className="h-1.5 w-full cursor-pointer accent-[var(--accent)]"
        />
        <p className="text-[10px] text-[var(--text-secondary)]">
          Más opacidad mejora la lectura; menos deja ver más el escritorio.
        </p>
      </Section>

      <Section title={`Desenfoque — ${blur} px`}>
        <input
          type="range"
          min={0}
          max={40}
          step={1}
          value={blur}
          onChange={(event) => save('blur', Number.parseInt(event.target.value, 10))}
          aria-label="Desenfoque del fondo"
          className="h-1.5 w-full cursor-pointer accent-[var(--accent)]"
        />
      </Section>

      <Section title="Color de acento">
        <div className="flex items-center gap-3">
          <input
            type="color"
            value={accentColor}
            onChange={(event) => save('accentColor', event.target.value)}
            aria-label="Elegir color de acento"
            className="h-8 w-8 cursor-pointer rounded-lg border border-[var(--border)] bg-transparent"
          />
          <span className="w-16 font-mono text-[10px] text-[var(--text-secondary)]">
            {accentColor}
          </span>
          <div className="flex items-center gap-2">
            {ACCENT_PRESETS.map((color) => (
              <button
                key={color}
                type="button"
                title={color}
                aria-label={`Usar color ${color}`}
                aria-pressed={accentColor === color}
                onClick={() => save('accentColor', color)}
                style={{ background: color }}
                className={`
                  h-5 w-5 rounded-full border-2 transition-transform hover:scale-110
                  ${accentColor === color ? 'scale-110 border-white shadow' : 'border-transparent'}
                `}
              />
            ))}
          </div>
        </div>
      </Section>
    </div>
  )
}

function Section({ title, children }) {
  return (
    <section className="flex flex-col gap-2">
      <h3 className="text-[10px] font-medium uppercase tracking-wider text-[var(--text-secondary)]">
        {title}
      </h3>
      {children}
    </section>
  )
}
