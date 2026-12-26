using System;
using System.IO;
using System.Text;

namespace WorkBuddyPortable
{
    internal static class PortableTrayIdentity
    {
        private const string SharedGuid = "5ac83215-61ec-59c3-adee-4f9c2a0acd78";
        private const string PortableGuid = "6a6bc0a4-673b-4b1b-8bb2-96d23fe6c3f1";

        public static string Apply(PortableEnvironment env)
        {
            Version version = env.ResolveCurrentVersion();
            if (version == null) return null;

            string productPath = Path.Combine(
                env.VersionsDir,
                version.ToString(),
                "resources",
                "app.asar.unpacked",
                "cli",
                "product.json");
            if (!File.Exists(productPath)) return null;

            byte[] shared = Encoding.UTF8.GetBytes(SharedGuid);
            byte[] portable = Encoding.UTF8.GetBytes(PortableGuid);

            try
            {
                byte[] data = File.ReadAllBytes(productPath);
                int sharedCount;
                int portableCount;
                int sharedOffset = Find(data, shared, out sharedCount);
                Find(data, portable, out portableCount);

                if (portableCount == 1 && sharedCount == 0)
                {
                    return null;
                }
                if (sharedCount != 1 || portableCount != 0 || sharedOffset < 0)
                {
                    return "独立系统托盘标识未应用：便携版产品配置结构已变化。";
                }

                string backupPath = productPath + ".workbuddy-original";
                if (!File.Exists(backupPath))
                {
                    File.Copy(productPath, backupPath, false);
                }

                using (var stream = new FileStream(
                    productPath,
                    FileMode.Open,
                    FileAccess.Write,
                    FileShare.None))
                {
                    stream.Position = sharedOffset;
                    stream.Write(portable, 0, portable.Length);
                    stream.Flush(true);
                }

                byte[] verified = File.ReadAllBytes(productPath);
                int verifiedPortable;
                int verifiedShared;
                Find(verified, portable, out verifiedPortable);
                Find(verified, shared, out verifiedShared);
                if (verifiedPortable != 1 || verifiedShared != 0)
                {
                    return "独立系统托盘标识写入后校验失败，启动器下次启动会重试。";
                }
                return "已启用便携版独立系统托盘标识。";
            }
            catch (Exception ex)
            {
                return "独立系统托盘标识未应用：" + ex.Message;
            }
        }

        private static int Find(byte[] data, byte[] pattern, out int count)
        {
            int first = -1;
            count = 0;
            for (int i = 0; i <= data.Length - pattern.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < pattern.Length; j++)
                {
                    if (data[i + j] != pattern[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (!match) continue;
                if (first < 0) first = i;
                count++;
                i += pattern.Length - 1;
            }
            return first;
        }
    }
}
