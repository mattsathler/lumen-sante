using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using LumenSante.Interface;

internal static partial class Program
{
    private static void HudBadgesAndIcons()
    {
        string directory = Path.Combine(root, "badges"); Directory.CreateDirectory(directory);
        string source = Path.Combine(directory, "icon.png");
        using (var bitmap = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
        {
            using (var graphics = Graphics.FromImage(bitmap)) graphics.FillRectangle(Brushes.White, 20, 20, 24, 24);
            bitmap.Save(source, ImageFormat.Png);
        }
        string white = HudBadgeFiles.Prepare(source, directory, 0xFFFFFFFF, false);
        string amber = HudBadgeFiles.Prepare(source, directory, 0xFFFFB454, false);
        using (var bitmap = new Bitmap(white))
        {
            Assert(bitmap.GetPixel(0, 0).A == 0 && bitmap.GetPixel(255, 255).A == 0,
                "rounded badge corners contain no protruding background pixels");
            int alpha = bitmap.GetPixel(30, 128).A;
            Assert(alpha > 0 && alpha < 255 && HudTextureFiles.IsRgba(File.ReadAllBytes(white)),
                "badge background is truly translucent and DirectX-compatible RGBA8");
        }
        using (var bitmap = new Bitmap(amber))
            Assert(bitmap.GetPixel(128, 128).R == 255 && bitmap.GetPixel(128, 128).G == 180 && bitmap.GetPixel(128, 128).B == 84 && white != amber,
                "destructive icon uses amber independently of badge background");
        foreach (string subject in new[] { "Cabelo", "Barba", "Camisa", "Calçado", "Calça", "Chapéu" })
        {
            string icon = CharacterMenuIcons.Subject(subject);
            Assert(CharacterMenuIcons.Subject("Cor · " + subject) == icon && CharacterMenuIcons.Subject("Textura · " + subject) == icon &&
                CharacterMenuIcons.Subject("Intensidade · " + subject) == icon,
                "subject icon is shared by item, color, texture and intensity: " + subject);
        }
        Assert(CharacterMenuIcons.Subject("Cor do cabelo") == CharacterMenuIcons.Subject("Cabelo") &&
            CharacterMenuIcons.Subject("Luzes") == CharacterMenuIcons.Subject("Cabelo"), "hair color and highlights use the hair icon");
    }
}
