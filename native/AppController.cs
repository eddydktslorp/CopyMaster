using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace CopyMaster
{
    public sealed class AppController : IDisposable
    {
        private const int HotkeyId = 0x434D;
        private readonly DataStore _store;
        private readonly ClipboardService _capture;
        private readonly List<string> _selectedIds = new List<string>();
        private readonly DispatcherTimer _foregroundTimer;
        private WinForms.NotifyIcon _tray;
        private WinForms.ToolStripMenuItem _trayPauseItem;
        private CopyMasterWindow _window;
        private IntPtr _windowHandle = IntPtr.Zero;
        private HwndSource _source;
        private HotkeySpec _hotkey;
        private IntPtr _lastExternalWindow = IntPtr.Zero;
        private bool _hotkeyRegistered;
        private bool _expanded;
        private bool _chooseMode;
        private bool _settingsOpen;
        private bool _isPasting;
        private bool _capturePaused;
        private bool _quitting;
        private string _search = string.Empty;

        public SettingsModel Settings { get { return _store.Settings; } }
        public List<ClipModel> Clips { get { return _store.Clips; } }
        public WindowBoundsModel WindowBounds { get { return _store.WindowBounds; } }
        public string SearchText { get { return _search; } }
        public bool IsExpanded { get { return _expanded; } }
        public bool IsSettingsOpen { get { return _settingsOpen; } }
        public bool IsChooseMode { get { return _chooseMode; } }
        public bool IsPasting { get { return _isPasting; } }
        public bool IsCapturePaused { get { return _capturePaused; } }
        public IList<string> SelectedIds { get { return _selectedIds.AsReadOnly(); } }
        public bool IsAutoStartInstalled { get { return PlatformService.ReadAutostart(); } }

        public WindowMode Mode
        {
            get
            {
                if (_settingsOpen) return WindowMode.Settings;
                if (_expanded) return WindowMode.Expanded;
                return WindowMode.Collapsed;
            }
        }

        public AppController(bool startHidden)
        {
            AppPaths.Initialize();
            _store = new DataStore();
            _store.Load();
            _capture = new ClipboardService();
            _capture.TextCaptured = OnCapturedText;
            _capture.ImageCaptured = OnCapturedImage;
            _foregroundTimer = new DispatcherTimer();
            _foregroundTimer.Interval = TimeSpan.FromMilliseconds(100);
            _foregroundTimer.Tick += delegate { TrackExternalForeground(); };
            _startHidden = startHidden;
        }

        private readonly bool _startHidden;

        public void AttachWindow(CopyMasterWindow window)
        {
            _window = window;
        }

        public void Start()
        {
            bool actualAutostart = PlatformService.ReadAutostart();
            if (actualAutostart)
            {
                // Si la aplicación cambió de ruta (instalada/portable), actualiza el destino.
                bool refreshed = PlatformService.SetAutostart(true);
                actualAutostart = refreshed || PlatformService.ReadAutostart();
            }
            if (actualAutostart != _store.Settings.Autostart)
            {
                _store.Settings.Autostart = actualAutostart;
                _store.Save();
            }
            ThemeManager.Apply(Application.Current, _store.Settings);
            _window.SetWindowOpacity(_store.Settings.Transparency);
            _window.RefreshThemeState();
            _window.EnsureHandle();
            CreateTray();
            _capture.Start();
            _foregroundTimer.Start();

            if (!_startHidden)
            {
                _expanded = true;
                _window.Topmost = true;
                _window.ApplyMode();
                _window.Show();
                _window.Activate();
            }
            else
            {
                _window.ApplyMode();
            }
            _window.RefreshState();
        }

        public void OnSourceInitialized(IntPtr handle, HwndSource source)
        {
            _windowHandle = handle;
            _source = source;
            _source.AddHook(WndProc);

            // Redondeo nativo en Windows 11. En sistemas anteriores se mantiene el borde estándar.
            try
            {
                int preference = 2;
                NativeMethods.DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
            }
            catch { }

            _hotkey = HotkeySpec.Parse(_store.Settings.ShortcutToggle);
            if (_hotkey == null) _hotkey = HotkeySpec.Parse("Alt+V");
            TryRegisterHotkey(_hotkey, true);
            TrackExternalForeground();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
            {
                handled = true;
                ToggleOverlayFromHotkey();
            }
            else if (msg == Program.ShowMessageId && Program.ShowMessageId != 0)
            {
                handled = true;
                ShowHistory();
            }
            return IntPtr.Zero;
        }

        private void TrackExternalForeground()
        {
            IntPtr foreground = PlatformService.GetForegroundWindow();
            if (foreground != IntPtr.Zero && foreground != _windowHandle && PlatformService.IsUsableWindow(foreground))
            {
                _lastExternalWindow = foreground;
            }
        }

        public void CaptureExternalForeground()
        {
            TrackExternalForeground();
        }

        private bool TryRegisterHotkey(HotkeySpec spec, bool initial)
        {
            if (spec == null) return false;
            if (_hotkeyRegistered) NativeMethods.UnregisterHotKey(_windowHandle, HotkeyId);
            _hotkeyRegistered = false;
            bool ok = NativeMethods.RegisterHotKey(
                _windowHandle, HotkeyId, spec.Modifiers | NativeMethods.MOD_NOREPEAT, spec.VirtualKey
            );
            if (ok)
            {
                _hotkeyRegistered = true;
                _hotkey = spec;
                return true;
            }
            if (!initial && _hotkey != null)
            {
                bool restored = NativeMethods.RegisterHotKey(
                    _windowHandle, HotkeyId, _hotkey.Modifiers | NativeMethods.MOD_NOREPEAT, _hotkey.VirtualKey
                );
                _hotkeyRegistered = restored;
            }
            if (initial)
            {
                _window.QueueToast(
                    "No se pudo usar " + HotkeySpec.FormatDisplay(spec.Canonical) +
                    ". Puede estar reservado por otra aplicación. Elige otro atajo en Ajustes.",
                    "error"
                );
            }
            return false;
        }

        public bool TrySetShortcut(string accelerator)
        {
            HotkeySpec spec = HotkeySpec.Parse(accelerator);
            if (spec == null)
            {
                _window.ShowToast("La combinación debe incluir al menos un modificador y una tecla.", "error");
                return false;
            }
            if (_hotkey != null && spec.Canonical == _hotkey.Canonical)
            {
                if (!_hotkeyRegistered && !TryRegisterHotkey(spec, false)) return false;
                _store.Settings.ShortcutToggle = spec.Canonical;
                _store.Save();
                return true;
            }
            if (!TryRegisterHotkey(spec, false))
            {
                _window.ShowToast("No se pudo usar " + HotkeySpec.FormatDisplay(spec.Canonical) +
                    ". Puede estar reservado por otra aplicación.", "error");
                return false;
            }
            _store.Settings.ShortcutToggle = spec.Canonical;
            _store.Save();
            return true;
        }

        public void ToggleOverlayFromHotkey()
        {
            if (_window.IsVisible)
            {
                HideWindow();
                return;
            }
            if (_isPasting) return;
            TrackExternalForeground();
            if (!_window.IsVisible) _window.Show();
            if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
            _expanded = true;
            _settingsOpen = false;
            _window.Topmost = true;
            _window.ApplyMode();
            _window.Activate();
            _window.RefreshState();
        }

        public void ShowHistory()
        {
            if (_isPasting) return;
            _expanded = true;
            _settingsOpen = false;
            _window.Topmost = true;
            if (!_window.IsVisible) _window.Show();
            if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
            _window.ApplyMode();
            _window.Activate();
            _window.RefreshState();
        }

        public void OpenSettings()
        {
            if (_isPasting) return;
            _expanded = true;
            _settingsOpen = true;
            _window.Topmost = true;
            if (!_window.IsVisible) _window.Show();
            _window.ApplyMode();
            _window.Activate();
            _window.RefreshState();
        }

        public void CloseSettings()
        {
            _settingsOpen = false;
            _expanded = true;
            _window.ApplyMode();
            _window.RefreshState();
        }

        public void ExpandBar()
        {
            if (_isPasting) return;
            _expanded = true;
            _window.Topmost = true;
            _window.ApplyMode();
            _window.RefreshState();
        }

        public void CollapseBar()
        {
            if (_isPasting) return;
            _expanded = false;
            _settingsOpen = false;
            _window.Topmost = true;
            _window.ApplyMode();
            _window.RefreshState();
        }

        public void ToggleExpanded()
        {
            if (_expanded) CollapseBar();
            else ExpandBar();
        }

        public void HideWindow()
        {
            if (_isPasting) return;
            _expanded = false;
            _settingsOpen = false;
            _window.Topmost = false;
            _window.Hide();
            _window.RefreshState();
        }

        public void HideToTrayFromClose()
        {
            _expanded = false;
            _settingsOpen = false;
            _window.Topmost = false;
            _window.Hide();
        }

        public void Exit()
        {
            if (_quitting) return;
            _quitting = true;
            _foregroundTimer.Stop();
            _capture.Stop();
            if (_hotkeyRegistered) NativeMethods.UnregisterHotKey(_windowHandle, HotkeyId);
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            if (_source != null) _source.RemoveHook(WndProc);
            _store.Save();
            _window.ForceClose();
            Application.Current.Shutdown();
        }

        public void SetSearch(string value)
        {
            _search = value ?? string.Empty;
        }

        public List<ClipModel> GetVisibleClips()
        {
            return _store.FindClips(_search);
        }

        public void SetChooseMode(bool value)
        {
            _chooseMode = value;
            if (!value) _selectedIds.Clear();
            if (value && !_expanded)
            {
                _expanded = true;
                _window.ApplyMode();
            }
            _window.RefreshState();
        }

        public void ClearSelection()
        {
            _selectedIds.Clear();
            _window.RefreshState();
        }

        public int SelectionOrder(string id)
        {
            return _selectedIds.IndexOf(id);
        }

        public bool IsSelected(string id)
        {
            return _selectedIds.Contains(id);
        }

        public void ToggleSelected(string id)
        {
            if (!_chooseMode || _isPasting) return;
            if (_selectedIds.Contains(id)) _selectedIds.Remove(id);
            else _selectedIds.Add(id);
            _window.RefreshState();
        }

        public async Task ActivateClip(string id)
        {
            if (_isPasting) return;
            if (_chooseMode)
            {
                ToggleSelected(id);
                return;
            }
            await PasteClipsAsync(new List<ClipModel> { FindClip(id) });
        }

        private ClipModel FindClip(string id)
        {
            return _store.Clips.FirstOrDefault(c => c.Id == id);
        }

        public void CopyClipToClipboard(string id)
        {
            ClipModel clip = FindClip(id);
            if (clip == null)
            {
                _window.ShowToast("El fragmento ya no existe.", "error");
                return;
            }
            try
            {
                if (clip.IsImage)
                {
                    ClipboardService.SetImage(clip.ImageSource);
                    _capture.IgnoreCurrentImage();
                }
                else
                {
                    ClipboardService.SetText(clip.Content);
                    _capture.IgnoreCurrentText();
                }
                _window.ShowToast("Fragmento copiado al portapapeles.", "success");
            }
            catch
            {
                _window.ShowToast("No se pudo escribir en el portapapeles.", "error");
            }
        }

        public void RemoveClip(string id)
        {
            if (_isPasting) return;
            if (_store.RemoveClip(id))
            {
                _selectedIds.Remove(id);
                _window.RefreshState();
            }
        }

        public void RequestClearHistory()
        {
            if (_isPasting) return;
            _window.ShowConfirm(
                "¿Borrar todo el historial?",
                "Se eliminarán los textos e imágenes guardados en este equipo. Esta acción no se puede deshacer.",
                "Borrar historial",
                true,
                delegate
                {
                    _store.ClearClips();
                    _selectedIds.Clear();
                    _chooseMode = false;
                    _window.RefreshState();
                    _window.ShowToast("Historial borrado.", "success");
                }
            );
        }

        public async void PasteSelected()
        {
            List<ClipModel> ordered = new List<ClipModel>();
            foreach (string id in _selectedIds)
            {
                ClipModel clip = FindClip(id);
                if (clip != null) ordered.Add(clip);
            }
            if (ordered.Count == 0)
            {
                _window.ShowToast("Selecciona al menos un fragmento.", "info");
                return;
            }
            await PasteClipsAsync(ordered);
        }

        private async Task PasteClipsAsync(List<ClipModel> requested)
        {
            if (_isPasting) return;
            List<ClipModel> ordered = requested.Where(c => c != null).ToList();
            if (ordered.Count == 0) return;

            _isPasting = true;
            _window.RefreshState();
            List<PasteOperation> plan = BuildPastePlan(ordered);
            int pastedClips = 0;
            string error = null;
            IntPtr intendedTarget = _lastExternalWindow;
            try
            {
                // Preferir la última ventana externa que el usuario enfocó. Solo si ya no
                // es válida se usa la ventana que esté en primer plano.
                IntPtr effectiveTarget = intendedTarget;
                if (effectiveTarget == _windowHandle || !PlatformService.IsUsableWindow(effectiveTarget))
                {
                    IntPtr fallback = PlatformService.GetForegroundWindow();
                    if (fallback != IntPtr.Zero && fallback != _windowHandle
                        && PlatformService.IsUsableWindow(fallback))
                        effectiveTarget = fallback;
                }
                _lastExternalWindow = effectiveTarget;

                if (!PlatformService.IsUsableWindow(effectiveTarget)
                    || !PlatformService.FocusWindow(effectiveTarget))
                {
                    error = "No se pudo enfocar la ventana de destino. Haz clic en el campo donde quieres pegar e inténtalo de nuevo.";
                }
                else
                {
                    // Dar tiempo a que Windows y el navegador restauren el foco interno del
                    // campo editable antes de inyectar Ctrl+V.
                    await Task.Delay(160);
                    if (PlatformService.GetForegroundWindow() != effectiveTarget)
                    {
                        PlatformService.FocusWindow(effectiveTarget);
                        await Task.Delay(120);
                    }
                    if (PlatformService.GetForegroundWindow() != effectiveTarget)
                    {
                        error = "La ventana de destino perdió el foco antes de pegar. Haz clic en el campo e inténtalo de nuevo.";
                    }
                    else
                    {
                        foreach (PasteOperation operation in plan)
                        {
                            if (_quitting) break;
                            if (operation.Image != null)
                            {
                                if (operation.Image.ImageSource == null)
                                    throw new InvalidOperationException("No se pudo leer una de las imágenes seleccionadas.");
                                ClipboardService.SetImage(operation.Image.ImageSource);
                                _capture.IgnoreCurrentImage();
                                await Task.Delay(70);
                                SendPasteKeys();
                                await Task.Delay(150);
                                pastedClips++;
                            }
                            else
                            {
                                ClipboardService.SetText(operation.Text);
                                _capture.IgnoreCurrentText();
                                await Task.Delay(50);
                                SendPasteKeys();
                                await Task.Delay(150);
                                if (!operation.IsSeparator) pastedClips++;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                error = "No se completó el pegado (" + pastedClips + " de " + ordered.Count + "): " + ex.Message;
            }
            finally
            {
                _isPasting = false;
                if (error != null)
                {
                    _window.RefreshState();
                    _window.ShowToast(error, "error");
                }
                else
                {
                    _selectedIds.Clear();
                    _chooseMode = false;
                    _window.RefreshState();
                }
            }
        }

        private sealed class PasteOperation
        {
            public ClipModel Image;
            public string Text;
            public bool IsSeparator;
        }

        private static void SendPasteKeys()
        {
            string coreError;
            if (!CoreBridge.SendCtrlV(out coreError)) PlatformService.SendCtrlV();
        }

        private List<PasteOperation> BuildPastePlan(List<ClipModel> clips)
        {
            // Al menos un salto de línea entre fragmentos; el espacio es opcional.
            bool useNewline = _store.Settings.PasteNewline || !_store.Settings.PasteSpacing;
            string separator = (_store.Settings.PasteSpacing ? " " : string.Empty)
                + (useNewline ? "\n" : string.Empty);
            List<PasteOperation> operations = new List<PasteOperation>();
            for (int index = 0; index < clips.Count; index++)
            {
                ClipModel clip = clips[index];
                bool hasNext = index < clips.Count - 1;
                if (clip.IsImage)
                {
                    PasteOperation image = new PasteOperation();
                    image.Image = clip;
                    operations.Add(image);
                    if (hasNext && separator.Length > 0)
                    {
                        PasteOperation sep = new PasteOperation();
                        sep.Text = separator;
                        sep.IsSeparator = true;
                        operations.Add(sep);
                    }
                }
                else
                {
                    PasteOperation text = new PasteOperation();
                    text.Text = clip.Content + (hasNext ? separator : string.Empty);
                    operations.Add(text);
                }
            }
            return operations;
        }

        public bool SetSetting(string key, object value)
        {
            switch (key)
            {
                case "theme":
                    _store.Settings.Theme = Convert.ToString(value);
                    break;
                case "backgroundStyle":
                    _store.Settings.BackgroundStyle = Convert.ToString(value);
                    break;
                case "accentColor":
                    _store.Settings.AccentColor = Convert.ToString(value);
                    break;
                case "transparency":
                    _store.Settings.Transparency = Convert.ToDouble(value);
                    break;
                case "pasteSpacing":
                    _store.Settings.PasteSpacing = Convert.ToBoolean(value);
                    break;
                case "pasteNewline":
                    _store.Settings.PasteNewline = Convert.ToBoolean(value);
                    break;
                case "searchEnabled":
                    _store.Settings.SearchEnabled = Convert.ToBoolean(value);
                    if (!_store.Settings.SearchEnabled) _search = string.Empty;
                    break;
                default:
                    return false;
            }
            _store.NormalizeSettings();
            _store.Save();
            ThemeManager.Apply(Application.Current, _store.Settings);
            _window.SetWindowOpacity(_store.Settings.Transparency);
            _window.RefreshThemeState();
            if (key == "pasteSpacing" || key == "pasteNewline" || key == "searchEnabled")
            {
                _window.RefreshState();
            }
            return true;
        }

        public void AddCustomAccentColor(string color)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(color ?? string.Empty, "^#[0-9a-fA-F]{6}$")) return;
            string normalized = color.ToLowerInvariant();
            _store.Settings.CustomAccentColors.RemoveAll(delegate(string existing)
            {
                return string.Equals(existing, normalized, StringComparison.OrdinalIgnoreCase);
            });
            _store.Settings.CustomAccentColors.Insert(0, normalized);
            _store.NormalizeSettings();
            _store.Save();
        }

        public void SaveLayout()
        {
            _store.NormalizeWindow();
            _store.Save();
        }

        public void Notify(string message, string tone)
        {
            _window.ShowToast(message, tone);
        }

        public bool ExportBackup(string path)
        {
            string error;
            if (BackupService.Export(_store, path, out error))
            {
                _window.ShowToast("Respaldo exportado.", "success");
                return true;
            }
            _window.ShowToast("No se pudo exportar el respaldo: " + error, "error");
            return false;
        }

        public bool ImportBackup(string path)
        {
            string error;
            if (BackupService.Import(_store, path, out error))
            {
                _window.RefreshState();
                _window.ShowToast("Respaldo importado.", "success");
                return true;
            }
            _window.ShowToast("No se pudo importar el respaldo: " + error, "error");
            return false;
        }

        public bool SetAutostart(bool enabled)
        {
            if (!PlatformService.SetAutostart(enabled))
            {
                string detail = string.IsNullOrEmpty(PlatformService.LastError)
                    ? string.Empty
                    : " (" + PlatformService.LastError + ")";
                _window.ShowToast("Windows no permitió cambiar el inicio automático." + detail, "error");
                return false;
            }
            _store.Settings.Autostart = enabled;
            _store.Save();
            return true;
        }

        public void SetCapturePaused(bool paused)
        {
            _capturePaused = paused;
            _capture.SetPaused(paused);
            if (_trayPauseItem != null) _trayPauseItem.Checked = paused;
            _window.RefreshState();
            _window.ShowToast(paused ? "Captura pausada." : "Captura reanudada.", "info");
        }

        public void ToggleCapturePaused()
        {
            SetCapturePaused(!_capturePaused);
        }

        private void OnCapturedText(string text)
        {
            if (_capturePaused) return;
            try
            {
                _store.AddText(text);
                _window.RefreshState();
            }
            catch
            {
                _window.ShowToast("No se pudo guardar el texto copiado.", "error");
            }
        }

        private void OnCapturedImage(System.Windows.Media.Imaging.BitmapSource image)
        {
            if (_capturePaused) return;
            try
            {
                int width;
                int height;
                var normalized = ClipboardService.NormalizeForStorage(image, out width, out height);
                byte[] png = ClipboardService.EncodePng(normalized);
                _store.AddImage(png, width, height);
                _window.RefreshState();
            }
            catch
            {
                _window.ShowToast("No se pudo guardar la imagen copiada.", "error");
            }
        }

        private void CreateTray()
        {
            _tray = new WinForms.NotifyIcon();
            try
            {
                _tray.Icon = Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName)
                    ?? Drawing.SystemIcons.Application;
            }
            catch
            {
                _tray.Icon = Drawing.SystemIcons.Application;
            }
            _tray.Text = "CopyMaster · portapapeles multiposición";
            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
            WinForms.ToolStripMenuItem show = new WinForms.ToolStripMenuItem("Mostrar CopyMaster");
            show.Click += delegate { ShowHistory(); };
            WinForms.ToolStripMenuItem settings = new WinForms.ToolStripMenuItem("Ajustes…");
            settings.Click += delegate { OpenSettings(); };
            _trayPauseItem = new WinForms.ToolStripMenuItem("Pausar captura");
            _trayPauseItem.Click += delegate { ToggleCapturePaused(); };
            WinForms.ToolStripMenuItem exit = new WinForms.ToolStripMenuItem("Salir de CopyMaster");
            exit.Click += delegate { Exit(); };
            menu.Items.Add(show);
            menu.Items.Add(settings);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(_trayPauseItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(exit);
            _tray.ContextMenuStrip = menu;
            _tray.MouseUp += delegate(object sender, WinForms.MouseEventArgs e)
            {
                if (e.Button == WinForms.MouseButtons.Left) ShowHistory();
            };
            _tray.Visible = true;
        }

        public void Dispose()
        {
            try { _foregroundTimer.Stop(); } catch { }
            try { _capture.Stop(); } catch { }
            if (_hotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(_windowHandle, HotkeyId);
                _hotkeyRegistered = false;
            }
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
        }
    }
}
