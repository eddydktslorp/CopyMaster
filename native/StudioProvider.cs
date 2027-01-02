using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace CopyMaster
{
    /// <summary>
    /// Proveedor del sistema de diseño Studio para la interfaz WPF.
    /// Equivale al StudioProvider web: expone tokens con prefijo Studio.*
    /// y los aplica a los recursos reales de la aplicación.
    /// </summary>
    public static class StudioProvider
    {
        public const string Name = "Studio";
        public const string Version = "1.0";
        public const string FontFamilyName = "Segoe UI Variable Display, Segoe UI, Arial";

        private static readonly Dictionary<string, double> Radii = new Dictionary<string, double>
        {
            { "Control", 8 }, { "Card", 10 }, { "Panel", 16 }, { "Badge", 6 }
        };
        private static readonly Dictionary<string, double> Spacings = new Dictionary<string, double>
        {
            { "Xs", 4 }, { "Sm", 6 }, { "Md", 10 }, { "Lg", 16 }, { "Xl", 20 }
        };
        private static readonly Dictionary<string, double> TypeScale = new Dictionary<string, double>
        {
            { "Caption", 9 }, { "Body", 11 }, { "Title", 14 }
        };

        public static double Radius(string name)
        {
            double value;
            return Radii.TryGetValue(name ?? string.Empty, out value) ? value : Radii["Control"];
        }

        public static double Spacing(string name)
        {
            double value;
            return Spacings.TryGetValue(name ?? string.Empty, out value) ? value : Spacings["Md"];
        }

        public static double FontSize(string name)
        {
            double value;
            return TypeScale.TryGetValue(name ?? string.Empty, out value) ? value : TypeScale["Body"];
        }

        public static void Apply(Application app)
        {
            if (app == null) throw new ArgumentNullException("app");
            app.Resources["Studio.Provider"] = Name;
            app.Resources["Studio.Version"] = Version;
            app.Resources["Studio.FontFamily"] = FontFamilyName;
            foreach (KeyValuePair<string, double> pair in Radii)
                app.Resources["Studio.Radius." + pair.Key] = pair.Value;
            foreach (KeyValuePair<string, double> pair in Spacings)
                app.Resources["Studio.Spacing." + pair.Key] = pair.Value;
            foreach (KeyValuePair<string, double> pair in TypeScale)
                app.Resources["Studio.Typography." + pair.Key] = pair.Value;
        }

        public static void SetColors(Application app, Brush background, Brush surface, Brush surfaceRaised,
            Brush text, Brush textMuted, Brush border, Brush accent, Brush onAccent, Brush selected,
            Brush success, Brush danger)
        {
            if (app == null) return;
            app.Resources["Studio.Color.Background"] = background;
            app.Resources["Studio.Color.Surface"] = surface;
            app.Resources["Studio.Color.SurfaceRaised"] = surfaceRaised;
            app.Resources["Studio.Color.Text"] = text;
            app.Resources["Studio.Color.TextMuted"] = textMuted;
            app.Resources["Studio.Color.Border"] = border;
            app.Resources["Studio.Color.Accent"] = accent;
            app.Resources["Studio.Color.OnAccent"] = onAccent;
            app.Resources["Studio.Color.Selected"] = selected;
            app.Resources["Studio.Color.Success"] = success;
            app.Resources["Studio.Color.Danger"] = danger;
        }
    }
}
