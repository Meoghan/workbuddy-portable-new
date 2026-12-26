using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace WorkBuddyPortable
{
    internal static class ProcessTools
    {
        private static readonly string[] MainNames =
        {
            "WorkBuddy-app", "WorkBuddy", "WorkBuddyUpdateService", "RepairApp"
        };

        private static readonly string[] WorkerNames = { "node", "python", "git", "bash" };

        public static List<Process> GetPortableProcesses(string root, bool includeWorkers)
        {
            string prefix = Path.GetFullPath(root).TrimEnd('\\') + "\\";
            var result = new List<Process>();
            string[] names = includeWorkers ? MainNames.Concat(WorkerNames).ToArray() : MainNames;
            foreach (string name in names)
            {
                Process[] processes;
                try
                {
                    processes = Process.GetProcessesByName(name);
                }
                catch
                {
                    continue;
                }
                foreach (Process process in processes)
                {
                    try
                    {
                        string path = process.MainModule.FileName;
                        if (!string.IsNullOrEmpty(path)
                            && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        {
                            result.Add(process);
                        }
                        else
                        {
                            process.Dispose();
                        }
                    }
                    catch
                    {
                        process.Dispose();
                    }
                }
            }
            return result;
        }

        public static bool AnyMainRunning(string root)
        {
            List<Process> processes = GetPortableProcesses(root, false);
            bool running = processes.Count > 0;
            foreach (Process process in processes)
            {
                process.Dispose();
            }
            return running;
        }

        public static bool BringToFront(string root)
        {
            List<Process> processes = GetPortableProcesses(root, false);
            var ids = new HashSet<uint>();
            foreach (Process process in processes)
            {
                ids.Add((uint)process.Id);
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        NativeMethods.ShowWindow(process.MainWindowHandle, NativeMethods.SW_RESTORE);
                        NativeMethods.BringWindowToTop(process.MainWindowHandle);
                        NativeMethods.SetForegroundWindow(process.MainWindowHandle);
                        return true;
                    }
                }
                catch
                {
                }
            }

            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (ids.Contains(pid) && NativeMethods.IsWindowVisible(hWnd))
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            foreach (Process process in processes)
            {
                process.Dispose();
            }
            if (found != IntPtr.Zero)
            {
                NativeMethods.ShowWindow(found, NativeMethods.SW_RESTORE);
                NativeMethods.BringWindowToTop(found);
                NativeMethods.SetForegroundWindow(found);
                return true;
            }
            return false;
        }

        public static bool HasVisibleWindow(string root)
        {
            List<Process> processes = GetPortableProcesses(root, false);
            var ids = new HashSet<uint>();
            foreach (Process process in processes)
            {
                ids.Add((uint)process.Id);
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }

            bool found = false;
            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (ids.Contains(pid) && NativeMethods.IsWindowVisible(hWnd))
                {
                    found = true;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            foreach (Process process in processes)
            {
                process.Dispose();
            }
            return found;
        }

        public static void StopPortableProcesses(string root)
        {
            List<Process> processes = GetPortableProcesses(root, true);
            foreach (Process process in processes)
            {
                try
                {
                    process.Kill();
                }
                catch
                {
                }
            }
            DateTime deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline && processes.Any(IsAlive))
            {
                System.Threading.Thread.Sleep(150);
            }
            foreach (Process process in processes)
            {
                process.Dispose();
            }
        }

        private static bool IsAlive(Process process)
        {
            try
            {
                return !process.HasExited;
            }
            catch
            {
                return false;
            }
        }

        public static void StartGuardian(PortableEnvironment env, int startedPid)
        {
            string localRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Temp", "WorkBuddyPortableLauncher");
            Directory.CreateDirectory(localRoot);
            string target = Path.Combine(localRoot, "guardian-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
            File.Copy(Process.GetCurrentProcess().MainModule.FileName, target, true);

            var start = new ProcessStartInfo();
            start.FileName = target;
            start.Arguments = "--guardian --root \"" + env.Root + "\" --started " + startedPid;
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.WorkingDirectory = localRoot;
            Process.Start(start);
        }
    }
}
