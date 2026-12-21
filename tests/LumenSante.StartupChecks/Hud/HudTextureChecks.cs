using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using LumenSante.Interface;

internal static partial class Program
{
    private static void HudTextures()
    {
        string directory = Path.Combine(root, "hud-textures");
        Directory.CreateDirectory(directory);
        string source = Path.Combine(directory, "add.png"), cache = Path.Combine(directory, "cache");
        // Exact grayscale/1-bit Material add PNG that caused ScriptHookV's fatal texture error.
        byte[] original = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAMAAAADAAQAAAAB6p1GqAAAAAnRSTlMAAHaTzTgAAAAtSURBVHgB7dKxDQAgAMMw/n+6zFxApTqr15ypJCXtAAAAefoNwKIAgFZYStIFumOecAmbCqEAAAAASUVORK5CYII=");
        File.WriteAllBytes(source, original);
        string prepared = HudTextureFiles.Prepare(source, cache);
        Assert(!HudTextureFiles.IsRgba(original) && HudTextureFiles.IsRgba(File.ReadAllBytes(prepared)), "crashing grayscale add icon is converted to RGBA8 before DirectX");
        using (var image = new Bitmap(prepared))
            Assert(image.Width == 256 && image.Height == 256 && image.GetPixel(128, 128).A == 255 && image.GetPixel(0, 0).A == 0,
                "texture conversion fills a power-of-two canvas and preserves transparent background");
        Assert(HudTextureFiles.Prepare(source, cache) == prepared, "same texture content has stable cache path across reloads");
        File.WriteAllBytes(prepared, new byte[] { 1, 2, 3 });
        Assert(HudTextureFiles.IsRgba(File.ReadAllBytes(HudTextureFiles.Prepare(source, cache))), "partial texture cache is rebuilt before native texture creation");
        using (var image = new Bitmap(3, 5, PixelFormat.Format32bppArgb))
        {
            using (var graphics = Graphics.FromImage(image)) graphics.Clear(Color.White);
            image.Save(source, ImageFormat.Png);
        }
        using (var image = new Bitmap(HudTextureFiles.Prepare(source, cache)))
            Assert(image.Width == 4 && image.Height == 8 && image.GetPixel(0, 0).A == 255 && image.GetPixel(3, 7).A == 255,
                "non-square texture occupies full power-of-two UV area without empty right or bottom strips");
        using (var image = new Bitmap(2, 2, PixelFormat.Format32bppArgb))
        {
            image.SetPixel(0, 0, Color.FromArgb(120, 237, 28, 36));
            image.Save(source, ImageFormat.Png);
        }
        string changed = HudTextureFiles.Prepare(source, cache);
        using (var image = new Bitmap(changed))
            Assert(changed != prepared && image.GetPixel(0, 0).A == 120, "changed asset has a new cache path and preserves alpha");
        File.WriteAllText(source, "not a PNG");
        bool rejected = false;
        try { HudTextureFiles.Prepare(source, cache); }
        catch (ArgumentException) { rejected = true; }
        catch (OutOfMemoryException) { rejected = true; }
        Assert(rejected, "corrupt image is rejected in managed code before CustomSprite");
    }
}
