using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;

namespace LumenSante.Interface
{
    internal static class HudBadgeFiles
    {
        internal static string Prepare(string source, string cacheDirectory, uint tint, bool circle)
        {
            string key;
            using (var hash = SHA256.Create()) key = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(source))).Replace("-", "");
            Directory.CreateDirectory(cacheDirectory);
            string target = Path.Combine(cacheDirectory, "badge-v1-" + key + "-" + tint.ToString("X8") + (circle ? "-circle.png" : "-round.png"));
            using (var bitmap = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var path = new GraphicsPath())
            using (var icon = Image.FromFile(source))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (circle) path.AddEllipse(3, 3, 250, 250);
                else
                {
                    const int d = 112;
                    path.AddArc(3, 3, d, d, 180, 90);
                    path.AddArc(253 - d, 3, d, d, 270, 90);
                    path.AddArc(253 - d, 253 - d, d, d, 0, 90);
                    path.AddArc(3, 253 - d, d, d, 90, 90);
                    path.CloseFigure();
                }
                using (var fill = new LinearGradientBrush(new Rectangle(0, 0, 256, 256), Color.FromArgb(145, 58, 57, 65), Color.FromArgb(125, 32, 32, 40), 90f)) graphics.FillPath(fill, path);
                using (var border = new Pen(Color.FromArgb(80, 145, 142, 152), 3)) graphics.DrawPath(border, path);
                using (var attributes = new ImageAttributes())
                {
                    var matrix = new ColorMatrix { Matrix00 = 0, Matrix11 = 0, Matrix22 = 0,
                        Matrix40 = ((tint >> 16) & 255) / 255f, Matrix41 = ((tint >> 8) & 255) / 255f,
                        Matrix42 = (tint & 255) / 255f, Matrix33 = (tint >> 24) / 255f };
                    attributes.SetColorMatrix(matrix);
                    graphics.DrawImage(icon, new Rectangle(42, 42, 172, 172), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attributes);
                }
                bitmap.Save(target, ImageFormat.Png);
            }
            return target;
        }
    }
}
