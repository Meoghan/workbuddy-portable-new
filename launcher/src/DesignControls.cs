using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal static class UiTheme
    {
        public static readonly Color Canvas = Color.FromArgb(241, 247, 253);
        public static readonly Color Sidebar = Color.FromArgb(234, 243, 251);
        public static readonly Color SidebarMuted = Color.FromArgb(111, 132, 153);
        public static readonly Color Ink = Color.FromArgb(24, 36, 51);
        public static readonly Color Muted = Color.FromArgb(98, 116, 134);
        public static readonly Color Border = Color.FromArgb(211, 226, 239);
        public static readonly Color Surface = Color.FromArgb(252, 254, 255);
        public static readonly Color Blue = Color.FromArgb(10, 132, 255);
        public static readonly Color BlueHover = Color.FromArgb(8, 115, 226);
        public static readonly Color Green = Color.FromArgb(5, 150, 105);
        public static readonly Color Red = Color.FromArgb(220, 38, 38);
        public static readonly Color Amber = Color.FromArgb(217, 119, 6);
    }

    internal static class GraphicsTools
    {
        public static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class RoundedPanel : Panel
    {
        public int Radius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public int BorderWidth { get; set; }

        public RoundedPanel()
        {
            DoubleBuffered = true;
            Radius = 10;
            FillColor = UiTheme.Surface;
            BorderColor = Color.Transparent;
            BorderWidth = 0;
            BackColor = Color.White;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent == null ? UiTheme.Canvas : Parent.BackColor);
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = GraphicsTools.RoundRect(rect, Radius))
            using (var brush = new SolidBrush(FillColor))
            {
                e.Graphics.FillPath(brush, path);
                if (BorderWidth > 0 && BorderColor != Color.Transparent)
                {
                    using (var pen = new Pen(BorderColor, BorderWidth))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
        }
    }

    internal sealed class ModernButton : Button
    {
        public string IconGlyph { get; set; }
        public string HoverText { get; set; }
        public string HoverIconGlyph { get; set; }
        public bool Primary { get; set; }
        public bool Compact { get; set; }
        public bool AccentOutline { get; set; }
        private bool hovered;
        private bool pressed;

        public ModernButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            Height = 40;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            pressed = true;
            Invalidate();
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent == null ? UiTheme.Canvas : Parent.BackColor);
            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill;
            Color border;
            Color text;
            if (!Enabled)
            {
                fill = Primary ? Color.FromArgb(203, 213, 225) : Color.FromArgb(241, 245, 249);
                border = Color.FromArgb(226, 232, 240);
                text = Color.FromArgb(148, 163, 184);
            }
            else if (Primary)
            {
                fill = pressed ? Color.FromArgb(7, 103, 204) : (hovered ? UiTheme.BlueHover : UiTheme.Blue);
                border = fill;
                text = Color.White;
            }
            else if (AccentOutline)
            {
                fill = pressed ? Color.FromArgb(219, 234, 254) : (hovered ? Color.FromArgb(239, 246, 255) : Color.White);
                border = Color.FromArgb(147, 197, 253);
                text = UiTheme.Blue;
            }
            else
            {
                fill = pressed ? Color.FromArgb(226, 232, 240) : (hovered ? Color.FromArgb(248, 250, 252) : Color.White);
                border = UiTheme.Border;
                text = UiTheme.Ink;
            }

            using (GraphicsPath path = GraphicsTools.RoundRect(rect, Compact ? 7 : 8))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border, 1))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }

            string displayText = hovered && !string.IsNullOrEmpty(HoverText) ? HoverText : Text;
            string displayGlyph = hovered && !string.IsNullOrEmpty(HoverIconGlyph) ? HoverIconGlyph : IconGlyph;
            float textWidth;
            float iconWidth = string.IsNullOrEmpty(displayGlyph) ? 0F : (Compact ? 20F : 24F);
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            Size textSize = TextRenderer.MeasureText(e.Graphics, displayText, Font, new Size(Width, Height), flags);
            textWidth = textSize.Width;
            float total = iconWidth + textWidth + (iconWidth > 0 ? 7F : 0F);
            float x = Math.Max(7F, (Width - total) / 2F);
            if (!string.IsNullOrEmpty(displayGlyph))
            {
                using (var iconFont = new Font("Segoe MDL2 Assets", Compact ? 9F : 10F))
                using (var iconBrush = new SolidBrush(text))
                {
                    e.Graphics.DrawString(displayGlyph, iconFont, iconBrush, x, (Height - iconFont.Height) / 2F - 1F);
                }
                x += iconWidth + 5F;
            }
            var textRect = new Rectangle((int)x, 0, Math.Max(10, Width - (int)x - 6), Height);
            TextRenderer.DrawText(e.Graphics, displayText, Font, textRect, text, flags | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(42, 42);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent == null ? UiTheme.Sidebar : Parent.BackColor);
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = GraphicsTools.RoundRect(rect, 13))
            using (var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(91, 207, 255),
                UiTheme.Blue,
                55F))
            {
                e.Graphics.FillPath(brush, path);
            }

            using (var font = new Font("Segoe MDL2 Assets", 18F))
            using (var brush = new SolidBrush(Color.White))
            {
                const string glyph = "\uE7E8";
                SizeF size = e.Graphics.MeasureString(glyph, font);
                e.Graphics.DrawString(
                    glyph,
                    font,
                    brush,
                    (Width - size.Width) / 2F + 0.5F,
                    (Height - size.Height) / 2F - 1F);
            }
        }
    }

    internal sealed class NavButton : Button
    {
        public string IconGlyph { get; set; }
        public bool Selected { get; set; }
        private bool hovered;

        public NavButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            Height = 44;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(UiTheme.Sidebar);
            Rectangle rect = new Rectangle(10, 2, Width - 20, Height - 4);
            if (Selected || hovered)
            {
                using (GraphicsPath path = GraphicsTools.RoundRect(rect, 8))
                using (var brush = new SolidBrush(Selected ? UiTheme.Blue : Color.FromArgb(218, 234, 248)))
                {
                    e.Graphics.FillPath(brush, path);
                }
            }
            if (Selected)
            {
                using (var accent = new SolidBrush(Color.FromArgb(185, 219, 247)))
                {
                    e.Graphics.FillRectangle(accent, 16, Height - 7, Width - 32, 2);
                }
            }
            Color color = Selected ? Color.White : Color.FromArgb(79, 101, 124);
            using (var iconFont = new Font("Segoe MDL2 Assets", 11F))
            using (var brush = new SolidBrush(color))
            {
                e.Graphics.DrawString(IconGlyph, iconFont, brush, 29, (Height - iconFont.Height) / 2F - 1F);
            }
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                new Rectangle(62, 0, Width - 72, Height),
                color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class StatusVisual : Control
    {
        public enum VisualState { Idle, Busy, Success, Error }

        private VisualState state = VisualState.Idle;
        private float phase;
        private readonly Timer timer;

        public StatusVisual()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(96, 96);
            timer = new Timer { Interval = 40 };
            timer.Tick += delegate
            {
                phase += 5F;
                if (phase >= 360F) phase -= 360F;
                Invalidate();
            };
        }

        public VisualState State
        {
            get { return state; }
            set
            {
                state = value;
                timer.Enabled = state == VisualState.Busy;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(10, 10, Width - 21, Height - 21);
            using (var track = new Pen(Color.FromArgb(226, 232, 240), 6F))
            using (var glow = new SolidBrush(Color.FromArgb(239, 246, 255)))
            {
                e.Graphics.FillEllipse(glow, rect);
                e.Graphics.DrawEllipse(track, rect);
            }
            Color accent = state == VisualState.Success
                ? UiTheme.Green
                : state == VisualState.Error
                    ? UiTheme.Red
                    : UiTheme.Blue;
            using (var pen = new Pen(accent, 6F) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (state == VisualState.Busy)
                {
                    e.Graphics.DrawArc(pen, rect, phase, 95F);
                }
                else if (state == VisualState.Success || state == VisualState.Error)
                {
                    e.Graphics.DrawArc(pen, rect, -90F, 360F);
                }
                else
                {
                    e.Graphics.DrawArc(pen, rect, -90F, 270F);
                }
            }
            using (var inner = new SolidBrush(accent))
            {
                e.Graphics.FillEllipse(inner, Width / 2 - 8, Height / 2 - 8, 16, 16);
            }
            string glyph = state == VisualState.Success
                ? "\uE73E"
                : state == VisualState.Error
                    ? "\uE711"
                    : state == VisualState.Busy
                        ? "\uE7E8"
                        : "\uE7E8";
            using (var font = new Font("Segoe MDL2 Assets", 14F))
            using (var brush = new SolidBrush(Color.White))
            {
                SizeF size = e.Graphics.MeasureString(glyph, font);
                e.Graphics.DrawString(glyph, font, brush, (Width - size.Width) / 2F, (Height - size.Height) / 2F - 1F);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class PillLabel : Control
    {
        public Color FillColor { get; set; }
        public Color TextColor { get; set; }
        public string IconGlyph { get; set; }

        public PillLabel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            FillColor = Color.FromArgb(239, 246, 255);
            TextColor = UiTheme.Blue;
            Font = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular);
            Height = 26;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.White);
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = GraphicsTools.RoundRect(rect, Height / 2))
            using (var brush = new SolidBrush(FillColor))
            {
                e.Graphics.FillPath(brush, path);
            }
            int x = 12;
            if (!string.IsNullOrEmpty(IconGlyph))
            {
                using (var iconFont = new Font("Segoe MDL2 Assets", 8F))
                using (var brush = new SolidBrush(TextColor))
                {
                    e.Graphics.DrawString(IconGlyph, iconFont, brush, x, (Height - iconFont.Height) / 2F - 1F);
                }
                x += 17;
            }
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                new Rectangle(x, 0, Width - x - 8, Height),
                TextColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
