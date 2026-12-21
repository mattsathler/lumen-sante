using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace LumenSante.Interface
{
    internal static class PhoneFrameArtwork
    {
        // The glass keeps the original 360 x 700 coordinates used by input.
        internal const int Margin = 16;
        internal const int Width = 360 + 2 * Margin;
        internal const int Height = 700 + 2 * Margin;

        internal static GraphicsPath Screen() => Rounded(new RectangleF(0, 0, 360, 700), 40);

        internal static Bitmap Render(Image wallpaper, bool appOpen, Image bankLogo)
        {
            var bitmap = new Bitmap(1024, 2048, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.ScaleTransform(bitmap.Width / (float)Width, bitmap.Height / (float)Height);
                g.TranslateTransform(Margin, Margin);

                Button(g, 110, 27);
                Button(g, 166, 53);
                Button(g, 232, 53);
                var body = new RectangleF(-10, -10, 380, 720);
                using (var metal = new LinearGradientBrush(body, Color.White, Color.Black, 86f))
                using (var rim = Rounded(body, 50))
                using (var edge = new Pen(Color.FromArgb(27, 29, 33), 1f))
                {
                    metal.InterpolationColors = new ColorBlend
                    {
                        Positions = new[] { 0f, .06f, .18f, .48f, .78f, .94f, 1f },
                        Colors = new[] { Color.Silver, Color.FromArgb(69, 74, 81), Color.LightGray,
                            Color.FromArgb(98, 102, 110), Color.FromArgb(51, 54, 61), Color.Silver, Color.DimGray }
                    };
                    g.FillPath(metal, rim);
                    g.DrawPath(edge, rim);
                }
                using (var bezel = Rounded(new RectangleF(-7, -7, 374, 714), 47))
                using (var highlight = new Pen(Color.FromArgb(135, Color.White), .65f))
                {
                    g.FillPath(Brushes.Black, bezel);
                    g.DrawPath(highlight, bezel);
                }
                using (var screen = Screen())
                {
                    g.SetClip(screen);
                    g.FillRectangle(Brushes.Black, 0, 0, 360, 700);
                    if (appOpen)
                    {
                        using (var brand = new SolidBrush(Color.FromArgb(190, 0, 28)))
                            g.FillRectangle(brand, 0, 0, 360, 700);
                        if (bankLogo != null)
                        {
                            const float width = 216f;
                            float height = width * bankLogo.Height / bankLogo.Width;
                            g.DrawImage(bankLogo, new RectangleF((360 - width) / 2, (700 - height) / 2, width, height));
                        }
                        else
                        {
                            using (var font = new Font("Segoe UI", 26, FontStyle.Bold, GraphicsUnit.Pixel))
                            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                                g.DrawString("MAZE BANK", font, Brushes.White, new PointF(180, 350), format);
                        }
                    }
                    else if (wallpaper != null) g.DrawImage(wallpaper, new Rectangle(0, 0, 360, 700));
                    g.ResetClip();
                }
                DrawIsland(g);
            }
            return bitmap;
        }

        internal static void DrawIsland(Graphics g)
        {
            using (var island = Rounded(new RectangleF(130, 7, 100, 24), 12))
            using (var outline = new Pen(Color.FromArgb(37, 39, 44), .7f))
            using (var lens = new SolidBrush(Color.FromArgb(14, 18, 31)))
            using (var glint = new SolidBrush(Color.FromArgb(49, 63, 99)))
            {
                g.FillPath(Brushes.Black, island);
                g.DrawPath(outline, island);
                g.FillEllipse(lens, 208, 14, 10, 10);
                g.FillEllipse(glint, 211, 16, 3, 3);
            }
        }

        private static void Button(Graphics g, int top, int height)
        {
            var bounds = new RectangleF(-14, top, 6, height);
            using (var shape = Rounded(bounds, 2))
            using (var surface = new LinearGradientBrush(bounds, Color.LightGray, Color.FromArgb(46, 48, 54), 0f))
            using (var edge = new Pen(Color.FromArgb(37, 39, 43), .85f))
            {
                g.FillPath(surface, shape);
                g.DrawPath(edge, shape);
            }
        }

        internal static GraphicsPath Rounded(RectangleF rectangle, float radius)
        {
            float diameter = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
