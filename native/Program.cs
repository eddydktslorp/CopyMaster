using System;
using System.Reflection;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("CopyMaster")]
[assembly: AssemblyDescription("Portapapeles multiposición nativo para Windows")]
[assembly: AssemblyCompany("eddydktslorp")]
[assembly: AssemblyProduct("CopyMaster")]
[assembly: AssemblyCopyright("Copyright (c) 2026 eddydktslorp")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

namespace CopyMaster
{
    internal static class Program
    {
        public static uint ShowMessageId;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\CopyMaster.Native.SingleInstance", out createdNew))
            {
                ShowMessageId = NativeMethods.RegisterWindowMessage("CopyMaster.Native.ShowWindow");
                if (!createdNew)
                {
                    NativeMethods.PostMessage(new IntPtr(0xffff), ShowMessageId, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                bool startHidden = false;
                if (args != null)
                {
                    foreach (string arg in args)
                    {
                        if (string.Equals(arg, "--hidden", StringComparison.OrdinalIgnoreCase)) startHidden = true;
                    }
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                AppController controller = null;
                app.Startup += delegate
                {
                    controller = new AppController(startHidden);
                    ThemeManager.Apply(app, controller.Settings);
                    CopyMasterWindow window = new CopyMasterWindow(controller);
                    controller.AttachWindow(window);
                    controller.Start();
                };
                app.Run();
                if (controller != null) controller.Dispose();
                GC.KeepAlive(mutex);
            }
        }
    }
}
