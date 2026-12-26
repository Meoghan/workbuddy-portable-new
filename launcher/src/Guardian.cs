using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal static class Guardian
    {
        public static int Run(string[] args)
        {
            string root = ArgumentValue(args, "--root");
            int startedPid = 0;
            int.TryParse(ArgumentValue(args, "--started") ?? "0", out startedPid);
            if (string.IsNullOrEmpty(root))
            {
                return 2;
            }

            PortableEnvironment env;
            try
            {
                env = PortableEnvironment.Find(root);
            }
            catch
            {
                return 3;
            }

            Thread.Sleep(2500);
            int idleTicks = 0;
            int monitorTicks = 0;
            DateTime started = DateTime.UtcNow;
            while (true)
            {
                if (monitorTicks == 0 || monitorTicks % 30 == 0)
                {
                    try
                    {
                        UpdateGuard.Monitor(env);
                    }
                    catch
                    {
                    }
                }
                monitorTicks++;

                bool running = ProcessTools.AnyMainRunning(env.Root) || ProcessExistsUnderRoot(startedPid, env.Root);
                if (running)
                {
                    idleTicks = 0;
                }
                else
                {
                    idleTicks++;
                    if (idleTicks >= 3)
                    {
                        break;
                    }
                    if ((DateTime.UtcNow - started).TotalSeconds > 30 && startedPid > 0)
                    {
                        break;
                    }
                }
                Thread.Sleep(1000);
            }

            bool linksRemoved = CleanupAfterExit(env);
            WriteStatus(env, linksRemoved);
            if (linksRemoved)
            {
                NotificationForm.ShowMessage("WorkBuddy 已退出", "本机目录联接已清理，现在可以安全拔出 U 盘。");
            }
            else
            {
                NotificationForm.ShowMessage(
                    "WorkBuddy 已退出",
                    "本机目录联接仍被其他 WorkBuddy 进程占用。请关闭主机版，或正常关机后再拔盘。");
            }
            return 0;
        }

        internal static bool CleanupAfterExit(PortableEnvironment env)
        {
            PortablePerformance.Release(env);
            bool linksRemoved = RemoveHostLinks(env);
            UpdateGuard.CleanCache(env);
            return linksRemoved;
        }

        private static bool ProcessExistsUnderRoot(int pid, string root)
        {
            if (pid <= 0)
            {
                return false;
            }
            try
            {
                using (Process process = Process.GetProcessById(pid))
                {
                    string path = process.MainModule.FileName;
                    string prefix = Path.GetFullPath(root).TrimEnd('\\') + "\\";
                    return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool RemoveHostLinks(PortableEnvironment env)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            bool ok = true;
            ok &= RemoveReparsePoint(Path.Combine(local, "CodeBuddyExtension"));
            ok &= RemoveReparsePoint(Path.Combine(profile, ".workbuddy-key-fallback"));
            ok &= RemoveReparsePoint(Path.Combine(profile, ".workbuddy"));
            return ok;
        }

        private static bool RemoveReparsePoint(string path)
        {
            try
            {
                uint attributes = NativeMethods.GetFileAttributes(path);
                if (attributes == 0xFFFFFFFF)
                {
                    return true;
                }
                if ((attributes & NativeMethods.FILE_ATTRIBUTE_REPARSE_POINT) == 0)
                {
                    return true;
                }
                for (int i = 0; i < 3; i++)
                {
                    NativeMethods.RemoveDirectory(path);
                    if (NativeMethods.GetFileAttributes(path) == 0xFFFFFFFF)
                    {
                        return true;
                    }
                    Thread.Sleep(400);
                }
                return NativeMethods.GetFileAttributes(path) == 0xFFFFFFFF;
            }
            catch
            {
                return false;
            }
        }

        private static void WriteStatus(PortableEnvironment env, bool linksRemoved)
        {
            try
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string dir = Path.Combine(local, "Temp", "WorkBuddyPortableLauncher");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "last-cleanup.txt");
                File.WriteAllText(
                    file,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n"
                    + env.Root + "\r\n"
                    + "linksRemoved=" + (linksRemoved ? "true" : "false") + "\r\n");
            }
            catch
            {
            }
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

    internal sealed class NotificationForm : Form
    {
        private readonly System.Windows.Forms.Timer timer;
        private readonly string title;
        private readonly string message;
        private readonly PrivateFontCollection fontCollection;
        private readonly FontFamily fontFamily;
        private readonly Bitmap logo;
        private readonly byte[] fontData;
        private bool closeHovered;

        private NotificationForm(string title, string message)
        {
            this.title = title;
            this.message = message;
            Text = title;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(460, 148);
            BackColor = Color.FromArgb(225, 238, 248);
            DoubleBuffered = true;
            Opacity = 0.98;

            fontCollection = new PrivateFontCollection();
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "WorkBuddyPortable.Resources.NotoSansSC.ttf"))
            {
                fontData = new byte[stream.Length];
                int offset = 0;
                while (offset < fontData.Length)
                {
                    int read = stream.Read(fontData, offset, fontData.Length - offset);
                    if (read <= 0) break;
                    offset += read;
                }
                GCHandle handle = GCHandle.Alloc(fontData, GCHandleType.Pinned);
                try
                {
                    fontCollection.AddMemoryFont(handle.AddrOfPinnedObject(), fontData.Length);
                }
                finally
                {
                    handle.Free();
                }
            }
            fontFamily = fontCollection.Families.Length > 0
                ? fontCollection.Families[0]
                : FontFamily.GenericSansSerif;

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "WorkBuddyPortable.Resources.logo.png"))
            {
                using (var loaded = new Bitmap(stream))
                {
                    logo = new Bitmap(loaded);
                }
            }

            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 22, area.Bottom - Height - 22);
            timer = new System.Windows.Forms.Timer { Interval = 1000 };
            timer.Tick += delegate { Close(); };
            Resize += delegate { ApplyRegion(); };
            ApplyRegion();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            timer.Start();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hover = e.X >= Width - 46 && e.Y <= 44;
            if (hover != closeHovered)
            {
                closeHovered = hover;
                Cursor = hover ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && e.X >= Width - 46 && e.Y <= 44)
            {
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle bounds = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = GraphicsTools.RoundRect(bounds, 18))
            using (var fill = new LinearGradientBrush(
                bounds,
                Color.FromArgb(250, 253, 255),
                Color.FromArgb(232, 244, 252),
                90F))
            using (var border = new Pen(Color.FromArgb(210, 229, 243), 1.2F))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            g.DrawImage(logo, new Rectangle(22, 25, 50, 50));

            using (var titleFont = PixelFont(20F, FontStyle.Bold))
            using (var messageFont = PixelFont(16F))
            {
                TextRenderer.DrawText(
                    g,
                    title,
                    titleFont,
                    new Rectangle(94, 20, Width - 142, 34),
                    Color.FromArgb(24, 36, 51),
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding |
                    TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(
                    g,
                    message,
                    messageFont,
                    new Rectangle(94, 55, Width - 120, 54),
                    Color.FromArgb(93, 114, 133),
                    TextFormatFlags.Left |
                    TextFormatFlags.Top |
                    TextFormatFlags.WordBreak |
                    TextFormatFlags.NoPadding);
            }

            using (var dot = new SolidBrush(UiTheme.Green))
            {
                g.FillEllipse(dot, 94, 122, 8, 8);
            }
            using (var footFont = PixelFont(13F))
            {
                TextRenderer.DrawText(
                    g,
                    "WorkBuddy 便携版",
                    footFont,
                    new Rectangle(110, 112, 240, 28),
                    Color.FromArgb(98, 119, 138),
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding);
            }

            Color closeColor = closeHovered
                ? Color.FromArgb(220, 38, 38)
                : Color.FromArgb(75, 94, 112);
            using (var closePen = new Pen(closeColor, 1.8F)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawLine(closePen, Width - 35, 19, Width - 24, 30);
                g.DrawLine(closePen, Width - 24, 19, Width - 35, 30);
            }
        }

        private Font PixelFont(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font(fontFamily, size, style, GraphicsUnit.Pixel);
        }

        private void ApplyRegion()
        {
            using (GraphicsPath path = GraphicsTools.RoundRect(
                new Rectangle(0, 0, Width - 1, Height - 1),
                18))
            {
                Region = new Region(path);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                logo.Dispose();
                fontCollection.Dispose();
            }
            base.Dispose(disposing);
        }

        public static void ShowMessage(string title, string message)
        {
            try
            {
                Application.Run(new NotificationForm(title, message));
            }
            catch (Exception ex)
            {
                try
                {
                    File.WriteAllText(
                        Path.Combine(Path.GetTempPath(), "wb-notification-error.txt"),
                        ex.ToString());
                }
                catch
                {
                }
            }
        }
    }
}
