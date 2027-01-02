using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace CopyMaster
{
    [System.Runtime.Serialization.DataContract]
    public sealed class UpdateAsset
    {
        [System.Runtime.Serialization.DataMember(Name = "name")] public string Name;
        [System.Runtime.Serialization.DataMember(Name = "url")] public string Url;
        [System.Runtime.Serialization.DataMember(Name = "size")] public long Size;
        [System.Runtime.Serialization.DataMember(Name = "sha256")] public string Sha256;
    }

    [System.Runtime.Serialization.DataContract]
    public sealed class UpdateManifest
    {
        [System.Runtime.Serialization.DataMember(Name = "version")] public string Version;
        [System.Runtime.Serialization.DataMember(Name = "tag")] public string Tag;
        [System.Runtime.Serialization.DataMember(Name = "publishedAt")] public string PublishedAt;
        [System.Runtime.Serialization.DataMember(Name = "notes")] public string Notes;
        [System.Runtime.Serialization.DataMember(Name = "portable")] public UpdateAsset Portable;
        [System.Runtime.Serialization.DataMember(Name = "setup")] public UpdateAsset Setup;
    }

    public static class Updater
    {
        private static readonly HttpClient Client = CreateClient();

        public static bool IsInstalled
        {
            get { return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uninstall.exe")); }
        }

        private static HttpClient CreateClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CopyMaster/" + AppInfo.Version);
            return client;
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            int[] remote = ParseVersion(candidate);
            int[] local = ParseVersion(current);
            if (remote == null || local == null) return false;
            for (int index = 0; index < 4; index++)
            {
                if (remote[index] != local[index]) return remote[index] > local[index];
            }
            return false;
        }

        public static int[] ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string clean = text.Trim().TrimStart('v', 'V');
            int separator = clean.IndexOf('-');
            if (separator >= 0) clean = clean.Substring(0, separator);
            string[] parts = clean.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return null;
            int[] result = new int[4];
            for (int index = 0; index < parts.Length; index++)
            {
                int value;
                if (!int.TryParse(parts[index], out value) || value < 0) return null;
                result[index] = value;
            }
            return result;
        }

        public static async Task<UpdateManifest> FetchAsync(CancellationToken cancellationToken)
        {
            using (HttpResponseMessage response = await Client.GetAsync(AppInfo.UpdateFeed, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                return ParseManifest(json);
            }
        }

        public static UpdateManifest ParseManifest(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Los metadatos de actualización están vacíos.");
            using (MemoryStream stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(UpdateManifest));
                UpdateManifest manifest = serializer.ReadObject(stream) as UpdateManifest;
                if (manifest == null || string.IsNullOrWhiteSpace(manifest.Version)
                    || string.IsNullOrWhiteSpace(manifest.Portable == null ? null : manifest.Portable.Url)
                    || string.IsNullOrWhiteSpace(manifest.Setup == null ? null : manifest.Setup.Url))
                    throw new InvalidDataException("Los metadatos de actualización no son válidos.");
                return manifest;
            }
        }

        public static UpdateAsset SelectAsset(UpdateManifest manifest)
        {
            if (manifest == null) return null;
            return IsInstalled ? manifest.Setup : manifest.Portable;
        }

        public static string DownloadDestination(UpdateAsset asset, bool installed)
        {
            string safeName = Path.GetFileName(asset.Name);
            if (string.IsNullOrWhiteSpace(safeName) || safeName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidOperationException("El nombre del archivo de actualización no es válido.");
            string directory = installed
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CopyMaster", "Updates")
                : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, safeName);
        }

        public static async Task<string> DownloadAsync(UpdateAsset asset, string destination,
            IProgress<int> progress, CancellationToken cancellationToken)
        {
            if (asset == null || string.IsNullOrWhiteSpace(asset.Url)) throw new InvalidOperationException("No hay descarga disponible.");
            if (string.IsNullOrWhiteSpace(asset.Sha256) || asset.Sha256.Length != 64)
                throw new InvalidDataException("La actualización no incluye un SHA-256 válido.");
            string temporary = destination + ".download-" + Guid.NewGuid().ToString("N");
            try
            {
                using (HttpResponseMessage response = await Client.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    long total = response.Content.Headers.ContentLength ?? asset.Size;
                    using (Stream input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (FileStream output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                    {
                        byte[] buffer = new byte[81920];
                        long received = 0;
                        int read;
                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                        {
                            await output.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                            received += read;
                            if (progress != null && total > 0)
                                progress.Report((int)Math.Min(100, received * 100 / total));
                        }
                    }
                }
                string actual = ComputeSha256(temporary);
                if (!string.Equals(actual, asset.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("El archivo descargado no coincide con el SHA-256 publicado.");
                if (File.Exists(destination)) File.Delete(destination);
                File.Move(temporary, destination);
                return destination;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        public static void InstallDownloaded(string destination, UpdateManifest manifest)
        {
            if (string.IsNullOrWhiteSpace(destination) || !File.Exists(destination))
                throw new InvalidOperationException("Todavía no hay una actualización descargada.");
            if (IsInstalled)
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = destination,
                    Arguments = "/S",
                    UseShellExecute = true
                });
                return;
            }
            // El portable nuevo se inicia cuando este proceso libere la instancia única.
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = destination,
                Arguments = "--update-wait " + System.Diagnostics.Process.GetCurrentProcess().Id,
                UseShellExecute = true
            });
        }

        public static bool ValidateDownload(string path, UpdateAsset asset)
        {
            if (asset == null || !File.Exists(path)) return false;
            return string.Equals(ComputeSha256(path), asset.Sha256, StringComparison.OrdinalIgnoreCase);
        }
    }
}
