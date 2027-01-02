using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Media.Imaging;

namespace CopyMaster
{
    [DataContract]
    internal sealed class BackupImage
    {
        [DataMember(Name = "name")] public string Name;
        [DataMember(Name = "base64")] public string Base64;
    }

    [DataContract]
    internal sealed class BackupDocument
    {
        [DataMember(Name = "format")] public int Format = 1;
        [DataMember(Name = "clips")] public List<ClipModel> Clips = new List<ClipModel>();
        [DataMember(Name = "images")] public List<BackupImage> Images = new List<BackupImage>();
    }

    public static class BackupService
    {
        public static bool Export(DataStore store, string path, out string error)
        {
            error = null;
            try
            {
                BackupDocument document = new BackupDocument();
                document.Clips.AddRange(store.Clips);
                foreach (ClipModel clip in store.Clips)
                {
                    if (!clip.IsImage || string.IsNullOrEmpty(clip.MediaFile)) continue;
                    string name = Path.GetFileName(clip.MediaFile);
                    string file = Path.Combine(AppPaths.MediaDirectory, name);
                    if (!File.Exists(file)) continue;
                    document.Images.Add(new BackupImage { Name = name, Base64 = Convert.ToBase64String(File.ReadAllBytes(file)) });
                }
                string temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
                using (FileStream stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(BackupDocument));
                    serializer.WriteObject(stream, document);
                }
                if (File.Exists(path)) File.Replace(temporary, path, null, true);
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool Import(DataStore store, string path, out string error)
        {
            error = null;
            try
            {
                BackupDocument document;
                using (FileStream stream = File.OpenRead(path))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(BackupDocument));
                    document = serializer.ReadObject(stream) as BackupDocument;
                }
                if (document == null || document.Format != 1 || document.Clips == null)
                    throw new InvalidDataException("El archivo no es un respaldo válido de CopyMaster.");
                Dictionary<string, byte[]> images = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                if (document.Images != null)
                {
                    foreach (BackupImage image in document.Images)
                    {
                        if (image == null || string.IsNullOrWhiteSpace(image.Base64)) continue;
                        string name = Path.GetFileName(image.Name ?? string.Empty);
                        if (string.IsNullOrWhiteSpace(name) || !string.Equals(Path.GetExtension(name), ".png", StringComparison.OrdinalIgnoreCase))
                            continue;
                        images[name] = Convert.FromBase64String(image.Base64);
                    }
                }
                List<ClipModel> restored = new List<ClipModel>();
                foreach (ClipModel clip in document.Clips)
                {
                    if (clip == null) continue;
                    if (string.Equals(clip.Type, "text", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.IsNullOrEmpty(clip.Content)) continue;
                        clip.Id = string.IsNullOrWhiteSpace(clip.Id) ? Guid.NewGuid().ToString("N") : clip.Id;
                        clip.MediaFile = null;
                        clip.ImageSource = null;
                        restored.Add(clip);
                    }
                    else if (string.Equals(clip.Type, "image", StringComparison.OrdinalIgnoreCase))
                    {
                        byte[] bytes;
                        if (string.IsNullOrEmpty(clip.MediaFile) || !images.TryGetValue(Path.GetFileName(clip.MediaFile), out bytes))
                            continue;
                        string name = Path.GetFileName(clip.MediaFile);
                        string target = Path.Combine(AppPaths.MediaDirectory, name);
                        string temporary = target + ".restore-" + Guid.NewGuid().ToString("N");
                        File.WriteAllBytes(temporary, bytes);
                        if (File.Exists(target)) File.Replace(temporary, target, null, true);
                        else File.Move(temporary, target);
                        clip.MediaFile = name;
                        clip.ImageSource = DataStore.LoadImage(target);
                        if (clip.ImageSource == null) continue;
                        clip.Id = string.IsNullOrWhiteSpace(clip.Id) ? Guid.NewGuid().ToString("N") : clip.Id;
                        restored.Add(clip);
                    }
                }
                store.State.Clips = restored;
                store.NormalizeClips();
                store.Save();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
