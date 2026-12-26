const MODIFIER_ORDER = ['Ctrl', 'Alt', 'Shift', 'Super']

const MODIFIER_ALIASES = new Map([
  ['ctrl', 'Ctrl'],
  ['control', 'Ctrl'],
  ['alt', 'Alt'],
  ['option', 'Alt'],
  ['shift', 'Shift'],
  ['super', 'Super'],
  ['meta', 'Super'],
  ['cmd', 'Super'],
  ['command', 'Super']
])

const KEY_ALIASES = new Map([
  ['space', 'Space'],
  ['spacebar', 'Space'],
  ['enter', 'Enter'],
  ['return', 'Enter'],
  ['tab', 'Tab'],
  ['backspace', 'Backspace'],
  ['delete', 'Delete'],
  ['del', 'Delete'],
  ['insert', 'Insert'],
  ['home', 'Home'],
  ['end', 'End'],
  ['pageup', 'PageUp'],
  ['pagedown', 'PageDown'],
  ['up', 'Up'],
  ['arrowup', 'Up'],
  ['down', 'Down'],
  ['arrowdown', 'Down'],
  ['left', 'Left'],
  ['arrowleft', 'Left'],
  ['right', 'Right'],
  ['arrowright', 'Right'],
  ['esc', 'Escape'],
  ['escape', 'Escape'],
  ['comma', ','],
  ['period', '.'],
  ['slash', '/'],
  ['semicolon', ';'],
  ['quote', "'"],
  ['minus', '-'],
  ['equal', '='],
  ['bracketleft', '['],
  ['bracketright', ']'],
  ['backslash', '\\'],
  ['backquote', '`']
])

const CODE_KEYS = new Map([
  ['Space', 'Space'],
  ['Enter', 'Enter'],
  ['Tab', 'Tab'],
  ['Backspace', 'Backspace'],
  ['Delete', 'Delete'],
  ['Insert', 'Insert'],
  ['Home', 'Home'],
  ['End', 'End'],
  ['PageUp', 'PageUp'],
  ['PageDown', 'PageDown'],
  ['ArrowUp', 'Up'],
  ['ArrowDown', 'Down'],
  ['ArrowLeft', 'Left'],
  ['ArrowRight', 'Right'],
  ['Comma', ','],
  ['Period', '.'],
  ['Slash', '/'],
  ['Semicolon', ';'],
  ['Quote', "'"],
  ['Minus', '-'],
  ['Equal', '='],
  ['BracketLeft', '['],
  ['BracketRight', ']'],
  ['Backslash', '\\'],
  ['Backquote', '`']
])

function canonicalKey(value) {
  const raw = String(value ?? '').trim()
  if (!raw) return null
  if (/^[a-z]$/i.test(raw)) return raw.toUpperCase()
  if (/^[0-9]$/.test(raw)) return raw
  if (/^f([1-9]|1[0-9]|2[0-4])$/i.test(raw)) return raw.toUpperCase()

  const lower = raw.toLowerCase()
  if (KEY_ALIASES.has(lower)) return KEY_ALIASES.get(lower)
  if (['comma', 'period', 'slash', 'semicolon', 'quote', 'minus', 'equal', 'bracketleft', 'bracketright', 'backslash', 'backquote'].includes(lower)) {
    return KEY_ALIASES.get(lower)
  }
  if (raw.length === 1 && 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'.includes(raw.toUpperCase())) {
    return raw.toUpperCase()
  }
  return null
}

/**
 * Devuelve un acelerador canónico de Electron o null si la combinación no
 * tiene al menos un modificador y una tecla válidos.
 */
export function normalizeShortcut(input) {
  if (typeof input !== 'string') return null
  const tokens = input.split('+').map((token) => token.trim()).filter(Boolean)
  if (tokens.length < 2) return null

  const modifiers = new Set()
  for (const token of tokens.slice(0, -1)) {
    const modifier = MODIFIER_ALIASES.get(token.toLowerCase())
    if (!modifier) return null
    modifiers.add(modifier)
  }

  const key = canonicalKey(tokens.at(-1))
  if (!key) return null

  return [...MODIFIER_ORDER.filter((modifier) => modifiers.has(modifier)), key].join('+')
}

export function shortcutFromKeyboardEvent(event) {
  const modifiers = []
  if (event.ctrlKey) modifiers.push('Ctrl')
  if (event.altKey) modifiers.push('Alt')
  if (event.shiftKey) modifiers.push('Shift')
  if (event.metaKey) modifiers.push('Super')

  const { code } = event
  let key = null
  if (/^Key[A-Z]$/.test(code)) key = code.slice(3)
  else if (/^Digit[0-9]$/.test(code)) key = code.slice(5)
  else key = CODE_KEYS.get(code) ?? null

  return { modifiers, key }
}

export function formatShortcut(accelerator) {
  const normalized = normalizeShortcut(accelerator)
  return normalized ? normalized.split('+').join(' + ') : accelerator || ''
}
