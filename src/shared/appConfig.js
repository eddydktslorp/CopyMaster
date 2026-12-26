export const APP_NAME = 'CopyMaster'
export const APP_ID = 'com.eddydktslorp.copymaster'
export const AUTHOR = 'eddydktslorp'

export const DEFAULT_SHORTCUT = 'Alt+V'
export const MAX_CLIPS = 100
export const CLIPBOARD_POLL_MS = 500
export const PREVIEW_LENGTH = 260
export const MAX_IMAGE_DIMENSION = 2560

export const THEME_IDS = ['dark', 'light', 'midnight', 'rose']
export const BACKGROUND_STYLES = ['frosted', 'hud', 'solid']

export const DEFAULT_SETTINGS = Object.freeze({
  theme: 'dark',
  transparency: 0.86,
  blur: 20,
  accentColor: '#6366f1',
  backgroundStyle: 'frosted',
  pasteSpacing: false,
  pasteNewline: false,
  autostart: false,
  shortcutToggle: DEFAULT_SHORTCUT
})

export const WINDOW_DEFAULTS = Object.freeze({
  width: 640,
  height: 72,
  x: null,
  y: null
})

export const WINDOW_LIMITS = Object.freeze({
  minWidth: 500,
  minHeight: 64,
  maxBaseHeight: 360,
  expandedHeight: 300,
  settingsWidth: 700,
  settingsHeight: 680,
  snapThreshold: 30,
  snapMargin: 8
})

export const SETTING_KEYS = Object.keys(DEFAULT_SETTINGS)
