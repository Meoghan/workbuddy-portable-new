using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal sealed class ReferenceDashboard : Control
    {
        private const float ArtworkInset = 28F;

        private readonly Bitmap reference;
        private readonly Bitmap maintenanceReference;
        private readonly PrivateFontCollection fontCollection;
        private readonly FontFamily fontFamily;
        private readonly byte[] fontData;
        private readonly System.Windows.Forms.Timer animationTimer;
        private readonly string rootText;
        private string deviceName = "U 盘便携版";
        private string versionText = "5.13.1";
        private string statusText = "准备就绪";
        private StatusVisual.VisualState state = StatusVisual.VisualState.Idle;
        private float phase;
        private string hoverRegion;
        private string maintenanceLog = "";
        private string maintenanceCaption = "准备就绪";
        private bool running;
        private bool busy;
        private bool maintenanceMode;
        private bool maintenanceBusy;
        private bool dragging;
        private int? progressPercent;
        private Point dragOrigin;

        public event Action MainActionRequested;
        public event Action MaintenanceRequested;
        public event Action StartRequested;
        public event Action WorkspaceRequested;
        public event Action LogsRequested;
        public event Action SelfCheckRequested;
        public event Action RepairRequested;
        public event Action UpgradeRequested;
        public event Action CleanRequested;
        public event Action MinimizeRequested;
        public event Action CloseRequested;

        public ReferenceDashboard(PortableEnvironment env)
        {
            rootText = env.Root;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(221, 232, 242);

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "WorkBuddyPortable.Resources.ui.png"))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("启动器界面资源缺失。");
                }
                using (var loaded = new Bitmap(stream))
                {
                    reference = new Bitmap(loaded);
                }
            }
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "WorkBuddyPortable.Resources.maintenance.png"))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("维护中心界面资源缺失。");
                }
                using (var loaded = new Bitmap(stream))
                {
                    maintenanceReference = new Bitmap(loaded);
                }
            }

            fontCollection = new PrivateFontCollection();
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "WorkBuddyPortable.Resources.NotoSansSC.ttf"))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("启动器字体资源缺失。");
                }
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

            animationTimer = new System.Windows.Forms.Timer { Interval = 40 };
            animationTimer.Tick += delegate
            {
                phase = (phase + 5F) % 360F;
                Invalidate();
            };
        }

        public void SetEnvironment(string device, string version, string root)
        {
            deviceName = string.IsNullOrEmpty(device) ? "U 盘便携版" : device;
            if (deviceName.StartsWith("U盘", StringComparison.Ordinal))
            {
                deviceName = "U " + deviceName.Substring(1);
            }
            versionText = string.IsNullOrEmpty(version) ? "未安装" : version;
            Invalidate();
        }

        public void SetState(
            bool isRunning,
            bool isBusy,
            StatusVisual.VisualState visualState,
            string status)
        {
            running = isRunning;
            busy = isBusy;
            state = visualState;
            statusText = status ?? "";
            animationTimer.Enabled = busy || visualState == StatusVisual.VisualState.Busy;
            Invalidate();
        }

        public void SetMaintenance(
            bool enabled,
            bool isBusy,
            string caption,
            string log)
        {
            maintenanceMode = enabled;
            maintenanceBusy = isBusy;
            maintenanceCaption = string.IsNullOrEmpty(caption) ? "准备就绪" : caption;
            maintenanceLog = log ?? "";
            Invalidate();
        }

        public void SetMaintenanceData(string caption, string log)
        {
            maintenanceCaption = string.IsNullOrEmpty(caption) ? "准备就绪" : caption;
            maintenanceLog = log ?? "";
            if (maintenanceMode) Invalidate();
        }

        public void SetProgress(int? value)
        {
            int? normalized = value.HasValue
                ? Math.Max(0, Math.Min(100, value.Value))
                : (int?)null;
            if (progressPercent == normalized)
            {
                return;
            }
            progressPercent = normalized;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animationTimer.Dispose();
                reference.Dispose();
                maintenanceReference.Dispose();
                fontCollection.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging && FindForm() != null)
            {
                Point screen = PointToScreen(e.Location);
                FindForm().Location = new Point(screen.X - dragOrigin.X, screen.Y - dragOrigin.Y);
                return;
            }
            string region = HitTest(e.Location);
            if (!string.Equals(region, hoverRegion, StringComparison.Ordinal))
            {
                hoverRegion = region;
                Cursor = region == null ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y <= 72F - ArtworkInset && HitTest(e.Location) == null)
            {
                dragging = true;
                dragOrigin = e.Location;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (!dragging)
            {
                hoverRegion = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            switch (HitTest(e.Location))
            {
                case "main":
                    if (!busy && MainActionRequested != null) MainActionRequested();
                    break;
                case "maintain":
                    if (MaintenanceRequested != null) MaintenanceRequested();
                    break;
                case "start":
                    if (StartRequested != null) StartRequested();
                    break;
                case "workspace":
                    if (WorkspaceRequested != null) WorkspaceRequested();
                    break;
                case "logs":
                    if (LogsRequested != null) LogsRequested();
                    break;
                case "check":
                    if (!maintenanceBusy && SelfCheckRequested != null) SelfCheckRequested();
                    break;
                case "repair":
                    if (!maintenanceBusy && RepairRequested != null) RepairRequested();
                    break;
                case "upgrade":
                    if (!maintenanceBusy && UpgradeRequested != null) UpgradeRequested();
                    break;
                case "clean":
                    if (!maintenanceBusy && CleanRequested != null) CleanRequested();
                    break;
                case "minimize":
                    if (MinimizeRequested != null) MinimizeRequested();
                    break;
                case "close":
                    if (CloseRequested != null) CloseRequested();
                    break;
            }
        }

        private string HitTest(Point p)
        {
            if (Rect(46.7F, 173.4F, 216F, 54F).Contains(p)) return "start";
            if (Rect(46.7F, 237.4F, 216F, 54F).Contains(p)) return "maintain";
            if (maintenanceMode)
            {
                if (Rect(332F, 309F, 222F, 43F).Contains(p)) return "check";
                if (Rect(602F, 309F, 222F, 43F).Contains(p)) return "repair";
                if (Rect(872F, 309F, 222F, 43F).Contains(p)) return "upgrade";
                if (Rect(1142F, 309F, 222F, 43F).Contains(p)) return "clean";
                if (Rect(1269.3F, 33.2F, 54F, 46F).Contains(p)) return "minimize";
                if (Rect(1333.3F, 33.2F, 54F, 46F).Contains(p)) return "close";
                return null;
            }
            if (Rect(1142.3F, 279.8F, 210.4F, 48F).Contains(p)) return "main";
            if (Rect(314.7F, 656.4F, 253.7F, 60F).Contains(p)) return "workspace";
            if (Rect(584.3F, 656.4F, 253.7F, 60F).Contains(p)) return "logs";
            if (Rect(854F, 656.4F, 253.7F, 60F).Contains(p)) return "check";
            if (Rect(1123.7F, 656.4F, 253.7F, 60F).Contains(p)) return "upgrade";
            if (Rect(1269.3F, 33.2F, 54F, 46F).Contains(p)) return "minimize";
            if (Rect(1333.3F, 33.2F, 54F, 46F).Contains(p)) return "close";
            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (maintenanceMode)
            {
                g.DrawImageUnscaled(maintenanceReference, 0, 0);
                DrawMaintenanceData(g);
                return;
            }
            g.DrawImageUnscaled(reference, 0, 0);

            DrawDynamicText(g);
            if (running || busy || state != StatusVisual.VisualState.Idle)
            {
                DrawDynamicState(g);
            }
            DrawMainButton(g);
        }

        private void DrawMaintenanceData(Graphics g)
        {
            RectangleF surface = Rect(345F, 459F, 1002F, 259F);
            FillTextPatch(g, surface, Color.FromArgb(245, 249, 254));

            string text = string.IsNullOrWhiteSpace(maintenanceLog)
                ? "等待维护操作"
                : TailText(maintenanceLog.Trim(), 1000);
            using (var font = PixelFont("Noto Sans SC", 16F))
            {
                TextRenderer.DrawText(
                    g,
                    text,
                    font,
                    Rectangle.Round(Rect(355F, 473F, 980F, 232F)),
                    Color.FromArgb(40, 60, 80),
                    TextFormatFlags.WordBreak |
                    TextFormatFlags.TextBoxControl |
                    TextFormatFlags.NoPadding);
            }

            FillTextPatch(g, Rect(1225F, 406F, 145F, 34F), Color.FromArgb(252, 254, 255));
            using (var font = PixelFont("Noto Sans SC", 15F))
            {
                TextRenderer.DrawText(
                    g,
                    maintenanceCaption,
                    font,
                    Rectangle.Round(Rect(1225F, 406F, 132F, 34F)),
                    Color.FromArgb(104, 123, 144),
                    TextFormatFlags.Right |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPadding);
            }
        }

        private static string TailText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength) return text;
            string tail = text.Substring(text.Length - maxLength);
            int newline = tail.IndexOf('\n');
            if (newline >= 0 && newline < 160) tail = tail.Substring(newline + 1);
            return "…" + Environment.NewLine + tail;
        }

        private void DrawDynamicText(Graphics g)
        {
            if (!string.Equals(deviceName, "U 盘便携版", StringComparison.Ordinal))
            {
                FillReferenceRows(g, Rect(49F, 790F, 190F, 38F), 220);
                using (var font = PixelFont("Noto Sans SC", 20F))
                {
                    DrawText(g, deviceName, font, Color.FromArgb(38, 59, 78), Rect(52.7F, 791F, 185F, 36F));
                }
            }

            if (!string.Equals(versionText, "5.13.1", StringComparison.Ordinal))
            {
                FillReferenceRows(g, Rect(49F, 823F, 190F, 35F), 220);
                using (var small = PixelFont("Noto Sans SC", 16F))
                using (var value = PixelFont("Noto Sans SC", 20F))
                {
                    DrawText(g, "版本 " + versionText, small, Color.FromArgb(123, 140, 158), Rect(52.7F, 824F, 185F, 33F));
                    DrawVersionPill(g);
                    FillReferenceRows(g, Rect(597F, 559F, 180F, 43F), 775);
                    DrawText(g, versionText, value, UiTheme.Ink, Rect(600F, 561F, 180F, 39F));
                }
            }

            string defaultRoot = "E:\\WorkBuddy";
            if (!string.Equals(rootText, defaultRoot, StringComparison.OrdinalIgnoreCase))
            {
                using (var value = PixelFont("Noto Sans SC", 20F))
                {
                    FillReferenceRows(g, Rect(327F, 559F, 240F, 43F), 520);
                    DrawText(g, rootText, value, UiTheme.Ink, Rect(330.3F, 561F, 238F, 39F));
                }
            }
        }

        private void DrawVersionPill(Graphics g)
        {
            RectangleF pill = Rect(463F, 320F, 145F, 39F);
            using (GraphicsPath path = GraphicsTools.RoundRect(
                Rectangle.Round(pill),
                19))
            using (var brush = new SolidBrush(Color.FromArgb(206, 230, 255)))
            {
                g.FillPath(brush, path);
            }

            DrawShield(
                g,
                new RectangleF(pill.X + 12F, pill.Y + 9F, 20F, 20F),
                UiTheme.Blue,
                1.8F);
            using (var font = PixelFont("Noto Sans SC", 17F))
            {
                DrawText(
                    g,
                    "版本 " + versionText,
                    font,
                    UiTheme.Blue,
                    new RectangleF(
                        pill.X + 38F,
                        pill.Y,
                        pill.Width - 42F,
                        pill.Height));
            }
        }

        private void DrawDynamicState(Graphics g)
        {
            Color card = Color.FromArgb(253, 254, 255);

            FillTextPatch(g, Rect(458F, 244F, 690F, progressPercent.HasValue ? 112F : 65F), card);
            using (var font = PixelFont("Noto Sans SC", 38F, FontStyle.Bold))
            {
                DrawText(g, statusText, font, Color.FromArgb(16, 26, 40), Rect(463.3F, 247F, 650F, 60F));
            }
            if (!progressPercent.HasValue)
            {
                return;
            }

            RectangleF track = Rect(463F, 330F, 620F, 10F);
            using (GraphicsPath trackPath = GraphicsTools.RoundRect(
                new Rectangle(
                    (int)track.X,
                    (int)track.Y,
                    (int)track.Width,
                    (int)track.Height),
                5))
            using (var trackBrush = new SolidBrush(Color.FromArgb(222, 236, 249)))
            {
                g.FillPath(trackBrush, trackPath);
            }

            int fillWidth = (int)Math.Round(track.Width * progressPercent.Value / 100F);
            if (fillWidth <= 0)
            {
                return;
            }
            using (GraphicsPath fillPath = GraphicsTools.RoundRect(
                new Rectangle(
                    (int)track.X,
                    (int)track.Y,
                    Math.Max(10, fillWidth),
                    (int)track.Height),
                5))
            using (var fillBrush = new SolidBrush(UiTheme.Blue))
            {
                g.FillPath(fillBrush, fillPath);
            }
        }

        private void DrawMainButton(Graphics g)
        {
            RectangleF bounds = Rect(1142.3F, 279.8F, 210.4F, 48F);
            bool hovered = string.Equals(hoverRegion, "main", StringComparison.Ordinal);
            string text;
            string icon;
            Color fill;
            if (busy)
            {
                text = running ? "正在结束" : "正在启动";
                icon = running ? "x" : "power";
                fill = Color.FromArgb(88, 165, 220);
            }
            else if (running)
            {
                text = hovered ? "结束程序" : "运行中";
                icon = hovered ? "x" : "power";
                fill = hovered ? UiTheme.BlueHover : UiTheme.Blue;
            }
            else
            {
                text = "启动 WorkBuddy";
                icon = "play";
                fill = hovered ? UiTheme.BlueHover : UiTheme.Blue;
            }

            using (GraphicsPath path = GraphicsTools.RoundRect(
                new Rectangle((int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height),
                10))
            using (var brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            using (var font = PixelFont("Noto Sans SC", 20F, FontStyle.Bold))
            {
                const TextFormatFlags measureFlags =
                    TextFormatFlags.NoPadding |
                    TextFormatFlags.SingleLine;
                Size textSize = TextRenderer.MeasureText(
                    g,
                    text,
                    font,
                    new Size(1000, 100),
                    measureFlags);
                const float iconSize = 21F;
                const float gap = 8F;
                float total = iconSize + gap + textSize.Width;
                float startX = bounds.X + (bounds.Width - total) / 2F;
                float iconY = bounds.Y + (bounds.Height - iconSize) / 2F;
                RectangleF iconRect = new RectangleF(startX, iconY, iconSize, iconSize);
                if (icon == "x") DrawX(g, iconRect, Color.White, 2F);
                else if (icon == "power") DrawPower(g, iconRect, Color.White, 2F);
                else
                {
                    using (var pen = new Pen(Color.White, 2F)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    })
                    {
                        PointF[] points =
                        {
                            new PointF(iconRect.X + 5F, iconRect.Y + 2F),
                            new PointF(iconRect.X + iconRect.Width - 2F, iconRect.Y + iconRect.Height / 2F),
                            new PointF(iconRect.X + 5F, iconRect.Y + iconRect.Height - 2F)
                        };
                        g.DrawPolygon(pen, points);
                    }
                }
                TextRenderer.DrawText(
                    g,
                    text,
                    font,
                    new Rectangle(
                        (int)Math.Round(startX + iconSize + gap),
                        (int)Math.Round(bounds.Y),
                        textSize.Width + 2,
                        (int)Math.Round(bounds.Height)),
                    Color.White,
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding |
                    TextFormatFlags.SingleLine);
            }
        }

        private static void FillTextPatch(Graphics g, RectangleF rect, Color color)
        {
            using (var brush = new SolidBrush(color))
            {
                g.FillRectangle(brush, rect);
            }
        }

        private void FillReferenceRows(Graphics g, RectangleF rect, int sourceX)
        {
            Rectangle bounds = Rectangle.Round(rect);
            int x = Math.Max(0, Math.Min(reference.Width - 1, sourceX));
            for (int y = Math.Max(0, bounds.Top); y < Math.Min(reference.Height, bounds.Bottom); y++)
            {
                Color color = reference.GetPixel(x, y);
                using (var pen = new Pen(color, 1F))
                {
                    g.DrawLine(pen, bounds.Left, y, bounds.Right, y);
                }
            }
        }

        private static void DrawText(
            Graphics g,
            string text,
            Font font,
            Color color,
            RectangleF bounds)
        {
            TextRenderer.DrawText(
                g,
                text ?? "",
                font,
                Rectangle.Round(bounds),
                color,
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.EndEllipsis);
        }

        private static void DrawPower(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(pen, rect.X + 2, rect.Y + 3, rect.Width - 4, rect.Height - 4, -48, 276);
                g.DrawLine(pen, rect.X + rect.Width / 2, rect.Y, rect.X + rect.Width / 2, rect.Y + rect.Height * 0.48F);
            }
        }

        private static void DrawShield(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            })
            {
                PointF[] points =
                {
                    new PointF(rect.X + rect.Width * 0.50F, rect.Y + rect.Height * 0.08F),
                    new PointF(rect.X + rect.Width * 0.12F, rect.Y + rect.Height * 0.23F),
                    new PointF(rect.X + rect.Width * 0.12F, rect.Y + rect.Height * 0.52F),
                    new PointF(rect.X + rect.Width * 0.24F, rect.Y + rect.Height * 0.80F),
                    new PointF(rect.X + rect.Width * 0.50F, rect.Y + rect.Height * 0.95F),
                    new PointF(rect.X + rect.Width * 0.76F, rect.Y + rect.Height * 0.80F),
                    new PointF(rect.X + rect.Width * 0.88F, rect.Y + rect.Height * 0.52F),
                    new PointF(rect.X + rect.Width * 0.88F, rect.Y + rect.Height * 0.23F)
                };
                g.DrawPolygon(pen, points);
            }
        }

        private static void DrawX(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, rect.X + 3, rect.Y + 3, rect.X + rect.Width - 3, rect.Y + rect.Height - 3);
                g.DrawLine(pen, rect.X + rect.Width - 3, rect.Y + 3, rect.X + 3, rect.Y + rect.Height - 3);
            }
        }

        private Font PixelFont(string family, float size, FontStyle style = FontStyle.Regular)
        {
            try
            {
                return new Font(fontFamily, size, style, GraphicsUnit.Pixel);
            }
            catch
            {
                return new Font("Noto Sans SC", size, style, GraphicsUnit.Pixel);
            }
        }

        private static RectangleF Rect(float x, float y, float width, float height)
        {
            return new RectangleF(x - ArtworkInset, y - ArtworkInset, width, height);
        }
    }
}
