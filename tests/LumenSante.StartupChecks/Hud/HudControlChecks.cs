using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using LumenSante.Interface;

internal static partial class Program
{
    private static void HudControls()
    {
        string directory = Path.Combine(root, "controls"); Directory.CreateDirectory(directory);
        bool armed=false;
        Assert(!ImagingPanel.AcceptClick(true,false,ref armed) && ImagingPanel.AcceptClick(true,true,ref armed) &&
            !ImagingPanel.AcceptClick(true,true,ref armed) && !ImagingPanel.AcceptClick(true,false,ref armed) &&
            ImagingPanel.AcceptClick(true,true,ref armed),"Holding exam start cannot activate cancel until a new click");
        foreach(var mode in new[]{ImagingMode.Mri,ImagingMode.Xray})
        foreach(bool scanning in new[]{false,true})
        using(var panel=ImagingArtwork.Render(mode,scanning))
        {
            var button=ImagingArtwork.Button;
            var pixel=panel.GetPixel((int)((button.Left+20)*panel.Width/ImagingArtwork.Width),
                (int)((button.Top+20)*panel.Height/ImagingArtwork.Height));
            Assert(panel.GetPixel(0,0).A==0 && (scanning ? pixel.G<80 : pixel.G>160) &&
                HudTextureFiles.IsRgba(File.ReadAllBytes(HudTextureFiles.SaveGenerated(panel,directory))),
                mode+" artwork matches action region and uses RGBA8, scanning="+scanning);
        }
        using (var selector = new Bitmap(HudControlFiles.Selector("Nenhum", directory)))
            Assert(selector.GetPixel(0, 0).A == 0 && selector.GetPixel(selector.Width - 1, selector.Height - 1).A == 0,
                "selector capsule has transparent rounded corners and no lateral rectangle protrusions");
        foreach (float fraction in new[] { 0f, .5f, 1f })
        {
            string file = HudControlFiles.Slider(fraction, 470, directory);
            using (var image = new Bitmap(file))
            {
                float center = 12 + 446 * fraction;
                int cx = (int)(center * image.Width / 470f), cy = (int)(17 * image.Height / 34f);
                int cornerX = (int)((center + (fraction == 1 ? -10 : 10)) * image.Width / 470f);
                int cornerY = (int)(6f * image.Height / 34f);
                Assert(image.GetPixel(cx, cy).A > 240 && image.GetPixel(cornerX, cornerY).A < 200 && HudTextureFiles.IsRgba(File.ReadAllBytes(file)),
                    "slider knob is round, visible and RGBA8 at " + fraction);
            }
        }
        string logo = Path.Combine(directory, "padded-logo.png");
        using (var image = new Bitmap(64, 32, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(image)) g.FillRectangle(Brushes.Red, 7, 9, 10, 6);
            image.Save(logo, ImageFormat.Png);
        }
        using (var crop = new Bitmap(HudTextureFiles.Prepare(logo, directory, true)))
        using (var original = new Bitmap(logo))
            Assert(crop.Width == 16 && crop.Height == 8 && crop.GetPixel(8, 4).A == 255 && original.Width == 64 && original.Height == 32,
                "logo rendering trims empty margins without modifying source file");
        var heritage = new CharacterMenuEntry { Label = "Semelhança", Slider = true, Value = "0.50", Minimum = 0, Maximum = 1, Number = .5f };
        CharacterMenuIcons.SliderLabels(heritage);
        Assert(heritage.MinimumLabel == "Pai" && heritage.MaximumLabel == "Mãe", "heritage endpoints follow father-first and mother-second blend order");
        var opacity = new CharacterMenuEntry { Label = "Intensidade · Barba", Slider = true, Value = "0.50", Minimum = 0, Maximum = 1, Number = .5f };
        CharacterMenuIcons.SliderLabels(opacity);
        var capture = new HudLabelCapture();
        var rows = new List<CharacterMenuEntry> { heritage, opacity, new CharacterMenuEntry { Label = "Salvar personagem", Complete = true } };
        CharacterMenuLayout.Draw(capture, "Editar Médico", rows, 2, 0, 3);
        Assert(capture.Labels.Contains("Pai") && capture.Labels.Contains("Mãe") && !capture.Labels.Contains("0.50") && !capture.Labels.Contains("0.00") && !capture.Labels.Contains("1.00"),
            "slider layout has contextual endpoints and no current-value text or generic numeric bounds");
        Assert(capture.HeaderColor == 0xFF167D72, "completion action changes menu accent to teal");
        Assert(CharacterMenuIcons.Action("Editar personagem") == "edit" && CharacterMenuIcons.Subject("Óculos") != CharacterMenuIcons.Subject("Relógio") &&
            CharacterMenuIcons.Subject("Chapéu") != CharacterMenuIcons.Subject("Brincos"), "editing and accessory groups have distinct semantic icons");
    }

    private sealed class HudLabelCapture : CharacterMenuCanvas
    {
        internal readonly List<string> Labels = new List<string>();
        internal uint HeaderColor;
        internal override void Box(float x, float y, float w, float h, float r, uint top, uint bottom, uint border = 0)
        { if (x == 0 && y == 135) HeaderColor = top; }
        internal override void Text(string text, float x, float y, float size, float width, uint color = 0xFFFFFFFF) { Labels.Add(text); }
        internal override void Icon(string name, float x, float y, float size) { }
        internal override void Logo(float x, float y, float width, float height) { }
    }
}
