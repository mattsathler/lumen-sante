using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using GTA;
using GTA.Chrono;
using GTA.Native;
using GTA.UI;
using LumenSante.Apps;
using LumenSante.Apps.Ulsa;
using System.Collections.Generic;
using LumenSante.Apps.MazeBank;

namespace LumenSante.Interface
{
    internal enum PhonePage { Home, App, Notifications }

    internal struct PhoneFrameLayout
    {
        internal readonly float Left;
        internal readonly float Top;
        internal readonly float Width;
        internal readonly float Height;
        internal readonly float UnitX;
        internal readonly float UnitY;

        internal PhoneFrameLayout(float deviceScale, float slideOffset = 0f)
        {
            const float logicalWidth = 360f;
            const float logicalHeight = 700f;
            const float baseHeight = .54f;
            Height = baseHeight * deviceScale;
            Width = Height * (logicalWidth / logicalHeight) / (16f / 9f);
            UnitY = Height / logicalHeight;
            UnitX = Width / logicalWidth;
            Left = .97f - Width;
            Top = .96f - Height + slideOffset;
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

        internal bool IsShortcutHovered(int index, float screenX, float screenY) =>
            ContainsLocal(screenX, screenY, 14f + 84f * index, 186f, 84f, 118f);

        internal const int BannerTop = 43;
        internal bool IsBannerHovered(float screenX, float screenY) =>
            ContainsLocal(screenX, screenY, NotificationArtwork.Inset, BannerTop,
                NotificationArtwork.Width, NotificationArtwork.Banner);

        internal bool StartsCenterPull(float x, float y) => ContainsLocal(x, y, 0, 0, 360, 104);

        internal bool OpensCenter(float startX, float startY, float x, float y) =>
            StartsCenterPull(startX, startY) && ContainsLocal(x, y, 0, 0, 360, 700) &&
            LocalY(y) - LocalY(startY) >= 96 &&
            LocalY(y) - LocalY(startY) > Math.Abs(LocalX(x) - LocalX(startX));

        internal bool IsDeleteHovered(int row, float x, float y)
        {
            var button = NotificationArtwork.DeleteBounds(NotificationArtwork.Height(row));
            return ContainsLocal(x, y, NotificationArtwork.Inset + button.X,
                NotificationArtwork.Top(row) + button.Y, button.Width, button.Height);
        }

        internal bool IsNotificationHovered(int index, float screenX, float screenY) =>
            ContainsLocal(screenX, screenY, NotificationArtwork.Inset, NotificationArtwork.Top(index),
                NotificationArtwork.Width, NotificationArtwork.Height(index));

        internal const float HiddenOffset = .60f;
        internal static float PreviewOffset(float progress) =>
            HiddenOffset - .26f * progress * progress * (3f - 2f * progress);

        private static bool Inside(float x, float y, float left, float top, float width, float height) =>
            x >= left && x <= left + width && y >= top && y <= top + height;
    }

    /// <summary>Draws the phone's C# UI in the GTA HUD coordinate space.</summary>
    internal sealed class PlayerPhoneRenderer
    {
        private readonly string assetDirectory;
        private readonly string textureCache;
        private readonly Action<string> log;
        private readonly MazeBankRenderer mazeBankRenderer;
        private CustomSprite homeWallpaper;
        private CustomSprite appWallpaper;
        private readonly IReadOnlyList<PhoneAppRegistration> apps;
        private readonly CustomSprite[] shortcuts;
        private CustomSprite ulsaPage;
        private readonly UlsaCalendarCache<CustomSprite> ulsaCache = new UlsaCalendarCache<CustomSprite>();
        private CustomSprite ulsaIndicator;
        private readonly System.Diagnostics.Stopwatch ulsaClock = new System.Diagnostics.Stopwatch();
        private float previousTab;
        private UlsaView lastUlsaView;
        private Bitmap ulsaHeader;
        private Bitmap ulsaCampus;
        private CustomSprite statusArtwork;
        private CustomSprite homeClockArtwork;
        private CustomSprite homeIndicatorArtwork;
        private CustomSprite pointer;
        private bool statusArtworkAttempted;
        private bool pointerAttempted;
        private GameClockDate? homeClockDate;
        private bool homeIndicatorAttempted;
        private float opacity = 1f;

        internal PlayerPhoneRenderer(string assetDirectory, string textureCache, Action<string> log, IReadOnlyList<PhoneAppRegistration> apps)
        {
            this.apps = apps;
            shortcuts = new CustomSprite[apps.Count];
            this.assetDirectory = assetDirectory;
            this.textureCache = textureCache;
            this.log = log;
            mazeBankRenderer = new MazeBankRenderer(assetDirectory, textureCache, log);
        }

        internal void ResetAppTransition()
        {
            lastUlsaView = null;
            ulsaPage = null;
            ulsaCache.Clear();
            ulsaClock.Reset();
            mazeBankRenderer.ResetTransition();
        }

        internal void Dispose()
        {
            ulsaHeader?.Dispose();
            ulsaCampus?.Dispose();
        }
        internal PhoneAppInput MapAppInput(float x, float y, int scroll) => mazeBankRenderer.MapInput(x, y, scroll);

        internal PhoneFrameLayout? Draw(PhonePage page, PhonePage previousPage, string doctorName,
            IPhoneAppView appView, string appError, IReadOnlyList<PhoneNotification> notifications,
            int notificationScroll,
            float deviceScale, float deviceOpacity, float deviceSlideOffset, float pageProgress, bool pageAnimating,
            float mouseX, float mouseY, PhoneNotification banner, float bannerAlpha)
        {
            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || Function.Call<bool>(Hash.IS_HUD_HIDDEN))
                return null;

            var layout = new PhoneFrameLayout(deviceScale, deviceSlideOffset);
            opacity = deviceOpacity;
            GameClockDateTime gameTime = GameClock.Now;

            // Finish GDI and texture work before submitting any layers of this frame.
            if (appView is UlsaView university && lastUlsaView != university)
                PrepareUniversity(university);

            if (banner != null) PrepareCard(0, banner, NotificationArtwork.Banner);
            if (page == PhonePage.Notifications || (pageAnimating && previousPage == PhonePage.Notifications))
            {
                bool empty = notifications.Count == 0;
                if (emptyBackdrop != empty)
                {
                    using (var bitmap = NotificationArtwork.Backdrop(empty))
                        notificationBackdrop = CreateArtwork(bitmap);
                    emptyBackdrop = empty;
                }
                for (int i = 0; i < 4 && i + notificationScroll < notifications.Count; i++)
                {
                    var item = notifications[notificationScroll + i];
                    PrepareCard(i, item, NotificationArtwork.Height(i));
                }
            }

            // Keep the resident device visible while the bank texture reaches the GPU.
            DrawDevice(homeWallpaper, layout);
            float shade = page == PhonePage.Notifications ? pageProgress :
                pageAnimating && previousPage == PhonePage.Notifications ? 1f - pageProgress : 0f;
            if (shade > 0)
                DrawLiveText(notificationBackdrop, layout.Left, layout.Top, layout.Width, layout.Height, shade);
            if (page == PhonePage.App && !(appView is UlsaView))
                DrawDevice(appWallpaper, layout);

            float homeAlpha = pageProgress;
            if (page == PhonePage.Home)
            {
                for (int i = 0; i < shortcuts.Length; i++)
                    DrawLiveText(shortcuts[i], layout.Left + i * 84f * layout.UnitX, layout.Top + 190f * layout.UnitY,
                        112f * layout.UnitX, 112f * layout.UnitY, homeAlpha);
            }

            if (!(appView is UlsaView)) DrawStatus(layout);

            if (page != PhonePage.Home)
                DrawPageContent(page, doctorName, appView, appError, notifications,
                    notificationScroll, layout, pageProgress);
            if (pageAnimating && previousPage != PhonePage.Home)
                DrawPageContent(previousPage, doctorName, appView, appError, notifications,
                    notificationScroll, layout, 1f - pageProgress);

            if (appView is UlsaView) DrawStatus(layout);
            if (page != PhonePage.Home) DrawTime(gameTime, layout, 44f, 19f, .25f, 1f);
            if (page == PhonePage.Home)
            {
                DrawHomeClock(gameTime, layout, homeAlpha);
            }

            float closeX = layout.Left + layout.Width / 2f;
            float closeY = layout.Top + layout.Height - 12f * layout.UnitY;
            bool darkFooter = appView is UlsaView;
            DrawHomeIndicator(layout, closeY, mouseX, mouseY, page == PhonePage.App && !darkFooter);

            if (banner != null) DrawCard(0, layout, PhoneFrameLayout.BannerTop, bannerAlpha);
            DrawPointer(mouseX, mouseY, layout);
            opacity = 1f;
            return layout;
        }

        internal void DrawNotificationPreview(PhoneNotification notification, float progress)
        {
            if (notification == null || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) ||
                Function.Call<bool>(Hash.IS_HUD_HIDDEN)) return;
            var layout = new PhoneFrameLayout(1f, PhoneFrameLayout.PreviewOffset(progress));
            PrepareCard(0, notification, NotificationArtwork.Preview);
            DrawDevice(homeWallpaper, layout);
            DrawStatus(layout);
            DrawTime(GameClock.Now, layout, 44f, 19f, .25f, 1f);
            DrawCard(0, layout, 48, 1);
        }

        private void DrawPageContent(PhonePage page, string doctorName,
            IPhoneAppView appView, string appError, IReadOnlyList<PhoneNotification> notifications,
            int notificationScroll, PhoneFrameLayout layout, float pageOpacity)
        {
            if (page == PhonePage.Notifications)
            {
                DrawNotificationCenter(notifications, notificationScroll, layout, pageOpacity);
                return;
            }
            if (page != PhonePage.App) return;
            float alpha = Math.Max(0f, Math.Min(1f, pageOpacity));
            if (appView is UlsaView)
            {
                DrawUniversity(layout, alpha);
                return;
            }
            var bankView = appView as MazeBankView;
            if (bankView == null)
                bankView = new MazeBankView(doctorName,
                    PhoneWalletSnapshot.Unavailable(appError ?? "Carteira indisponível."), 0, 3);
            // Bank transactions are stored as real UTC timestamps.
            mazeBankRenderer.Draw(bankView, layout, opacity * alpha, DateTime.UtcNow);
        }

        // The game's native text and rectangles are composited behind CustomSprite.
        private readonly CustomSprite[] cards = new CustomSprite[4];
        private readonly PhoneNotification[] cardItems = new PhoneNotification[4];
        private readonly int[] cardHeights = new int[4];
        private CustomSprite notificationBackdrop;
        private bool? emptyBackdrop;
        private void PrepareCard(int slot, PhoneNotification item, int height)
        {
            if (cardItems[slot] == item && cardHeights[slot] == height) return;
            cardItems[slot] = item;
            cardHeights[slot] = height;
            using (var bitmap = NotificationArtwork.Render(item, height))
                cards[slot] = CreateArtwork(bitmap);
        }

        private void DrawCard(int slot, PhoneFrameLayout layout, int top, float alpha)
        {
            DrawLiveText(cards[slot], layout.Left + NotificationArtwork.Inset * layout.UnitX,
                layout.Top + top * layout.UnitY, NotificationArtwork.Width * layout.UnitX,
                cardHeights[slot] * layout.UnitY, alpha);
        }

        private void DrawNotificationCenter(IReadOnlyList<PhoneNotification> notifications,
            int notificationScroll, PhoneFrameLayout layout, float alpha)
        {
            for (int i = 0; i < 4 && i + notificationScroll < notifications.Count; i++)
                DrawCard(i, layout, NotificationArtwork.Top(i), alpha);
        }

        private CustomSprite CreateUniversityPage(UlsaView view)
        {
            using (var bitmap = UlsaArtwork.Render(view, ulsaHeader, ulsaCampus, ulsaIndicator == null))
                return CreateArtwork(bitmap);
        }

        private void PrepareUniversity(UlsaView view)
        {
            var image = ulsaCache.Get(view, CreateUniversityPage);
            bool animate = lastUlsaView != null && ulsaPage != null &&
                (lastUlsaView.Screen != view.Screen || lastUlsaView.Tab != view.Tab ||
                 lastUlsaView.Page != view.Page || lastUlsaView.Notice != view.Notice ||
                 lastUlsaView.Pending != view.Pending);
            if (animate)
            {
                previousTab = IndicatorPosition(UlsaView.Transition(ulsaClock.ElapsedMilliseconds));
                ulsaClock.Restart();
            }
            else if (lastUlsaView == null)
            {
                previousTab = view.NavIndex;
                ulsaClock.Reset();
            }
            lastUlsaView = view;
            ulsaPage = image;
        }

        private void DrawUniversity(PhoneFrameLayout layout, float alpha)
        {
            // Submit exactly one opaque app page. Only the underline moves between destinations.
            DrawLiveText(ulsaPage, layout.Left, layout.Top, layout.Width, layout.Height, alpha);
            float t = ulsaClock.IsRunning ? UlsaView.Transition(ulsaClock.ElapsedMilliseconds) : 1f;
            float width = 26f + 4f * t * (1f - t) * 20f;
            float left = 36f + 72f * IndicatorPosition(t) - width / 2f;
            DrawLiveText(ulsaIndicator, layout.Left + left * layout.UnitX, layout.Top + 669f * layout.UnitY,
                width * layout.UnitX, 3f * layout.UnitY, alpha);
        }

        private float IndicatorPosition(float t) => previousTab + (lastUlsaView.NavIndex - previousTab) * t;

        private void EnsureShortcuts()
        {
            try
            {
                using (var header = Image.FromFile(Path.Combine(assetDirectory, "phone", "ulsa_header.png")))
                    ulsaHeader = new Bitmap(header, 756, 252);
            }
            catch (Exception error) { log?.Invoke("ULSA header unavailable: " + error.Message); }
            try
            {
                using (var bar = new Bitmap(32, 4, PixelFormat.Format32bppArgb))
                {
                    using (var graphics = Graphics.FromImage(bar)) graphics.Clear(Color.FromArgb(255, 193, 48));
                    ulsaIndicator = CreateArtwork(bar);
                }
                using (var campus = Image.FromFile(Path.Combine(assetDirectory, "phone", "ulsa_campus.png")))
                    ulsaCampus = new Bitmap(campus, 900, 300);
            }
            catch (Exception error) { log?.Invoke("ULSA campus unavailable: " + error.Message); }
            for (int i = 0; i < apps.Count; i++)
            {
                var app = apps[i];
                try
                {
                    string source = Path.Combine(assetDirectory, "phone", app.Icon);
                    using (var bitmap = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
                    {
                        using (var graphics = Graphics.FromImage(bitmap))
                        using (var logoImage = Image.FromFile(source))
                        using (var shadow = new SolidBrush(Color.FromArgb(72, 9, 12, 28)))
                        using (var tile = new SolidBrush(Color.White))
                        using (var border = new Pen(Color.FromArgb(224, 255, 255, 255), 1f))
                        using (var labelBrush = new SolidBrush(Color.White))
                        using (var labelFont = new System.Drawing.Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (var labelFormat = new StringFormat { Alignment = StringAlignment.Center })
                        {
                            graphics.SmoothingMode = SmoothingMode.AntiAlias;
                            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                            graphics.Clear(Color.Transparent);
                            using (var shadowPath = PhoneFrameArtwork.Rounded(new RectangleF(29f, 4f, 72f, 72f), 13f))
                                graphics.FillPath(shadow, shadowPath);
                            using (var tilePath = PhoneFrameArtwork.Rounded(new RectangleF(28f, 2f, 72f, 72f), 13f))
                            {
                                graphics.FillPath(tile, tilePath);
                                var state = graphics.Save();
                                graphics.SetClip(tilePath);
                                graphics.DrawImage(logoImage, new Rectangle(28, 2, 72, 72));
                                graphics.Restore(state);
                                graphics.DrawPath(border, tilePath);
                            }
                            graphics.DrawString(app.Name, labelFont, labelBrush,
                                new RectangleF(0f, 81f, 128f, 26f), labelFormat);
                        }
                        shortcuts[i] = CreateArtwork(bitmap);
                    }
                }
                catch (Exception error) { log?.Invoke(app.Name + " icon unavailable: " + error.Message); }
            }
        }

        private Task<string> deviceJob;
        private int preloadStep;
        private MazeBankView preloadView;
        private PhoneAppContext preloadContext;
        private DateTime preparedDate;
        private bool bankReady;

        internal bool DeviceReady => preloadStep >= 6 + clockGlyphs.Length;

        internal void Preload(string id, string name, DateTime? created, Func<PhoneWalletSnapshot> readWallet)
        {
            if (preloadStep < 2)
            {
                bool bank = preloadStep == 1;
                if (deviceJob == null)
                {
                    deviceJob = Task.Run(() => PrepareDevice(bank));
                    return;
                }
                if (!deviceJob.IsCompleted) return;
                try
                {
                    string path = deviceJob.GetAwaiter().GetResult();
                    var sprite = new CustomSprite(path, SizeF.Empty, PointF.Empty, Color.White);
                    if (bank) appWallpaper = sprite;
                    else homeWallpaper = sprite;
                }
                catch (Exception error) { log?.Invoke("Phone frame unavailable: " + error.Message); }
                deviceJob = null;
                preloadStep++;
                return;
            }
            if (preloadStep < 6)
            {
                switch (preloadStep++)
                {
                    case 2: EnsureShortcuts(); break;
                    case 3: EnsurePointer(); break;
                    case 4: EnsureIndicator(); break;
                    case 5: EnsureStatus(); break;
                }
                return;
            }

            if (!DeviceReady)
            {
                PrepareClockGlyph(preloadStep++ - 6);
                return;
            }

            var now = DateTime.UtcNow;
            PhoneWalletSnapshot wallet = null;
            if (id != null)
            {
                try { wallet = readWallet(); }
                catch (Exception error) { log?.Invoke("Phone preload wallet unavailable: " + error.Message); }
            }
            if (preloadContext?.DoctorId != id || preloadContext?.DoctorName != name ||
                preloadContext?.CreatedUtc != created || !ReferenceEquals(preloadContext?.Wallet, wallet) ||
                preparedDate != now.ToLocalTime().Date)
            {
                preloadContext = id == null ? null : new PhoneAppContext(id, name, wallet, created);
                preloadView = id == null ? null : new MazeBankView(name, wallet, 0, 3, BankPage.Home, created);
                preparedDate = now.ToLocalTime().Date;
                bankReady = false;
            }
            if (!bankReady && mazeBankRenderer.PrepareTabs(preloadView, now))
            {
                bankReady = true;
                log?.Invoke(id == null ? "Phone static textures ready." : "Phone and Maze Bank pages ready.");
            }
        }

        private string PrepareDevice(bool bank)
        {
            Directory.CreateDirectory(textureCache);
            Image wallpaper = null;
            if (!bank)
            {
                try { wallpaper = Image.FromFile(Path.Combine(assetDirectory, "phone", "wallpaper-home-overlay.png")); }
                catch (Exception error) { log?.Invoke("Phone wallpaper unavailable: " + error.Message); }
            }
            using (wallpaper)
            using (var bitmap = PhoneFrameArtwork.Render(wallpaper, bank, bank ? mazeBankRenderer.SplashLogo : null))
                return HudTextureFiles.SaveGenerated(bitmap, Path.Combine(textureCache, "phone-live-text"));
        }

        private void DrawDevice(CustomSprite sprite, PhoneFrameLayout layout)
        {
            DrawLiveText(sprite, layout.Left - PhoneFrameArtwork.Margin * layout.UnitX,
                layout.Top - PhoneFrameArtwork.Margin * layout.UnitY, PhoneFrameArtwork.Width * layout.UnitX,
                PhoneFrameArtwork.Height * layout.UnitY, 1f);
        }

        private void EnsureStatus()
        {
            if (!statusArtworkAttempted)
            {
                statusArtworkAttempted = true;
                try
                {
                    string source = Path.Combine(assetDirectory, "phone", "status-icons.png");
                    if (!File.Exists(source)) throw new FileNotFoundException("Phone artwork is missing.", source);
                    statusArtwork = new CustomSprite(HudTextureFiles.Prepare(source, textureCache),
                        SizeF.Empty, PointF.Empty, Color.White);
                }
                catch (Exception error) when (error is IOException || error is ArgumentException ||
                    error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                    error is OutOfMemoryException)
                { log?.Invoke("Phone status icons unavailable: " + error.Message); }
            }
        }

        private void DrawStatus(PhoneFrameLayout layout)
        {
            var sprite = statusArtwork;
            const float layerOpacity = 1f;
            if (sprite == null) return;
            sprite.Position = new PointF(layout.Left * 1280f, layout.Top * 720f);
            sprite.Size = new SizeF(layout.Width * 1280f, layout.Height * 720f);
            sprite.Color = Color.FromArgb(ScaleAlpha(255, opacity * layerOpacity), 255, 255, 255);
            sprite.Draw();
        }

        private const int Colon = 10;
        private readonly CustomSprite[] clockGlyphs = new CustomSprite[11];

        private void PrepareClockGlyph(int index)
        {
            using (var bitmap = new Bitmap(64, 128, PixelFormat.Format32bppArgb))
            using (var font = new System.Drawing.Font("Segoe UI Semibold", 100f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var centered = new StringFormat(StringFormat.GenericTypographic)
                { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    string glyph = index == Colon ? ":" : index.ToString(CultureInfo.InvariantCulture);
                    graphics.DrawString(glyph, font, Brushes.White, new PointF(32, 64), centered);
                }
                clockGlyphs[index] = CreateArtwork(bitmap);
            }
        }

        private void DrawTime(GameClockDateTime now, PhoneFrameLayout layout, float centerX, float centerY,
            float scale, float alpha)
        {
            // Both clocks use the same game-time snapshot. Changing minutes only selects other glyphs.
            void Digit(int glyph, float offset) =>
                DrawLiveText(clockGlyphs[glyph], layout.Left + (centerX + (offset - 18f) * scale) * layout.UnitX,
                    layout.Top + (centerY - 36f * scale) * layout.UnitY,
                    36f * scale * layout.UnitX, 72f * scale * layout.UnitY, alpha);

            Digit(now.Hour / 10, -56f);
            Digit(now.Hour % 10, -24f);
            Digit(Colon, 0);
            Digit(now.Minute / 10, 24f);
            Digit(now.Minute % 10, 56f);
        }

        private void EnsureIndicator()
        {
            if (!homeIndicatorAttempted)
            {
                homeIndicatorAttempted = true;
                using (var bitmap = RenderHomeIndicator())
                    homeIndicatorArtwork = CreateArtwork(bitmap);
            }
        }

        private void DrawHomeIndicator(PhoneFrameLayout layout, float centerY, float mouseX, float mouseY, bool lightBackground)
        {
            if (homeIndicatorArtwork == null) return;

            bool hovered = layout.IsCloseHovered(mouseX, mouseY);
            int intensity = lightBackground ? (hovered ? 12 : 55) : (hovered ? 255 : 235);
            byte alpha = ScaleAlpha(hovered ? (byte)255 : (byte)245, opacity);
            homeIndicatorArtwork.Position = new PointF((layout.Left + 130f * layout.UnitX) * 1280f,
                (centerY - 1.5f * layout.UnitY) * 720f);
            homeIndicatorArtwork.Size = new SizeF(100f * layout.UnitX * 1280f, 3f * layout.UnitY * 720f);
            homeIndicatorArtwork.Color = Color.FromArgb(alpha, intensity, intensity, intensity);
            homeIndicatorArtwork.Draw();
        }

        private void DrawHomeClock(GameClockDateTime now, PhoneFrameLayout layout, float layerOpacity)
        {
            if (homeClockDate != now.Date)
            {
                using (var bitmap = RenderHomePanel(now))
                    homeClockArtwork = CreateArtwork(bitmap);
                homeClockDate = now.Date;
            }
            DrawLiveText(homeClockArtwork, layout.Left, layout.Top, layout.Width,
                layout.Height * (180f / 700f), layerOpacity);
            DrawTime(now, layout, 180f, 84f, 1f, layerOpacity);
        }

        private CustomSprite CreateArtwork(Bitmap bitmap)
        {
            try
            {
                string path = HudTextureFiles.SaveGenerated(bitmap, Path.Combine(textureCache, "phone-live-text"));
                return new CustomSprite(path, SizeF.Empty, PointF.Empty, Color.White);
            }
            catch (Exception error)
            {
                log?.Invoke("Phone artwork unavailable: " + error.Message);
                return null;
            }
        }

        private static Bitmap RenderHomeIndicator()
        {
            var bitmap = new Bitmap(8, 8, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
                graphics.Clear(Color.White);
            return bitmap;
        }

        private static Bitmap RenderHomePanel(GameClockDateTime now)
        {
            var bitmap = new Bitmap(512, 256, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var dateFont = new System.Drawing.Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var panel = PhoneFrameArtwork.Rounded(new RectangleF(16f, 40f, 328f, 124f), 23f))
            using (var tint = new LinearGradientBrush(panel.GetBounds(), Color.FromArgb(46, 207, 231, 255),
                Color.FromArgb(54, 48, 72, 109), 45f))
            using (var border = new Pen(Color.FromArgb(48, Color.White), 1f))
            using (var dateBrush = new SolidBrush(Color.FromArgb(222, 234, 250)))
            {
                graphics.Clear(Color.Transparent);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.ScaleTransform(512f / 360f, 256f / 180f);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.FillPath(tint, panel);
                graphics.DrawPath(border, panel);
                var culture = CultureInfo.GetCultureInfo("pt-BR");
                string date = culture.DateTimeFormat.GetDayName(now.DayOfWeek) + ", " +
                    now.Day + " de " + culture.DateTimeFormat.GetMonthName(now.Month);
                date = char.ToUpper(date[0], culture) + date.Substring(1);
                graphics.DrawString(date, dateFont, dateBrush, new PointF(180f, 131f), centered);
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

        private void EnsurePointer()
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
        }

        private void DrawPointer(float mouseX, float mouseY, PhoneFrameLayout layout)
        {
            if (pointer == null) return;
            pointer.Position = new PointF(mouseX * 1280f, mouseY * 720f);
            pointer.Size = new SizeF(23f * layout.UnitX * 1280f, 34f * layout.UnitY * 720f);
            pointer.Draw();
        }


        private static byte ScaleAlpha(byte alpha, float value) =>
            (byte)Math.Max(0, Math.Min(255, (int)Math.Round(alpha * Math.Max(0f, Math.Min(1f, value)))));
    }
}
