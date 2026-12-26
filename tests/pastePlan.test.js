import assert from 'node:assert/strict'
import test from 'node:test'
import { buildPastePlan, describeSeparator } from '../src/shared/pastePlan.js'

const clips = [
  { id: 'a', type: 'text', content: 'uno' },
  { id: 'b', type: 'text', content: 'dos' },
  { id: 'c', type: 'text', content: 'tres' }
]

test('planifica textos en el orden seleccionado y sin añadir nada al último', () => {
  assert.deepEqual(
    buildPastePlan(clips).map((operation) => operation.text),
    ['uno', 'dos', 'tres']
  )
  assert.deepEqual(
    buildPastePlan(clips, { pasteSpacing: true }).map((operation) => operation.text),
    ['uno ', 'dos ', 'tres']
  )
  assert.deepEqual(
    buildPastePlan(clips, { pasteNewline: true }).map((operation) => operation.text),
    ['uno\n', 'dos\n', 'tres']
  )
  assert.deepEqual(
    buildPastePlan(clips, { pasteSpacing: true, pasteNewline: true }).map((operation) => operation.text),
    ['uno \n', 'dos \n', 'tres']
  )
})

test('un único fragmento nunca recibe separador', () => {
  assert.equal(buildPastePlan([clips[0]], { pasteSpacing: true, pasteNewline: true })[0].text, 'uno')
})

test('intercala el separador como operación propia después de una imagen', () => {
  const image = { id: 'i', type: 'image', content: 'copymaster-media://clip/i' }
  const plan = buildPastePlan([image, clips[0]], { pasteNewline: true })
  assert.deepEqual(plan.map((operation) => operation.type), ['image', 'text', 'text'])
  assert.equal(plan[1].separator, true)
  assert.equal(plan[1].text, '\n')
  assert.equal(plan[2].text, 'uno')
})

test('describe el separador de forma legible', () => {
  assert.equal(describeSeparator(), 'sin separación adicional')
  assert.equal(describeSeparator({ pasteSpacing: true }), 'un espacio')
  assert.equal(describeSeparator({ pasteNewline: true }), 'un salto de línea')
  assert.equal(
    describeSeparator({ pasteSpacing: true, pasteNewline: true }),
    'espacio y salto de línea'
  )
})
