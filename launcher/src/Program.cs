using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (HasArgument(args, "--guardian"))
            {
                return Guardian.Run(args);
            }

            if (HasArgument(args, "--apply-update-policy"))
            {
                try
                {
                    PortableEnvironment policyEnv = PortableEnvironment.Find(ArgumentValue(args, "--root"));
                    policyEnv.EnsureLayout();
                    bool running = ProcessTools.AnyMainRunning(policyEnv.Root);
                    UpdateGuard.Apply(policyEnv, !running);
                    return 0;
                }
                catch
                {
                    return 2;
                }
            }

            if (HasArgument(args, "--show-notification"))
            {
                NotificationForm.ShowMessage(
                    "WorkBuddy 已退出",
                    "便携版已结束，本机目录联接已清理，可以安全拔出 U 盘。");
                return 0;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\WorkBuddyPortableLauncherFormal", out createdNew))
            {
                if (!createdNew)
                {
                    BringExistingLauncherToFront();
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    ShowFatal(e.Exception);
                };

                try
                {
                    PortableEnvironment env = PortableEnvironment.Find(ArgumentValue(args, "--root"));
                    env.EnsureLayout();
                    Application.Run(new LauncherForm(env));
                    return 0;
                }
                catch (Exception ex)
                {
                    ShowFatal(ex);
                    return 2;
                }
            }
        }

        private static void BringExistingLauncherToFront()
        {
            try
            {
                string name = Path.GetFileNameWithoutExtension(Process.GetCurrentProcess().MainModule.FileName);
                foreach (Process process in Process.GetProcessesByName(name))
                {
                    try
                    {
                        if (process.Id != Process.GetCurrentProcess().Id && process.MainWindowHandle != IntPtr.Zero)
                        {
                            NativeMethods.ShowWindow(process.MainWindowHandle, NativeMethods.SW_RESTORE);
                            NativeMethods.SetForegroundWindow(process.MainWindowHandle);
                            return;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        private static void ShowFatal(Exception ex)
        {
            try
            {
                MessageBox.Show(
                    ex.Message,
                    "WorkBuddy 便携启动器",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
            }
        }

        private static bool HasArgument(string[] args, string name)
        {
            foreach (string arg in args)
            {
                if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static string ArgumentValue(string[] args, string name)
        {
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }
    }
}
