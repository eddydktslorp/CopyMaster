using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CopyMaster;

internal static class NativeTests
{
    private static int _passed;
    private static int _failed;

    [STAThread]
    private static int Main()
    {
        AppPaths.Initialize();
        if (Directory.Exists(AppPaths.DataDirectory)) Directory.Delete(AppPaths.DataDirectory, true);
        AppPaths.Initialize();

        Run("normaliza atajos", TestHotkeys);
        Run("sanea temas y colores", TestThemeParsing);
        Run("valida el selector de color y la paleta", TestAccentPicker);
        Run("persiste textos y elimina duplicados", TestTextPersistence);
        Run("guarda imágenes y las elimina", TestImagePersistence);
        Run("respeta el máximo del historial", TestLimit);
        Run("migra datos del formato anterior", TestLegacyImport);
        Run("compara y valida actualizaciones", TestUpdaterVersioning);
        Run("valida el hash de una actualización descargada", TestUpdaterHash);
        Run("exporta e importa respaldo local", TestBackupRoundTrip);
        Run("descarga el QR de apoyo", TestSupportQrExport);

        Console.WriteLine();
        Console.WriteLine("Resultado: " + _passed + " superadas, " + _failed + " fallidas.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine("OK  " + name);
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine("FAIL " + name + ": " + ex.Message);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void TestHotkeys()
    {
        Assert(HotkeySpec.Parse("alt+v").Canonical == "Alt+V", "Alt+V");
        Assert(HotkeySpec.Parse("Shift+Ctrl+v").Canonical == "Ctrl+Shift+V", "orden de modificadores");
        Assert(HotkeySpec.Parse("Control+Alt+F5").Canonical == "Ctrl+Alt+F5", "tecla de función");
        Assert(HotkeySpec.Parse("Super+ArrowUp").Canonical == "Super+Up", "flechas");
        Assert(HotkeySpec.Parse("V") == null, "sin modificador");
        Assert(HotkeySpec.Parse("Alt+TeclaInventada") == null, "tecla inválida");
        Assert(HotkeySpec.FormatDisplay("Alt+v") == "Alt + V", "formato visible");
    }

    private static void TestThemeParsing()
    {
        var color = ThemeManager.ParseColor("#ABCDEF", System.Windows.Media.Colors.Black);
        Assert(color.R == 0xAB && color.G == 0xCD && color.B == 0xEF, "parseo de color");
        Assert(ThemeManager.ToHex(color) == "#abcdef", "color a hexadecimal");
    }

    private static void TestAccentPicker()
    {
        ResetData();
        var fallback = System.Windows.Media.Colors.Black;
        var valid = ThemeManager.ParseColor("#12AB34", fallback);
        Assert(valid.R == 0x12 && valid.G == 0xAB && valid.B == 0x34, "hexadecimal válido del selector");
        Assert(ThemeManager.ParseColor("#12AB3", fallback) == fallback, "rechaza hex corto");
        Assert(ThemeManager.ParseColor("#GGGGGG", fallback) == fallback, "rechaza caracteres no hexadecimales");
        Assert(ThemeManager.ParseColor("12AB34", fallback) == fallback, "exige el prefijo #");
        Assert(ThemeManager.ParseColor(null, fallback) == fallback, "hex vacío usa el respaldo");

        DataStore store = new DataStore();
        store.Load();
        store.Settings.AccentColor = "#12AB34";
        store.Settings.CustomAccentColors = new List<string>
        {
            "#ABCDEF", "#abcdef", "#12345", "rojo", "#0A0B0C", "#GGGGGG"
        };
        store.NormalizeSettings();
        Assert(store.Settings.AccentColor == "#12AB34", "conserva un acento válido");
        Assert(store.Settings.CustomAccentColors.SequenceEqual(new[] { "#abcdef", "#0a0b0c" }),
            "normaliza la paleta, descarta valores inválidos y elimina duplicados");
        store.Save();

        store.Settings.AccentColor = "#sin-color";
        store.NormalizeSettings();
        Assert(store.Settings.AccentColor == "#6366f1", "un acento inválido vuelve al predeterminado");
        store.Settings.AccentColor = "#12AB34";
        store.Settings.CustomAccentColors = new List<string> { "#ABCDEF", "#0A0B0C" };
        store.Save();

        DataStore reloaded = new DataStore();
        reloaded.Load();
        Assert(reloaded.Settings.AccentColor == "#12AB34", "el acento persiste tras recargar");
        Assert(reloaded.Settings.CustomAccentColors.SequenceEqual(new[] { "#abcdef", "#0a0b0c" }),
            "la paleta persiste normalizada tras recargar");

        List<string> many = new List<string>();
        for (int i = 0; i < 14; i++)
            many.Add("#" + (i * 16).ToString("x2") + "0000");
        store.Settings.CustomAccentColors = many;
        store.NormalizeSettings();
        Assert(store.Settings.CustomAccentColors.Count == 12, "limita la paleta a doce colores");
    }

    private static void TestUpdaterVersioning()
    {
        Assert(Updater.IsNewerVersion("1.1.0", "1.0.0"), "versión nueva");
        Assert(Updater.IsNewerVersion("v1.2.0", "1.1.9"), "prefijo v");
        Assert(!Updater.IsNewerVersion("1.1.0", "1.1.0"), "misma versión");
        Assert(!Updater.IsNewerVersion("1.0.9", "1.1.0"), "versión anterior");
        Assert(!Updater.IsNewerVersion("texto", "1.1.0"), "versión inválida");
        Assert(Updater.ParseVersion("1.1.0")[0] == 1 && Updater.ParseVersion("1.1.0")[2] == 0, "parseo");
        string json = "{\"version\":\"1.2.0\",\"tag\":\"v1.2.0\",\"notes\":\"Prueba\"," +
            "\"portable\":{\"name\":\"portable.exe\",\"url\":\"https://example.invalid/portable.exe\",\"size\":10,\"sha256\":\"" + new string('a', 64) + "\"}," +
            "\"setup\":{\"name\":\"setup.exe\",\"url\":\"https://example.invalid/setup.exe\",\"size\":12,\"sha256\":\"" + new string('b', 64) + "\"}}";
        UpdateManifest manifest = Updater.ParseManifest(json);
        Assert(manifest.Version == "1.2.0" && manifest.Portable != null && manifest.Setup.Size == 12, "manifiesto de actualización");
        Assert(Updater.IsNewerVersion(manifest.Version, AppInfo.Version), "AppInfo.Version legible");
    }

    private static void TestUpdaterHash()
    {
        string path = Path.Combine(AppPaths.DataDirectory,
            "copymaster-update-test-" + Guid.NewGuid().ToString("N") + ".bin");
        try
        {
            File.WriteAllBytes(path, Encoding.UTF8.GetBytes("paquete de actualización de prueba"));
            UpdateAsset asset = new UpdateAsset { Sha256 = Updater.ComputeSha256(path).ToUpperInvariant() };
            Assert(Updater.ValidateDownload(path, asset), "acepta el SHA-256 publicado sin distinguir mayúsculas");

            asset.Sha256 = new string('0', 64);
            Assert(!Updater.ValidateDownload(path, asset), "rechaza un hash incorrecto");
            asset.Sha256 = "abc";
            Assert(!Updater.ValidateDownload(path, asset), "rechaza un hash incompleto");
            asset.Sha256 = null;
            Assert(!Updater.ValidateDownload(path, asset), "rechaza un paquete sin hash");
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static void TestBackupRoundTrip()
    {
        ResetData();
        DataStore store = new DataStore();
        store.Load();
        store.AddText("respaldo de texto");
        byte[] png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl2nJ0AAAAASUVORK5CYII="
        );
        store.AddImage(png, 1, 1);
        string backup = Path.Combine(Path.GetDirectoryName(AppPaths.DataDirectory),
            "copymaster-test-" + Guid.NewGuid().ToString("N") + ".cmbackup.json");
        string error;
        try
        {
            Assert(BackupService.Export(store, backup, out error), "exportar: " + error);
            ResetData();
            DataStore restored = new DataStore();
            restored.Load();
            Assert(restored.Clips.Count == 0, "historial limpio antes de importar");
            Assert(BackupService.Import(restored, backup, out error), "importar: " + error);
            Assert(restored.Clips.Count == 2 && restored.Clips.Any(c => c.Content == "respaldo de texto"), "texto restaurado");
            ClipModel image = restored.Clips.FirstOrDefault(c => c.IsImage);
            Assert(image != null && image.ImageSource != null && File.Exists(restored.GetMediaPath(image.Id)), "imagen restaurada");
        }
        finally
        {
            if (File.Exists(backup)) File.Delete(backup);
        }
    }

    private static void TestSupportQrExport()
    {
        string target = Path.Combine(Path.GetDirectoryName(AppPaths.DataDirectory),
            "copymaster-qr-" + Guid.NewGuid().ToString("N") + ".png");
        string error;
        try
        {
            Assert(AppInfo.SaveQrPng(target, out error), "guardar QR: " + error);
            byte[] bytes = File.ReadAllBytes(target);
            Assert(bytes.Length > 1000, "QR descargado no vacío");
            Assert(bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47, "firma PNG");
        }
        finally
        {
            if (File.Exists(target)) File.Delete(target);
        }
    }

    private static void ResetData()
    {
        if (File.Exists(AppPaths.DataFile)) File.Delete(AppPaths.DataFile);
        if (Directory.Exists(AppPaths.MediaDirectory))
            foreach (string file in Directory.GetFiles(AppPaths.MediaDirectory)) File.Delete(file);
    }

    private static void TestTextPersistence()
    {
        ResetData();
        DataStore store = new DataStore();
        store.Load();
        store.AddText("primero");
        store.AddText("segundo");
        ClipModel repeated = store.AddText("primero");
        Assert(store.Clips.Count == 2, "deduplicación");
        Assert(store.Clips[0].Id == repeated.Id, "el repetido pasa al inicio");
        Assert(store.Clips[0].Content == "primero", "contenido guardado");

        DataStore reloaded = new DataStore();
        reloaded.Load();
        Assert(reloaded.Clips.Count == 2 && reloaded.Clips[0].Content == "primero", "persistencia");
    }

    private static void TestImagePersistence()
    {
        ResetData();
        DataStore store = new DataStore();
        store.Load();
        byte[] png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl2nJ0AAAAASUVORK5CYII="
        );
        ClipModel clip = store.AddImage(png, 1, 1);
        Assert(clip != null && clip.IsImage, "clip de imagen");
        Assert(clip.ImageSource != null, "imagen cargada");
        Assert(File.Exists(store.GetMediaPath(clip.Id)), "archivo PNG");
        Assert(store.AddImage(png, 1, 1).Id == clip.Id && store.Clips.Count == 1, "deduplicación por hash");
        string path = store.GetMediaPath(clip.Id);
        Assert(store.RemoveClip(clip.Id), "eliminar clip");
        Assert(!File.Exists(path), "archivo de imagen eliminado");

        ClipModel image2 = store.AddImage(png, 1, 1);
        store.ClearClips();
        Assert(store.Clips.Count == 0, "historial vacío");
        Assert(!File.Exists(Path.Combine(AppPaths.MediaDirectory, image2.MediaFile)), "limpieza total");
    }

    private static void TestLimit()
    {
        ResetData();
        DataStore store = new DataStore();
        store.Load();
        for (int i = 0; i < DataStore.MaxClips + 5; i++) store.AddText("fragmento-" + i);
        Assert(store.Clips.Count == DataStore.MaxClips, "máximo de clips");
        Assert(store.Clips[0].Content == "fragmento-" + (DataStore.MaxClips + 4), "orden más reciente");
    }

    private static void TestLegacyImport()
    {
        ResetData();
        string json = "{\"version\":1,\"settings\":{\"theme\":\"rose\",\"transparency\":0.86," +
            "\"accentColor\":\"#6366f1\",\"backgroundStyle\":\"hud\",\"pasteMode\":\"afterClick\"," +
            "\"pasteSpacing\":true,\"pasteNewline\":false,\"autostart\":false,\"shortcutToggle\":\"Alt+V\"}," +
            "\"windowBounds\":{\"x\":100,\"y\":20,\"width\":640,\"height\":72}," +
            "\"clips\":[{\"id\":\"old-1\",\"type\":\"text\",\"content\":\"texto antiguo\"," +
            "\"preview\":\"texto antiguo\",\"timestamp\":1700000000000}]}";
        File.WriteAllText(AppPaths.DataFile, json, new UTF8Encoding(false));
        DataStore store = new DataStore();
        store.Load();
        Assert(store.Settings.Theme == "rose", "tema antiguo");
        Assert(store.Settings.BackgroundStyle == "hud", "fondo antiguo");
        Assert(store.Settings.PasteSpacing, "separador antiguo");
        Assert(store.Clips.Count == 1 && store.Clips[0].Content == "texto antiguo", "clip antiguo");
        Assert(store.WindowBounds.Width == 600 && store.WindowBounds.Height == 64, "ventana compacta migrada");
        Assert(store.State.UiRevision == 3, "revisión de interfaz migrada");
        ResetData();
        File.WriteAllText(AppPaths.DataFile, json.Replace("\"pasteSpacing\":true,\"pasteNewline\":false", "\"pasteSpacing\":false,\"pasteNewline\":false"), new UTF8Encoding(false));
        DataStore fallback = new DataStore();
        fallback.Load();
        Assert(fallback.Settings.PasteNewline, "salto de línea mínimo entre fragmentos");
        Assert(fallback.State.UiRevision == 3, "migración de separación");
    }
}
