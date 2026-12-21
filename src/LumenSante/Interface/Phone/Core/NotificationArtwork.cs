using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using LumenSante.Apps;

namespace LumenSante.Interface
{
    internal static class NotificationArtwork
    {
        internal const int Width = 324, Height = 82, VisibleRows = 6;
        internal const int Inset = (360 - Width) / 2;
        internal static int Top(int index) => 43 + (Height + 11) * index;
        internal static readonly RectangleF DeleteBounds = new RectangleF(272, (Height - 40) / 2, 40, 40);

        internal static Bitmap Backdrop(bool empty)
        {
            var bitmap = new Bitmap(512, 1024, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            using (var screen = PhoneFrameArtwork.Screen())
            using (var shade = new SolidBrush(Color.FromArgb(166, Color.Black)))
            {
                g.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(shade, screen);
                PhoneFrameArtwork.DrawIsland(g);
                if (empty)
                {
                    using (var font = new Font("Segoe UI", 16, GraphicsUnit.Pixel))
                    using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString("Nenhuma notificação", font, Brushes.White, new PointF(180, 350), center);
                }
            }
            return bitmap;
        }

        internal static Bitmap Render(PhoneNotification item, bool canDelete)
        {
            var bitmap = new Bitmap(512, 128,
                PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            using (var shape = PhoneFrameArtwork.Rounded(new RectangleF(1, 1, Width - 2, Height - 2), 16))
            using (var fill = new SolidBrush(Color.FromArgb(244, 22, 32, 48)))
            using (var edge = new Pen(Color.FromArgb(55, 120, 200, 248)))
            using (var accent = new SolidBrush(Color.FromArgb(139, 217, 255)))
            using (var body = new SolidBrush(Color.FromArgb(221, 231, 243)))
            {
                g.ScaleTransform(bitmap.Width / (float)Width, bitmap.Height / (float)Height);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.FillPath(fill, shape);
                g.DrawPath(edge, shape);
                if (canDelete)
                {
                    var button = DeleteBounds;
                    using (var background = new SolidBrush(Color.FromArgb(91, 43, 56)))
                    using (var pen = new Pen(Color.FromArgb(255, 198, 201), 2f)
                        { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    using (var pill = PhoneFrameArtwork.Rounded(button, 12))
                    {
                        g.FillPath(background, pill);
                        float x = button.X + button.Width / 2, y = button.Y + button.Height / 2;
                        g.DrawLine(pen, x - 3, y - 10, x + 3, y - 10);
                        g.DrawLine(pen, x - 9, y - 7, x + 9, y - 7);
                        g.DrawLines(pen, new[] { new PointF(x - 7, y - 4), new PointF(x - 6, y + 9),
                            new PointF(x + 6, y + 9), new PointF(x + 7, y - 4) });
                        g.DrawLine(pen, x - 2, y - 2, x - 2, y + 5);
                        g.DrawLine(pen, x + 2, y - 2, x + 2, y + 5);
                    }
                }
                int textWidth = canDelete ? 246 : 292;
                Label(g, item.SenderName, accent, 13, new RectangleF(16, 6, canDelete ? 190 : 234, 20), true);
                Label(g, item.Timestamp.ToString("HH:mm"), body, 13, new RectangleF(canDelete ? 212 : 260, 6, 50, 20));
                Label(g, item.Title, Brushes.White, 15, new RectangleF(16, 26, textWidth, 22), true);
                Label(g, item.Message, body, 13, new RectangleF(16, 49, textWidth, 23));
            }
            return bitmap;
        }

        private static void Label(Graphics g, string text, Brush brush, int size, RectangleF bounds,
            bool bold = false)
        {
            using (var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                g.DrawString(text, font, brush, bounds, format);
        }
    }
}
