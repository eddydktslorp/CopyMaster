using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace CopyMaster
{
    public sealed class DataStore
    {
        public const int MaxClips = 100;
        public const int PreviewLength = 260;

        private static readonly string[] ValidThemes = new string[] { "dark", "light", "midnight", "rose" };
        private static readonly string[] ValidBackgrounds = new string[] { "frosted", "hud", "solid" };
        private readonly Regex _accentPattern = new Regex("^#[0-9a-fA-F]{6}$");

        public StoreModel State { get; private set; }
        public SettingsModel Settings { get { return State.Settings; } }
        public WindowBoundsModel WindowBounds { get { return State.WindowBounds; } }
        public List<ClipModel> Clips { get { return State.Clips; } }

        public DataStore()
        {
            State = new StoreModel();
        }

        public void Load()
        {
            if (!File.Exists(AppPaths.DataFile))
            {
                State = new StoreModel();
                NormalizeSettings();
                NormalizeWindow();
                Save();
                return;
            }

            try
            {
                using (FileStream stream = File.OpenRead(AppPaths.DataFile))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(StoreModel));
                    State = (StoreModel)serializer.ReadObject(stream);
                }
                if (State == null) State = new StoreModel();
            }
            catch
            {
                try
                {
                    string backup = AppPaths.DataFile + ".corrupt-" + DateTime.UtcNow.Ticks;
                    File.Move(AppPaths.DataFile, backup);
                }
                catch { }
                State = new StoreModel();
            }

            if (State.Settings == null) State.Settings = new SettingsModel();
            if (State.WindowBounds == null) State.WindowBounds = new WindowBoundsModel();
            if (State.Clips == null) State.Clips = new List<ClipModel>();

            if (State.UiRevision < 2)
            {
                MigrateToCompactDefaults();
            }
            if (State.UiRevision < 3)
            {
                MigrateSeparatorDefaults();
            }
            NormalizeSettings();
            NormalizeWindow();
            NormalizeClips();
            Save();
        }

        public void NormalizeSettings()
        {
            SettingsModel s = State.Settings;
            if (!ValidThemes.Contains(s.Theme)) s.Theme = "dark";
            if (!ValidBackgrounds.Contains(s.BackgroundStyle)) s.BackgroundStyle = "frosted";
            if (!_accentPattern.IsMatch(s.AccentColor ?? string.Empty)) s.AccentColor = "#6366f1";
            if (double.IsNaN(s.Transparency) || double.IsInfinity(s.Transparency)) s.Transparency = 0.98;
            s.Transparency = Math.Max(0.84, Math.Min(1.0, s.Transparency));
            s.Blur = Math.Max(0, Math.Min(40, s.Blur));
            HotkeySpec parsed = HotkeySpec.Parse(s.ShortcutToggle);
            s.ShortcutToggle = parsed == null ? "Alt+V" : parsed.Canonical;
            List<string> colors = new List<string>();
            if (s.CustomAccentColors != null)
            {
                foreach (string color in s.CustomAccentColors)
                {
                    if (!_accentPattern.IsMatch(color ?? string.Empty)) continue;
                    string normalized = color.ToLowerInvariant();
                    if (!colors.Contains(normalized)) colors.Add(normalized);
                    if (colors.Count == 12) break;
                }
            }
            s.CustomAccentColors = colors;
        }

        public void NormalizeWindow()
        {
            WindowBoundsModel w = State.WindowBounds;
            if (double.IsNaN(w.Width) || double.IsInfinity(w.Width)) w.Width = 600;
            if (double.IsNaN(w.Height) || double.IsInfinity(w.Height)) w.Height = 64;
            w.Width = Math.Max(500, Math.Min(1200, w.Width));
            w.Height = Math.Max(64, Math.Min(360, w.Height));
            if (w.X.HasValue && (w.X.Value < -10000 || w.X.Value > 100000)) w.X = null;
            if (w.Y.HasValue && (w.Y.Value < -10000 || w.Y.Value > 100000)) w.Y = null;
        }

        private void MigrateToCompactDefaults()
        {
            if (Math.Abs(State.WindowBounds.Width - 640) < 0.1) State.WindowBounds.Width = 600;
            if (Math.Abs(State.WindowBounds.Height - 72) < 0.1) State.WindowBounds.Height = 64;
            State.UiRevision = 2;
        }

        private void MigrateSeparatorDefaults()
        {
            // No permitir pegar varios fragmentos totalmente pegados entre sí.
            if (!State.Settings.PasteSpacing && !State.Settings.PasteNewline)
            {
                State.Settings.PasteNewline = true;
            }
            State.UiRevision = 3;
        }

        public void NormalizeClips()
        {
            List<ClipModel> valid = new List<ClipModel>();
            HashSet<string> ids = new HashSet<string>();
            foreach (ClipModel clip in State.Clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.Id) || ids.Contains(clip.Id)) continue;
                if (clip.Type == "text")
                {
                    if (string.IsNullOrEmpty(clip.Content)) continue;
                    clip.Preview = MakePreview(clip.Content);
                    clip.MediaFile = null;
                    clip.ImageSource = null;
                    valid.Add(clip);
                    ids.Add(clip.Id);
                }
                else if (clip.Type == "image")
                {
                    if (string.IsNullOrEmpty(clip.MediaFile)) clip.MediaFile = clip.Id + ".png";
                    string path = Path.Combine(AppPaths.MediaDirectory, clip.MediaFile);
                    if (!File.Exists(path)) continue;
                    clip.Content = null;
                    clip.Preview = string.Empty;
                    if (string.IsNullOrEmpty(clip.Hash))
                    {
                        clip.Hash = ComputeHash(File.ReadAllBytes(path));
                    }
                    clip.ImageSource = LoadImage(path);
                    if (clip.ImageSource == null) continue;
                    valid.Add(clip);
                    ids.Add(clip.Id);
                }
            }
            State.Clips = valid.Take(MaxClips).ToList();
            State.Version = 1;
        }

        public void Save()
        {
            try
            {
                NormalizeSettings();
                NormalizeWindow();
                string temporary = AppPaths.DataFile + ".tmp-" + Guid.NewGuid().ToString("N");
                using (FileStream stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(StoreModel));
                    serializer.WriteObject(stream, State);
                }
                if (File.Exists(AppPaths.DataFile))
                {
                    try
                    {
                        File.Replace(temporary, AppPaths.DataFile, null, true);
                    }
                    catch (IOException)
                    {
                        File.Copy(temporary, AppPaths.DataFile, true);
                        File.Delete(temporary);
                    }
                }
                else
                {
                    File.Move(temporary, AppPaths.DataFile);
                }
            }
            catch
            {
                // Un fallo de disco no debe cerrar la aplicación; se avisará desde la interfaz.
            }
        }

        public bool HasContent()
        {
            return State.Clips.Count > 0;
        }

        public List<ClipModel> FindClips(string search)
        {
            if (string.IsNullOrWhiteSpace(search)) return new List<ClipModel>(State.Clips);
            string query = search.Trim();
            return State.Clips.Where(c =>
                c.Type == "text" && !string.IsNullOrEmpty(c.Content) &&
                c.Content.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
            ).ToList();
        }

        public ClipModel AddText(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            long now = NowMilliseconds();
            ClipModel existing = State.Clips.FirstOrDefault(c => c.Type == "text" && c.Content == text);
            if (existing != null)
            {
                State.Clips.Remove(existing);
                existing.Timestamp = now;
                existing.Preview = MakePreview(text);
                State.Clips.Insert(0, existing);
                Save();
                return existing;
            }

            ClipModel clip = new ClipModel();
            clip.Id = Guid.NewGuid().ToString("D");
            clip.Type = "text";
            clip.Content = text;
            clip.Preview = MakePreview(text);
            clip.Timestamp = now;
            State.Clips.Insert(0, clip);
            Trim();
            Save();
            return clip;
        }

        public ClipModel AddImage(byte[] png, int width, int height)
        {
            if (png == null || png.Length == 0) return null;
            string hash = ComputeHash(png);
            long now = NowMilliseconds();
            ClipModel existing = State.Clips.FirstOrDefault(c => c.Type == "image" && c.Hash == hash);
            if (existing != null)
            {
                State.Clips.Remove(existing);
                existing.Timestamp = now;
                State.Clips.Insert(0, existing);
                Save();
                return existing;
            }

            ClipModel clip = new ClipModel();
            clip.Id = Guid.NewGuid().ToString("D");
            clip.Type = "image";
            clip.MediaFile = clip.Id + ".png";
            clip.Hash = hash;
            clip.Timestamp = now;
            clip.Width = width;
            clip.Height = height;
            clip.Preview = string.Empty;
            string path = Path.Combine(AppPaths.MediaDirectory, clip.MediaFile);
            File.WriteAllBytes(path, png);
            clip.ImageSource = LoadImage(path);
            State.Clips.Insert(0, clip);
            Trim();
            Save();
            return clip;
        }

        public bool RemoveClip(string id)
        {
            ClipModel clip = State.Clips.FirstOrDefault(c => c.Id == id);
            if (clip == null) return false;
            State.Clips.Remove(clip);
            DeleteMedia(clip);
            Save();
            return true;
        }

        public void ClearClips()
        {
            foreach (ClipModel clip in State.Clips) DeleteMedia(clip);
            State.Clips.Clear();
            Save();
        }

        private void Trim()
        {
            while (State.Clips.Count > MaxClips)
            {
                ClipModel removed = State.Clips[State.Clips.Count - 1];
                State.Clips.RemoveAt(State.Clips.Count - 1);
                DeleteMedia(removed);
            }
        }

        private void DeleteMedia(ClipModel clip)
        {
            if (clip == null || clip.Type != "image" || string.IsNullOrEmpty(clip.MediaFile)) return;
            try
            {
                string path = Path.Combine(AppPaths.MediaDirectory, clip.MediaFile);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        public string GetMediaPath(string id)
        {
            ClipModel clip = State.Clips.FirstOrDefault(c => c.Id == id && c.Type == "image");
            if (clip == null || string.IsNullOrEmpty(clip.MediaFile)) return null;
            return Path.Combine(AppPaths.MediaDirectory, clip.MediaFile);
        }

        public static string MakePreview(string text)
        {
            if (text == null) return string.Empty;
            if (text.Length <= PreviewLength) return text;
            return text.Substring(0, PreviewLength) + "…";
        }

        public static long NowMilliseconds()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        public static string ComputeHash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) builder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return builder.ToString();
            }
        }

        public static BitmapSource LoadImage(string path)
        {
            try
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch
            {
                return null;
            }
        }
    }
}
