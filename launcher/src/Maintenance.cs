using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace WorkBuddyPortable
{
    internal static class Maintenance
    {
        internal sealed class Result
        {
            public int ExitCode;
            public string Output;
        }

        public static Result SelfCheck(PortableEnvironment env)
        {
            string python = env.GetBundledPython();
            if (string.IsNullOrEmpty(python))
            {
                return new Result { ExitCode = 2, Output = "找不到便携 Python 运行时。" };
            }
            return Run(
                python,
                "\"" + Path.Combine(env.Root, "bin", "verify-layout.py") + "\"",
                env.Root,
                Encoding.GetEncoding(936),
                90000);
        }

        public static Result Repair(PortableEnvironment env)
        {
            string script = Path.Combine(env.Root, "bin", "boot-prep.ps1");
            Result repair = Run(
                PowershellPath(),
                "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -Root \"" + env.Root
                    + "\" -NoKill -Force -Quiet",
                env.Root,
                Encoding.GetEncoding(936),
                180000);
            Result check = SelfCheck(env);
            return new Result
            {
                ExitCode = repair.ExitCode != 0 ? repair.ExitCode : check.ExitCode,
                Output = Combine(repair.Output, check.Output)
            };
        }

        public static Result Prepare(PortableEnvironment env)
        {
            string script = Path.Combine(env.Root, "bin", "boot-prep.ps1");
            return Run(
                PowershellPath(),
                "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -Root \"" + env.Root
                    + "\" -NoKill -Quiet",
                env.Root,
                Encoding.GetEncoding(936),
                180000);
        }

        public static Result LaunchEngine(PortableEnvironment env)
        {
            string engine = Path.Combine(env.Root, "bin", "launch-engine.cmd");
            return RunNoCapture(
                Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                "/d /c call \"" + engine + "\" --no-kill",
                env.Root,
                300000);
        }

        private static Result RunNoCapture(
            string fileName,
            string arguments,
            string workingDirectory,
            int timeoutMs)
        {
            try
            {
                var start = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = false,
                    RedirectStandardError = false
                };
                using (Process process = new Process { StartInfo = start })
                {
                    process.Start();
                    if (!process.WaitForExit(timeoutMs))
                    {
                        try { process.Kill(); } catch { }
                        return new Result { ExitCode = 124, Output = "启动准备超时。" };
                    }
                    return new Result { ExitCode = process.ExitCode, Output = "" };
                }
            }
            catch (Exception ex)
            {
                return new Result { ExitCode = 1, Output = ex.Message };
            }
        }

        public static Result UpgradeDryRun(PortableEnvironment env)
        {
            return Upgrade(env, true);
        }

        public static Result Upgrade(PortableEnvironment env, bool dryRun)
        {
            string script = Path.Combine(env.Root, "bin", "upgrade-from-local.ps1");
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + script
                + "\" -Root \"" + env.Root + "\"" + (dryRun ? " -DryRun" : "");
            return Run(
                PowershellPath(),
                args,
                env.Root,
                Encoding.GetEncoding(936),
                dryRun ? 120000 : 2700000);
        }

        public static Result Run(
            string fileName,
            string arguments,
            string workingDirectory,
            Encoding encoding,
            int timeoutMs)
        {
            var output = new StringBuilder();
            try
            {
                var start = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = encoding,
                    StandardErrorEncoding = encoding
                };
                using (Process process = new Process { StartInfo = start })
                {
                    process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null)
                        {
                            lock (output) { output.AppendLine(e.Data); }
                        }
                    };
                    process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null)
                        {
                            lock (output) { output.AppendLine(e.Data); }
                        }
                    };
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    if (!process.WaitForExit(timeoutMs))
                    {
                        try { process.Kill(); } catch { }
                        return new Result
                        {
                            ExitCode = 124,
                            Output = "操作超时。" + Environment.NewLine + output
                        };
                    }
                    process.WaitForExit();
                    return new Result { ExitCode = process.ExitCode, Output = output.ToString().Trim() };
                }
            }
            catch (Exception ex)
            {
                return new Result { ExitCode = 1, Output = ex.Message };
            }
        }

        private static string Combine(string first, string second)
        {
            if (string.IsNullOrEmpty(first))
            {
                return second ?? "";
            }
            if (string.IsNullOrEmpty(second))
            {
                return first;
            }
            return first.TrimEnd() + Environment.NewLine + Environment.NewLine + second.TrimStart();
        }

        private static string PowershellPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
        }
    }
}
