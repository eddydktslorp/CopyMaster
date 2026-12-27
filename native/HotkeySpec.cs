using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace CopyMaster
{
    public sealed class HotkeySpec
    {
        public uint Modifiers { get; private set; }
        public uint VirtualKey { get; private set; }
        public string Canonical { get; private set; }

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;

        private static readonly Dictionary<string, uint> ModifierNames =
            new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
            {
                { "ctrl", MOD_CONTROL }, { "control", MOD_CONTROL },
                { "alt", MOD_ALT }, { "option", MOD_ALT },
                { "shift", MOD_SHIFT },
                { "super", MOD_WIN }, { "meta", MOD_WIN },
                { "cmd", MOD_WIN }, { "command", MOD_WIN }, { "win", MOD_WIN }
            };

        private static readonly Dictionary<string, uint> NamedKeys =
            new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
            {
                { "space", 0x20 }, { "enter", 0x0D }, { "return", 0x0D },
                { "tab", 0x09 }, { "backspace", 0x08 }, { "delete", 0x2E }, { "del", 0x2E },
                { "insert", 0x2D }, { "home", 0x24 }, { "end", 0x23 },
                { "pageup", 0x21 }, { "pagedown", 0x22 },
                { "up", 0x26 }, { "arrowup", 0x26 }, { "down", 0x28 }, { "arrowdown", 0x28 },
                { "left", 0x25 }, { "arrowleft", 0x25 }, { "right", 0x27 }, { "arrowright", 0x27 },
                { "escape", 0x1B }, { "esc", 0x1B },
                { "comma", 0xBC }, { "period", 0xBE }, { "slash", 0xBF },
                { "semicolon", 0xBA }, { "quote", 0xDE }, { "minus", 0xBD },
                { "equal", 0xBB }, { "bracketleft", 0xDB }, { "bracketright", 0xDD },
                { "backslash", 0xDC }, { "backquote", 0xC0 }
            };

        private static readonly Dictionary<uint, string> KeyLabels =
            new Dictionary<uint, string>
            {
                { 0x20, "Space" }, { 0x0D, "Enter" }, { 0x09, "Tab" }, { 0x08, "Backspace" },
                { 0x2E, "Delete" }, { 0x2D, "Insert" }, { 0x24, "Home" }, { 0x23, "End" },
                { 0x21, "PageUp" }, { 0x22, "PageDown" }, { 0x26, "Up" }, { 0x28, "Down" },
                { 0x25, "Left" }, { 0x27, "Right" }, { 0x1B, "Escape" },
                { 0xBC, "," }, { 0xBE, "." }, { 0xBF, "/" }, { 0xBA, ";" }, { 0xDE, "'" },
                { 0xBD, "-" }, { 0xBB, "=" }, { 0xDB, "[" }, { 0xDD, "]" }, { 0xDC, "\\" },
                { 0xC0, "`" }
            };

        public static HotkeySpec Parse(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            string[] tokens = value.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 2) return null;

            uint modifiers = 0;
            for (int i = 0; i < tokens.Length - 1; i++)
            {
                uint modifier;
                if (!ModifierNames.TryGetValue(tokens[i].Trim(), out modifier)) return null;
                modifiers |= modifier;
            }

            uint key;
            if (!TryKeyToVirtual(tokens[tokens.Length - 1].Trim(), out key)) return null;
            return From(modifiers, key);
        }

        public static HotkeySpec From(uint modifiers, uint virtualKey)
        {
            if (modifiers == 0) return null;
            string label;
            if (!TryVirtualToLabel(virtualKey, out label)) return null;
            HotkeySpec spec = new HotkeySpec();
            spec.Modifiers = modifiers;
            spec.VirtualKey = virtualKey;
            List<string> parts = new List<string>();
            if ((modifiers & MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((modifiers & MOD_ALT) != 0) parts.Add("Alt");
            if ((modifiers & MOD_SHIFT) != 0) parts.Add("Shift");
            if ((modifiers & MOD_WIN) != 0) parts.Add("Super");
            parts.Add(label);
            spec.Canonical = string.Join("+", parts.ToArray());
            return spec;
        }

        public static HotkeySpec FromKeyEvent(KeyEventArgs e, out bool hasModifierOnly)
        {
            hasModifierOnly = false;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (IsModifierKey(key))
            {
                hasModifierOnly = true;
                return null;
            }

            ModifierKeys current = Keyboard.Modifiers;
            uint modifiers = 0;
            if ((current & ModifierKeys.Control) != 0) modifiers |= MOD_CONTROL;
            if ((current & ModifierKeys.Alt) != 0) modifiers |= MOD_ALT;
            if ((current & ModifierKeys.Shift) != 0) modifiers |= MOD_SHIFT;
            if ((current & ModifierKeys.Windows) != 0) modifiers |= MOD_WIN;
            if (modifiers == 0) return null;

            int virtualInt = KeyInterop.VirtualKeyFromKey(key);
            if (virtualInt <= 0) return null;
            return From(modifiers, (uint)virtualInt);
        }

        public static string FormatDisplay(string accelerator)
        {
            HotkeySpec spec = Parse(accelerator);
            return spec == null ? (accelerator ?? string.Empty) : spec.Canonical.Replace("+", " + ");
        }

        public static bool IsModifierKey(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl
                || key == Key.LeftAlt || key == Key.RightAlt
                || key == Key.LeftShift || key == Key.RightShift
                || key == Key.LWin || key == Key.RWin;
        }

        public static string ModifiersPreview(ModifierKeys keys)
        {
            List<string> parts = new List<string>();
            if ((keys & ModifierKeys.Control) != 0) parts.Add("Ctrl");
            if ((keys & ModifierKeys.Alt) != 0) parts.Add("Alt");
            if ((keys & ModifierKeys.Shift) != 0) parts.Add("Shift");
            if ((keys & ModifierKeys.Windows) != 0) parts.Add("Super");
            return parts.Count == 0 ? "Pulsa una combinación…" : string.Join(" + ", parts.ToArray()) + " + …";
        }

        private static bool TryKeyToVirtual(string token, out uint key)
        {
            key = 0;
            if (token.Length == 1)
            {
                char c = char.ToUpperInvariant(token[0]);
                if (c >= 'A' && c <= 'Z') { key = (uint)c; return true; }
                if (c >= '0' && c <= '9') { key = (uint)c; return true; }
            }

            if (token.Length >= 2 && token[0] == 'F')
            {
                int number;
                if (int.TryParse(token.Substring(1), out number) && number >= 1 && number <= 24)
                {
                    key = (uint)(0x70 + number - 1);
                    return true;
                }
            }

            return NamedKeys.TryGetValue(token, out key);
        }

        private static bool TryVirtualToLabel(uint virtualKey, out string label)
        {
            if (virtualKey >= 'A' && virtualKey <= 'Z') { label = ((char)virtualKey).ToString(); return true; }
            if (virtualKey >= '0' && virtualKey <= '9') { label = ((char)virtualKey).ToString(); return true; }
            if (virtualKey >= 0x70 && virtualKey <= 0x87)
            {
                label = "F" + (virtualKey - 0x70 + 1);
                return true;
            }
            return KeyLabels.TryGetValue(virtualKey, out label);
        }
    }
}
