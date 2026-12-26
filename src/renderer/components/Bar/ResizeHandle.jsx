import { useEffect, useRef } from 'react'
import { WINDOW_LIMITS } from '../../../shared/appConfig.js'

export default function ResizeHandle() {
  const cleanupRef = useRef(null)

  useEffect(() => () => cleanupRef.current?.(), [])

  const startResize = (event) => {
    event.preventDefault()
    const startY = event.clientY
    const startHeight = window.innerHeight
    const previousCursor = document.body.style.cursor
    document.body.style.cursor = 'ns-resize'

    const onMove = (moveEvent) => {
      const nextHeight = Math.min(
        WINDOW_LIMITS.maxBaseHeight,
        Math.max(WINDOW_LIMITS.minHeight, startHeight + moveEvent.clientY - startY)
      )
      window.copyMaster.window.setBaseHeight(nextHeight)
    }

    const stop = () => {
      window.removeEventListener('mousemove', onMove)
      window.removeEventListener('mouseup', stop)
      window.removeEventListener('blur', stop)
      document.body.style.cursor = previousCursor
      cleanupRef.current = null
    }

    cleanupRef.current = stop
    window.addEventListener('mousemove', onMove)
    window.addEventListener('mouseup', stop)
    window.addEventListener('blur', stop)
  }

  return (
    <div
      onMouseDown={startResize}
      title="Arrastra para cambiar la altura de la barra"
      aria-label="Cambiar altura de la barra"
      className="no-drag flex h-1.5 w-full shrink-0 cursor-ns-resize items-center justify-center"
    >
      <span className="h-1 w-8 rounded-full bg-[var(--border)] transition-colors duration-150 hover:bg-[var(--accent)]" />
    </div>
  )
}
