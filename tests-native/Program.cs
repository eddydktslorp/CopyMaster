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
        Run("persiste textos y elimina duplicados", TestTextPersistence);
        Run("guarda imágenes y las elimina", TestImagePersistence);
        Run("respeta el máximo del historial", TestLimit);
        Run("migra datos del formato anterior", TestLegacyImport);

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
