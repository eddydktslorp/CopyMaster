import assert from 'node:assert/strict'
import fs from 'node:fs'
import os from 'node:os'
import path from 'node:path'
import test from 'node:test'
import {
  createDataStore,
  sanitizeSettings,
  sanitizeWindowBounds
} from '../src/main/store.js'
import { DEFAULT_SETTINGS, MAX_CLIPS } from '../src/shared/appConfig.js'

function makeDirectory(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'copymaster-test-'))
  t.after(() => fs.rmSync(directory, { recursive: true, force: true }))
  return directory
}

test('sanea ajustes y descarta tipos o rangos inválidos', () => {
  assert.deepEqual(sanitizeSettings({}), DEFAULT_SETTINGS)
  const settings = sanitizeSettings({
    theme: 'inexistente',
    transparency: 5,
    blur: 100,
    accentColor: '#ABCDEF',
    backgroundStyle: 'hud',
    pasteSpacing: true,
    autostart: 'sí',
    shortcutToggle: 'shift+ctrl+v'
  })
  assert.equal(settings.theme, 'dark')
  assert.equal(settings.transparency, 1)
  assert.equal(settings.blur, 40)
  assert.equal(settings.accentColor, '#abcdef')
  assert.equal(settings.backgroundStyle, 'hud')
  assert.equal(settings.pasteSpacing, true)
  assert.equal(settings.autostart, false)
  assert.equal(settings.shortcutToggle, 'Ctrl+Shift+V')
})

test('mantiene los límites de tamaño y posición de la ventana', () => {
  assert.deepEqual(sanitizeWindowBounds({ width: 10, height: 9999, x: 'oops' }), {
    x: null,
    y: null,
    width: 500,
    height: 360
  })
})

test('persiste textos, los deduplica y conserva el orden más reciente', (t) => {
  const directory = makeDirectory(t)
  const store = createDataStore(directory)
  const first = store.addTextClip('primero')
  store.addTextClip('segundo')
  const repeated = store.addTextClip('primero')

  assert.equal(repeated.id, first.id)
  assert.deepEqual(store.getClips().map((clip) => clip.content), ['primero', 'segundo'])

  const reloaded = createDataStore(directory)
  assert.deepEqual(reloaded.getClips().map((clip) => clip.content), ['primero', 'segundo'])
  assert.equal(reloaded.getClips()[0].preview, 'primero')
})

test('guarda imágenes en media, las sirve mediante URL interna y las limpia', (t) => {
  const directory = makeDirectory(t)
  const store = createDataStore(directory)
  const png = Buffer.from('png-de-prueba')
  const clip = store.addImageClip(png, { width: 80, height: 60 })

  assert.equal(clip.type, 'image')
  assert.equal(clip.content, `copymaster-media://clip/${clip.id}`)
  assert.equal(clip.width, 80)
  assert.ok(fs.existsSync(store.getMediaPath(clip.id)))

  const reloaded = createDataStore(directory)
  assert.equal(reloaded.getClips().length, 1)
  assert.equal(reloaded.addImageClip(png, { width: 80, height: 60 }).id, clip.id)
  assert.equal(reloaded.getClips().length, 1)

  assert.equal(reloaded.removeClip(clip.id), true)
  assert.equal(fs.existsSync(path.join(directory, 'media', `${clip.id}.png`)), false)
  assert.equal(reloaded.getClips().length, 0)
})

test('respeta el máximo de fragmentos y elimina los medios antiguos', (t) => {
  const directory = makeDirectory(t)
  const store = createDataStore(directory)
  for (let index = 0; index < MAX_CLIPS + 3; index += 1) {
    store.addTextClip(`fragmento-${index}`)
  }
  assert.equal(store.getClips().length, MAX_CLIPS)
  assert.equal(store.getClips()[0].content, `fragmento-${MAX_CLIPS + 2}`)
  assert.equal(store.getClips().at(-1).content, 'fragmento-3')
})

test('migra el atajo del formato anterior y recupera un archivo corrupto', (t) => {
  const directory = makeDirectory(t)
  const legacy = {
    settings: { theme: 'rose' },
    shortcuts: { toggle: 'Control+Alt+X' },
    windowBounds: { x: 10, y: 15, width: 650, height: 80 },
    clips: []
  }
  fs.writeFileSync(path.join(directory, 'data.json'), JSON.stringify(legacy))

  const migrated = createDataStore(directory)
  assert.equal(migrated.getSettings().theme, 'rose')
  assert.equal(migrated.getSettings().shortcutToggle, 'Ctrl+Alt+X')
  assert.equal(migrated.getWindowBounds().width, 650)

  fs.writeFileSync(path.join(directory, 'data.json'), '{esto no es json')
  const recovered = createDataStore(directory)
  assert.deepEqual(recovered.getSettings(), DEFAULT_SETTINGS)
  assert.ok(fs.readdirSync(directory).some((name) => name.startsWith('data.json.corrupt-')))
})

test('borrar todo elimina los archivos de imagen asociados', (t) => {
  const directory = makeDirectory(t)
  const store = createDataStore(directory)
  const clip = store.addImageClip(Buffer.from('imagen'), { width: 12, height: 10 })
  const file = store.getMediaPath(clip.id)
  assert.ok(fs.existsSync(file))
  store.clearClips()
  assert.equal(store.getClips().length, 0)
  assert.equal(fs.existsSync(file), false)
})
