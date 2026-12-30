using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using LumenSante.Apps;

namespace LumenSante.Interface
{
    internal static class PhoneModalArtwork
    {
        internal static Bitmap Render(PhoneModal modal, string appName)
        {
            var bitmap = new Bitmap(512, 1024, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            using (var screen = PhoneFrameArtwork.Screen())
            using (var shade = new SolidBrush(Color.FromArgb(150, 4, 14, 28)))
            {
                g.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.FillPath(shade, screen);
                bool estate = appName == "LS Real Estate";
                var ink = estate ? EstateArtwork.Ink : Color.FromArgb(15, 36, 57);
                var accent = modal.Destructive || appName == "Maze Bank" ? Color.FromArgb(174, 32, 49) :
                    estate ? EstateArtwork.Teal : appName == "Ride4U" ? Color.FromArgb(175, 66, 5) : Color.FromArgb(24, 73, 111);

                void Box(int x, int y, int width, int height, int radius, Color color)
                {
                    using (var path = PhoneFrameArtwork.Rounded(new RectangleF(x, y, width, height), radius))
                    using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
                }
                void Text(string text, int size, RectangleF bounds, Color color, bool bold, bool center = false)
                {
                    using (var format = new StringFormat { Trimming = StringTrimming.EllipsisWord,
                        Alignment = center ? StringAlignment.Center : StringAlignment.Near,
                        LineAlignment = center ? StringAlignment.Center : StringAlignment.Near })
                    using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(color)) g.DrawString(text, font, brush, bounds, format);
                }
                Box(22, 224, 316, 252, 20, Color.White);
                Text(appName, 14, new RectangleF(42, 242, 276, 22), accent, true);
                Text(modal.Title, 20, new RectangleF(42, 268, 276, 32), ink, true);
                Text(modal.Message, 16, new RectangleF(42, 304, 276, 100), Color.FromArgb(53, 72, 90), false);

                void Button(string text, int left, int right, Color background, Color foreground)
                {
                    Box(left, PhoneModal.ButtonTop, right - left, PhoneModal.ButtonHeight, 12, background);
                    Text(text, 16, new RectangleF(left, PhoneModal.ButtonTop, right - left, PhoneModal.ButtonHeight), foreground, true, true);
                }
                if (modal.Confirm != null)
                    Button(estate ? "Cancel" : "Cancelar", PhoneModal.Left, 180 - PhoneModal.Gap, Color.FromArgb(233, 239, 244), ink);
                Button(modal.Button, modal.Confirm == null ? PhoneModal.Left : 180 + PhoneModal.Gap,
                    PhoneModal.Right, accent, Color.White);
            }
            return bitmap;
        }
    }
}
