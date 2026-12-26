using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WorkBuddyPortable
{
    internal sealed class PortableEnvironment
    {
        public const string MarkerToken = "WB-PORTABLE-1";
        public const string LauncherName = "WorkBuddy便携版.exe";

        public string Root { get; private set; }
        public string DataDir { get { return Path.Combine(Root, ".workbuddy"); } }
        public string ProgramDir { get { return Path.Combine(Root, "程序"); } }
        public string VersionsDir { get { return Path.Combine(ProgramDir, "versions"); } }
        public string ProfileDir { get { return Path.Combine(Root, "AppData", "WorkBuddy"); } }
        public string MarkerPath { get { return Path.Combine(DataDir, ".wb-portable.marker"); } }
        public string ConfigPath { get { return Path.Combine(DataDir, "portable.conf"); } }

        private PortableEnvironment(string root)
        {
            Root = Path.GetFullPath(root).TrimEnd('\\');
        }

        public static PortableEnvironment Find(string explicitRoot)
        {
            if (!string.IsNullOrWhiteSpace(explicitRoot))
            {
                string supplied = explicitRoot.Trim().Trim('"').TrimEnd('\\');
                if (HasMarker(supplied))
                {
                    return new PortableEnvironment(supplied);
                }
                throw new DirectoryNotFoundException("指定的目录不是 WorkBuddy 便携版根目录：" + supplied);
            }

            string exeDir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName);
            var candidates = new List<string>();
            string probe = exeDir;
            for (int i = 0; i < 4 && !string.IsNullOrEmpty(probe); i++)
            {
                candidates.Add(probe);
                candidates.Add(Path.Combine(probe, "WorkBuddy"));
                DirectoryInfo parent = Directory.GetParent(probe);
                probe = parent == null ? null : parent.FullName;
            }

            foreach (string candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (HasMarker(candidate))
                {
                    return new PortableEnvironment(candidate);
                }
            }

            throw new DirectoryNotFoundException(
                "找不到 WorkBuddy 便携版根目录。请确认启动器位于 U 盘根目录，或 U 盘的 WorkBuddy 文件夹内。");
        }

        private static bool HasMarker(string directory)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return false;
            }
            try
            {
                return File.Exists(Path.Combine(directory, ".workbuddy", ".wb-portable.marker"));
            }
            catch
            {
                return false;
            }
        }

        public void EnsureLayout()
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(ProfileDir);
            Directory.CreateDirectory(Path.Combine(Root, "data", "temp"));
            Directory.CreateDirectory(Path.Combine(Root, "logs"));
            Directory.CreateDirectory(Path.Combine(Root, "workspace"));

            string current = File.Exists(MarkerPath) ? File.ReadAllText(MarkerPath, Encoding.UTF8).Trim() : "";
            if (!string.Equals(current, MarkerToken, StringComparison.Ordinal))
            {
                WriteAtomic(MarkerPath, MarkerToken);
            }
        }

        public string ReadDeviceId()
        {
            string path = Path.Combine(DataDir, "device-id");
            string value = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8).Trim() : "";
            if (!IsGuid(value))
            {
                value = Guid.NewGuid().ToString();
                WriteAtomic(path, value);
            }
            string machinePath = Path.Combine(DataDir, "device-id.machine");
            string machineValue = File.Exists(machinePath)
                ? File.ReadAllText(machinePath, Encoding.UTF8).Trim()
                : "";
            if (!string.Equals(value, machineValue, StringComparison.OrdinalIgnoreCase))
            {
                WriteAtomic(machinePath, value);
            }
            return value;
        }

        private static bool IsGuid(string value)
        {
            Guid parsed;
            return Guid.TryParse(value, out parsed);
        }

        public string ReadDeviceName()
        {
            Dictionary<string, string> config = ReadPortableConfig();
            string value;
            if (config.TryGetValue("device_name", out value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
            return "U盘便携版";
        }

        public bool UsePortableTemp()
        {
            Dictionary<string, string> config = ReadPortableConfig();
            string value;
            if (config.TryGetValue("temp_scope", out value))
            {
                return string.Equals(value.Trim(), "portable", StringComparison.OrdinalIgnoreCase);
            }
            // 机房 C 盘会在关机后还原，默认把临时文件放本机可明显减少 U 盘写放大。
            return false;
        }

        private Dictionary<string, string> ReadPortableConfig()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(ConfigPath))
            {
                return result;
            }
            try
            {
                Encoding encoding = Encoding.GetEncoding(936);
                foreach (string raw in File.ReadAllLines(ConfigPath, encoding))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                    {
                        continue;
                    }
                    int split = line.IndexOf('=');
                    if (split <= 0)
                    {
                        continue;
                    }
                    result[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
            }
            catch
            {
            }
            return result;
        }

        public Version ResolveCurrentVersion()
        {
            string record = Path.Combine(ProgramDir, "activation.record");
            if (File.Exists(record))
            {
                try
                {
                    string[] lines = File.ReadAllLines(record, Encoding.UTF8);
                    if (lines.Length >= 4)
                    {
                        Version parsed;
                        if (Version.TryParse(lines[3].Trim(), out parsed)
                            && File.Exists(Path.Combine(VersionsDir, lines[3].Trim(), "WorkBuddy-app.exe")))
                        {
                            return parsed;
                        }
                    }
                }
                catch
                {
                }
            }

            Version best = null;
            if (Directory.Exists(VersionsDir))
            {
                foreach (string dir in Directory.GetDirectories(VersionsDir))
                {
                    string name = Path.GetFileName(dir);
                    Version parsed;
                    if (!Version.TryParse(name, out parsed))
                    {
                        continue;
                    }
                    if (!File.Exists(Path.Combine(dir, "WorkBuddy-app.exe")))
                    {
                        continue;
                    }
                    if (best == null || parsed > best)
                    {
                        best = parsed;
                    }
                }
            }
            return best;
        }

        public string ResolveAppPath()
        {
            Version version = ResolveCurrentVersion();
            if (version == null)
            {
                return null;
            }
            return Path.Combine(VersionsDir, version.ToString(), "WorkBuddy-app.exe");
        }

        public Process Launch()
        {
            string appPath = ResolveAppPath();
            if (string.IsNullOrEmpty(appPath) || !File.Exists(appPath))
            {
                throw new FileNotFoundException("没有找到可用的 WorkBuddy-app.exe。请先通过启动器从本机官方版升级。");
            }

            EnsureLayout();
            string deviceId = ReadDeviceId();
            string tempRoot;
            if (UsePortableTemp())
            {
                tempRoot = Path.Combine(Root, "data", "temp");
            }
            else
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                tempRoot = Path.Combine(local, "Temp", "WorkBuddyPortable", "Temp");
            }
            Directory.CreateDirectory(tempRoot);

            var before = new HashSet<int>();
            foreach (Process existing in ProcessTools.GetPortableProcesses(Root, false))
            {
                before.Add(existing.Id);
                existing.Dispose();
            }

            // Electron 的启动环境与旧启动链保持一致，由隐藏 cmd 只执行 start /high。
            // 直接 CreateProcess 会让当前 WorkBuddy 构建在日志初始化前以代码 9 退出。
            var start = new ProcessStartInfo();
            start.FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe";
            start.WorkingDirectory = Root;
            start.Arguments = "/d /c start \"\" /high \"" + appPath
                + "\" --user-data-dir=\"" + ProfileDir + "\"";
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.EnvironmentVariables["WORKBUDDY_CONFIG_DIR"] = DataDir;
            start.EnvironmentVariables["WORKBUDDY_DATA_FOLDER_NAME"] = ".workbuddy";
            start.EnvironmentVariables["WORKBUDDY_DEVICE_ID"] = deviceId;
            start.EnvironmentVariables["CLIENT_INFO_MACHINE_ID"] = deviceId;
            start.EnvironmentVariables["WORKBUDDY_OHOS_DEVICE_NAME"] = ReadDeviceName();
            start.EnvironmentVariables["ELECTRON_RUN_AS_NODE"] = "";
            start.EnvironmentVariables["TEMP"] = tempRoot;
            start.EnvironmentVariables["TMP"] = tempRoot;

            string gitBash = ResolveGitBash();
            if (!string.IsNullOrEmpty(gitBash))
            {
                start.EnvironmentVariables["CODEBUDDY_CODE_GIT_BASH_PATH"] = gitBash;
            }

            ConfigureProxy(start);
            using (Process starter = Process.Start(start))
            {
                if (starter == null)
                {
                    throw new InvalidOperationException("WorkBuddy 启动命令执行失败。");
                }
                starter.WaitForExit(8000);
            }

            DateTime deadline = DateTime.UtcNow.AddSeconds(12);
            while (DateTime.UtcNow < deadline)
            {
                foreach (Process process in ProcessTools.GetPortableProcesses(Root, false))
                {
                    if (!before.Contains(process.Id)
                        && string.Equals(process.ProcessName, "WorkBuddy-app", StringComparison.OrdinalIgnoreCase))
                    {
                        return process;
                    }
                    process.Dispose();
                }
                System.Threading.Thread.Sleep(250);
            }
            throw new InvalidOperationException("启动命令已执行，但没有检测到 WorkBuddy-app.exe 进程。");
        }

        private string ResolveGitBash()
        {
            string currentFile = Path.Combine(DataDir, "binaries", "PortableGit", "versions", "current");
            if (File.Exists(currentFile))
            {
                string current = File.ReadAllText(currentFile, Encoding.ASCII).Trim();
                string bash = Path.Combine(DataDir, "binaries", "PortableGit", "versions", current, "bin", "bash.exe");
                if (File.Exists(bash))
                {
                    return bash;
                }
            }
            return null;
        }

        private static void ConfigureProxy(ProcessStartInfo start)
        {
            try
            {
                object enabled = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings",
                    "ProxyEnable", 0);
                object server = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings",
                    "ProxyServer", null);
                bool proxyEnabled = enabled is int && (int)enabled != 0;
                string proxy = server as string;
                if (proxyEnabled && !string.IsNullOrWhiteSpace(proxy) && proxy.IndexOf('=') < 0)
                {
                    start.EnvironmentVariables["HTTP_PROXY"] = "http://" + proxy.Trim();
                    start.EnvironmentVariables["HTTPS_PROXY"] = "http://" + proxy.Trim();
                    start.EnvironmentVariables["NO_PROXY"] = "127.0.0.1,localhost,::1";
                }
            }
            catch
            {
            }
        }

        public string GetBundledPython()
        {
            string root = Path.Combine(DataDir, "binaries", "python", "versions");
            string currentFile = Path.Combine(root, "current");
            if (File.Exists(currentFile))
            {
                string current = File.ReadAllText(currentFile, Encoding.ASCII).Trim();
                string candidate = Path.Combine(root, current, "python.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            if (Directory.Exists(root))
            {
                foreach (string dir in Directory.GetDirectories(root).OrderByDescending(x => x))
                {
                    string candidate = Path.Combine(dir, "python.exe");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }

        public static void WriteAtomic(string path, string content)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string temp = path + ".tmp-" + Guid.NewGuid().ToString("N");
            File.WriteAllText(temp, content, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Replace(temp, path, null);
            }
            else
            {
                File.Move(temp, path);
            }
        }
    }
}
