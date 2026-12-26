import assert from 'node:assert/strict'
import test from 'node:test'
import { calculateSnappedBounds } from '../src/main/snapManager.js'

const workArea = { x: 0, y: 0, width: 1920, height: 1040 }

test('acopla al borde más cercano manteniendo el margen', () => {
  const left = calculateSnappedBounds({ x: 17, y: 300, width: 640, height: 72 }, workArea)
  assert.equal(left.snapped, true)
  assert.deepEqual(left.bounds, { x: 8, y: 300, width: 640, height: 72 })

  const bottom = calculateSnappedBounds({ x: 640, y: 962, width: 640, height: 72 }, workArea)
  assert.equal(bottom.snapped, true)
  assert.equal(bottom.bounds.y, 960)
})

test('no mueve una ventana que está lejos de todos los bordes', () => {
  const result = calculateSnappedBounds({ x: 500, y: 300, width: 640, height: 72 }, workArea)
  assert.equal(result.snapped, false)
  assert.deepEqual(result.bounds, { x: 500, y: 300, width: 640, height: 72 })
})

test('si dos bordes son posibles elige el más cercano', () => {
  const result = calculateSnappedBounds(
    { x: 28, y: 12, width: 300, height: 72 },
    { x: 0, y: 0, width: 360, height: 72 }
  )
  assert.equal(result.snapped, true)
  assert.equal(result.bounds.x, 8)
})
