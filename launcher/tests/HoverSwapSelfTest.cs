using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal static class HoverSwapSelfTest
    {
        [STAThread]
        private static int Main()
        {
            var button = new ModernButton
            {
                Text = "运行中",
                HoverText = "结束程序",
                IconGlyph = "\uE7E8",
                HoverIconGlyph = "\uE711",
                Primary = true,
                Enabled = true,
                Size = new Size(160, 40)
            };

            using (Bitmap normal = Render(button))
            {
                MethodInfo enter = typeof(ModernButton).GetMethod(
                    "OnMouseEnter",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (enter == null)
                {
                    return 2;
                }
                enter.Invoke(button, new object[] { EventArgs.Empty });
                using (Bitmap hover = Render(button))
                {
                    int changed = 0;
                    for (int y = 0; y < normal.Height; y++)
                    {
                        for (int x = 0; x < normal.Width; x++)
                        {
                            if (normal.GetPixel(x, y).ToArgb() != hover.GetPixel(x, y).ToArgb())
                            {
                                changed++;
                            }
                        }
                    }
                    if (changed < 80)
                    {
                        return 3;
                    }
                    Console.WriteLine("hover-swap-ok changed-pixels=" + changed);
                }
            }
            button.Dispose();
            return 0;
        }

        private static Bitmap Render(Control control)
        {
            var bitmap = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            return bitmap;
        }
    }
}
