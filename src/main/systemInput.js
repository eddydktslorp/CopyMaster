const KEYEVENTF_KEYUP = 0x0002
const VK_CONTROL = 0x11
const VK_V = 0x56
const SW_RESTORE = 9
const SW_SHOW = 5

function wait(milliseconds) {
  return new Promise((resolve) => setTimeout(resolve, milliseconds))
}

export function windowHandleNumber(browserWindow) {
  const buffer = browserWindow.getNativeWindowHandle()
  return buffer.length >= 8
    ? Number(buffer.readBigUInt64LE(0))
    : buffer.readUInt32LE(0)
}

function unavailableInput(reason) {
  const fail = () => {
    throw new Error(reason)
  }
  return {
    available: false,
    getForegroundWindow: () => null,
    isWindow: () => false,
    focusWindow: async () => false,
    sendCtrlV: fail
  }
}

/**
 * Entrada global de Windows mediante user32.dll. Koffi usa N-API, por lo que
 * el mismo binario sirve con distintas versiones de Electron sin recompilar.
 */
export async function createSystemInput(platform = process.platform) {
  if (platform !== 'win32') {
    return unavailableInput('El pegado global automático solo está disponible en Windows.')
  }

  let koffi
  let user32
  let kernel32
  try {
    const module = await import('koffi')
    koffi = module.default ?? module
    user32 = koffi.load('user32.dll')
    kernel32 = koffi.load('kernel32.dll')
  } catch {
    return unavailableInput('No se pudo cargar el control de entrada de Windows.')
  }

  const GetForegroundWindow = user32.func('uintptr_t __stdcall GetForegroundWindow()')
  const IsWindow = user32.func('bool __stdcall IsWindow(uintptr_t hWnd)')
  const IsIconic = user32.func('bool __stdcall IsIconic(uintptr_t hWnd)')
  const ShowWindow = user32.func('bool __stdcall ShowWindow(uintptr_t hWnd, int nCmdShow)')
  const BringWindowToTop = user32.func('bool __stdcall BringWindowToTop(uintptr_t hWnd)')
  const SetForegroundWindow = user32.func('bool __stdcall SetForegroundWindow(uintptr_t hWnd)')
  const SetFocus = user32.func('uintptr_t __stdcall SetFocus(uintptr_t hWnd)')
  const GetWindowThreadProcessId = user32.func(
    'uint32_t __stdcall GetWindowThreadProcessId(uintptr_t hWnd, void *lpdwProcessId)'
  )
  const AttachThreadInput = user32.func(
    'bool __stdcall AttachThreadInput(uint32_t idAttach, uint32_t idAttachTo, bool fAttach)'
  )
  const GetCurrentThreadId = kernel32.func('uint32_t __stdcall GetCurrentThreadId()')
  const MapVirtualKeyW = user32.func('uint32_t __stdcall MapVirtualKeyW(uint32_t uCode, uint32_t uMapType)')

  const MOUSEINPUT = koffi.struct('COPYMASTER_MOUSEINPUT', {
    dx: 'int32_t',
    dy: 'int32_t',
    mouseData: 'uint32_t',
    dwFlags: 'uint32_t',
    time: 'uint32_t',
    dwExtraInfo: 'uintptr_t'
  })
  const KEYBDINPUT = koffi.struct('COPYMASTER_KEYBDINPUT', {
    wVk: 'uint16_t',
    wScan: 'uint16_t',
    dwFlags: 'uint32_t',
    time: 'uint32_t',
    dwExtraInfo: 'uintptr_t'
  })
  const HARDWAREINPUT = koffi.struct('COPYMASTER_HARDWAREINPUT', {
    uMsg: 'uint32_t',
    wParamL: 'uint16_t',
    wParamH: 'uint16_t'
  })
  const INPUT_UNION = koffi.union('COPYMASTER_INPUT_UNION', {
    mi: MOUSEINPUT,
    ki: KEYBDINPUT,
    hi: HARDWAREINPUT
  })
  const INPUT = koffi.struct('COPYMASTER_INPUT', {
    type: 'uint32_t',
    union: INPUT_UNION
  })
  const SendInput = user32.func(
    'uint32_t __stdcall SendInput(uint32_t cInputs, COPYMASTER_INPUT *pInputs, int cbSize)'
  )
  const inputSize = koffi.sizeof(INPUT)

  function keyboardInput(virtualKey, flags) {
    return {
      type: 1,
      union: {
        ki: {
          wVk: virtualKey,
          wScan: Number(MapVirtualKeyW(virtualKey, 0)),
          dwFlags: flags,
          time: 0,
          dwExtraInfo: 0
        }
      }
    }
  }

  function getForegroundWindow() {
    const handle = Number(GetForegroundWindow())
    return handle > 0 ? handle : null
  }

  function isWindow(handle) {
    return Boolean(handle) && Boolean(IsWindow(handle))
  }

  async function focusWindow(handle) {
    if (!isWindow(handle)) return false
    if (IsIconic(handle)) ShowWindow(handle, SW_RESTORE)
    else ShowWindow(handle, SW_SHOW)

    for (let attempt = 0; attempt < 2; attempt += 1) {
      if (getForegroundWindow() === handle) return true

      const foreground = getForegroundWindow()
      const currentThread = Number(GetCurrentThreadId())
      const foregroundThread = foreground
        ? Number(GetWindowThreadProcessId(foreground, null))
        : 0
      const targetThread = Number(GetWindowThreadProcessId(handle, null))
      const attachedForeground = foregroundThread > 0
        && foregroundThread !== currentThread
        && Boolean(AttachThreadInput(currentThread, foregroundThread, true))
      const attachedTarget = targetThread > 0
        && targetThread !== currentThread
        && Boolean(AttachThreadInput(currentThread, targetThread, true))

      BringWindowToTop(handle)
      SetForegroundWindow(handle)
      SetFocus(handle)

      if (attachedTarget) AttachThreadInput(currentThread, targetThread, false)
      if (attachedForeground) AttachThreadInput(currentThread, foregroundThread, false)

      await wait(100)
    }

    return getForegroundWindow() === handle
  }

  async function sendCtrlV() {
    const down = [
      keyboardInput(VK_CONTROL, 0),
      keyboardInput(VK_V, 0)
    ]
    const up = [
      keyboardInput(VK_V, KEYEVENTF_KEYUP),
      keyboardInput(VK_CONTROL, KEYEVENTF_KEYUP)
    ]
    const sentDown = SendInput(down.length, down, inputSize)
    await wait(22)
    const sentUp = SendInput(up.length, up, inputSize)
    if (sentDown !== down.length || sentUp !== up.length) {
      throw new Error('Windows rechazó la entrada de teclado simulada.')
    }
  }

  return {
    available: true,
    getForegroundWindow,
    isWindow,
    focusWindow,
    sendCtrlV
  }
}
