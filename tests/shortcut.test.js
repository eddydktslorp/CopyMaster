import assert from 'node:assert/strict'
import test from 'node:test'
import {
  formatShortcut,
  normalizeShortcut,
  shortcutFromKeyboardEvent
} from '../src/shared/shortcut.js'

test('normaliza modificadores y teclas de un acelerador', () => {
  assert.equal(normalizeShortcut('alt+v'), 'Alt+V')
  assert.equal(normalizeShortcut('Shift+Ctrl+v'), 'Ctrl+Shift+V')
  assert.equal(normalizeShortcut('Control+Alt+F5'), 'Ctrl+Alt+F5')
  assert.equal(normalizeShortcut('Super+ArrowUp'), 'Super+Up')
})

test('rechaza combinaciones incompletas o modificadores sin tecla', () => {
  assert.equal(normalizeShortcut('V'), null)
  assert.equal(normalizeShortcut('Alt+Shift'), null)
  assert.equal(normalizeShortcut('Alt+TeclaInventada'), null)
  assert.equal(normalizeShortcut(''), null)
  assert.equal(normalizeShortcut(null), null)
})

test('convierte una pulsación de teclado a una combinación canónica', () => {
  const { modifiers, key } = shortcutFromKeyboardEvent({
    ctrlKey: true,
    altKey: false,
    shiftKey: true,
    metaKey: false,
    code: 'KeyV'
  })
  assert.deepEqual(modifiers, ['Ctrl', 'Shift'])
  assert.equal(key, 'V')
  assert.equal(normalizeShortcut([...modifiers, key].join('+')), 'Ctrl+Shift+V')
  assert.equal(shortcutFromKeyboardEvent({ code: 'Digit7' }).key, '7')
  assert.equal(shortcutFromKeyboardEvent({ code: 'ArrowDown' }).key, 'Down')
  assert.equal(shortcutFromKeyboardEvent({ code: 'KeyV', metaKey: true }).modifiers[0], 'Super')
})

test('formatea el atajo para mostrarlo en la interfaz', () => {
  assert.equal(formatShortcut('Alt+v'), 'Alt + V')
  assert.equal(formatShortcut('no-es-un-atajo'), 'no-es-un-atajo')
})
