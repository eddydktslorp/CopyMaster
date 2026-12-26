import { WINDOW_LIMITS } from '../shared/appConfig.js'

/**
 * Calcula el acople a los bordes del área útil. `workArea` ya descuenta una
 * barra de tareas visible, por lo que no hace falta detectarla por separado.
 */
export function calculateSnappedBounds(bounds, workArea) {
  const { snapThreshold: threshold, snapMargin: margin } = WINDOW_LIMITS
  const result = { ...bounds }
  let snapped = false

  if (bounds.width < workArea.width) {
    const leftDistance = Math.abs(bounds.x - workArea.x)
    const rightDistance = Math.abs(workArea.x + workArea.width - (bounds.x + bounds.width))

    if (leftDistance <= threshold || rightDistance <= threshold) {
      result.x = leftDistance <= rightDistance
        ? workArea.x + margin
        : workArea.x + workArea.width - bounds.width - margin
      snapped = true
    }
  }

  if (bounds.height < workArea.height) {
    const topDistance = Math.abs(bounds.y - workArea.y)
    const bottomDistance = Math.abs(workArea.y + workArea.height - (bounds.y + bounds.height))

    if (topDistance <= threshold || bottomDistance <= threshold) {
      result.y = topDistance <= bottomDistance
        ? workArea.y + margin
        : workArea.y + workArea.height - bounds.height - margin
      snapped = true
    }
  }

  return { bounds: result, snapped }
}

export function setupSnapBehavior(win, { getWorkArea, isPaused, onSnapped }) {
  let timer = null

  const onMoved = () => {
    if (isPaused?.()) return
    if (timer) clearTimeout(timer)
    timer = setTimeout(() => {
      timer = null
      if (isPaused?.()) return
      const bounds = win.getBounds()
      const { bounds: nextBounds, snapped } = calculateSnappedBounds(bounds, getWorkArea(bounds))
      if (!snapped) return
      win.setBounds(nextBounds, true)
      onSnapped?.(nextBounds)
    }, 80)
  }

  win.on('moved', onMoved)

  return () => {
    if (timer) clearTimeout(timer)
    win.removeListener('moved', onMoved)
  }
}
