param([string]$Output = 'artifacts/character-hud-preview.png', [ValidateSet('Appearance','Heritage','Profile','Accessories')][string]$View = 'Appearance')
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
$layout = Get-Content (Join-Path $workspace 'src/LumenSante/Interface/CharacterSelection/CharacterMenuLayout.cs') -Raw -Encoding utf8
$badge = (Get-Content (Join-Path $workspace 'src/LumenSante/Interface/Shared/HudBadgeFiles.cs') -Raw -Encoding utf8) -replace '(?m)^using .+;\r?\n', ''
$subjects = (Get-Content (Join-Path $workspace 'src/LumenSante/Interface/CharacterSelection/CharacterMenuIcons.cs') -Raw -Encoding utf8) -replace '(?m)^using .+;\r?\n', ''
$controls = (Get-Content (Join-Path $workspace 'src/LumenSante/Interface/Shared/HudControlFiles.cs') -Raw -Encoding utf8) -replace '(?m)^using .+;\r?\n', ''
$layout = "using System.Drawing;`nusing System.Drawing.Drawing2D;`nusing System.Drawing.Imaging;`nusing System.IO;`nusing System.Security.Cryptography;`nusing System.Text;`n" + $layout + $badge + $subjects + $controls
$preview = @'
namespace LumenSante.Interface
{
    internal sealed class PreviewCanvas : CharacterMenuCanvas, System.IDisposable
    {
        private readonly System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(1140, 1120);
        private readonly System.Drawing.Graphics graphics;
        private readonly string assets;
        internal PreviewCanvas(string assets)
        {
            this.assets = assets;
            graphics = System.Drawing.Graphics.FromImage(bitmap);
            graphics.Clear(System.Drawing.Color.FromArgb(55, 54, 58));
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            graphics.TranslateTransform(20, 15);
        }
        private static System.Drawing.Color Color(uint color) { return System.Drawing.Color.FromArgb(unchecked((int)color)); }
        internal override void Box(float x, float y, float width, float height, float radius, uint top, uint bottom, uint border = 0)
        {
            if (width <= 0 || height <= 0) return;
            if (width >= 400) radius = 0;
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                radius = System.Math.Min(radius, System.Math.Min(width, height) / 2);
                if (radius < 1) path.AddRectangle(new System.Drawing.RectangleF(x, y, width, height));
                else
                {
                    float diameter = radius * 2;
                    path.AddArc(x, y, diameter, diameter, 180, 90);
                    path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
                    path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
                    path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
                    path.CloseFigure();
                }
                using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.RectangleF(x, y, width, height), Color(top), Color(bottom), 90f)) graphics.FillPath(brush, path);
                if (border != 0) using (var pen = new System.Drawing.Pen(Color(border), 1)) graphics.DrawPath(pen, path);
            }
        }
        internal override void Text(string text, float x, float y, float size, float width, uint color = 0xFFFFFFFF)
        {
            using (var font = new System.Drawing.Font("Segoe UI", size, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel))
            using (var brush = new System.Drawing.SolidBrush(Color(color)))
            {
                float measured = graphics.MeasureString(text, font, int.MaxValue, System.Drawing.StringFormat.GenericTypographic).Width;
                using (var fit = new System.Drawing.Font("Segoe UI", size * System.Math.Min(1, width / System.Math.Max(1, measured)), System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel))
                    graphics.DrawString(text, fit, brush, x, y, System.Drawing.StringFormat.GenericTypographic);
            }
        }
        internal override void Icon(string name, float x, float y, float size)
        {
            using (var image = System.Drawing.Image.FromFile(System.IO.Path.Combine(assets, "material-icons", name + ".png"))) graphics.DrawImage(image, x, y, size, size);
        }
        internal override void Badge(string icon, float x, float y, float width, float height, uint tint, bool circle = false)
        {
            string file = HudBadgeFiles.Prepare(System.IO.Path.Combine(assets, "material-icons", icon + ".png"),
                System.IO.Path.Combine(System.IO.Path.GetDirectoryName(assets), "artifacts", "preview-badges"), tint, circle);
            using (var image = System.Drawing.Image.FromFile(file)) graphics.DrawImage(image, x, y, width, height);
        }
        internal override void Logo(float x, float y, float width, float height)
        {
            using (var image = new System.Drawing.Bitmap(System.IO.Path.Combine(assets, "logo.png")))
            {
                int left = image.Width, top = image.Height, right = 0, bottom = 0;
                for (int yy = 0; yy < image.Height; yy++) for (int xx = 0; xx < image.Width; xx++)
                    if (image.GetPixel(xx, yy).A > 8) { left = System.Math.Min(left, xx); right = System.Math.Max(right, xx); top = System.Math.Min(top, yy); bottom = System.Math.Max(bottom, yy); }
                graphics.DrawImage(image, new System.Drawing.RectangleF(x, y, width, height), new System.Drawing.RectangleF(left, top, right - left + 1, bottom - top + 1), System.Drawing.GraphicsUnit.Pixel);
            }
        }
        private string ControlCache { get { return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(assets), "artifacts", "preview-controls"); } }
        private void Control(string path, float x, float y, float width, float height)
        { using (var image = System.Drawing.Image.FromFile(path)) graphics.DrawImage(image, x, y, width, height); }
        internal override void Selector(string value, float x, float y, float width, float height)
        { Control(HudControlFiles.Selector(value, ControlCache), x, y, width, height); }
        internal override void Slider(float fraction, float x, float y, float width, float height)
        { Control(HudControlFiles.Slider(fraction, (int)width, ControlCache), x, y, width, height); }
        internal override void Key(string text, string icon, float x, float y, float width, uint top, uint bottom)
        { Control(HudControlFiles.Key(text, icon, (int)width, top, bottom, ControlCache), x, y, width, 48); }
        internal void Save(string path) { bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
        public void Dispose() { graphics.Dispose(); bitmap.Dispose(); }
    }
    public static class CharacterHudPreview
    {
        public static void Render(string assets, string output, string view)
        {
            var rows = new System.Collections.Generic.List<CharacterMenuEntry>();
            for (int i = 0; i < 44; i++) rows.Add(new CharacterMenuEntry { Label = "Opção", Value = "Nenhum" });
            string[] labels = { "Intensidade · Pintas", "Cor · Pintas", "Pelos do peito", "Intensidade · Pelos do peito", "Cor · Pelos do peito", "Marcas do corpo", "Intensidade · Marcas do corpo", "Cor · Marcas do corpo", "Marcas extras", "Intensidade · Marcas extras" };
            for (int i = 0; i < labels.Length; i++)
            {
                bool intensity = labels[i].StartsWith("Intensidade"), color = labels[i].StartsWith("Cor");
                rows[32 + i] = new CharacterMenuEntry
                {
                    Label = labels[i], Value = intensity ? "1,00" : color ? "0" : "Nenhum",
                    Icon = CharacterMenuIcons.Subject(labels[i]),
                    Slider = intensity || color, Number = intensity ? 1 : 0, Minimum = 0, Maximum = intensity ? 1 : 63,
                    Adjust = delegate(int step) { }
                };
            }
            string title = "Novo Médico";
            int selected = 40, start = 32, count = 10;
            if (view == "Heritage")
            {
                rows.Clear();
                rows.Add(new CharacterMenuEntry { Label = "Pai", Value = "6", Icon = "person" });
                rows.Add(new CharacterMenuEntry { Label = "Mãe", Value = "37", Icon = "person" });
                rows.Add(new CharacterMenuEntry { Label = "Semelhança", Slider = true, Minimum = 0, Maximum = 1, Number = .5f, Icon = "supervisor_account" });
                rows.Add(new CharacterMenuEntry { Label = "Tom de pele", Slider = true, Minimum = 0, Maximum = 1, Number = .3f, Icon = "face" });
                foreach (var row in rows) CharacterMenuIcons.SliderLabels(row);
                rows.Add(new CharacterMenuEntry { Label = "Voltar", Icon = "arrow_back" });
                title = "Editar Médico"; selected = 2; start = 0; count = rows.Count;
            }
            else if (view == "Profile")
            {
                rows.Clear();
                foreach (string action in new[] { "Jogar com este médico", "Editar personagem", "Excluir médico", "Voltar" })
                    rows.Add(new CharacterMenuEntry { Label = action, Icon = CharacterMenuIcons.Action(action), Complete = action.StartsWith("Jogar"), Destructive = action.StartsWith("Excluir"), Select = delegate { } });
                title = "Gabriela"; selected = 0; start = 0; count = rows.Count;
            }
            else if (view == "Accessories")
            {
                rows.Clear();
                foreach (string label in new[] { "Chapéu", "Textura · Chapéu", "Óculos", "Textura · Óculos", "Brincos", "Textura · Brincos", "Relógio", "Textura · Relógio", "Pulseira", "Textura · Pulseira" })
                    rows.Add(new CharacterMenuEntry { Label = label, Icon = CharacterMenuIcons.Subject(label), Value = "0" });
                title = "Editar Médico"; selected = 0; start = 0; count = rows.Count;
            }
            using (var canvas = new PreviewCanvas(assets))
            {
                CharacterMenuLayout.Draw(canvas, title, rows, selected, start, count);
                canvas.Save(output);
            }
        }
    }
}
'@
Add-Type -TypeDefinition ($layout + $preview) -ReferencedAssemblies System.Drawing -IgnoreWarnings
$target = [IO.Path]::GetFullPath((Join-Path $workspace $Output))
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
[LumenSante.Interface.CharacterHudPreview]::Render((Join-Path $workspace 'assets'), $target, $View)
Write-Output $target
