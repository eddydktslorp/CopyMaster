using System;
using System.IO;
using System.Reflection;

namespace CopyMaster
{
    public static class AppInfo
    {
        public const string Version = "1.1.0";
        public const string Author = "eddydktslorp";
        public const string AuthorUrl = "https://github.com/eddydktslorp";
        public const string KoFiUrl = "https://ko-fi.com/eddydktslorp";
        public const string RepositoryUrl = "https://github.com/eddydktslorp/CopyMaster";
        public const string UpdateFeed = "https://github.com/eddydktslorp/CopyMaster/releases/latest/download/update.json";
        public const string QrResourceName = "copymaster.support.qr.png";

        public static byte[] ReadQrPng()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(QrResourceName))
            {
                if (stream == null) return new byte[0];
                using (MemoryStream memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    return memory.ToArray();
                }
            }
        }

        public static bool SaveQrPng(string path, out string error)
        {
            error = null;
            try
            {
                byte[] png = ReadQrPng();
                if (png.Length == 0)
                {
                    error = "No se encontró el recurso del QR de apoyo.";
                    return false;
                }
                File.WriteAllBytes(path, png);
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
