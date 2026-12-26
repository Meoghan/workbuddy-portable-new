using System;
using System.IO;

namespace WorkBuddyPortable
{
    internal static class PerformanceSelfTest
    {
        private static int Main()
        {
            string root = Path.Combine(
                Path.GetTempPath(),
                "wb-performance-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, ".workbuddy"));
                File.WriteAllText(
                    Path.Combine(root, ".workbuddy", ".wb-portable.marker"),
                    PortableEnvironment.MarkerToken);
                string deviceId = Guid.NewGuid().ToString();
                File.WriteAllText(
                    Path.Combine(root, ".workbuddy", "device-id"),
                    deviceId);

                WriteFile(root, @".workbuddy\app\CodeCache\sample.txt");
                WriteFile(root, @".workbuddy\cache\config.json");
                WriteFile(root, @".workbuddy\logs\sample.log");
                for (int i = 1; i <= 7; i++)
                {
                    WriteFile(
                        root,
                        @".workbuddy\workspace\sessions\session-a\modify_backup_v2\commits\"
                            + i + @"\sample.txt");
                }

                PortableEnvironment env = PortableEnvironment.Find(root);
                string result = PortablePerformance.Prepare(env);
                Console.WriteLine(result);
                Console.WriteLine(string.Join("|", Directory.GetFileSystemEntries(
                    Path.Combine(root, ".workbuddy", "app"))));
                string localRoot = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WorkBuddyPortableCache",
                    deviceId);
                Console.WriteLine(localRoot + " exists=" + Directory.Exists(localRoot));
                if (Directory.Exists(localRoot))
                {
                    Console.WriteLine(string.Join("|", Directory.GetFileSystemEntries(localRoot)));
                }
                if (string.IsNullOrEmpty(result)) return 2;
                if (!IsReparse(Path.Combine(root, ".workbuddy", "app", "CodeCache"))) return 3;
                if (!IsReparse(Path.Combine(root, ".workbuddy", "logs"))) return 4;
                string commits = Path.Combine(
                    root,
                    ".workbuddy",
                    "workspace",
                    "sessions",
                    "session-a",
                    "modify_backup_v2",
                    "commits");
                if (Directory.GetDirectories(commits).Length != 5) return 5;

                PortablePerformance.Release(env);
                if (IsReparse(Path.Combine(root, ".workbuddy", "app", "CodeCache"))) return 6;
                if (IsReparse(Path.Combine(root, ".workbuddy", "logs"))) return 7;
                Console.WriteLine("performance-self-test-ok");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.GetType().Name + ": " + ex.Message);
                return 9;
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        private static void WriteFile(string root, string relative)
        {
            string path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "sample");
        }

        private static bool IsReparse(string path)
        {
            uint attributes = NativeMethods.GetFileAttributes(path);
            return attributes != 0xFFFFFFFF
                && (attributes & NativeMethods.FILE_ATTRIBUTE_REPARSE_POINT) != 0;
        }
    }
}
