using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LumenSante.Interface
{
    // Whole controls are rasterized once per distinct value. Their rounded outline and
    // knob no longer depend on the native rectangle budget or overlapping borders.
    internal static class HudControlFiles
    {
        internal static string Selector(string value, string cache)
        {
            return Render("select-" + value, 324, 49, cache, delegate(Graphics g)
            {
                Panel(g, 324, 49, 23, 0xE02B2B33, 0xE01A1A22);
                Chevron(g, 23, 24, -1); Chevron(g, 301, 24, 1);
                Label(g, value, 49, 8, 26, 224);
            });
        }

        internal static string Slider(float fraction, int width, string cache)
        {
            int step = Math.Max(0, Math.Min(256, (int)Math.Round(fraction * 256)));
            return Render("slider-" + width + "-" + step, width, 34, cache, delegate(Graphics g)
            {
                float end = 12 + (width - 24) * step / 256f;
                using (var pen = new Pen(Color.FromArgb(255, 72, 71, 79), 8))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, 12, 17, width - 12, 17);
                    if (step > 0) { pen.Color = Color.FromArgb(237, 28, 36); g.DrawLine(pen, 12, 17, end, 17); }
                }
                using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(shadow, end - 12, 6, 25, 25);
                using (var fill = new LinearGradientBrush(new RectangleF(end - 12, 4, 24, 24), Color.White, Color.FromArgb(228, 228, 232), 90f))
                    g.FillEllipse(fill, end - 12, 4, 24, 24);
            });
        }

        internal static string Key(string text, string icon, int width, uint top, uint bottom, string cache)
        {
            return Render("key-" + text + "-" + icon + "-" + width + "-" + top + "-" + bottom, width, 48, cache, delegate(Graphics g)
            {
                Panel(g, width, 48, 12, top, bottom);
                if (icon == "pages")
                {
                    Chevron(g, 18, 24, -1); Chevron(g, width - 18, 24, 1);
                    Label(g, text, 46, 11, 22, width - 92);
                }
                else if (icon == "check")
                {
                    using (var pen = new Pen(Color.White, 2.5f)) g.DrawLines(pen, new[] { new PointF(17, 25), new PointF(23, 31), new PointF(36, 17) });
                    Label(g, text, 48, 11, 22, width - 55);
                }
                else Label(g, text, 12, 11, 22, width - 24);
            });
        }

        private static string Render(string key, int width, int height, string cache, Action<Graphics> draw)
        {
            string digest;
            using (var hash = SHA256.Create()) digest = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-", "");
            Directory.CreateDirectory(cache);
            string path = Path.Combine(cache, "control-v1-" + digest + ".png");
            using (var bitmap = new Bitmap(PowerOfTwo(width), PowerOfTwo(height), PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.ScaleTransform((float)bitmap.Width / width, (float)bitmap.Height / height);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                draw(g);
                bitmap.Save(path, ImageFormat.Png);
            }
            return path;
        }

        private static int PowerOfTwo(int n) { int result = 1; while (result < n) result *= 2; return result; }
        private static void Chevron(Graphics g, float x, float y, int direction)
        {
            using (var pen = new Pen(Color.White, 2.5f))
                g.DrawLines(pen, new[] { new PointF(x - direction * 4, y - 7), new PointF(x + direction * 3, y), new PointF(x - direction * 4, y + 7) });
        }
        private static void Label(Graphics g, string text, float x, float y, float size, float width)
        {
            using (var font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                float measured = g.MeasureString(text, font, int.MaxValue, StringFormat.GenericTypographic).Width;
                using (var fit = new Font("Segoe UI", size * Math.Min(1, width / Math.Max(1, measured)), FontStyle.Regular, GraphicsUnit.Pixel))
                    g.DrawString(text, fit, Brushes.White, x, y, StringFormat.GenericTypographic);
            }
        }
        private static void Panel(Graphics g, int width, int height, float radius, uint top, uint bottom)
        {
            float d = radius * 2;
            using (var path = new GraphicsPath())
            {
                path.AddArc(1, 1, d, d, 180, 90);
                path.AddArc(width - d - 1, 1, d, d, 270, 90);
                path.AddArc(width - d - 1, height - d - 1, d, d, 0, 90);
                path.AddArc(1, height - d - 1, d, d, 90, 90); path.CloseFigure();
                using (var fill = new LinearGradientBrush(new Rectangle(0, 0, width, height), Color.FromArgb(unchecked((int)top)), Color.FromArgb(unchecked((int)bottom)), 90f)) g.FillPath(fill, path);
                using (var pen = new Pen(Color.FromArgb(150, 145, 142, 152), 1)) g.DrawPath(pen, path);
            }
        }
    }
}
