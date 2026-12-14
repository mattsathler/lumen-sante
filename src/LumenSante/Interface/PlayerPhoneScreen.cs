using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;

namespace LumenSante.Interface
{
    /// <summary>Borderless phone screen with mouse navigation and animated app transitions.</summary>
    internal sealed class PlayerPhoneScreen : IDisposable
    {
        private enum Page { Home, Profile, Clock, Help }

        private const int DeviceAnimationMilliseconds = 240;
        private const int PageAnimationMilliseconds = 280;
        private bool open;
        private bool deviceClosing;
        private bool deviceAnimating;
        private bool pageAnimating;
        private Page page;
        private Page previousPage;
        private string doctorName;
        private DateTime deviceAnimationStarted;
        private DateTime pageAnimationStarted;
        private float drawOpacity = 1f;
        private readonly string assetDirectory;
        private readonly string textureCache;
        private readonly Action<string> log;
        private CustomSprite wallpaper;
        private CustomSprite homeArtwork;
        private CustomSprite dockArtwork;
        private CustomSprite statusArtwork;
        private CustomSprite backArrow;
        private CustomSprite pointer;
        private bool wallpaperAttempted;
        private bool homeArtworkAttempted;
        private bool dockArtworkAttempted;
        private bool statusArtworkAttempted;
        private bool backArrowAttempted;
        private bool pointerAttempted;

        internal PlayerPhoneScreen(string assetDirectory, string textureCache, Action<string> log)
        {
            this.assetDirectory = assetDirectory;
            this.textureCache = textureCache;
            this.log = log;
        }

        internal bool IsOpen => open;

        internal void Update(bool available, string activeDoctor)
        {
            bool phonePressed = Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.Phone) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.Phone);

            if (!available)
            {
                Close();
                return;
            }

            if (!open && phonePressed)
            {
                open = true;
                page = Page.Home;
                previousPage = Page.Home;
                deviceClosing = false;
                deviceAnimating = true;
                deviceAnimationStarted = DateTime.UtcNow;
            }
            if (!open) return;

            doctorName = activeDoctor ?? string.Empty;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);

            float mouseX = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, (int)Control.CursorX);
            float mouseY = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, (int)Control.CursorY);
            bool click = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.CursorAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.CursorAccept);
            bool back = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendCancel) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.FrontendCancel);

            if (deviceClosing)
            {
                if (Elapsed(deviceAnimationStarted) >= DeviceAnimationMilliseconds) { Close(); return; }
                Draw(mouseX, mouseY, false);
                return;
            }

            if (back)
            {
                if (page != Page.Home) Navigate(Page.Home);
                else BeginClose();
            }

            Draw(mouseX, mouseY, click);
        }

        private void Draw(float mouseX, float mouseY, bool click)
        {
            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || Function.Call<bool>(Hash.IS_HUD_HIDDEN)) return;
            const float logicalWidth = 360f;
            const float logicalHeight = 700f;
            const float baseHeight = .44f;
            float deviceScale = DeviceScale();
            float height = baseHeight * deviceScale;
            float baseWidth = baseHeight * .45f / (16f / 9f);
            float width = baseWidth * deviceScale;
            float unitY = height / logicalHeight;
            float unitX = width / logicalWidth;
            float left = .97f - baseWidth / 2f - width / 2f;
            float top = .265f + (baseHeight - height) / 2f;
            drawOpacity = DeviceOpacity();

            DrawRect(left + width / 2f, top + height / 2f, width, height, 14, 17, 39, 248);
            DrawRect(left + width / 2f, top + height * .64f, width, height * .36f, 42, 31, 80, 120);
            DrawRect(left + width / 2f, top + height * .79f, width, height * .21f, 18, 29, 61, 130);
            DrawArtwork(ref wallpaper, ref wallpaperAttempted, "wallpaper.png", left, top, width, height,
                "Phone CSS wallpaper unavailable; using native background: ");

            float pageProgress = PageProgress();
            float homeAlpha = page == Page.Home ? pageProgress : (previousPage == Page.Home ? 1f - pageProgress : 0f);
            if (page == Page.Home || (pageAnimating && previousPage == Page.Home))
            {
                DrawArtwork(ref homeArtwork, ref homeArtworkAttempted, "home-apps.png", left, top, width, height,
                    "Phone home artwork unavailable: ", homeAlpha);
                if (homeArtwork == null) DrawFallbackHome(left, top, unitX, unitY, homeAlpha);
            }
            DrawArtwork(ref statusArtwork, ref statusArtworkAttempted, "status-icons.png", left, top, width, height,
                "Phone Material status icons unavailable: ");

            Text(DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture), left + 16 * unitX, top + 12 * unitY, .16f, 250, 250, 255, 255);

            if (page == Page.Home || (pageAnimating && previousPage == Page.Home))
            {
                DateTime now = DateTime.Now;
                Text(now.ToString("HH:mm", CultureInfo.InvariantCulture), left + 17 * unitX,
                    top + 44 * unitY, .40f, 255, 255, 255, ScaleAlpha(255, homeAlpha));
                Text(now.ToString("dddd, d 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR")),
                    left + 18 * unitX, top + 100 * unitY, .14f, 238, 239, 255, ScaleAlpha(255, homeAlpha));
                Text("SEUS APPS", left + 18 * unitX, top + 125 * unitY, .12f, 211, 212, 236, ScaleAlpha(255, homeAlpha));
            }

            if (page != Page.Home)
                DrawPageContent(page, left, top, unitX, unitY, pageProgress, (1f - pageProgress) * 13f * unitY);
            if (pageAnimating && previousPage != Page.Home)
                DrawPageContent(previousPage, left, top, unitX, unitY, 1f - pageProgress, -(pageProgress * 8f * unitY));
            float dockOpacity = page == Page.Home ? pageProgress :
                (pageAnimating && previousPage == Page.Home ? 1f - pageProgress : 0f);
            if (dockOpacity > 0f)
            {
                DrawArtwork(ref dockArtwork, ref dockArtworkAttempted, "dock.png", left, top, width, height,
                    "Phone dock artwork unavailable: ", dockOpacity);
                if (dockArtwork == null) DrawFallbackDock(left, top, unitX, unitY, dockOpacity);
            }

            float closeX = left + width / 2f;
            float closeY = top + height - 12 * unitY;
            float closeW = 100 * unitX;
            float closeH = 5 * unitY;
            bool closeHovered = Inside(mouseX, mouseY, closeX - 52 * unitX, closeY - 12 * unitY, 104 * unitX, 24 * unitY);
            DrawRect(closeX, closeY, closeW, closeH, closeHovered ? (byte)250 : (byte)235, 237, 246, 245);

            if (click)
            {
                if (closeHovered)
                {
                    if (page == Page.Home) BeginClose();
                    else Navigate(Page.Home);
                }
                else if (HandleDockClick(mouseX, mouseY, left, top, unitX, unitY)) { }
                else if (page == Page.Home) HandleHomeClick(mouseX, mouseY, left, top, unitX, unitY);
                else HandlePageClick(mouseX, mouseY, left, top, unitX, unitY);
            }

            drawOpacity = 1f;
            DrawPointer(mouseX, mouseY, unitX, unitY);
        }

        private void DrawPageContent(Page pageToDraw, float left, float top, float unitX, float unitY,
            float opacity, float offset)
        {
            if (pageToDraw == Page.Home) return;
            float alpha = Math.Max(0f, Math.Min(1f, opacity));
            DrawMaterialBackArrow(left + 15 * unitX, top + 45 * unitY, unitX, unitY, alpha);
            PageText("Início", left + 40 * unitX, top + 49 * unitY, .16f, 215, 230, 255, unitY, offset, alpha);
            if (pageToDraw == Page.Profile)
            {
                PageText("CONTA PESSOAL", left + 16 * unitX, top + 138 * unitY, .11f, 190, 197, 216, unitY, offset, alpha);
                PageText("Meu perfil", left + 16 * unitX, top + 178 * unitY, .22f, 249, 250, 252, unitY, offset, alpha);
                PageText("MÉDICO ATIVO", left + 16 * unitX, top + 220 * unitY, .11f, 190, 197, 216, unitY, offset, alpha);
                PageText(doctorName, left + 16 * unitX, top + 248 * unitY, .16f, 249, 250, 252, unitY, offset, alpha);
            }
            else if (pageToDraw == Page.Clock)
            {
                PageText("HORÁRIO", left + 16 * unitX, top + 138 * unitY, .11f, 190, 197, 216, unitY, offset, alpha);
                PageText(DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture), left + 16 * unitX, top + 185 * unitY, .28f, 249, 250, 252, unitY, offset, alpha);
                PageText(DateTime.Now.ToString("dddd, d 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR")), left + 16 * unitX, top + 232 * unitY, .13f, 190, 197, 216, unitY, offset, alpha);
            }
            else
            {
                PageText("AJUDA", left + 16 * unitX, top + 138 * unitY, .11f, 190, 197, 216, unitY, offset, alpha);
                PageText("Telefone: abrir ou fechar", left + 16 * unitX, top + 183 * unitY, .14f, 249, 250, 252, unitY, offset, alpha);
                PageText("Esc: voltar ou fechar", left + 16 * unitX, top + 218 * unitY, .14f, 249, 250, 252, unitY, offset, alpha);
                PageText("Clique: selecionar", left + 16 * unitX, top + 253 * unitY, .14f, 249, 250, 252, unitY, offset, alpha);
            }
        }

        private void HandleHomeClick(float mouseX, float mouseY, float left, float top, float unitX, float unitY)
        {
            float localX = (mouseX - left) / unitX;
            float localY = (mouseY - top) / unitY;
            if (localX < 0 || localX > 360 || localY < 160 || localY > 253) return;
            if (localX < 120) Navigate(Page.Profile);
            else if (localX < 240) Navigate(Page.Clock);
            else Navigate(Page.Help);
        }

        private bool HandleDockClick(float mouseX, float mouseY, float left, float top, float unitX, float unitY)
        {
            if (page != Page.Home) return false;
            float x = (mouseX - left) / unitX;
            float y = (mouseY - top) / unitY;
            if (y < 607 || y > 678) return false;
            if (x < 30 || x > 330) return false;
            int slot = Math.Max(0, Math.Min(3, (int)((x - 25) / 80)));
            Navigate(slot == 0 ? Page.Home : slot == 1 ? Page.Profile : slot == 2 ? Page.Clock : Page.Help);
            return true;
        }

        private void HandlePageClick(float mouseX, float mouseY, float left, float top, float unitX, float unitY)
        {
            if (Inside(mouseX, mouseY, left + 8 * unitX, top + 38 * unitY, 118 * unitX, 52 * unitY))
                Navigate(Page.Home);
        }

        private void Navigate(Page target)
        {
            if (page == target) return;
            previousPage = page;
            page = target;
            pageAnimating = true;
            pageAnimationStarted = DateTime.UtcNow;
        }

        private float PageProgress()
        {
            if (!pageAnimating) return 1f;
            float t = Math.Max(0f, Math.Min(1f, (float)(Elapsed(pageAnimationStarted) / PageAnimationMilliseconds)));
            if (t >= 1f) { pageAnimating = false; return 1f; }
            return t * t * (3f - 2f * t);
        }

        private float DeviceProgress()
        {
            if (!deviceAnimating) return 1f;
            float t = Math.Max(0f, Math.Min(1f, (float)(Elapsed(deviceAnimationStarted) / DeviceAnimationMilliseconds)));
            if (t >= 1f) { deviceAnimating = false; return 1f; }
            return t * t * (3f - 2f * t);
        }

        private float DeviceScale()
        {
            float progress = DeviceProgress();
            return deviceClosing ? 1f - .09f * progress : .91f + .09f * progress;
        }

        private float DeviceOpacity()
        {
            if (!deviceAnimating) return 1f;
            float progress = DeviceProgress();
            return deviceClosing ? 1f - progress : .25f + .75f * progress;
        }

        private static double Elapsed(DateTime started) => (DateTime.UtcNow - started).TotalMilliseconds;

        private void BeginClose()
        {
            if (!open || deviceClosing) return;
            deviceClosing = true;
            deviceAnimating = true;
            deviceAnimationStarted = DateTime.UtcNow;
        }

        private void DrawFallbackHome(float left, float top, float unitX, float unitY, float opacity)
        {
            DrawFallbackApp(left, top, unitX, unitY, 75, "P", "Perfil", 67, 137, 239, opacity);
            DrawFallbackApp(left, top, unitX, unitY, 180, "◷", "Horário", 242, 156, 83, opacity);
            DrawFallbackApp(left, top, unitX, unitY, 285, "?", "Ajuda", 31, 193, 157, opacity);
        }

        private void DrawFallbackApp(float left, float top, float unitX, float unitY, float x, string glyph,
            string label, byte r, byte g, byte b, float opacity)
        {
            float centerX = left + x * unitX, centerY = top + 193 * unitY, size = 54 * unitX;
            DrawRect(centerX, centerY, size, size, r, g, b, ScaleAlpha(255, opacity));
            Text(glyph, centerX - 7 * unitX, centerY - 10 * unitY, .22f, 255, 255, 255, ScaleAlpha(255, opacity));
            Text(label, centerX - 38 * unitX, centerY + 38 * unitY, .13f, 249, 250, 255, ScaleAlpha(255, opacity));
        }

        private void DrawFallbackDock(float left, float top, float unitX, float unitY, float opacity)
        {
            DrawRect(left + 180 * unitX, top + 643 * unitY, 326 * unitX, 68 * unitY, 80, 82, 124, ScaleAlpha(190, opacity));
            string[] labels = { "Início", "Perfil", "Horário", "Ajuda" };
            for (int i = 0; i < labels.Length; i++)
                Text(labels[i], left + (65 + i * 80) * unitX - 23 * unitX, top + 655 * unitY, .10f, 250, 250, 255, ScaleAlpha(255, opacity));
        }

        private void DrawMaterialBackArrow(float x, float y, float unitX, float unitY, float opacity)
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
            backArrow.Size = new SizeF(18 * unitX * 1280f, 18 * unitY * 720f);
            backArrow.Color = Color.FromArgb(ScaleAlpha(255, drawOpacity * opacity), 255, 255, 255);
            backArrow.Draw();
        }

        private void DrawArtwork(ref CustomSprite sprite, ref bool attempted, string fileName,
            float left, float top, float width, float height, string errorPrefix, float opacity = 1f)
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
            sprite.Position = new PointF(left * 1280f, top * 720f);
            sprite.Size = new SizeF(width * 1280f, height * 720f);
            sprite.Color = Color.FromArgb(ScaleAlpha(255, drawOpacity * opacity), 255, 255, 255);
            sprite.Draw();
        }

        private void DrawPointer(float mouseX, float mouseY, float unitX, float unitY)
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
            float width = 23 * unitX, height = 34 * unitY;
            pointer.Position = new PointF(mouseX * 1280f, mouseY * 720f);
            pointer.Size = new SizeF(width * 1280f, height * 720f);
            pointer.Draw();
        }

        private void PageText(string value, float x, float y, float scale, byte r, byte g, byte b,
            float unitY, float offset, float opacity) =>
            Text(value, x, y + offset, scale, r, g, b, ScaleAlpha(255, opacity));

        private static bool Inside(float x, float y, float left, float top, float width, float height) =>
            x >= left && x <= left + width && y >= top && y <= top + height;

        private void DrawRect(float x, float y, float width, float height, byte r, byte g, byte b, byte a) =>
            Function.Call(Hash.DRAW_RECT, x, y, width, height, r, g, b, ScaleAlpha(a, drawOpacity), false);

        private void Text(string value, float x, float y, float scale, byte r, byte g, byte b, byte a)
        {
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
            Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, ScaleAlpha(a, drawOpacity));
            Function.Call(Hash.SET_TEXT_OUTLINE);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value ?? string.Empty);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
        }

        private static byte ScaleAlpha(byte alpha, float opacity) =>
            (byte)Math.Max(0, Math.Min(255, (int)Math.Round(alpha * Math.Max(0f, Math.Min(1f, opacity)))));

        private void Close()
        {
            open = false;
            page = Page.Home;
            previousPage = Page.Home;
            doctorName = null;
            deviceClosing = false;
            deviceAnimating = false;
            pageAnimating = false;
            drawOpacity = 1f;
        }

        public void Dispose() => Close();
    }
}
