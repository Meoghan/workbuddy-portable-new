using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace WorkBuddyPortable
{
    internal static class UpdateGuard
    {
        private static readonly Regex VersionRegex =
            new Regex(@"(?i)(?:version=|WorkBuddy-Versioned-|versioned[^0-9]*)(\d+\.\d+\.\d+)", RegexOptions.Compiled);

        public static string Apply(PortableEnvironment env, bool deleteCache)
        {
            var notes = new List<string>();
            HashSet<string> targets = FindBlockedTargets(env);
            if (targets.Count > 0)
            {
                WriteBlockedVersions(env, targets);
                notes.Add("已阻止自动更新版本：" + string.Join(", ", targets.OrderBy(x => x)));
            }

            string cache = GetCacheDir(env);
            if (deleteCache && Directory.Exists(cache))
            {
                if (TryDeleteDirectory(cache))
                {
                    notes.Add("已清理失败的官方更新缓存");
                }
                else
                {
                    notes.Add("更新缓存暂时被占用，将在 WorkBuddy 退出后继续清理");
                }
            }
            return string.Join("；", notes.ToArray());
        }

        public static void Monitor(PortableEnvironment env)
        {
            HashSet<string> targets = FindBlockedTargets(env);
            if (targets.Count > 0 && NeedsBlockUpdate(env, targets))
            {
                WriteBlockedVersions(env, targets);
            }
        }

        public static bool CleanCache(PortableEnvironment env)
        {
            string cache = GetCacheDir(env);
            return !Directory.Exists(cache) || TryDeleteDirectory(cache);
        }

        public static string GetCacheDir(PortableEnvironment env)
        {
            return Path.Combine(env.DataDir, "app", "workbuddy-update-x64-workbuddy");
        }

        private static HashSet<string> FindBlockedTargets(PortableEnvironment env)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Version current = env.ResolveCurrentVersion();
            if (current == null)
            {
                return result;
            }

            string cache = GetCacheDir(env);
            if (Directory.Exists(cache))
            {
                try
                {
                    foreach (string path in Directory.EnumerateFileSystemEntries(cache, "*", SearchOption.AllDirectories))
                    {
                        Match match = VersionRegex.Match(Path.GetFileName(path));
                        AddTarget(result, current, match);
                    }
                }
                catch
                {
                }
            }

            string updateLogs = Path.Combine(env.DataDir, "logs", "update");
            if (Directory.Exists(updateLogs))
            {
                foreach (string file in Directory.GetFiles(updateLogs, "*.log")
                    .OrderByDescending(File.GetLastWriteTimeUtc).Take(2))
                {
                    try
                    {
                        string tail = ReadTail(file, 128 * 1024);
                        foreach (Match match in VersionRegex.Matches(tail))
                        {
                            AddTarget(result, current, match);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            return result;
        }

        private static void AddTarget(HashSet<string> result, Version current, Match match)
        {
            if (match == null || !match.Success)
            {
                return;
            }
            Version target;
            if (Version.TryParse(match.Groups[1].Value, out target) && target > current)
            {
                result.Add(target.ToString());
            }
        }

        private static string ReadTail(string path, int maxBytes)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long start = Math.Max(0, stream.Length - maxBytes);
                stream.Seek(start, SeekOrigin.Begin);
                byte[] buffer = new byte[stream.Length - start];
                int read = stream.Read(buffer, 0, buffer.Length);
                return Encoding.UTF8.GetString(buffer, 0, read);
            }
        }

        private static void WriteBlockedVersions(PortableEnvironment env, IEnumerable<string> targets)
        {
            string[] locations =
            {
                Path.Combine(env.DataDir, "blocked-update-versions.json"),
                Path.Combine(env.ProfileDir, "blocked-update-versions.json")
            };

            foreach (string path in locations)
            {
                var serializer = new JavaScriptSerializer();
                var map = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(path))
                {
                    try
                    {
                        var existing = serializer.Deserialize<Dictionary<string, object>>(
                            File.ReadAllText(path, Encoding.UTF8));
                        if (existing != null)
                        {
                            foreach (KeyValuePair<string, object> pair in existing)
                            {
                                map[pair.Key] = pair.Value;
                            }
                        }
                    }
                    catch
                    {
                    }
                }

                long stamp = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
                foreach (string target in targets)
                {
                    map[target] = new Dictionary<string, object>
                    {
                        { "at", stamp },
                        { "count", 3 }
                    };
                }
                PortableEnvironment.WriteAtomic(path, serializer.Serialize(map));
            }

            string policy = Path.Combine(env.DataDir, "portable-update-policy.json");
            var serializer2 = new JavaScriptSerializer();
            var policyMap = new Dictionary<string, object>
            {
                { "mode", "manual-from-local-only" },
                { "blockedVersions", targets.OrderBy(x => x).ToArray() },
                { "updatedAt", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds }
            };
            PortableEnvironment.WriteAtomic(policy, serializer2.Serialize(policyMap));
        }

        private static bool NeedsBlockUpdate(PortableEnvironment env, HashSet<string> targets)
        {
            string[] locations =
            {
                Path.Combine(env.DataDir, "blocked-update-versions.json"),
                Path.Combine(env.ProfileDir, "blocked-update-versions.json")
            };
            foreach (string path in locations)
            {
                if (!File.Exists(path))
                {
                    return true;
                }
                try
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    foreach (string target in targets)
                    {
                        if (text.IndexOf("\"" + target + "\"", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            return true;
                        }
                    }
                }
                catch
                {
                    return true;
                }
            }
            return false;
        }

        private static bool TryDeleteDirectory(string directory)
        {
            try
            {
                Directory.Delete(directory, true);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
