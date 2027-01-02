using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace CopyMaster
{
    public static class ThemeManager
    {
        private sealed class Palette
        {
            public Color Primary;
            public Color PrimaryAlt;
            public Color Card;
            public Color CardHover;
            public Color TextPrimary;
            public Color TextSecondary;
            public Color Border;
            public bool IsLight;
        }

        private static readonly Color DefaultAccent = Color.FromRgb(0x63, 0x66, 0xF1);

        public static void Apply(Application app, SettingsModel settings)
        {
            Palette palette = GetPalette(settings.Theme);
            Color accent = ParseColor(settings.AccentColor, DefaultAccent);
            Color accentHover = Blend(accent, Colors.White, 0.18);
            Color selected = Blend(palette.Card, accent, 0.28);

            Brush window = BuildWindowBrush(palette, settings.BackgroundStyle, settings.Transparency);
            Set(app, "WindowBg", window);
            Set(app, "CardBg", Frozen(palette.Card));
            Set(app, "CardHoverBg", Frozen(palette.CardHover));
            Set(app, "TextPrimary", Frozen(WithAlpha(palette.TextPrimary, 0.94)));
            Set(app, "TextSecondary", Frozen(WithAlpha(palette.TextSecondary, 0.68)));
            Set(app, "BorderBrushSoft", Frozen(WithAlpha(palette.Border, 0.13)));
            Set(app, "AccentBrush", Frozen(accent));
            Set(app, "AccentHoverBrush", Frozen(accentHover));
            Set(app, "AccentForeground", Frozen(ContrastColor(accent)));
            Set(app, "SelectedBg", Frozen(selected));
            Set(app, "BorderSelected", Frozen(WithAlpha(accent, 0.85)));
            Set(app, "SearchBg", Frozen(Blend(palette.Card, Colors.Black, 0.10)));
            Set(app, "ControlBg", Frozen(Blend(palette.Card, Colors.White, palette.IsLight ? 0.08 : 0.05)));
            Set(app, "OverlayBackdrop", Frozen(Color.FromArgb(170, 0, 0, 0)));
            Set(app, "SuccessBg", Frozen(Color.FromRgb(16, 185, 129)));
            Set(app, "DangerBg", Frozen(Color.FromRgb(220, 38, 38)));
            Set(app, "DangerHover", Frozen(Color.FromRgb(185, 28, 28)));
            Set(app, "DangerForeground", Frozen(Colors.White));
            Set(app, "DangerSoftBg", Frozen(Color.FromArgb(30, 248, 113, 113)));
            Set(app, "OnStatusText", Frozen(Colors.White));
            Set(app, "DangerText", Frozen(Color.FromRgb(248, 113, 113)));
            Set(app, "TransparentBg", Brushes.Transparent);
            StudioProvider.SetColors(app,
                window,
                Frozen(palette.Card),
                Frozen(palette.CardHover),
                Frozen(WithAlpha(palette.TextPrimary, 0.94)),
                Frozen(WithAlpha(palette.TextSecondary, 0.68)),
                Frozen(WithAlpha(palette.Border, 0.13)),
                Frozen(accent),
                Frozen(ContrastColor(accent)),
                Frozen(selected),
                Frozen(Color.FromRgb(16, 185, 129)),
                Frozen(Color.FromRgb(220, 38, 38))
            );
        }

        private static Palette GetPalette(string theme)
        {
            switch ((theme ?? "dark").ToLowerInvariant())
            {
                case "light":
                    return new Palette
                    {
                        Primary = Color.FromRgb(242, 242, 250),
                        PrimaryAlt = Color.FromRgb(228, 230, 245),
                        Card = Color.FromRgb(252, 252, 255),
                        CardHover = Color.FromRgb(246, 246, 255),
                        TextPrimary = Color.FromRgb(22, 22, 34),
                        TextSecondary = Color.FromRgb(65, 65, 95),
                        Border = Color.FromRgb(30, 30, 70),
                        IsLight = true
                    };
                case "midnight":
                    return new Palette
                    {
                        Primary = Color.FromRgb(5, 5, 20),
                        PrimaryAlt = Color.FromRgb(12, 12, 38),
                        Card = Color.FromRgb(19, 19, 49),
                        CardHover = Color.FromRgb(28, 30, 68),
                        TextPrimary = Color.FromRgb(190, 200, 255),
                        TextSecondary = Color.FromRgb(135, 145, 215),
                        Border = Color.FromRgb(110, 115, 255)
                    };
                case "rose":
                    return new Palette
                    {
                        Primary = Color.FromRgb(30, 10, 20),
                        PrimaryAlt = Color.FromRgb(46, 16, 32),
                        Card = Color.FromRgb(54, 23, 39),
                        CardHover = Color.FromRgb(70, 32, 54),
                        TextPrimary = Color.FromRgb(255, 225, 238),
                        TextSecondary = Color.FromRgb(216, 165, 190),
                        Border = Color.FromRgb(255, 115, 160)
                    };
                default:
                    return new Palette
                    {
                        Primary = Color.FromRgb(15, 15, 21),
                        PrimaryAlt = Color.FromRgb(24, 24, 38),
                        Card = Color.FromRgb(30, 30, 42),
                        CardHover = Color.FromRgb(44, 45, 62),
                        TextPrimary = Color.FromRgb(250, 250, 255),
                        TextSecondary = Color.FromRgb(164, 166, 187),
                        Border = Color.FromRgb(255, 255, 255)
                    };
            }
        }

        private static Brush BuildWindowBrush(Palette palette, string style, double transparency)
        {
            Color start = palette.Primary;
            Color end = palette.PrimaryAlt;
            if (!string.Equals(style, "frosted", StringComparison.OrdinalIgnoreCase))
            {
                start = Blend(start, Colors.Black, 0.12);
                end = start;
            }
            if (string.Equals(style, "solid", StringComparison.OrdinalIgnoreCase))
            {
                return Frozen(start);
            }
            LinearGradientBrush gradient = new LinearGradientBrush(start, end, 90.0);
            gradient.Freeze();
            return gradient;
        }

        private static void Set(Application app, string key, Brush value)
        {
            app.Resources[key] = value;
        }

        public static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex) || hex.Length != 7 || hex[0] != '#') return fallback;
            int value;
            if (!int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value))
                return fallback;
            return Color.FromRgb((byte)((value >> 16) & 0xFF), (byte)((value >> 8) & 0xFF), (byte)(value & 0xFF));
        }

        public static string ToHex(Color color)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:x2}{1:x2}{2:x2}", color.R, color.G, color.B);
        }

        public static Color Blend(Color a, Color b, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                255,
                (byte)Math.Round(a.R + (b.R - a.R) * amount),
                (byte)Math.Round(a.G + (b.G - a.G) * amount),
                (byte)Math.Round(a.B + (b.B - a.B) * amount)
            );
        }

        private static Color WithAlpha(Color c, double alpha)
        {
            return Color.FromArgb((byte)Math.Round(Math.Max(0, Math.Min(1, alpha)) * 255), c.R, c.G, c.B);
        }

        private static Color ContrastColor(Color color)
        {
            double luminance = (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;
            return luminance > 0.58 ? Color.FromRgb(17, 24, 39) : Colors.White;
        }

        private static Brush Frozen(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
