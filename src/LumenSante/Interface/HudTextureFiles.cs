using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;

namespace LumenSante.Interface
{
    // ScriptHookV can terminate the process on unsupported PNGs; a managed catch around
    // CustomSprite cannot recover from that. Decode and rasterize before crossing that boundary.
    internal static class HudTextureFiles
    {
        internal static string Prepare(string source, string cacheDirectory, bool trimTransparent = false)
        {
            byte[] bytes = File.ReadAllBytes(source);
            string key;
            using (var hash = SHA256.Create()) key = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "");
            Directory.CreateDirectory(cacheDirectory);
            string target = Path.Combine(cacheDirectory, (trimTransparent ? "logo-crop-v3-" : "rgba-pot-v2-") + key + ".png");
            using (var input = new MemoryStream(bytes, false))
            using (var image = Image.FromStream(input, false, true))
            {
                if (image.Width > 4096 || image.Height > 4096) throw new ArgumentException("HUD texture exceeds 4096 pixels.");
                // Use full power-of-two textures, avoiding partial UV coverage in the external loader.
                // The sprite is still drawn at the original design aspect ratio.
                Rectangle bounds = new Rectangle(0, 0, image.Width, image.Height);
                if (trimTransparent) using (var pixels = new Bitmap(image)) bounds = VisibleBounds(pixels);
                using (var rgba = new Bitmap(PowerOfTwo(bounds.Width), PowerOfTwo(bounds.Height), PixelFormat.Format32bppArgb))
                {
                    using (var graphics = Graphics.FromImage(rgba))
                    {
                        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        using (var attributes = new ImageAttributes())
                        {
                            attributes.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                            graphics.DrawImage(image, new Rectangle(0, 0, rgba.Width, rgba.Height), bounds.X, bounds.Y,
                                bounds.Width, bounds.Height, GraphicsUnit.Pixel, attributes);
                        }
                    }
                    using (var encoded = new MemoryStream())
                    {
                        rgba.Save(encoded, ImageFormat.Png);
                        byte[] result = encoded.ToArray();
                        if (!IsRgba(result)) throw new InvalidDataException("HUD encoder did not produce an 8-bit RGBA PNG.");
                        File.WriteAllBytes(target, result);
                    }
                }
            }
            return target;
        }

        // Generated phone artwork is already rasterized in a power-of-two RGBA surface.
        internal static string SaveGenerated(Bitmap bitmap, string directory)
        {
            if (bitmap.PixelFormat != PixelFormat.Format32bppArgb ||
                bitmap.Width > 4096 || bitmap.Height > 4096 ||
                bitmap.Width != PowerOfTwo(bitmap.Width) || bitmap.Height != PowerOfTwo(bitmap.Height))
                throw new ArgumentException("Invalid generated HUD texture.");
            using (var encoded = new MemoryStream())
            using (var sha = SHA256.Create())
            {
                bitmap.Save(encoded, ImageFormat.Png);
                byte[] png = encoded.ToArray();
                if (!IsRgba(png)) throw new InvalidDataException("Expected an RGBA8 HUD texture.");
                string key = BitConverter.ToString(sha.ComputeHash(png)).Replace("-", "");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, "generated-" + key + ".png");
                File.WriteAllBytes(path, png);
                return path;
            }
        }

        private static Rectangle VisibleBounds(Bitmap image)
        {
            int left = image.Width, top = image.Height, right = -1, bottom = -1;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (image.GetPixel(x, y).A > 8)
                    {
                        left = Math.Min(left, x); right = Math.Max(right, x);
                        top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    }
            return right < left ? new Rectangle(0, 0, image.Width, image.Height) : Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
        }

        private static int PowerOfTwo(int size)
        {
            int result = 1;
            while (result < size) result *= 2;
            return result;
        }

        internal static bool IsRgba(byte[] png) => png.Length >= 33 &&
            png[0] == 137 && png[1] == 80 && png[2] == 78 && png[3] == 71 &&
            png[4] == 13 && png[5] == 10 && png[6] == 26 && png[7] == 10 &&
            png[12] == 73 && png[13] == 72 && png[14] == 68 && png[15] == 82 &&
            png[24] == 8 && png[25] == 6 && png[26] == 0 && png[27] == 0 && png[28] == 0;
    }
}
