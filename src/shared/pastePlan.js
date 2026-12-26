/**
 * Convierte los fragmentos elegidos en operaciones consecutivas de portapapeles.
 * El separador se aplica entre fragmentos, nunca después del último.
 */
export function buildPastePlan(clips, { pasteSpacing = false, pasteNewline = false } = {}) {
  const validClips = clips.filter(Boolean)
  const separator = `${pasteSpacing ? ' ' : ''}${pasteNewline ? '\n' : ''}`
  const plan = []

  validClips.forEach((clip, index) => {
    const hasNext = index < validClips.length - 1
    const suffix = hasNext ? separator : ''

    if (clip.type === 'image') {
      plan.push({ type: 'image', clip })
      if (suffix) plan.push({ type: 'text', text: suffix, separator: true })
    } else {
      plan.push({ type: 'text', clip, text: `${clip.content}${suffix}` })
    }
  })

  return plan
}

export function describeSeparator({ pasteSpacing = false, pasteNewline = false } = {}) {
  if (pasteSpacing && pasteNewline) return 'espacio y salto de línea'
  if (pasteSpacing) return 'un espacio'
  if (pasteNewline) return 'un salto de línea'
  return 'sin separación adicional'
}
