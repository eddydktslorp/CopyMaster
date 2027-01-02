using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Windows.Media.Imaging;

namespace CopyMaster
{
    [DataContract]
    public sealed class SettingsModel
    {
        [DataMember(Name = "theme")] public string Theme = "dark";
        [DataMember(Name = "transparency")] public double Transparency = 0.98;
        [DataMember(Name = "blur")] public int Blur = 18;
        [DataMember(Name = "accentColor")] public string AccentColor = "#6366f1";
        [DataMember(Name = "backgroundStyle")] public string BackgroundStyle = "frosted";
        [DataMember(Name = "pasteSpacing")] public bool PasteSpacing;
        [DataMember(Name = "pasteNewline")] public bool PasteNewline = true;
        [DataMember(Name = "autostart")] public bool Autostart;
        [DataMember(Name = "shortcutToggle")] public string ShortcutToggle = "Alt+V";
        [DataMember(Name = "searchEnabled")] public bool SearchEnabled = true;
        [DataMember(Name = "customAccentColors")] public List<string> CustomAccentColors = new List<string>();
    }

    [DataContract]
    public sealed class WindowBoundsModel
    {
        [DataMember(Name = "x")] public int? X;
        [DataMember(Name = "y")] public int? Y;
        [DataMember(Name = "width")] public double Width = 600;
        [DataMember(Name = "height")] public double Height = 64;
    }

    [DataContract]
    public sealed class ClipModel
    {
        [DataMember(Name = "id")] public string Id;
        [DataMember(Name = "type")] public string Type;
        [DataMember(Name = "content")] public string Content;
        [DataMember(Name = "preview")] public string Preview;
        [DataMember(Name = "timestamp")] public long Timestamp;
        [DataMember(Name = "width")] public int Width;
        [DataMember(Name = "height")] public int Height;
        [DataMember(Name = "mediaFile")] public string MediaFile;
        [DataMember(Name = "hash")] public string Hash;
        [IgnoreDataMember] public BitmapSource ImageSource;

        [IgnoreDataMember]
        public bool IsImage
        {
            get { return string.Equals(Type, "image", StringComparison.OrdinalIgnoreCase); }
        }
    }

    [DataContract]
    public sealed class StoreModel
    {
        [DataMember(Name = "version")] public int Version = 1;
        [DataMember(Name = "uiRevision")] public int UiRevision = 3;
        [DataMember(Name = "settings")] public SettingsModel Settings = new SettingsModel();
        [DataMember(Name = "windowBounds")] public WindowBoundsModel WindowBounds = new WindowBoundsModel();
        [DataMember(Name = "clips")] public List<ClipModel> Clips = new List<ClipModel>();
    }

    public enum WindowMode
    {
        Collapsed,
        Expanded,
        Settings
    }
}
