using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace CopyMaster
{
    public static class PlatformService
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "CopyMaster";
        public static string LastError { get; private set; }

        private static string StartupScriptPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                    "CopyMaster.vbs"
                );
            }
        }

        public static IntPtr GetForegroundWindow()
        {
            return NativeMethods.GetForegroundWindow();
        }

        public static bool IsUsableWindow(IntPtr handle)
        {
            return handle != IntPtr.Zero && NativeMethods.IsWindow(handle) && NativeMethods.IsWindowVisible(handle);
        }

        public static bool FocusWindow(IntPtr target)
        {
            if (!NativeMethods.IsWindow(target)) return false;
            // No tocar una ventana que ya está activa: en navegadores, un ShowWindow
            // innecesario puede robar el foco al campo editable que había dentro.
            if (NativeMethods.GetForegroundWindow() == target) return true;
            if (NativeMethods.IsIconic(target)) NativeMethods.ShowWindow(target, NativeMethods.SW_RESTORE);
            else if (!NativeMethods.IsWindowVisible(target)) NativeMethods.ShowWindow(target, NativeMethods.SW_SHOW);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (NativeMethods.GetForegroundWindow() == target) return true;

                IntPtr foreground = NativeMethods.GetForegroundWindow();
                uint currentThread = NativeMethods.GetCurrentThreadId();
                uint dummy;
                uint foregroundThread = foreground == IntPtr.Zero
                    ? 0
                    : NativeMethods.GetWindowThreadProcessId(foreground, out dummy);
                uint targetThread = NativeMethods.GetWindowThreadProcessId(target, out dummy);

                bool attachedForeground = foregroundThread != 0 && foregroundThread != currentThread
                    && NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
                bool attachedTarget = targetThread != 0 && targetThread != currentThread
                    && NativeMethods.AttachThreadInput(currentThread, targetThread, true);

                NativeMethods.BringWindowToTop(target);
                NativeMethods.SetForegroundWindow(target);

                if (attachedTarget) NativeMethods.AttachThreadInput(currentThread, targetThread, false);
                if (attachedForeground) NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
                Thread.Sleep(90);
            }
            return NativeMethods.GetForegroundWindow() == target;
        }

        public static void SendCtrlV()
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[]
            {
                MakeKeyInput(NativeMethods.VK_CONTROL, 0),
                MakeKeyInput(NativeMethods.VK_V, 0),
                MakeKeyInput(NativeMethods.VK_V, NativeMethods.KEYEVENTF_KEYUP),
                MakeKeyInput(NativeMethods.VK_CONTROL, NativeMethods.KEYEVENTF_KEYUP)
            };
            int size = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            uint sent = NativeMethods.SendInput((uint)inputs.Length, inputs, size);
            if (sent != inputs.Length)
            {
                throw new InvalidOperationException("Windows rechazó la entrada de teclado simulada.");
            }
        }

        private static NativeMethods.INPUT MakeKeyInput(uint virtualKey, uint flags)
        {
            NativeMethods.INPUT input = new NativeMethods.INPUT();
            input.type = NativeMethods.INPUT_KEYBOARD;
            input.u.ki.wVk = (ushort)virtualKey;
            input.u.ki.wScan = (ushort)NativeMethods.MapVirtualKey(virtualKey, 0);
            input.u.ki.dwFlags = flags;
            input.u.ki.time = 0;
            input.u.ki.dwExtraInfo = UIntPtr.Zero;
            return input;
        }

        public static string AutostartCommand()
        {
            return "\"" + Process.GetCurrentProcess().MainModule.FileName + "\" --hidden";
        }

        public static bool ReadAutostart()
        {
            return ReadRegistryAutostart() || File.Exists(StartupScriptPath);
        }

        private static bool ReadRegistryAutostart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    return key.GetValue(RunValueName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutostart(bool enabled)
        {
            LastError = null;
            try
            {
                if (enabled)
                {
                    try
                    {
                        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                        {
                            if (key != null)
                                key.SetValue(RunValueName, AutostartCommand(), RegistryValueKind.String);
                        }
                    }
                    catch (Exception ex) { LastError = ex.Message; }
                    if (!ReadRegistryAutostart())
                    {
                        string script = "On Error Resume Next\r\n" +
                            "CreateObject(\"WScript.Shell\").Run \"" +
                            AutostartCommand().Replace("\"", "\"\"") + "\", 0, False\r\n";
                        File.WriteAllText(StartupScriptPath, script, Encoding.Unicode);
                        LastError = null;
                    }
                }
                else
                {
                    try
                    {
                        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                        {
                            if (key != null) key.DeleteValue(RunValueName, false);
                        }
                    }
                    catch { }
                    if (File.Exists(StartupScriptPath)) File.Delete(StartupScriptPath);
                }
                return ReadAutostart() == enabled;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }
    }
}
