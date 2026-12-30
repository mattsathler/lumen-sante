using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using GTA.UI;
using LemonUI.Elements;
using LemonUI.Extensions;
using LemonUI.Menus;

namespace LumenSante.Interface
{
    internal enum MenuTone { Normal, Positive, Destructive }

    internal sealed class MenuIcons
    {
        private readonly Dictionary<string, CustomSprite> sprites = new Dictionary<string, CustomSprite>();
        private readonly string cache;
        private readonly Action<string> log;

        internal MenuIcons(string directory, Action<string> log)
        {
            cache = Path.Combine(directory, "cache", "menu-icons");
            this.log = log;
        }

        internal void Apply(NativeItem item, string icon, MenuTone tone = MenuTone.Normal)
        {
            var colors = new ColorSet();
            if (tone != MenuTone.Normal)
            {
                bool positive = tone == MenuTone.Positive;
                colors.TitleNormal = positive
                    ? Color.FromArgb(119, 232, 166) : Color.FromArgb(255, 132, 127);
                colors.TitleHovered = positive
                    ? Color.FromArgb(9, 94, 57) : Color.FromArgb(159, 33, 38);
            }
            colors.BadgeLeftNormal = colors.TitleNormal;
            colors.BadgeLeftHovered = colors.TitleHovered;
            colors.BadgeLeftDisabled = colors.TitleDisabled;
            item.Colors = colors;
            if (string.IsNullOrWhiteSpace(icon))
            {
                item.LeftBadge = null;
                return;
            }
            if (!sprites.TryGetValue(icon, out var sprite))
            {
                try { sprite = Load(icon); }
                catch (Exception error)
                {
                    log("Menu icon unavailable: " + icon + ". " + error.Message);
                }
                sprites.Add(icon, sprite);
            }
            item.LeftBadge = sprite == null ? null : new MaterialBadge(sprite);
        }

        private CustomSprite Load(string icon)
        {
            // Material sources contain both black and white artwork. Keep only their alpha.
            using (var source = typeof(MenuIcons).Assembly.GetManifestResourceStream("Menu." + icon + ".png"))
            using (var image = Image.FromStream(source))
            using (var mask = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(mask))
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetColorMatrix(new ColorMatrix { Matrix40 = 1, Matrix41 = 1, Matrix42 = 1 });
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image, new Rectangle(0, 0, 64, 64), 0, 0, image.Width, image.Height,
                        GraphicsUnit.Pixel, attributes);
                }
                return new CustomSprite(HudTextureFiles.SaveGenerated(mask, cache), SizeF.Empty, PointF.Empty, Color.White);
            }
        }

        // LemonUI supplies the badge slot and its current selected/disabled tint.
        private sealed class MaterialBadge : I2Dimensional
        {
            private readonly CustomSprite sprite;
            public PointF Position { get; set; }
            public SizeF Size { get; set; }
            public Color Color { get; set; }

            internal MaterialBadge(CustomSprite sprite) => this.sprite = sprite;
            public void Recalculate() { } // Alignment is only active during the menu draw.

            public void Draw()
            {
                const float iconScale = .624f;
                float side = Math.Min(Size.Width, Size.Height) * iconScale;
                if (side <= 0 || Color.A == 0) return;
                // LemonUI 2.2 places the badge at (+2, -3) in a 37.4 unit row.
                // Match the normal text inset and center on the row, not the badge slot.
                const float textInset = 6f, rowHeight = 37.4f;
                var origin = LemonUI.Tools.SafeZone.GetSafePosition(Position.X - 2f + textInset,
                    Position.Y + 3f + (rowHeight - side) / 2f).ToRelative();
                var size = new SizeF(side, side).ToRelative();
                sprite.Position = new PointF(origin.X * 1280, origin.Y * 720);
                sprite.Size = new SizeF(size.Width * 1280, size.Height * 720);
                sprite.Color = Color;
                sprite.Draw();
            }
        }
    }
}
