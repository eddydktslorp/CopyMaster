//! Núcleo de entrada de CopyMaster.
//! Se ejecuta desde la aplicación WPF para inyectar Ctrl+V mediante SendInput.

use std::env;
use std::mem::size_of;
use std::process::ExitCode;

const VERSION: &str = env!("CARGO_PKG_VERSION");
const INPUT_KEYBOARD: u32 = 1;
const KEYEVENTF_KEYUP: u32 = 0x0002;
const VK_CONTROL: u16 = 0x11;
const VK_V: u16 = 0x56;

#[repr(C)]
#[derive(Clone, Copy)]
struct KeybdInput {
    w_vk: u16,
    w_scan: u16,
    dw_flags: u32,
    time: u32,
    dw_extra_info: usize,
}

#[repr(C)]
#[derive(Clone, Copy)]
struct MouseInput {
    dx: i32,
    dy: i32,
    mouse_data: u32,
    dw_flags: u32,
    time: u32,
    dw_extra_info: usize,
}

#[repr(C)]
#[derive(Clone, Copy)]
struct HardwareInput {
    u_msg: u32,
    w_param_l: u16,
    w_param_h: u16,
}

#[repr(C)]
union InputUnion {
    mi: MouseInput,
    ki: KeybdInput,
    hi: HardwareInput,
}

#[repr(C)]
struct Input {
    kind: u32,
    data: InputUnion,
}

#[link(name = "user32")]
extern "system" {
    fn SendInput(count: u32, inputs: *const Input, size: i32) -> u32;
    fn MapVirtualKeyW(code: u32, map_type: u32) -> u32;
    fn GetForegroundWindow() -> *mut core::ffi::c_void;
}

fn key_input(vk: u16, release: bool) -> Input {
    let scan = unsafe { MapVirtualKeyW(vk as u32, 0) as u16 };
    Input {
        kind: INPUT_KEYBOARD,
        data: InputUnion {
            ki: KeybdInput {
                w_vk: vk,
                w_scan: scan,
                dw_flags: if release { KEYEVENTF_KEYUP } else { 0 },
                time: 0,
                dw_extra_info: 0,
            },
        },
    }
}

fn ctrl_v_sequence() -> [Input; 4] {
    [
        key_input(VK_CONTROL, false),
        key_input(VK_V, false),
        key_input(VK_V, true),
        key_input(VK_CONTROL, true),
    ]
}

fn send_ctrl_v() -> Result<(), &'static str> {
    if size_of::<Input>() != 40 {
        return Err("tamaño de INPUT incompatible");
    }
    let sequence = ctrl_v_sequence();
    let sent = unsafe { SendInput(sequence.len() as u32, sequence.as_ptr(), size_of::<Input>() as i32) };
    if sent != sequence.len() as u32 {
        return Err("Windows rechazó SendInput");
    }
    Ok(())
}

fn main() -> ExitCode {
    let args: Vec<String> = env::args().skip(1).collect();
    match args.first().map(String::as_str) {
        Some("send-ctrl-v") => match send_ctrl_v() {
            Ok(()) => {
                let foreground = unsafe { GetForegroundWindow() as usize };
                println!("ok foreground={foreground}");
                ExitCode::SUCCESS
            }
            Err(message) => {
                eprintln!("error: {message}");
                ExitCode::from(2)
            }
        },
        Some("--version") | Some("-V") => {
            println!("copymaster-core {VERSION}");
            ExitCode::SUCCESS
        }
        _ => {
            eprintln!("Uso: copymaster-core send-ctrl-v | --version");
            ExitCode::from(64)
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn input_layout_matches_win64() {
        assert_eq!(size_of::<Input>(), 40);
        assert_eq!(size_of::<KeybdInput>(), 24);
    }

    #[test]
    fn builds_ctrl_v_sequence() {
        let sequence = ctrl_v_sequence();
        unsafe {
            assert_eq!(sequence[0].kind, INPUT_KEYBOARD);
            assert_eq!(sequence[0].data.ki.w_vk, VK_CONTROL);
            assert_eq!(sequence[1].data.ki.w_vk, VK_V);
            assert_eq!(sequence[1].data.ki.dw_flags, 0);
            assert_eq!(sequence[2].data.ki.dw_flags, KEYEVENTF_KEYUP);
            assert_eq!(sequence[3].data.ki.w_vk, VK_CONTROL);
            assert_eq!(sequence[3].data.ki.dw_flags, KEYEVENTF_KEYUP);
        }
    }
}
