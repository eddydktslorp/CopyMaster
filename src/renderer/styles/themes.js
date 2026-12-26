const THEME_DATA = {
  dark: {
    label: 'Oscuro',
    tone: 'dark',
    bgPrimary: [15, 15, 20],
    bgCard: [30, 30, 40],
    bgCardHover: [45, 45, 60],
    textPrimary: [255, 255, 255],
    textSecondary: [255, 255, 255],
    border: [255, 255, 255],
    scrollbar: [255, 255, 255]
  },
  light: {
    label: 'Claro',
    tone: 'light',
    bgPrimary: [242, 242, 250],
    bgCard: [255, 255, 255],
    bgCardHover: [244, 244, 255],
    textPrimary: [20, 20, 32],
    textSecondary: [42, 42, 68],
    border: [20, 20, 50],
    scrollbar: [20, 20, 40]
  },
  midnight: {
    label: 'Medianoche',
    tone: 'dark',
    bgPrimary: [5, 5, 20],
    bgCard: [15, 15, 40],
    bgCardHover: [25, 25, 60],
    textPrimary: [185, 195, 255],
    textSecondary: [130, 140, 205],
    border: [105, 110, 255],
    scrollbar: [105, 110, 255]
  },
  rose: {
    label: 'Rosa',
    tone: 'dark',
    bgPrimary: [30, 10, 20],
    bgCard: [50, 20, 35],
    bgCardHover: [65, 30, 50],
    textPrimary: [255, 220, 235],
    textSecondary: [210, 160, 185],
    border: [255, 110, 155],
    scrollbar: [255, 110, 155]
  }
}

export const THEMES = Object.fromEntries(
  Object.entries(THEME_DATA).map(([id, theme]) => [id, { label: theme.label, ...theme }])
)

const ACCENT_PATTERN = /^#[0-9a-f]{6}$/i

function clamp(value, minimum, maximum) {
  return Math.min(maximum, Math.max(minimum, value))
}

function rgba(rgb, alpha) {
  return `rgba(${rgb[0]}, ${rgb[1]}, ${rgb[2]}, ${alpha})`
}

function contrastColor(hex) {
  const channels = [1, 3, 5].map((offset) => parseInt(hex.slice(offset, offset + 2), 16) / 255)
  const linear = channels.map((channel) => channel <= 0.04045
    ? channel / 12.92
    : ((channel + 0.055) / 1.055) ** 2.4)
  const luminance = linear[0] * 0.2126 + linear[1] * 0.7152 + linear[2] * 0.0722
  return luminance > 0.42 ? '#111827' : '#ffffff'
}

function surfaceFilter(backgroundStyle, blur) {
  if (backgroundStyle === 'solid') return 'none'
  if (backgroundStyle === 'hud') {
    return `blur(${Math.min(blur, 12)}px) saturate(130%) brightness(0.78)`
  }
  return `blur(${blur}px) saturate(170%)`
}

/**
 * Aplica un preset y los ajustes de superficie al documento. Las variables
 * derivadas del acento se calculan en CSS con color-mix.
 */
export function applyTheme({
  theme = 'dark',
  accentColor = '#6366f1',
  transparency = 0.86,
  blur = 20,
  backgroundStyle = 'frosted'
}) {
  if (typeof document === 'undefined') return
  const preset = THEMES[theme] ?? THEMES.dark
  const root = document.documentElement
  const alpha = clamp(Number(transparency) || 0.86, 0.35, 1)
  const solid = backgroundStyle === 'solid'
  const primaryAlpha = solid ? 1 : alpha
  const cardAlpha = solid ? 1 : Math.min(1, alpha + 0.06)
  const hoverAlpha = solid ? 1 : Math.min(1, alpha + 0.12)
  const accent = ACCENT_PATTERN.test(accentColor) ? accentColor : '#6366f1'

  root.style.setProperty('--bg-primary', rgba(preset.bgPrimary, primaryAlpha))
  root.style.setProperty('--bg-card', rgba(preset.bgCard, cardAlpha))
  root.style.setProperty('--bg-card-hover', rgba(preset.bgCardHover, hoverAlpha))
  root.style.setProperty('--text-primary', rgba(preset.textPrimary, 0.93))
  root.style.setProperty('--text-secondary', rgba(preset.textSecondary, 0.64))
  root.style.setProperty('--border', rgba(preset.border, 0.11))
  root.style.setProperty('--scrollbar', rgba(preset.scrollbar, 0.24))
  root.style.setProperty('--accent', accent)
  root.style.setProperty('--accent-foreground', contrastColor(accent))
  root.style.setProperty('--surface-filter', surfaceFilter(backgroundStyle, blur))
  root.dataset.theme = preset.tone
  root.dataset.background = backgroundStyle
}
