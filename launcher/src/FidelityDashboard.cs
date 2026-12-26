using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal sealed class FidelityDashboard : Control
    {
        private readonly System.Windows.Forms.Timer animationTimer;
        private readonly string rootText;
        private string deviceName = "U盘便携版";
        private string versionText = "5.13.1";
        private string statusText = "准备就绪";
        private StatusVisual.VisualState state = StatusVisual.VisualState.Idle;
        private float phase;
        private string hoverRegion;
        private bool running;
        private bool busy;
        private bool dragging;
        private Point dragOrigin;

        public event Action MainActionRequested;
        public event Action MaintenanceRequested;
        public event Action StartRequested;
        public event Action WorkspaceRequested;
        public event Action LogsRequested;
        public event Action SelfCheckRequested;
        public event Action UpgradeRequested;
        public event Action MinimizeRequested;
        public event Action CloseRequested;

        public FidelityDashboard(PortableEnvironment env)
        {
            rootText = env.Root;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(241, 247, 253);
            animationTimer = new System.Windows.Forms.Timer { Interval = 40 };
            animationTimer.Tick += delegate
            {
                phase = (phase + 5F) % 360F;
                Invalidate();
            };
        }

        public void SetEnvironment(string device, string version, string root)
        {
            deviceName = string.IsNullOrEmpty(device) ? "U盘便携版" : device;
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animationTimer.Dispose();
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
            if (e.Button == MouseButtons.Left && e.Y <= 54 && HitTest(e.Location) == null)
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
            hoverRegion = null;
            Cursor = Cursors.Default;
            Invalidate();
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
                    if (SelfCheckRequested != null) SelfCheckRequested();
                    break;
                case "upgrade":
                    if (UpgradeRequested != null) UpgradeRequested();
                    break;
                case "minimize":
                    if (MinimizeRequested != null) MinimizeRequested();
                    break;
                case "close":
                    if (CloseRequested != null) CloseRequested();
                    break;
            }
        }

        private string HitTest(Point point)
        {
            if (Rect(22, 118, 136, 40).Contains(point)) return "start";
            if (Rect(22, 166, 136, 40).Contains(point)) return "maintain";
            if (Rect(776, 166, 176, 42).Contains(point)) return "main";
            if (Rect(208, 510, 174, 44).Contains(point)) return "workspace";
            if (Rect(394, 510, 174, 44).Contains(point)) return "logs";
            if (Rect(580, 510, 174, 44).Contains(point)) return "check";
            if (Rect(766, 510, 174, 44).Contains(point)) return "upgrade";
            if (Rect(900, 16, 36, 30).Contains(point)) return "minimize";
            if (Rect(948, 16, 36, 30).Contains(point)) return "close";
            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (var mainBrush = new LinearGradientBrush(
                new Rectangle(180, 0, Width - 180, Height),
                Color.FromArgb(247, 251, 254),
                Color.FromArgb(234, 244, 252),
                90F))
            {
                g.FillRectangle(mainBrush, 180, 0, Width - 180, Height);
            }
            using (var sideBrush = new LinearGradientBrush(
                new Rectangle(0, 0, 180, Height),
                Color.FromArgb(243, 249, 254),
                Color.FromArgb(224, 237, 247),
                90F))
            {
                g.FillRectangle(sideBrush, 0, 0, 180, Height);
            }
            using (var divider = new Pen(Color.FromArgb(205, 224, 239)))
            {
                g.DrawLine(divider, 180, 0, 180, Height);
            }

            DrawSidebar(g);
            DrawHeader(g);
            DrawHero(g);
            DrawMetrics(g);
            DrawQuickActions(g);
            DrawFooter(g);
        }

        private void DrawSidebar(Graphics g)
        {
            FillRoundedGradient(
                g,
                Rect(30, 29, 42, 42),
                12,
                Color.FromArgb(91, 207, 255),
                UiTheme.Blue,
                new Point(30, 29));
            DrawPower(g, new RectangleF(40, 39, 22, 22), Color.White, 2.5F);

            using (var brandFont = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (var subFont = new Font("Segoe UI", 4F, FontStyle.Bold))
            using (var navFont = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular))
            using (var navCaptionFont = new Font("Microsoft YaHei UI", 7F, FontStyle.Bold))
            using (var deviceFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold))
            using (var deviceSmall = new Font("Microsoft YaHei UI", 7F))
            {
                DrawText(g, "WorkBuddy", brandFont, UiTheme.Ink, Rect(78, 27, 100, 27));
                DrawText(g, "PORTABLE CONTROL", subFont, Color.FromArgb(112, 133, 153), Rect(79, 53, 100, 14));
                DrawText(g, "工作空间", navCaptionFont, Color.FromArgb(116, 137, 157), Rect(34, 94, 100, 22));

                DrawNavItem(g, Rect(22, 118, 136, 40), "启动中心", "start", true, navFont);
                DrawNavItem(g, Rect(22, 166, 136, 40), "维护中心", "maintain", false, navFont);

                using (var line = new Pen(Color.FromArgb(190, 211, 228)))
                {
                    g.DrawLine(line, 34, 578, 148, 578);
                }
                DrawText(g, "当前设备", deviceSmall, Color.FromArgb(116, 137, 157), Rect(34, 590, 110, 20));
                DrawText(g, deviceName, deviceFont, UiTheme.Ink, Rect(34, 610, 130, 24));
                DrawText(g, "版本 " + versionText, deviceSmall, Color.FromArgb(116, 137, 157), Rect(34, 637, 130, 20));
            }
        }

        private void DrawNavItem(
            Graphics g,
            Rectangle bounds,
            string label,
            string region,
            bool selected,
            Font font)
        {
            bool hovered = string.Equals(hoverRegion, region, StringComparison.Ordinal);
            if (selected || hovered)
            {
                Color fill = selected
                    ? UiTheme.Blue
                    : Color.FromArgb(214, 231, 246);
                FillRounded(g, bounds, 9, fill);
            }
            Color color = selected ? Color.White : Color.FromArgb(79, 101, 124);
            if (region == "start")
            {
                DrawHome(g, new RectangleF(bounds.X + 14, bounds.Y + 10, 18, 18), color, 1.8F);
            }
            else
            {
                DrawGear(g, new RectangleF(bounds.X + 14, bounds.Y + 10, 18, 18), color, 1.7F);
            }
            DrawText(
                g,
                label,
                font,
                color,
                new Rectangle(bounds.X + 42, bounds.Y, bounds.Width - 48, bounds.Height));
        }

        private void DrawHeader(Graphics g)
        {
            using (var dot = new SolidBrush(UiTheme.Blue))
            {
                g.FillEllipse(dot, 212, 29, 8, 8);
            }
            using (var topFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (var eyebrow = new Font("Segoe UI", 6.5F, FontStyle.Bold))
            using (var title = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold))
            {
                DrawText(g, "Windows Fluent Studio", topFont, Color.FromArgb(89, 112, 134), Rect(228, 18, 220, 30));
                DrawText(g, "PORTABLE WORKSPACE", eyebrow, UiTheme.Blue, Rect(210, 61, 220, 20));
                DrawText(g, "WorkBuddy 便携控制中心", title, UiTheme.Ink, Rect(208, 78, 540, 44));
            }

            DrawWindowButton(g, Rect(900, 16, 36, 30), "minimize");
            DrawWindowButton(g, Rect(948, 16, 36, 30), "close");
        }

        private void DrawWindowButton(Graphics g, Rectangle bounds, string region)
        {
            bool hovered = string.Equals(hoverRegion, region, StringComparison.Ordinal);
            if (hovered)
            {
                FillRounded(
                    g,
                    bounds,
                    8,
                    region == "close"
                        ? Color.FromArgb(255, 230, 230)
                        : Color.FromArgb(225, 236, 246));
            }
            using (var pen = new Pen(hovered && region == "close" ? UiTheme.Red : Color.FromArgb(55, 72, 90), 1.5F))
            {
                if (region == "minimize")
                {
                    g.DrawLine(pen, bounds.X + 12, bounds.Y + 16, bounds.X + 24, bounds.Y + 16);
                }
                else
                {
                    g.DrawLine(pen, bounds.X + 12, bounds.Y + 9, bounds.X + 24, bounds.Y + 21);
                    g.DrawLine(pen, bounds.X + 24, bounds.Y + 9, bounds.X + 12, bounds.Y + 21);
                }
            }
        }

        private void DrawHero(Graphics g)
        {
            Rectangle hero = Rect(208, 132, 772, 176);
            FillRounded(g, hero, 14, Color.FromArgb(253, 254, 255));
            using (var border = new Pen(Color.FromArgb(218, 232, 244)))
            {
                using (GraphicsPath path = GraphicsTools.RoundRect(hero, 14))
                {
                    g.DrawPath(border, path);
                }
            }

            DrawStatusRing(g, new RectangleF(238, 164, 88, 88));

            using (var statusFont = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold))
            using (var pillFont = new Font("Microsoft YaHei UI", 7F, FontStyle.Bold))
            {
                DrawText(g, statusText, statusFont, UiTheme.Ink, Rect(350, 151, 390, 36));
                DrawPill(g, Rect(340, 208, 126, 28), "版本 " + versionText, Color.FromArgb(232, 243, 255), Color.FromArgb(13, 113, 216), "shield", pillFont);
                DrawPill(g, Rect(472, 208, 132, 28), "U 盘 · 已连接", Color.FromArgb(229, 248, 238), Color.FromArgb(19, 119, 79), "arrow", pillFont);
                DrawPill(g, Rect(610, 208, 138, 28), "手动升级模式", Color.FromArgb(255, 242, 223), Color.FromArgb(170, 102, 8), "plus", pillFont);
            }

            DrawMainButton(g, Rect(776, 166, 176, 42));
        }

        private void DrawStatusRing(Graphics g, RectangleF bounds)
        {
            using (var track = new Pen(Color.FromArgb(223, 235, 246), 8F))
            {
                g.DrawEllipse(track, bounds);
            }

            Color accent = state == StatusVisual.VisualState.Success
                ? UiTheme.Green
                : state == StatusVisual.VisualState.Error
                    ? UiTheme.Red
                    : UiTheme.Blue;
            using (var pen = new Pen(accent, 8F)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                if (state == StatusVisual.VisualState.Busy)
                {
                    g.DrawArc(pen, bounds, phase, 95F);
                }
                else if (state == StatusVisual.VisualState.Success || state == StatusVisual.VisualState.Error)
                {
                    g.DrawArc(pen, bounds, -90F, 360F);
                }
                else
                {
                    g.DrawArc(pen, bounds, -90F, 270F);
                }
            }

            RectangleF core = new RectangleF(
                bounds.X + 22,
                bounds.Y + 22,
                bounds.Width - 44,
                bounds.Height - 44);
            using (var coreBrush = new LinearGradientBrush(
                Rectangle.Round(core),
                Color.FromArgb(88, 202, 255),
                accent,
                55F))
            {
                g.FillEllipse(coreBrush, core);
            }
            if (state == StatusVisual.VisualState.Success)
            {
                DrawCheck(g, new RectangleF(core.X + 8, core.Y + 8, core.Width - 16, core.Height - 16), Color.White, 2.6F);
            }
            else if (state == StatusVisual.VisualState.Error)
            {
                DrawX(g, new RectangleF(core.X + 9, core.Y + 9, core.Width - 18, core.Height - 18), Color.White, 2.4F);
            }
            else
            {
                DrawPower(g, new RectangleF(core.X + 7, core.Y + 7, core.Width - 14, core.Height - 14), Color.White, 2.5F);
            }
        }

        private void DrawMainButton(Graphics g, Rectangle bounds)
        {
            bool hovered = string.Equals(hoverRegion, "main", StringComparison.Ordinal);
            string label;
            string icon;
            Color fill;
            if (busy)
            {
                label = running ? "正在结束" : "正在启动";
                icon = running ? "x" : "power";
                fill = Color.FromArgb(91, 169, 224);
            }
            else if (running)
            {
                label = hovered ? "结束程序" : "运行中";
                icon = hovered ? "x" : "power";
                fill = hovered ? UiTheme.BlueHover : UiTheme.Blue;
            }
            else
            {
                label = "启动 WorkBuddy";
                icon = "play";
                fill = hovered ? UiTheme.BlueHover : UiTheme.Blue;
            }

            FillRounded(g, bounds, 9, fill);
            using (var font = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold))
            {
                Color text = Color.White;
                RectangleF iconRect = new RectangleF(bounds.X + 17, bounds.Y + 11, 20, 20);
                if (icon == "power") DrawPower(g, iconRect, text, 1.8F);
                else if (icon == "x") DrawX(g, iconRect, text, 1.8F);
                else DrawPlay(g, iconRect, text, 1.8F);
                DrawText(
                    g,
                    label,
                    font,
                    text,
                    new Rectangle(bounds.X + 45, bounds.Y, bounds.Width - 52, bounds.Height));
            }
        }

        private void DrawMetrics(Graphics g)
        {
            using (var caption = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold))
            using (var small = new Font("Microsoft YaHei UI", 7F))
            {
                DrawText(g, "运行概览", caption, UiTheme.Ink, Rect(208, 326, 160, 26));
                DrawText(g, "实时状态", small, Color.FromArgb(127, 143, 159), Rect(870, 326, 100, 26), ContentAlignment.MiddleRight);
            }

            DrawMetric(g, Rect(208, 356, 174, 92), "drive", "运行位置", rootText);
            DrawMetric(g, Rect(394, 356, 174, 92), "shield", "当前版本", versionText);
            DrawMetric(g, Rect(580, 356, 174, 92), "refresh", "自动更新", "手动升级");
            DrawMetric(g, Rect(766, 356, 174, 92), "check", "退出清理", "已启用");
        }

        private void DrawMetric(Graphics g, Rectangle bounds, string icon, string caption, string value)
        {
            FillRounded(g, bounds, 11, Color.FromArgb(253, 254, 255));
            using (var border = new Pen(Color.FromArgb(220, 232, 243)))
            using (GraphicsPath path = GraphicsTools.RoundRect(bounds, 11))
            {
                g.DrawPath(border, path);
            }
            FillRounded(g, Rect(bounds.X + 14, bounds.Y + 13, 28, 28), 8, Color.FromArgb(228, 243, 255));
            DrawNamedIcon(g, icon, new RectangleF(bounds.X + 21, bounds.Y + 20, 14, 14), Color.FromArgb(15, 125, 224), 1.6F);
            using (var labelFont = new Font("Microsoft YaHei UI", 7F))
            using (var valueFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold))
            {
                DrawText(g, caption, labelFont, Color.FromArgb(110, 128, 147), Rect(bounds.X + 14, bounds.Y + 46, 146, 18));
                DrawText(g, value, valueFont, UiTheme.Ink, Rect(bounds.X + 14, bounds.Y + 64, 148, 23));
            }
        }

        private void DrawQuickActions(Graphics g)
        {
            using (var caption = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold))
            using (var small = new Font("Microsoft YaHei UI", 7F))
            {
                DrawText(g, "快捷入口", caption, UiTheme.Ink, Rect(208, 478, 160, 26));
                DrawText(g, "常用维护", small, Color.FromArgb(127, 143, 159), Rect(870, 478, 100, 26), ContentAlignment.MiddleRight);
            }
            DrawQuick(g, Rect(208, 510, 174, 44), "workspace", "folder", "打开工作区");
            DrawQuick(g, Rect(394, 510, 174, 44), "logs", "logs", "查看日志");
            DrawQuick(g, Rect(580, 510, 174, 44), "check", "check", "布局自检");
            DrawQuick(g, Rect(766, 510, 174, 44), "upgrade", "download", "版本升级");
        }

        private void DrawQuick(Graphics g, Rectangle bounds, string region, string icon, string label)
        {
            bool hovered = string.Equals(hoverRegion, region, StringComparison.Ordinal);
            FillRounded(
                g,
                bounds,
                10,
                hovered ? Color.FromArgb(241, 248, 254) : Color.FromArgb(252, 254, 255));
            using (var border = new Pen(Color.FromArgb(219, 232, 243)))
            using (GraphicsPath path = GraphicsTools.RoundRect(bounds, 10))
            {
                g.DrawPath(border, path);
            }
            DrawNamedIcon(g, icon, new RectangleF(bounds.X + 18, bounds.Y + 14, 16, 16), Color.FromArgb(19, 123, 218), 1.7F);
            using (var font = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Bold))
            {
                DrawText(g, label, font, UiTheme.Ink, Rect(bounds.X + 43, bounds.Y, bounds.Width - 50, bounds.Height));
            }
        }

        private void DrawFooter(Graphics g)
        {
            using (var brush = new SolidBrush(UiTheme.Green))
            {
                g.FillEllipse(brush, 208, 600, 8, 8);
            }
            using (var font = new Font("Microsoft YaHei UI", 7F))
            {
                DrawText(
                    g,
                    "守护进程运行中 · 关闭 WorkBuddy 后自动清理本机联接",
                    font,
                    Color.FromArgb(105, 124, 143),
                    Rect(222, 590, 520, 28));
            }
        }

        private void DrawPill(
            Graphics g,
            Rectangle bounds,
            string text,
            Color fill,
            Color foreground,
            string icon,
            Font font)
        {
            FillRounded(g, bounds, bounds.Height / 2, fill);
            DrawNamedIcon(g, icon, new RectangleF(bounds.X + 11, bounds.Y + 7, 14, 14), foreground, 1.5F);
            DrawText(g, text, font, foreground, new Rectangle(bounds.X + 29, bounds.Y, bounds.Width - 35, bounds.Height));
        }

        private void DrawNamedIcon(Graphics g, string name, RectangleF rect, Color color, float width)
        {
            if (name == "drive")
            {
                using (var pen = new Pen(color, width))
                {
                    g.DrawRectangle(pen, rect.X, rect.Y + 2, rect.Width, rect.Height - 4);
                    g.DrawLine(pen, rect.X + 3, rect.Y + rect.Height - 4, rect.X + rect.Width - 3, rect.Y + rect.Height - 4);
                }
            }
            else if (name == "shield") DrawShield(g, rect, color, width);
            else if (name == "refresh") DrawRefresh(g, rect, color, width);
            else if (name == "check") DrawCheck(g, rect, color, width);
            else if (name == "arrow") DrawArrow(g, rect, color, width);
            else if (name == "plus")
            {
                using (var pen = new Pen(color, width))
                {
                    g.DrawLine(pen, rect.X + rect.Width / 2, rect.Y + 2, rect.X + rect.Width / 2, rect.Y + rect.Height - 2);
                    g.DrawLine(pen, rect.X + 2, rect.Y + rect.Height / 2, rect.X + rect.Width - 2, rect.Y + rect.Height / 2);
                }
            }
            else if (name == "folder") DrawFolder(g, rect, color, width);
            else if (name == "logs")
            {
                using (var pen = new Pen(color, width))
                {
                    g.DrawRectangle(pen, rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                    g.DrawLine(pen, rect.X + 4, rect.Y + 5, rect.X + rect.Width - 4, rect.Y + 5);
                    g.DrawLine(pen, rect.X + 4, rect.Y + 9, rect.X + rect.Width - 4, rect.Y + 9);
                }
            }
            else if (name == "download")
            {
                using (var pen = new Pen(color, width))
                {
                    g.DrawLine(pen, rect.X + rect.Width / 2, rect.Y + 1, rect.X + rect.Width / 2, rect.Y + rect.Height - 5);
                    g.DrawLine(pen, rect.X + 4, rect.Y + 8, rect.X + rect.Width / 2, rect.Y + rect.Height - 3);
                    g.DrawLine(pen, rect.X + rect.Width - 4, rect.Y + 8, rect.X + rect.Width / 2, rect.Y + rect.Height - 3);
                    g.DrawLine(pen, rect.X + 3, rect.Y + rect.Height - 1, rect.X + rect.Width - 3, rect.Y + rect.Height - 1);
                }
            }
        }

        private static void DrawPower(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(pen, rect.X + 2, rect.Y + 3, rect.Width - 4, rect.Height - 4, -48, 276);
                g.DrawLine(pen, rect.X + rect.Width / 2, rect.Y, rect.X + rect.Width / 2, rect.Y + rect.Height * 0.48F);
            }
        }

        private static void DrawPlay(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                PointF[] points =
                {
                    new PointF(rect.X + 4, rect.Y + 2),
                    new PointF(rect.X + rect.Width - 3, rect.Y + rect.Height / 2),
                    new PointF(rect.X + 4, rect.Y + rect.Height - 2)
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

        private static void DrawCheck(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                PointF[] points =
                {
                    new PointF(rect.X + 2, rect.Y + rect.Height * 0.52F),
                    new PointF(rect.X + rect.Width * 0.42F, rect.Y + rect.Height - 3),
                    new PointF(rect.X + rect.Width - 2, rect.Y + 3)
                };
                g.DrawLines(pen, points);
            }
        }

        private static void DrawShield(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { LineJoin = LineJoin.Round })
            {
                PointF[] points =
                {
                    new PointF(rect.X + rect.Width / 2, rect.Y + 1),
                    new PointF(rect.X + rect.Width - 2, rect.Y + 4),
                    new PointF(rect.X + rect.Width - 3, rect.Y + rect.Height * 0.58F),
                    new PointF(rect.X + rect.Width / 2, rect.Y + rect.Height - 1),
                    new PointF(rect.X + 3, rect.Y + rect.Height * 0.58F),
                    new PointF(rect.X + 2, rect.Y + 4)
                };
                g.DrawPolygon(pen, points);
            }
        }

        private static void DrawRefresh(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(pen, rect.X + 1, rect.Y + 2, rect.Width - 2, rect.Height - 2, -60, 230);
                g.DrawArc(pen, rect.X + 1, rect.Y + 2, rect.Width - 2, rect.Height - 2, 120, 230);
                g.DrawLine(pen, rect.X + rect.Width - 5, rect.Y + 2, rect.X + rect.Width - 1, rect.Y + 5);
                g.DrawLine(pen, rect.X + 2, rect.Y + rect.Height - 3, rect.X + 5, rect.Y + rect.Height - 6);
            }
        }

        private static void DrawArrow(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLine(pen, rect.X + 1, rect.Y + rect.Height / 2, rect.X + rect.Width - 2, rect.Y + rect.Height / 2);
                g.DrawLine(pen, rect.X + rect.Width - 6, rect.Y + 4, rect.X + rect.Width - 2, rect.Y + rect.Height / 2);
                g.DrawLine(pen, rect.X + rect.Width - 6, rect.Y + rect.Height - 4, rect.X + rect.Width - 2, rect.Y + rect.Height / 2);
            }
        }

        private static void DrawFolder(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { LineJoin = LineJoin.Round })
            {
                PointF[] points =
                {
                    new PointF(rect.X + 1, rect.Y + 4),
                    new PointF(rect.X + 6, rect.Y + 4),
                    new PointF(rect.X + 8, rect.Y + 6),
                    new PointF(rect.X + rect.Width - 1, rect.Y + 6),
                    new PointF(rect.X + rect.Width - 1, rect.Y + rect.Height - 2),
                    new PointF(rect.X + 1, rect.Y + rect.Height - 2)
                };
                g.DrawPolygon(pen, points);
            }
        }

        private static void DrawHome(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                PointF[] points =
                {
                    new PointF(rect.X + 1, rect.Y + rect.Height * 0.48F),
                    new PointF(rect.X + rect.Width / 2, rect.Y + 2),
                    new PointF(rect.X + rect.Width - 1, rect.Y + rect.Height * 0.48F)
                };
                g.DrawLines(pen, points);
                g.DrawLine(pen, rect.X + 4, rect.Y + rect.Height * 0.45F, rect.X + 4, rect.Y + rect.Height - 2);
                g.DrawLine(pen, rect.X + rect.Width - 4, rect.Y + rect.Height * 0.45F, rect.X + rect.Width - 4, rect.Y + rect.Height - 2);
                g.DrawLine(pen, rect.X + 4, rect.Y + rect.Height - 2, rect.X + rect.Width - 4, rect.Y + rect.Height - 2);
            }
        }

        private static void DrawGear(Graphics g, RectangleF rect, Color color, float width)
        {
            using (var pen = new Pen(color, width))
            {
                g.DrawEllipse(pen, rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
                for (int i = 0; i < 8; i++)
                {
                    double angle = Math.PI * i / 4D;
                    float cx = rect.X + rect.Width / 2F;
                    float cy = rect.Y + rect.Height / 2F;
                    g.DrawLine(
                        pen,
                        cx + (float)Math.Cos(angle) * rect.Width * 0.34F,
                        cy + (float)Math.Sin(angle) * rect.Height * 0.34F,
                        cx + (float)Math.Cos(angle) * rect.Width * 0.48F,
                        cy + (float)Math.Sin(angle) * rect.Height * 0.48F);
                }
            }
        }

        private static void FillRounded(Graphics g, Rectangle bounds, int radius, Color color)
        {
            using (GraphicsPath path = GraphicsTools.RoundRect(bounds, radius))
            using (var brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        private static void FillRoundedGradient(
            Graphics g,
            Rectangle bounds,
            int radius,
            Color from,
            Color to,
            Point anchor)
        {
            using (GraphicsPath path = GraphicsTools.RoundRect(bounds, radius))
            using (var brush = new LinearGradientBrush(bounds, from, to, 55F))
            {
                g.FillPath(brush, path);
            }
        }

        private static void DrawText(
            Graphics g,
            string text,
            Font font,
            Color color,
            Rectangle bounds,
            ContentAlignment alignment = ContentAlignment.MiddleLeft)
        {
            TextFormatFlags flags =
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.EndEllipsis;
            if (alignment == ContentAlignment.MiddleCenter)
            {
                flags |= TextFormatFlags.HorizontalCenter;
            }
            else if (alignment == ContentAlignment.MiddleRight)
            {
                flags |= TextFormatFlags.Right;
            }
            TextRenderer.DrawText(g, text ?? "", font, bounds, color, flags);
        }

        private static Rectangle Rect(int x, int y, int width, int height)
        {
            return new Rectangle(x, y, width, height);
        }
    }
}
