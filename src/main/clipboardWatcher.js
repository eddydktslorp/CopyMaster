import { createHash } from 'node:crypto'
import { clipboard } from 'electron'
import { CLIPBOARD_POLL_MS } from '../shared/appConfig.js'

function hashPng(png) {
  return createHash('sha256').update(png).digest('hex')
}

function readImageFingerprint() {
  const image = clipboard.readImage()
  if (image.isEmpty()) return { image: null, png: null, hash: null }
  const png = image.toPNG()
  return { image, png, hash: hashPng(png) }
}

/**
 * Observa el portapapeles mientras la aplicación está abierta. Si hay texto,
 * ese formato tiene prioridad; si no, se captura una imagen. Esto evita que un
 * mismo elemento con texto e imagen se registre dos veces en cada sondeo.
 */
export function startClipboardWatcher({ onText, onImage }) {
  let lastText = clipboard.readText()
  let lastImageHash = readImageFingerprint().hash
  let timer = null

  function poll() {
    const text = clipboard.readText()

    if (text) {
      if (text !== lastText) {
        lastText = text
        lastImageHash = null
        onText(text)
      }
      return
    }

    const { image, png, hash } = readImageFingerprint()
    if (image && hash !== lastImageHash) {
      lastText = ''
      lastImageHash = hash
      onImage(image, png)
      return
    }

    if (!image) {
      lastText = ''
      lastImageHash = null
    }
  }

  timer = setInterval(poll, CLIPBOARD_POLL_MS)

  return {
    /** Evita que una escritura propia se capture como si fuera del usuario. */
    ignoreWrittenText(text) {
      lastText = text
      lastImageHash = null
    },

    ignoreWrittenImage() {
      lastText = ''
      lastImageHash = readImageFingerprint().hash
    },

    stop() {
      if (timer) clearInterval(timer)
      timer = null
    }
  }
}
