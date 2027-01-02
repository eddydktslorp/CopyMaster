using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace CopyMaster
{
    /// <summary>Extrae y ejecuta el núcleo Rust incluido en el ejecutable.</summary>
    public static class CoreBridge
    {
        private const string ResourceName = "copymaster.core.exe";
        private static readonly object Gate = new object();
        private static string _verifiedPath;

        public static string CorePath
        {
            get
            {
                string path;
                string error;
                return EnsureExtracted(out path, out error) ? path : null;
            }
        }

        public static bool EnsureExtracted(out string path, out string error)
        {
            lock (Gate)
            {
                error = null;
                path = _verifiedPath;
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) return true;
                try
                {
                    byte[] payload = ReadPayload();
                    if (payload.Length == 0)
                    {
                        error = "El recurso del núcleo Rust no está incluido.";
                        return false;
                    }
                    string directory = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "CopyMaster", "Core"
                    );
                    Directory.CreateDirectory(directory);
                    string destination = Path.Combine(directory, "copymaster-core.exe");
                    if (!File.Exists(destination) || !SameHash(destination, payload))
                    {
                        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
                        File.WriteAllBytes(temporary, payload);
                        try
                        {
                            if (File.Exists(destination))
                            {
                                File.Replace(temporary, destination, null, true);
                            }
                            else
                            {
                                File.Move(temporary, destination);
                            }
                        }
                        finally
                        {
                            if (File.Exists(temporary)) File.Delete(temporary);
                        }
                    }
                    path = destination;
                    _verifiedPath = destination;
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
            }
        }

        private static byte[] ReadPayload()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (stream == null) return new byte[0];
                using (MemoryStream memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    return memory.ToArray();
                }
            }
        }

        private static bool SameHash(string path, byte[] payload)
        {
            try
            {
                byte[] disk = File.ReadAllBytes(path);
                if (disk.Length != payload.Length) return false;
                using (SHA256 sha = SHA256.Create())
                {
                    return FixedEquals(sha.ComputeHash(disk), sha.ComputeHash(payload));
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool FixedEquals(byte[] left, byte[] right)
        {
            if (left.Length != right.Length) return false;
            int difference = 0;
            for (int index = 0; index < left.Length; index++) difference |= left[index] ^ right[index];
            return difference == 0;
        }

        /// <summary>Envía Ctrl+V con el núcleo Rust; devuelve false si debe usarse el respaldo C#.</summary>
        public static bool SendCtrlV(out string error)
        {
            error = null;
            string path;
            if (!EnsureExtracted(out path, out error)) return false;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = "send-ctrl-v",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process process = Process.Start(info))
                {
                    if (process == null)
                    {
                        error = "No se pudo iniciar el núcleo Rust.";
                        return false;
                    }
                    if (!process.WaitForExit(2500))
                    {
                        try { process.Kill(); } catch { }
                        error = "El núcleo Rust no respondió a tiempo.";
                        return false;
                    }
                    if (process.ExitCode != 0)
                    {
                        error = process.StandardError.ReadToEnd().Trim();
                        if (string.IsNullOrEmpty(error)) error = "El núcleo Rust devolvió código " + process.ExitCode + ".";
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
