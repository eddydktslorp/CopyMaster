using System;
using System.Reflection;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("CopyMaster")]
[assembly: AssemblyDescription("Portapapeles multiposición nativo para Windows")]
[assembly: AssemblyCompany("eddydktslorp")]
[assembly: AssemblyProduct("CopyMaster")]
[assembly: AssemblyCopyright("Copyright (c) 2027 eddydktslorp")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace CopyMaster
{
    internal static class Program
    {
        public static uint ShowMessageId;

        [STAThread]
        public static void Main(string[] args)
        {
            int waitPid = 0;
            if (args != null)
            {
                for (int index = 0; index + 1 < args.Length; index++)
                {
                    if (string.Equals(args[index], "--update-wait", StringComparison.OrdinalIgnoreCase))
                        int.TryParse(args[index + 1], out waitPid);
                }
            }
            if (waitPid > 0)
            {
                try
                {
                    using (System.Diagnostics.Process previous = System.Diagnostics.Process.GetProcessById(waitPid))
                        previous.WaitForExit(12000);
                }
                catch { }
            }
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
                bool openSettings = false;
                if (args != null)
                {
                    foreach (string arg in args)
                    {
                        if (string.Equals(arg, "--hidden", StringComparison.OrdinalIgnoreCase)) startHidden = true;
                        if (string.Equals(arg, "--settings", StringComparison.OrdinalIgnoreCase)) openSettings = true;
                    }
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                AppController controller = null;
                app.Startup += delegate
                {
                    controller = new AppController(startHidden);
                    StudioProvider.Apply(app);
                    ThemeManager.Apply(app, controller.Settings);
                    CopyMasterWindow window = new CopyMasterWindow(controller);
                    controller.AttachWindow(window);
                    controller.Start();
                    if (openSettings)
                    {
                        Application.Current.Dispatcher.BeginInvoke(
                            new Action(delegate { controller.OpenSettings(); }),
                            System.Windows.Threading.DispatcherPriority.ApplicationIdle
                        );
                    }
                };
                app.Run();
                if (controller != null) controller.Dispose();
                GC.KeepAlive(mutex);
            }
        }
    }
}
