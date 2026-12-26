using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace WorkBuddyPortable
{
    internal static class PortablePerformance
    {
        private sealed class CacheScope
        {
            public string RelativePath;
            public string LocalName;
            public bool CopyExisting;
        }

        private static readonly CacheScope[] CacheScopes =
        {
            new CacheScope { RelativePath = @"AppData\WorkBuddy\CodeCache", LocalName = "user-codecache" },
            new CacheScope { RelativePath = @"AppData\WorkBuddy\session\Cache", LocalName = "session-cache" },
            new CacheScope { RelativePath = @"AppData\WorkBuddy\session\Code Cache", LocalName = "session-codecache" },
            new CacheScope { RelativePath = @"AppData\WorkBuddy\session\GPUCache", LocalName = "session-gpucache" },
            new CacheScope { RelativePath = @"AppData\WorkBuddy\session\DawnGraphiteCache", LocalName = "dawn-graphite-cache" },
            new CacheScope { RelativePath = @"AppData\WorkBuddy\session\DawnWebGPUCache", LocalName = "dawn-webgpu-cache" },
            new CacheScope { RelativePath = @".workbuddy\app\CodeCache", LocalName = "app-codecache" },
            new CacheScope { RelativePath = @".workbuddy\app\cache", LocalName = "app-cache" },
            new CacheScope { RelativePath = @".workbuddy\cache", LocalName = "product-cache", CopyExisting = true },
            new CacheScope { RelativePath = @".workbuddy\plugins\cache", LocalName = "plugin-cache" },
            new CacheScope { RelativePath = @".workbuddy\logs", LocalName = "logs" }
        };

        public static string Prepare(PortableEnvironment env)
        {
            string localRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WorkBuddyPortableCache",
                SafeName(env.ReadDeviceId()));
            Directory.CreateDirectory(localRoot);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string backupRoot = Path.Combine(env.Root, "data", "backup", "cache-relocation-" + stamp);
            var notes = new List<string>();

            foreach (CacheScope scope in CacheScopes)
            {
                try
                {
                    string source = Path.Combine(env.Root, scope.RelativePath);
                    string local = Path.Combine(localRoot, scope.LocalName);
                    if (IsReparsePoint(source))
                    {
                        RemoveJunction(source);
                    }

                    if (Directory.Exists(source))
                    {
                        Directory.CreateDirectory(local);
                        if (scope.CopyExisting)
                        {
                            CopyDirectory(source, local);
                        }
                        string backup = Path.Combine(backupRoot, scope.LocalName);
                        Directory.CreateDirectory(Path.GetDirectoryName(backup));
                        Directory.Move(source, backup);
                        notes.Add(scope.LocalName + "=relocated");
                    }

                    Directory.CreateDirectory(local);
                    Directory.CreateDirectory(Path.GetDirectoryName(source));
                    if (!Directory.Exists(source))
                    {
                        CreateJunction(source, local);
                        notes.Add(scope.LocalName + "=linked");
                    }
                }
                catch (Exception ex)
                {
                    notes.Add(scope.LocalName + "=failed:" + ex.GetType().Name);
                }
            }

            string history = SlimHistoryBackups(env, backupRoot);
            if (!string.IsNullOrEmpty(history))
            {
                notes.Add(history);
            }

            try
            {
                File.WriteAllLines(
                    Path.Combine(localRoot, "performance-last.txt"),
                    new[]
                    {
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        "root=" + env.Root,
                        "local=" + localRoot
                    }.Concat(notes));
            }
            catch
            {
            }
            return string.Join("; ", notes.ToArray());
        }

        public static void Release(PortableEnvironment env)
        {
            foreach (CacheScope scope in CacheScopes)
            {
                try
                {
                    string path = Path.Combine(env.Root, scope.RelativePath);
                    if (IsReparsePoint(path))
                    {
                        RemoveJunction(path);
                    }
                }
                catch
                {
                }
            }
        }

        private static string SlimHistoryBackups(PortableEnvironment env, string backupRoot)
        {
            string sessions = Path.Combine(env.Root, ".workbuddy", "workspace", "sessions");
            if (!Directory.Exists(sessions))
            {
                return "";
            }

            int moved = 0;
            foreach (string session in Directory.GetDirectories(sessions))
            {
                string commits = Path.Combine(session, "modify_backup_v2", "commits");
                if (!Directory.Exists(commits))
                {
                    continue;
                }
                var ordered = Directory.GetDirectories(commits)
                    .Select(path => new { Path = path, Name = Path.GetFileName(path), Number = ParseNumber(Path.GetFileName(path)) })
                    .OrderByDescending(item => item.Number)
                    .ToList();
                if (ordered.Count <= 5)
                {
                    continue;
                }
                string targetRoot = Path.Combine(
                    backupRoot,
                    "history-" + Path.GetFileName(session));
                Directory.CreateDirectory(targetRoot);
                foreach (var item in ordered.Skip(5))
                {
                    try
                    {
                        string target = Path.Combine(targetRoot, item.Name);
                        if (!Directory.Exists(target))
                        {
                            Directory.Move(item.Path, target);
                            moved++;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            return moved > 0 ? "history-commits-moved=" + moved : "";
        }

        private static int ParseNumber(string value)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : -1;
        }

        private static string SafeName(string value)
        {
            char[] chars = (value ?? "default").ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_')
                {
                    chars[i] = '_';
                }
            }
            return new string(chars);
        }

        private static bool IsReparsePoint(string path)
        {
            uint attributes = NativeMethods.GetFileAttributes(path);
            return attributes != 0xFFFFFFFF
                && (attributes & NativeMethods.FILE_ATTRIBUTE_REPARSE_POINT) != 0;
        }

        private static void RemoveJunction(string path)
        {
            try
            {
                NativeMethods.RemoveDirectory(path);
            }
            catch
            {
                try { Directory.Delete(path, false); } catch { }
            }
        }

        private static void CreateJunction(string link, string target)
        {
            var start = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                Arguments = "/d /c mklink /J \"" + link + "\" \"" + target + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (Process process = Process.Start(start))
            {
                process.WaitForExit(15000);
                if (process.ExitCode != 0)
                {
                    throw new IOException("无法创建本机缓存联接：" + link);
                }
            }
        }

        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (string directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                string relative = directory.Substring(source.Length).TrimStart('\\');
                Directory.CreateDirectory(Path.Combine(target, relative));
            }
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length).TrimStart('\\');
                string destination = Path.Combine(target, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                if (!File.Exists(destination))
                {
                    File.Copy(file, destination, false);
                }
            }
        }
    }
}
