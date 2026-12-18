using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using LumenSante.Apps;

namespace LumenSante.Interface
{
    internal static class NotificationArtwork
    {
        internal const int Width = 324, Preview = 156, Expanded = 258, Compact = 82;
        internal static int Top(int index) => index == 0 ? 43 : 43 + Expanded + 12 + (Compact + 11) * (index - 1);
        internal static int Height(int index) => index == 0 ? Expanded : Compact;

        internal const int Inset = (360 - Width) / 2;
        internal const int Banner = 84;
        internal static RectangleF DeleteBounds(int height) =>
            new RectangleF(272, height == Compact ? 21 : 8, 40, 40);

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

        internal static Bitmap Render(PhoneNotification item, int height)
        {
            var bitmap = new Bitmap(512, height == Expanded ? 512 : height == Preview ? 256 : 128,
                PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            using (var shape = PhoneFrameArtwork.Rounded(new RectangleF(1, 1, Width - 2, height - 2), 16))
            using (var fill = new SolidBrush(Color.FromArgb(244, 22, 32, 48)))
            using (var edge = new Pen(Color.FromArgb(height == Compact ? 55 : 145, 120, 200, 248)))
            using (var accent = new SolidBrush(Color.FromArgb(139, 217, 255)))
            using (var body = new SolidBrush(Color.FromArgb(221, 231, 243)))
            {
                g.ScaleTransform(bitmap.Width / (float)Width, bitmap.Height / (float)height);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.FillPath(fill, shape);
                g.DrawPath(edge, shape);
                bool compact = height == Compact || height == Banner;
                bool canDelete = height == Compact || height == Expanded;
                if (canDelete)
                {
                    var button = DeleteBounds(height);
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
                int textWidth = height == Compact ? 246 : 292;
                Label(g, item.SenderName, accent, 13, new RectangleF(16, compact ? 6 : 12, canDelete ? 190 : 234, 20), true);
                Label(g, item.Timestamp.ToString("HH:mm"), body, 13, new RectangleF(canDelete ? 212 : 260, compact ? 6 : 12, 50, 20));
                int titleTop = compact ? 26 : canDelete ? 51 : 36;
                int messageTop = compact ? 49 : titleTop + 26;
                using (var title = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel))
                    if (!compact && g.MeasureString(item.Title, title).Width > 292) messageTop = titleTop + 50;
                Label(g, item.Title, Brushes.White, compact ? 15 : 18,
                    new RectangleF(16, titleTop, textWidth, messageTop - titleTop - 1), true, !compact, height == Expanded);
                Label(g, item.Message, body, compact ? 13 : 15,
                    new RectangleF(16, messageTop, textWidth, height - messageTop - 10), false, !compact, height == Expanded);
            }
            return bitmap;
        }

        private static void Label(Graphics g, string text, Brush brush, int size, RectangleF bounds,
            bool bold = false, bool wrap = false, bool fit = false)
        {
            using (var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = wrap ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap })
            {
                for (; size >= 8; size--)
                using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    if (fit && size > 8 && g.MeasureString(text, font, (int)bounds.Width, format).Height > bounds.Height)
                        continue;
                    g.DrawString(text, font, brush, bounds, format);
                    break;
                }
            }
        }
    }
}
