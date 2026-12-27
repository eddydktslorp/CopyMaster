using System;
using System.IO;

namespace CopyMaster
{
    public static class AppPaths
    {
        public static string DataDirectory { get; private set; }
        public static string DataFile { get; private set; }
        public static string MediaDirectory { get; private set; }

        public static void Initialize()
        {
            string exeDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            string portable = Path.Combine(exeDirectory, "CopyMasterData");
            if (CanWrite(portable))
            {
                DataDirectory = portable;
            }
            else
            {
                DataDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "CopyMaster"
                );
                Directory.CreateDirectory(DataDirectory);
            }

            MediaDirectory = Path.Combine(DataDirectory, "media");
            Directory.CreateDirectory(MediaDirectory);
            DataFile = Path.Combine(DataDirectory, "data.json");
        }

        private static bool CanWrite(string directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
                string probe = Path.Combine(directory, ".write-test-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
