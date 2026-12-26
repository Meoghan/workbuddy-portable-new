using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal static class ProgressVisualSelfTest
    {
        [STAThread]
        private static int Main()
        {
            string root = Path.Combine(
                Path.GetTempPath(),
                "wb-progress-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, ".workbuddy"));
                File.WriteAllText(
                    Path.Combine(root, ".workbuddy", ".wb-portable.marker"),
                    PortableEnvironment.MarkerToken);
                PortableEnvironment env = PortableEnvironment.Find(root);

                using (var dashboard = new ReferenceDashboard(env))
                {
                    dashboard.Size = new Size(1384, 844);
                    dashboard.SetState(
                        false,
                        true,
                        StatusVisual.VisualState.Busy,
                        "正在复制新版本 · 37%");
                    dashboard.SetProgress(0);
                    using (Bitmap empty = Render(dashboard))
                    using (Bitmap partial = Render(dashboard, 37))
                    using (Bitmap complete = Render(dashboard, 100))
                    {
                        int partialChanges = CountTrackChanges(empty, partial);
                        int completeChanges = CountTrackChanges(empty, complete);
                        Console.WriteLine(
                            "progress-visual-ok partial=" + partialChanges
                            + " complete=" + completeChanges);
                        if (partialChanges < 150 || completeChanges < partialChanges + 300)
                        {
                            return 2;
                        }
                    }
                }
                return 0;
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        private static Bitmap Render(ReferenceDashboard dashboard, int? progress = null)
        {
            if (progress.HasValue)
            {
                dashboard.SetProgress(progress.Value);
            }
            var bitmap = new Bitmap(dashboard.Width, dashboard.Height);
            dashboard.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            return bitmap;
        }

        private static int CountTrackChanges(Bitmap first, Bitmap second)
        {
            int changed = 0;
            for (int y = 302; y < 312; y++)
            {
                for (int x = 435; x < 1055; x++)
                {
                    if (first.GetPixel(x, y).ToArgb() != second.GetPixel(x, y).ToArgb())
                    {
                        changed++;
                    }
                }
            }
            return changed;
        }
    }
}
