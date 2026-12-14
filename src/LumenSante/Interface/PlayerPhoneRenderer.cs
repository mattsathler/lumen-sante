using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;

namespace LumenSante.Interface
{
    internal enum PhonePage { Home, Profile, Clock, Help }

    internal struct PhoneFrameLayout
    {
        internal readonly float Left;
        internal readonly float Top;
        internal readonly float Width;
        internal readonly float Height;
        internal readonly float UnitX;
        internal readonly float UnitY;

        internal PhoneFrameLayout(float deviceScale)
        {
            const float logicalWidth = 360f;
            const float logicalHeight = 700f;
            const float baseHeight = .44f;
            Height = baseHeight * deviceScale;
            Width = Height * (logicalWidth / logicalHeight) / (16f / 9f);
            UnitY = Height / logicalHeight;
            UnitX = Width / logicalWidth;
            Left = .97f - Width;
            Top = .96f - Height;
        }

        internal float LocalX(float screenX) => (screenX - Left) / UnitX;
        internal float LocalY(float screenY) => (screenY - Top) / UnitY;

        internal bool IsCloseHovered(float screenX, float screenY)
        {
            float centerX = Left + Width / 2f;
            float centerY = Top + Height - 12f * UnitY;
            return Inside(screenX, screenY, centerX - 52f * UnitX, centerY - 12f * UnitY,
                104f * UnitX, 24f * UnitY);
        }

        internal bool ContainsLocal(float screenX, float screenY, float x, float y, float width, float height)
        {
            float localX = LocalX(screenX);
            float localY = LocalY(screenY);
            return localX >= x && localX <= x + width && localY >= y && localY <= y + height;
        }

        private static bool Inside(float x, float y, float left, float top, float width, float height) =>
            x >= left && x <= left + width && y >= top && y <= top + height;
    }

    /// <summary>Draws the phone's C# UI in the GTA HUD coordinate space.</summary>
    internal sealed class PlayerPhoneRenderer
    {
        private readonly string assetDirectory;
        private readonly string textureCache;
        private readonly Action<string> log;
        private CustomSprite homeWallpaper;
        private CustomSprite appWallpaper;
        private CustomSprite homeArtwork;
        private CustomSprite dockArtwork;
        private CustomSprite statusArtwork;
        private CustomSprite statusTextArtwork;
        private CustomSprite homeClockArtwork;
        private CustomSprite homeIndicatorArtwork;
        private CustomSprite profileTextArtwork;
        private CustomSprite clockTextArtwork;
        private CustomSprite helpTextArtwork;
        private CustomSprite backArrow;
        private CustomSprite pointer;
        private bool homeWallpaperAttempted;
        private bool appWallpaperAttempted;
        private bool homeArtworkAttempted;
        private bool dockArtworkAttempted;
        private bool statusArtworkAttempted;
        private bool backArrowAttempted;
        private bool pointerAttempted;
        private string statusTextStamp;
        private string homeClockTextStamp;
        private bool homeIndicatorAttempted;
        private string profileTextStamp;
        private string clockTextStamp;
        private string helpTextStamp;
        private float opacity = 1f;

        internal PlayerPhoneRenderer(string assetDirectory, string textureCache, Action<string> log)
        {
            this.assetDirectory = assetDirectory;
            this.textureCache = textureCache;
            this.log = log;
        }

        internal PhoneFrameLayout? Draw(PhonePage page, PhonePage previousPage, string doctorName,
            float deviceScale, float deviceOpacity, float pageProgress, bool pageAnimating,
            float mouseX, float mouseY)
        {
            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || Function.Call<bool>(Hash.IS_HUD_HIDDEN))
                return null;

            var layout = new PhoneFrameLayout(deviceScale);
            opacity = deviceOpacity;
            DateTime now = DateTime.Now;

            DrawRect(layout.Left + layout.Width / 2f, layout.Top + layout.Height / 2f,
                layout.Width, layout.Height, 14, 17, 39, 248);
            DrawRect(layout.Left + layout.Width / 2f, layout.Top + layout.Height * .64f,
                layout.Width, layout.Height * .36f, 42, 31, 80, 120);
            DrawRect(layout.Left + layout.Width / 2f, layout.Top + layout.Height * .79f,
                layout.Width, layout.Height * .21f, 18, 29, 61, 130);

            if (page == PhonePage.Home)
                DrawArtwork(ref homeWallpaper, ref homeWallpaperAttempted, "wallpaper-home-overlay.png",
                    layout, "Phone home wallpaper overlay unavailable; using native background: ");
            else
                DrawArtwork(ref appWallpaper, ref appWallpaperAttempted, "wallpaper-app-overlay.png",
                    layout, "Phone app wallpaper overlay unavailable; using native background: ");

            float homeAlpha = page == PhonePage.Home ? pageProgress :
                (previousPage == PhonePage.Home ? 1f - pageProgress : 0f);
            if (page == PhonePage.Home || (pageAnimating && previousPage == PhonePage.Home))
            {
                DrawArtwork(ref homeArtwork, ref homeArtworkAttempted, "home-apps.png", layout,
                    "Phone home artwork unavailable: ", homeAlpha);
                if (homeArtwork == null)
                    DrawFallbackHome(layout, homeAlpha);
            }

            DrawArtwork(ref statusArtwork, ref statusArtworkAttempted, "status-icons.png", layout,
                "Phone Material status icons unavailable: ");

            if (page != PhonePage.Home)
                DrawPageContent(page, doctorName, now, layout, pageProgress,
                    (1f - pageProgress) * 13f * layout.UnitY);
            if (pageAnimating && previousPage != PhonePage.Home)
                DrawPageContent(previousPage, doctorName, now, layout, 1f - pageProgress,
                    -(pageProgress * 8f * layout.UnitY));

            float dockOpacity = page == PhonePage.Home ? pageProgress :
                (pageAnimating && previousPage == PhonePage.Home ? 1f - pageProgress : 0f);
            if (dockOpacity > 0f)
            {
                DrawArtwork(ref dockArtwork, ref dockArtworkAttempted, "dock.png", layout,
                    "Phone dock artwork unavailable: ", dockOpacity);
                if (dockArtwork == null)
                    DrawFallbackDock(layout, dockOpacity);
            }

            DrawStatusTime(now, layout);
            if (page == PhonePage.Home || (pageAnimating && previousPage == PhonePage.Home))
                DrawHomeClock(now, layout, homeAlpha);

            float closeX = layout.Left + layout.Width / 2f;
            float closeY = layout.Top + layout.Height - 12f * layout.UnitY;
            DrawHomeIndicator(layout, closeY, mouseX, mouseY);

            DrawPointer(mouseX, mouseY, layout);
            opacity = 1f;
            return layout;
        }

        private void DrawPageContent(PhonePage page, string doctorName, DateTime now,
            PhoneFrameLayout layout, float pageOpacity, float offset)
        {
            if (page == PhonePage.Home) return;
            float alpha = Math.Max(0f, Math.Min(1f, pageOpacity));
            DrawMaterialBackArrow(layout.Left + 15f * layout.UnitX, layout.Top + 45f * layout.UnitY,
                layout.UnitX, layout.UnitY, alpha);
            DrawPageText(page, doctorName, now, layout, offset, alpha);
        }

        private void DrawPageText(PhonePage page, string doctorName, DateTime now,
            PhoneFrameLayout layout, float offset, float layerOpacity)
        {
            CustomSprite sprite;
            if (page == PhonePage.Profile)
            {
                string stamp = doctorName ?? string.Empty;
                UpdatePageText(ref profileTextArtwork, ref profileTextStamp, "phone-profile-text.png",
                    stamp, page, doctorName, now);
                sprite = profileTextArtwork;
            }
            else if (page == PhonePage.Clock)
            {
                string stamp = now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
                UpdatePageText(ref clockTextArtwork, ref clockTextStamp, "phone-clock-page-text.png",
                    stamp, page, doctorName, now);
                sprite = clockTextArtwork;
            }
            else
            {
                UpdatePageText(ref helpTextArtwork, ref helpTextStamp, "phone-help-text.png",
                    "help", page, doctorName, now);
                sprite = helpTextArtwork;
            }

            DrawLiveText(sprite, layout.Left, layout.Top + offset, layout.Width,
                300f * layout.UnitY, layerOpacity);
        }

        private void DrawFallbackHome(PhoneFrameLayout layout, float layerOpacity)
        {
            DrawFallbackApp(layout, 75f, "P", "Perfil", 67, 137, 239, layerOpacity);
            DrawFallbackApp(layout, 180f, "◷", "Horário", 242, 156, 83, layerOpacity);
            DrawFallbackApp(layout, 285f, "?", "Ajuda", 31, 193, 157, layerOpacity);
        }

        private void DrawFallbackApp(PhoneFrameLayout layout, float x, string glyph, string label,
            byte r, byte g, byte b, float layerOpacity)
        {
            float centerX = layout.Left + x * layout.UnitX;
            float centerY = layout.Top + 193f * layout.UnitY;
            float size = 54f * layout.UnitX;
            DrawRect(centerX, centerY, size, size, r, g, b, ScaleAlpha(255, layerOpacity));
            Text(glyph, centerX - 7f * layout.UnitX, centerY - 10f * layout.UnitY,
                .22f, 255, 255, 255, ScaleAlpha(255, layerOpacity));
            Text(label, centerX - 38f * layout.UnitX, centerY + 38f * layout.UnitY,
                .13f, 249, 250, 255, ScaleAlpha(255, layerOpacity));
        }

        private void DrawFallbackDock(PhoneFrameLayout layout, float layerOpacity)
        {
            DrawRect(layout.Left + 180f * layout.UnitX, layout.Top + 643f * layout.UnitY,
                326f * layout.UnitX, 68f * layout.UnitY, 80, 82, 124, ScaleAlpha(190, layerOpacity));
            string[] labels = { "Início", "Perfil", "Horário", "Ajuda" };
            for (int i = 0; i < labels.Length; i++)
                Text(labels[i], layout.Left + (42f + i * 80f) * layout.UnitX,
                    layout.Top + 655f * layout.UnitY, .10f, 250, 250, 255, ScaleAlpha(255, layerOpacity));
        }

        private void DrawArtwork(ref CustomSprite sprite, ref bool attempted, string fileName,
            PhoneFrameLayout layout, string errorPrefix, float layerOpacity = 1f)
        {
            if (!attempted)
            {
                attempted = true;
                try
                {
                    string source = Path.Combine(assetDirectory, "phone", fileName);
                    if (!File.Exists(source)) throw new FileNotFoundException("Phone artwork is missing.", source);
                    sprite = new CustomSprite(HudTextureFiles.Prepare(source, textureCache),
                        SizeF.Empty, PointF.Empty, Color.White);
                }
                catch (Exception error) when (error is IOException || error is ArgumentException ||
                    error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                    error is OutOfMemoryException)
                { log?.Invoke(errorPrefix + error.Message); }
            }
            if (sprite == null) return;
            sprite.Position = new PointF(layout.Left * 1280f, layout.Top * 720f);
            sprite.Size = new SizeF(layout.Width * 1280f, layout.Height * 720f);
            sprite.Color = Color.FromArgb(ScaleAlpha(255, opacity * layerOpacity), 255, 255, 255);
            sprite.Draw();
        }

        private void DrawMaterialBackArrow(float x, float y, float unitX, float unitY, float layerOpacity)
        {
            if (!backArrowAttempted)
            {
                backArrowAttempted = true;
                try
                {
                    string source = Path.Combine(assetDirectory, "material-icons", "arrow_back.png");
                    if (!File.Exists(source)) throw new FileNotFoundException("Material back icon is missing.", source);
                    backArrow = new CustomSprite(HudTextureFiles.Prepare(source, textureCache),
                        SizeF.Empty, PointF.Empty, Color.White);
                }
                catch (Exception error) when (error is IOException || error is ArgumentException ||
                    error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                    error is OutOfMemoryException)
                { log?.Invoke("Phone Material back icon unavailable: " + error.Message); }
            }
            if (backArrow == null) return;
            backArrow.Position = new PointF(x * 1280f, y * 720f);
            backArrow.Size = new SizeF(18f * unitX * 1280f, 18f * unitY * 720f);
            backArrow.Color = Color.FromArgb(ScaleAlpha(255, opacity * layerOpacity), 255, 255, 255);
            backArrow.Draw();
        }

        private void DrawStatusTime(DateTime now, PhoneFrameLayout layout)
        {
            string stamp = now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
            UpdateLiveText(ref statusTextArtwork, ref statusTextStamp, "phone-status-text.png", stamp,
                now, false, "Phone status time texture unavailable: ");
            DrawLiveText(statusTextArtwork, layout.Left + 14f * layout.UnitX, layout.Top + 7f * layout.UnitY,
                70f * layout.UnitX, 20f * layout.UnitY, 1f);
        }

        private void DrawHomeIndicator(PhoneFrameLayout layout, float centerY, float mouseX, float mouseY)
        {
            if (!homeIndicatorAttempted)
            {
                homeIndicatorAttempted = true;
                LoadTextSprite(ref homeIndicatorArtwork, "phone-home-indicator.png", RenderHomeIndicator(),
                    "Phone home indicator texture unavailable: ");
            }
            if (homeIndicatorArtwork == null) return;

            bool hovered = layout.IsCloseHovered(mouseX, mouseY);
            byte intensity = hovered ? (byte)250 : (byte)235;
            byte alpha = ScaleAlpha(hovered ? (byte)255 : (byte)245, opacity);
            homeIndicatorArtwork.Position = new PointF((layout.Left + 130f * layout.UnitX) * 1280f,
                (centerY - 5f * layout.UnitY) * 720f);
            homeIndicatorArtwork.Size = new SizeF(100f * layout.UnitX * 1280f, 10f * layout.UnitY * 720f);
            homeIndicatorArtwork.Color = Color.FromArgb(alpha, intensity, intensity, 246);
            homeIndicatorArtwork.Draw();
        }

        private void DrawHomeClock(DateTime now, PhoneFrameLayout layout, float layerOpacity)
        {
            string stamp = now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + "|" +
                now.ToString("dddd, d 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR"));
            UpdateLiveText(ref homeClockArtwork, ref homeClockTextStamp, "phone-home-clock.png", stamp,
                now, true, "Phone home clock texture unavailable: ");
            DrawLiveText(homeClockArtwork, layout.Left, layout.Top, layout.Width,
                layout.Height * (180f / 700f), layerOpacity);
        }

        private void UpdateLiveText(ref CustomSprite sprite, ref string renderedStamp, string fileName,
            string stamp, DateTime now, bool homeClock, string errorPrefix)
        {
            if (renderedStamp == stamp) return;
            renderedStamp = stamp;
            LoadTextSprite(ref sprite, fileName,
                homeClock ? RenderHomeClock(now) : RenderStatusTime(now), errorPrefix);
        }

        private void UpdatePageText(ref CustomSprite sprite, ref string renderedStamp, string fileName,
            string stamp, PhonePage page, string doctorName, DateTime now)
        {
            if (renderedStamp == stamp) return;
            renderedStamp = stamp;
            LoadTextSprite(ref sprite, fileName, RenderPageText(page, doctorName, now),
                "Phone page text texture unavailable: ");
        }

        private void LoadTextSprite(ref CustomSprite sprite, string fileName, Bitmap bitmap, string errorPrefix)
        {
            string sourcePath = Path.Combine(textureCache, fileName + ".source.png");
            string texturePath = Path.Combine(textureCache, fileName);
            string preparedPath = null;
            try
            {
                using (bitmap)
                {
                    Directory.CreateDirectory(textureCache);
                    bitmap.Save(sourcePath, ImageFormat.Png);
                    preparedPath = HudTextureFiles.Prepare(sourcePath, Path.Combine(textureCache, "phone-live-text"));
                    File.Copy(preparedPath, texturePath, true);
                    if (sprite == null)
                        sprite = new CustomSprite(texturePath, SizeF.Empty, PointF.Empty, Color.White);
                    else
                        sprite.LoadTexture(texturePath);
                }
            }
            catch (Exception error)
            {
                log?.Invoke(errorPrefix + error.Message);
            }
            finally
            {
                if (preparedPath != null)
                {
                    try { File.Delete(preparedPath); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static Bitmap RenderPageText(PhonePage page, string doctorName, DateTime now)
        {
            var bitmap = new Bitmap(512, 512, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var eyebrowFont = new System.Drawing.Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var bodyFont = new System.Drawing.Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var backFont = new System.Drawing.Font("Segoe UI", 16f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var titleFont = new System.Drawing.Font("Segoe UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var clockFont = new System.Drawing.Font("Segoe UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var dateFont = new System.Drawing.Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                graphics.Clear(Color.Transparent);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.ScaleTransform(512f / 360f, 512f / 300f);
                DrawPageLabel(graphics, "Início", backFont, Color.FromArgb(215, 230, 255), 40f, 49f);

                if (page == PhonePage.Profile)
                {
                    DrawPageLabel(graphics, "CONTA PESSOAL", eyebrowFont, Color.FromArgb(190, 197, 216), 16f, 138f);
                    DrawPageLabel(graphics, "Meu perfil", titleFont, Color.FromArgb(249, 250, 252), 16f, 178f);
                    DrawPageLabel(graphics, "MÉDICO ATIVO", eyebrowFont, Color.FromArgb(190, 197, 216), 16f, 220f);
                    DrawPageLabel(graphics, doctorName ?? string.Empty, backFont,
                        Color.FromArgb(249, 250, 252), 16f, 248f);
                }
                else if (page == PhonePage.Clock)
                {
                    DrawPageLabel(graphics, "HORÁRIO", eyebrowFont, Color.FromArgb(190, 197, 216), 16f, 138f);
                    DrawPageLabel(graphics, now.ToString("HH:mm", CultureInfo.InvariantCulture),
                        clockFont, Color.FromArgb(249, 250, 252), 16f, 185f);
                    DrawPageLabel(graphics, now.ToString("dddd, d 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR")),
                        dateFont, Color.FromArgb(190, 197, 216), 16f, 232f);
                }
                else
                {
                    DrawPageLabel(graphics, "AJUDA", eyebrowFont, Color.FromArgb(190, 197, 216), 16f, 138f);
                    DrawPageLabel(graphics, "Telefone: abrir ou fechar", bodyFont,
                        Color.FromArgb(249, 250, 252), 16f, 183f);
                    DrawPageLabel(graphics, "Esc: voltar ou fechar", bodyFont,
                        Color.FromArgb(249, 250, 252), 16f, 218f);
                    DrawPageLabel(graphics, "Clique: selecionar", bodyFont,
                        Color.FromArgb(249, 250, 252), 16f, 253f);
                }
            }
            return bitmap;
        }

        private static void DrawPageLabel(Graphics graphics, string value, System.Drawing.Font font,
            Color color, float x, float y)
        {
            using (var shadow = new SolidBrush(Color.FromArgb(105, 12, 13, 31)))
            using (var foreground = new SolidBrush(color))
            {
                graphics.DrawString(value, font, shadow, x + 1f, y + 1f);
                graphics.DrawString(value, font, foreground, x, y);
            }
        }

        private static Bitmap RenderStatusTime(DateTime now)
        {
            var bitmap = new Bitmap(128, 32, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var font = new System.Drawing.Font("Segoe UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var shadow = new SolidBrush(Color.FromArgb(150, 8, 10, 24)))
            using (var foreground = new SolidBrush(Color.White))
            {
                graphics.Clear(Color.Transparent);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                string value = now.ToString("HH:mm", CultureInfo.InvariantCulture);
                graphics.DrawString(value, font, shadow, 1f, 2f);
                graphics.DrawString(value, font, foreground, 1f, 1f);
            }
            return bitmap;
        }

        private static Bitmap RenderHomeIndicator()
        {
            var bitmap = new Bitmap(512, 64, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var shadow = new SolidBrush(Color.FromArgb(105, 8, 9, 30)))
            using (var foreground = new SolidBrush(Color.White))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.FillEllipse(shadow, 3f, 18f, 506f, 32f);
                graphics.FillEllipse(foreground, 4f, 16f, 504f, 32f);
            }
            return bitmap;
        }

        private static Bitmap RenderHomeClock(DateTime now)
        {
            var bitmap = new Bitmap(512, 256, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var clockFont = new System.Drawing.Font("Segoe UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var dateFont = new System.Drawing.Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var labelFont = new System.Drawing.Font("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var shadow = new SolidBrush(Color.FromArgb(105, 12, 13, 31)))
            using (var clockBrush = new SolidBrush(Color.White))
            using (var dateBrush = new SolidBrush(Color.FromArgb(238, 238, 247)))
            using (var labelBrush = new SolidBrush(Color.FromArgb(220, 211, 212, 236)))
            {
                graphics.Clear(Color.Transparent);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.ScaleTransform(512f / 360f, 256f / 180f);
                string time = now.ToString("HH:mm", CultureInfo.InvariantCulture);
                string date = now.ToString("dddd, d 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR"));
                graphics.DrawString(time, clockFont, shadow, 18f, 57f);
                graphics.DrawString(time, clockFont, clockBrush, 17f, 56f);
                graphics.DrawString(date, dateFont, shadow, 19f, 101f);
                graphics.DrawString(date, dateFont, dateBrush, 18f, 100f);
                graphics.DrawString("SEUS APPS", labelFont, shadow, 19f, 126f);
                graphics.DrawString("SEUS APPS", labelFont, labelBrush, 18f, 125f);
            }
            return bitmap;
        }

        private void DrawLiveText(CustomSprite sprite, float x, float y, float width, float height, float layerOpacity)
        {
            if (sprite == null) return;
            sprite.Position = new PointF(x * 1280f, y * 720f);
            sprite.Size = new SizeF(width * 1280f, height * 720f);
            sprite.Color = Color.FromArgb(ScaleAlpha(255, opacity * layerOpacity), 255, 255, 255);
            sprite.Draw();
        }

        private void DrawPointer(float mouseX, float mouseY, PhoneFrameLayout layout)
        {
            if (!pointerAttempted)
            {
                pointerAttempted = true;
                try
                {
                    string source = Path.Combine(assetDirectory, "phone", "cursor.png");
                    pointer = new CustomSprite(HudTextureFiles.Prepare(source, textureCache),
                        SizeF.Empty, PointF.Empty, Color.White);
                }
                catch (Exception error) when (error is IOException || error is ArgumentException ||
                    error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                    error is OutOfMemoryException)
                { log?.Invoke("Phone cursor texture unavailable: " + error.Message); }
            }
            if (pointer == null) return;
            pointer.Position = new PointF(mouseX * 1280f, mouseY * 720f);
            pointer.Size = new SizeF(23f * layout.UnitX * 1280f, 34f * layout.UnitY * 720f);
            pointer.Draw();
        }

        private void DrawRect(float x, float y, float width, float height, byte r, byte g, byte b, byte alpha) =>
            Function.Call(Hash.DRAW_RECT, x, y, width, height, r, g, b, ScaleAlpha(alpha, opacity), false);

        private void Text(string value, float x, float y, float scale, byte r, byte g, byte b, byte alpha)
        {
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
            Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, ScaleAlpha(alpha, opacity));
            Function.Call(Hash.SET_TEXT_OUTLINE);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value ?? string.Empty);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
        }

        private static byte ScaleAlpha(byte alpha, float value) =>
            (byte)Math.Max(0, Math.Min(255, (int)Math.Round(alpha * Math.Max(0f, Math.Min(1f, value)))));
    }
}
