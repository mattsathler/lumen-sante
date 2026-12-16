using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using GTA;
using GTA.UI;
using LumenSante.Apps;
using LumenSante.Apps.MazeBank;

namespace LumenSante.Interface
{
    /// <summary>Keeps navigation fixed while the bank content animates independently.</summary>
    internal sealed class MazeBankRenderer
    {
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-US");
        private static readonly CultureInfo LocalCulture = CultureInfo.GetCultureInfo("pt-BR");
        private readonly string assetDirectory;
        private readonly string textureCache;
        private readonly Action<string> log;
        private readonly Dictionary<BankPage, (string Stamp, CustomSprite Sprite)> pages =
            new Dictionary<BankPage, (string, CustomSprite)>();
        private (string Stamp, CustomSprite Sprite) scrolled;
        private readonly Dictionary<BankPage, CustomSprite> frames = new Dictionary<BankPage, CustomSprite>();
        private enum Layer { Frame, Content }
        private static readonly BankPage[] Tabs = (BankPage[])Enum.GetValues(typeof(BankPage));
        private bool loading = true;
        private const double TransitionMilliseconds = 300;
        private readonly Stopwatch frameTimer = new Stopwatch();
        private double elapsed;
        private int direction;
        private float inset;
        private BankPage? currentTab;
        private Graphics canvas;
        private Bitmap logo;
        private Bitmap headerLogo;
        private bool headerLogoAttempted;

        internal MazeBankRenderer(string assetDirectory, string textureCache, Action<string> log)
        {
            this.assetDirectory = assetDirectory;
            this.textureCache = textureCache;
            this.log = log;
        }

        internal Image SplashLogo => EnsureHeaderLogo() ? headerLogo : null;

        internal void Draw(MazeBankView view, PhoneFrameLayout layout, float layerOpacity,
            DateTime now)
        {
            if (loading && !PrepareTabs(view, now)) return;
            loading = false;

            var frame = frames[view.Page];
            string stamp = CreateStamp(view, now);
            var cached = view.FirstTransaction > 0 ? scrolled : pages.TryGetValue(view.Page, out var initial) ? initial : default;
            if (cached.Stamp != stamp)
            {
                cached = (stamp, LoadSprite(PrepareTexture(view, now, Layer.Content)));
                if (view.FirstTransaction > 0) scrolled = cached;
                else pages[view.Page] = cached;
            }
            if (frame == null || cached.Sprite == null)
            {
                return;
            }

            if (currentTab != view.Page)
            {
                direction = currentTab.HasValue ? Math.Sign((int)view.Page - (int)currentTab.Value) : 0;
                currentTab = view.Page;
                elapsed = direction == 0 ? TransitionMilliseconds : 0;
                frameTimer.Restart();
            }
            else if (elapsed < TransitionMilliseconds)
            {
                // A slow texture upload must not swallow the entire transition.
                elapsed += Math.Min(50d, frameTimer.Elapsed.TotalMilliseconds);
                frameTimer.Restart();
            }
            float t = (float)Math.Min(1d, elapsed / TransitionMilliseconds);
            float remaining = (1f - t) * (1f - t);
            inset = .12f * remaining;
            DrawSprite(frame, layout, layerOpacity, 0f, 0f, 1f);
            // Anchor the incoming page to the selected side and keep it inside the glass.
            DrawSprite(cached.Sprite, layout, layerOpacity * (1f - .72f * remaining),
                direction > 0 ? inset : 0f, inset * (362f / 700f), 1f - inset);
        }

        private static readonly MazeBankView StaticView = new MazeBankView("", null, 0, 3);
        private Task<string> pending;
        private BankPage pendingTab;
        private Layer pendingLayer;
        private string pendingStamp;

        // Only GDI+ and file I/O run on the worker. Sprite creation stays on ScriptHook's tick.
        internal bool PrepareTabs(MazeBankView active, DateTime now)
        {
            if (pending != null)
            {
                if (!pending.IsCompleted) return false;
                var finished = pending;
                pending = null;
                string path = null;
                try { path = finished.GetAwaiter().GetResult(); }
                catch (Exception error) { log?.Invoke("Bank texture preparation failed: " + error.Message); }
                if (pendingLayer == Layer.Frame)
                    frames[pendingTab] = LoadSprite(path);
                else if (pendingTab == BankPage.Cards ||
                    (active != null && pendingStamp == CreateStamp(active.ForPage(pendingTab), now)))
                    pages[pendingTab] = (pendingStamp, LoadSprite(path));
            }

            foreach (var tab in Tabs)
            {
                var view = (active ?? StaticView).ForPage(tab);
                Layer layer;
                string stamp = null;
                if (!frames.ContainsKey(tab)) layer = Layer.Frame;
                else
                {
                    if (active == null && tab != BankPage.Cards) continue;
                    stamp = CreateStamp(view, now);
                    if (pages.TryGetValue(tab, out var content) && content.Stamp == stamp) continue;
                    layer = Layer.Content;
                }
                pendingTab = tab;
                pendingLayer = layer;
                pendingStamp = stamp;
                pending = Task.Run(() => PrepareTexture(view, now, layer));
                return false;
            }
            return true;
        }

        private CustomSprite LoadSprite(string path)
        {
            if (path == null) return null;
            try { return new CustomSprite(path, SizeF.Empty, PointF.Empty, Color.White); }
            catch (Exception error)
            {
                log?.Invoke("Maze Bank texture unavailable: " + error.Message);
                return null;
            }
        }

        internal void ResetTransition()
        {
            scrolled = default;
            loading = true;
            frameTimer.Reset();
            inset = 0;
            currentTab = null;
        }

        internal PhoneAppInput MapInput(float x, float y, int scroll)
        {
            if (loading) return new PhoneAppInput(-1, -1, scroll);
            if (inset > 0 && y >= 96 && y < 628)
            {
                x = (x - (direction > 0 ? 360f * inset : 0f)) / (1f - inset);
                y = (y - 362f * inset) / (1f - inset);
                if (y < 96 || y >= 628) x = -1;
            }
            return new PhoneAppInput(x, y, scroll);
        }

        private static void DrawSprite(CustomSprite artwork, PhoneFrameLayout layout, float layerOpacity,
            float x, float y, float scale)
        {
            artwork.Position = new PointF((layout.Left + x * layout.Width) * 1280f, (layout.Top + y * layout.Height) * 720f);
            artwork.Size = new SizeF(layout.Width * scale * 1280f, layout.Height * scale * 720f);
            artwork.Color = Color.FromArgb(ScaleAlpha(255, layerOpacity), 255, 255, 255);
            artwork.Draw();
        }

        private string CreateStamp(MazeBankView view, DateTime now)
        {
            var stamp = new StringBuilder();
            if (view == null) return "missing-view";
            if (view.Page == BankPage.Cards) return "cards";
            if (view.Page == BankPage.Profile) return "profile|" + view.DoctorName + "|" + view.CreatedUtc?.Ticks;
            stamp.Append(view.Page).Append('|').Append(view.CreatedUtc?.Ticks).Append('|')
                .Append(view.DoctorName).Append('|').Append(view.WalletAvailable).Append('|')
                .Append(view.Balance).Append('|').Append(view.Error).Append('|')
                .Append(view.FirstTransaction).Append('|').Append(view.Transactions.Count).Append('|')
                .Append(now.ToLocalTime().Date.Ticks);
            int end = Math.Min(view.Transactions.Count, view.FirstTransaction + view.VisibleTransactionCount);
            for (int i = view.FirstTransaction; i < end; i++)
            {
                PhoneWalletEntry entry = view.Transactions[i];
                stamp.Append('|').Append(entry.Id).Append(':').Append(entry.Sequence).Append(':')
                    .Append(entry.TimestampUtc.Ticks).Append(':').Append(entry.Amount).Append(':')
                    .Append(entry.Description?.Length ?? 0).Append(':').Append(entry.Description);
            }
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(stamp.ToString()))).Replace("-", "");
        }

        private string PrepareTexture(MazeBankView view, DateTime now, Layer layer)
        {
            try
            {
                Directory.CreateDirectory(textureCache);
                using (var bitmap = new Bitmap(1024, 2048, PixelFormat.Format32bppArgb))
                {
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        canvas = graphics;
                        graphics.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                        graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        graphics.Clear(Color.Transparent);
                        using (var screen = PhoneFrameArtwork.Screen()) graphics.SetClip(screen);
                        if (layer == Layer.Frame)
                        {
                            Rect(0, 32, 360, 668, Color.FromArgb(241, 243, 246));
                            DrawHeader();
                            DrawNavigation(view.Page);
                        }
                        else
                        {
                            graphics.SetClip(new Rectangle(0, 96, 360, 532), CombineMode.Intersect);
                            DrawContent(view, now);
                        }
                        canvas = null;
                    }

                    return HudTextureFiles.SaveGenerated(bitmap, Path.Combine(textureCache, "maze-bank-textures"));
                }
            }
            catch (Exception error) when (error is IOException || error is ArgumentException ||
                error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                error is OutOfMemoryException)
            {
                canvas = null;
                try { log?.Invoke("Maze Bank artwork unavailable: " + error.Message); } catch { }
                return null;
            }
        }

        private void DrawContent(MazeBankView view, DateTime now)
        {
            switch (view.Page)
            {
                case BankPage.Statement:
                    DrawTransactions(view, now);
                    break;
                case BankPage.Cards:
                    DrawDecorativeCard(108, true);
                    break;
                case BankPage.Profile:
                    DrawProfile(view);
                    break;
                default:
                    DrawBalance(view);
                    DrawDecorativeActions();
                    DrawTransactions(view, now);
                    DrawDecorativeCard(view.CardSectionTop, false);
                    break;
            }
        }

        private void DrawHeader()
        {
            Rect(0, 32, 360, 64, Color.FromArgb(190, 0, 28));
            Rect(18, 54, 18, 2, Color.White);
            Rect(18, 61, 18, 2, Color.White);
            Rect(18, 68, 18, 2, Color.White);
            if (EnsureHeaderLogo())
            {
                const float width = 178f;
                float height = width * headerLogo.Height / headerLogo.Width;
                canvas.DrawImage(headerLogo, new RectangleF((360f - width) / 2f,
                    64f - height / 2f, width, height));
                return;
            }

            Card(112, 39, 35, 35, Color.White, 3);
            DrawLogo(115, 41, 29, 31);
            Text("MAZE BANK", 156, 44, .16f, Color.White, true);
            Text("OF LOS SANTOS", 158, 70, .08f, Color.White, true);
        }

        private bool EnsureHeaderLogo()
        {
            if (headerLogo != null) return true;
            if (headerLogoAttempted) return false;
            headerLogoAttempted = true;
            try
            {
                string source = Path.Combine(assetDirectory, "phone", "mazebank_header.png");
                using (var image = Image.FromFile(source)) headerLogo = CreateWhiteTintedBitmap(image);
                return true;
            }
            catch (Exception error) when (error is IOException || error is ArgumentException ||
                error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                error is OutOfMemoryException)
            {
                try { log?.Invoke("Maze Bank header logo unavailable: " + error.Message); } catch { }
                return false;
            }
        }

        private static Bitmap CreateWhiteTintedBitmap(Image source)
        {
            int width = source.Width;
            int height = source.Height;
            var bounds = new Rectangle(0, 0, width, height);
            using (var normalized = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (var graphics = Graphics.FromImage(normalized))
                {
                    graphics.Clear(Color.Transparent);
                    graphics.DrawImage(source, bounds);
                }

                var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                BitmapData sourceData = null;
                BitmapData resultData = null;
                bool succeeded = false;
                try
                {
                    sourceData = normalized.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    resultData = result.LockBits(bounds, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                    var pixels = new int[width];
                    for (int y = 0; y < height; y++)
                    {
                        IntPtr sourceRow = IntPtr.Add(sourceData.Scan0, y * sourceData.Stride);
                        IntPtr resultRow = IntPtr.Add(resultData.Scan0, y * resultData.Stride);
                        System.Runtime.InteropServices.Marshal.Copy(sourceRow, pixels, 0, width);
                        for (int x = 0; x < width; x++)
                        {
                            uint alpha = ((uint)pixels[x] >> 24) & 0xff;
                            pixels[x] = (int)((alpha << 24) | 0x00ffffff);
                        }
                        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, resultRow, width);
                    }
                    succeeded = true;
                }
                finally
                {
                    try
                    {
                        if (resultData != null) result.UnlockBits(resultData);
                    }
                    finally
                    {
                        if (sourceData != null) normalized.UnlockBits(sourceData);
                        if (!succeeded) result.Dispose();
                    }
                }
                return result;
            }
        }

        private void DrawBalance(MazeBankView view)
        {
            Card(12, 108, 336, 104, Color.White, 10);
            Rect(24, 120, 3, 80, Color.FromArgb(194, 0, 34));
            Text("Saldo em conta", 36, 118, .115f, Color.FromArgb(62, 62, 66), false);
            if (view != null && view.WalletAvailable)
            {
                Text("$" + view.Balance.ToString("N2", CurrencyCulture), 33, 138, .225f, Color.FromArgb(15, 15, 18), true);
                string holder = string.IsNullOrWhiteSpace(view.DoctorName) ? "Médico ativo" : Shorten(view.DoctorName, 20);
                Text(holder + "  •  Conta Maze Bank", 36, 181, .092f, Color.FromArgb(80, 80, 84), false);
            }
            else
            {
                Text("Saldo indisponível", 40, 145, .16f, Color.FromArgb(146, 22, 36), true);
                Text("Não foi possível ler esta carteira", 40, 179, .09f, Color.FromArgb(91, 91, 95), false);
            }
            DrawChevron(318, 174);
        }

        private void DrawDecorativeActions()
        {
            string[] labels = { "Transferir", "Pagar\ncontas", "Meus\ncartões", "Recarga\nde celular" };
            for (int i = 0; i < labels.Length; i++)
            {
                int x = 12 + i * 86;
                Card(x, 224, 78, 78, Color.White, 7);
                DrawActionGlyph(i, x + 39, 245);
                string[] rows = labels[i].Split('\n');
                for (int line = 0; line < rows.Length; line++)
                    TextCentered(rows[line], x + 4, (rows.Length == 1 ? 267 : 260) + line * 14,
                        70, 15, .09f, Color.FromArgb(26, 26, 29), false);
            }
        }

        private void DrawTransactions(MazeBankView view, DateTime now)
        {
            bool statement = view.Page == BankPage.Statement;
            int top = statement ? 108 : 314;
            int first = view.FirstTransaction;
            int rowCount = view.RowCount;
            Card(12, top, 336, view.TransactionPanelHeight, Color.White, 10);
            Text(statement ? "Extrato" : "Últimas transações", 22, top + 9, .136f, Color.FromArgb(35, 35, 38), true);
            if (statement && rowCount > 0)
            {
                string count = view.Transactions.Count == 1 ? "1 movimentação" :
                    $"{first + 1}–{first + rowCount} de {view.Transactions.Count}";
                TextCentered(count, 193, top + 9, 146, 25, .095f, Color.DimGray, false);
            }
            if (!view.WalletAvailable)
            {
                Text("Extrato indisponível", 22, top + 40, .115f, Color.FromArgb(148, 22, 36), true);
                Text("Confira o estado da carteira do médico", 22, top + 63, .09f, Color.FromArgb(84, 84, 88), false);
                return;
            }

            for (int row = 0; row < rowCount; row++)
            {
                PhoneWalletEntry entry = view.Transactions[first + row];
                int y = top + 42 + row * 50;
                bool incoming = entry.Amount > 0;
                bool outgoing = entry.Amount < 0;
                Card(24, y, 312, 44, incoming ? Color.FromArgb(231, 244, 234) : Color.FromArgb(250, 232, 234), 9);
                DrawTransactionGlyph(39, y + 22, incoming, outgoing);
                string description = string.IsNullOrWhiteSpace(entry.Description) ? "Movimentação" : entry.Description;
                string amount = FormatAmount(entry.Amount);
                using (var font = new System.Drawing.Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var format = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                {
                    float amountLeft = 326 - canvas.MeasureString(amount, font).Width;
                    canvas.DrawString(description, font, Brushes.Black, new RectangleF(51, y + 4, amountLeft - 55, 20), format);
                    using (var brush = new SolidBrush(incoming ? Color.FromArgb(18, 119, 43) : Color.FromArgb(187, 22, 39)))
                        canvas.DrawString(amount, font, brush, amountLeft, y + 13);
                }
                Text(FormatLocalTime(entry.TimestampUtc, now), 51, y + 23, .086f,
                    Color.FromArgb(76, 76, 80), false);
            }

            if (rowCount == 0)
                Text("Nenhuma transação registrada", 22, top + 51, .105f, Color.FromArgb(84, 84, 88), false);
        }

        private void DrawDecorativeCard(int sectionTop, bool standalone)
        {
            Card(12, sectionTop, 336, standalone ? 246 : 700 - sectionTop, Color.White, 10);
            Text("Meus cartões", 22, sectionTop + 9, .136f, Color.FromArgb(35, 35, 38), true);
            if (!standalone) TextCentered("Ver cartão", 262, sectionTop + 9, 78, 25, .098f, Color.FromArgb(190, 0, 28), false);

            int top = sectionTop + 42;
            var bounds = new RectangleF(38, top, 284, 178);
            using (var shape = RoundedRectangle(bounds, 14))
            using (var red = new LinearGradientBrush(bounds, Color.FromArgb(212, 6, 42), Color.FromArgb(117, 0, 26), 35f))
            using (var accent = new Pen(Color.FromArgb(26, Color.White), 1.1f))
            {
                canvas.FillPath(red, shape);
                var state = canvas.Save();
                canvas.SetClip(shape, CombineMode.Intersect);
                for (int i = 0; i < 12; i++)
                    canvas.DrawEllipse(accent, 180 + i * 6, top - 90 + i * 4, 230, 260);
                canvas.Restore(state);
            }
            if (EnsureHeaderLogo())
                canvas.DrawImage(headerLogo, new RectangleF(55, top + 15, 114, 114f * headerLogo.Height / headerLogo.Width));
            else Text("MAZE BANK", 54, top + 14, .125f, Color.White, true);

            var chip = new RectangleF(56, top + 59, 32, 24);
            using (var chipShape = RoundedRectangle(chip, 5))
            using (var gold = new LinearGradientBrush(chip, Color.FromArgb(255, 233, 157), Color.FromArgb(197, 144, 53), 45f))
            using (var pen = new Pen(Color.FromArgb(144, 103, 40), .8f))
            {
                canvas.FillPath(gold, chipShape);
                canvas.DrawRectangle(pen, 65, top + 65, 14, 12);
                canvas.DrawLine(pen, 56, top + 71, 65, top + 71);
                canvas.DrawLine(pen, 79, top + 71, 88, top + 71);
                canvas.DrawLine(pen, 72, top + 59, 72, top + 65);
                canvas.DrawLine(pen, 72, top + 77, 72, top + 83);
            }
            using (var pen = new Pen(Color.White, 1.6f))
                for (int r = 5; r <= 14; r += 3)
                    canvas.DrawArc(pen, 93 - r, top + 71 - r, r * 2, r * 2, -46, 92);

            for (int group = 0; group < 3; group++)
                for (int dot = 0; dot < 4; dot++)
                    canvas.FillEllipse(Brushes.White, 56 + group * 59 + dot * 11, top + 110, 5, 5);
            Text("1422", 231, top + 98, .145f, Color.White, true);
            Text("LOS SANTOS", 54, top + 139, .084f, Color.White, false);
        }

        private void DrawNavigation(BankPage page)
        {
            Rect(0, 628, 360, 72, Color.White);
            Rect(0, 628, 360, 1, Color.FromArgb(226, 228, 233));
            string[] labels = { "Início", "Extrato", "Cartões", "Perfil" };
            for (int i = 0; i < labels.Length; i++)
            {
                float centerX = 45f + i * 90f;
                bool selected = i == (int)page;
                Color color = selected ? Color.White : Color.FromArgb(62, 62, 66);
                Color selectionBackground = selected ? Color.FromArgb(190, 0, 28) : Color.FromArgb(247, 248, 250);
                Card(centerX - 33, 632, 66, 44, selectionBackground, 7);
                DrawMaterialNavigationIcon(i, centerX, 648, color, selectionBackground);
                TextCentered(labels[i], centerX - 33, 659, 66, 16, .08f,
                    selected ? Color.White : Color.FromArgb(40, 40, 43), false);
            }
        }

        private void DrawMaterialNavigationIcon(int index, float centerX, float centerY,
            Color color, Color cutoutColor)
        {
            using (var pen = new Pen(color, 2f))
            using (var brush = new SolidBrush(color))
            {
                if (index == 0)
                {
                    var house = new[]
                    {
                        new PointF(centerX, Y(centerY - 11)),
                        new PointF(centerX + 12, Y(centerY)),
                        new PointF(centerX + 9, Y(centerY)),
                        new PointF(centerX + 9, Y(centerY + 10)),
                        new PointF(centerX + 3, Y(centerY + 10)),
                        new PointF(centerX + 3, Y(centerY + 3)),
                        new PointF(centerX - 3, Y(centerY + 3)),
                        new PointF(centerX - 3, Y(centerY + 10)),
                        new PointF(centerX - 9, Y(centerY + 10)),
                        new PointF(centerX - 9, Y(centerY)),
                        new PointF(centerX - 12, Y(centerY))
                    };
                    canvas.FillPolygon(brush, house);
                    using (var cutout = new SolidBrush(cutoutColor))
                        canvas.FillRectangle(cutout, centerX - 2, Y(centerY + 4), 4, 6);
                }
                else if (index == 1)
                {
                    using (var path = RoundedRectangle(new RectangleF(centerX - 10, Y(centerY - 11), 20, 22), 2))
                        canvas.DrawPath(pen, path);
                    canvas.DrawLine(pen, centerX - 5, Y(centerY - 5), centerX + 5, Y(centerY - 5));
                    canvas.DrawLine(pen, centerX - 5, Y(centerY), centerX + 5, Y(centerY));
                    canvas.DrawLine(pen, centerX - 5, Y(centerY + 5), centerX + 3, Y(centerY + 5));
                }
                else if (index == 2)
                {
                    using (var path = RoundedRectangle(new RectangleF(centerX - 12, Y(centerY - 8), 24, 16), 3))
                        canvas.DrawPath(pen, path);
                    canvas.DrawLine(pen, centerX - 10, Y(centerY - 2), centerX + 10, Y(centerY - 2));
                }
                else
                {
                    canvas.DrawEllipse(pen, centerX - 5, Y(centerY - 11), 10, 10);
                    canvas.DrawBezier(pen, centerX - 10, Y(centerY + 10),
                        centerX - 10, Y(centerY + 1), centerX + 10, Y(centerY + 1),
                        centerX + 10, Y(centerY + 10));
                }
            }
        }

        private void DrawLogo(float x, float y, float width, float height)
        {
            if (!EnsureLogo())
            {
                Text("M", x + width / 4f, y + height / 4f, .18f, Color.FromArgb(194, 0, 34), true);
                return;
            }
            canvas.DrawImage(logo, new RectangleF(x, Y(y), width, height));
        }

        private bool EnsureLogo()
        {
            if (logo != null) return true;
            try
            {
                string source = Path.Combine(assetDirectory, "phone", "mazebank.png");
                using (var image = Image.FromFile(source)) logo = new Bitmap(image);
                return true;
            }
            catch (Exception error) when (error is IOException || error is ArgumentException ||
                error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException)
            {
                try { log?.Invoke("Maze Bank logo unavailable: " + error.Message); } catch { }
                return false;
            }
        }

        private void DrawProfile(MazeBankView view)
        {
            var ink = Color.FromArgb(35, 35, 38);
            var red = Color.FromArgb(190, 0, 28);
            string name = string.IsNullOrWhiteSpace(view.DoctorName) ? "Médico" : view.DoctorName.Trim();
            Card(12, 108, 336, 174, Color.White, 10);
            Text("Perfil", 22, 117, .136f, ink, true);
            using (var brush = new SolidBrush(red)) canvas.FillEllipse(brush, 149, 144, 62, 62);
            TextCentered(StringInfo.GetNextTextElement(name).ToUpper(LocalCulture), 149, 144, 62, 62, .21f, Color.White, true);
            TextCentered(name, 22, 209, 316, 62, .132f, ink, true);

            Card(12, 294, 336, 314, Color.White, 10);
            Text("Dados da conta", 22, 303, .136f, ink, true);
            string created = view.CreatedUtc?.ToLocalTime().ToString("dd/MM/yyyy", LocalCulture) ?? "Não registrada";
            string[] labels = { "Profissão", "Criação da conta", "Tipo de conta", "Agência" };
            string[] values = { "Médico", created, "Conta corrente", "Maze Bank • Los Santos" };
            for (int i = 0; i < labels.Length; i++)
            {
                int y = 338 + i * 66;
                if (i > 0) Rect(24, y - 6, 312, 1, Color.FromArgb(232, 234, 238));
                Text(labels[i], 23, y, .096f, Color.DimGray, false);
                Text(values[i], 22, y + 19, .116f, ink, true);
            }
        }

        private void DrawChevron(float x, float y)
        {
            using (var pen = new Pen(Color.FromArgb(63, 63, 67), 2.5f))
            {
                canvas.DrawLine(pen, x, Y(y), x + 7, Y(y + 7));
                canvas.DrawLine(pen, x + 7, Y(y + 7), x, Y(y + 14));
            }
        }

        private void DrawActionGlyph(int index, float centerX, float y)
        {
            using (var pen = new Pen(Color.FromArgb(194, 0, 34), 2.1f))
            using (var brush = new SolidBrush(Color.FromArgb(194, 0, 34)))
            {
                if (index == 0)
                {
                    canvas.DrawLine(pen, centerX - 4, Y(y + 8), centerX - 4, Y(y - 8));
                    canvas.DrawLine(pen, centerX + 4, Y(y - 7), centerX + 4, Y(y + 9));
                    canvas.DrawLine(pen, centerX - 4, Y(y - 8), centerX - 8, Y(y - 4));
                    canvas.DrawLine(pen, centerX - 4, Y(y - 8), centerX, Y(y - 4));
                    canvas.DrawLine(pen, centerX + 4, Y(y + 9), centerX, Y(y + 5));
                    canvas.DrawLine(pen, centerX + 4, Y(y + 9), centerX + 8, Y(y + 5));
                }
                else if (index == 1)
                {
                    for (int bar = -10; bar <= 10; bar += 4)
                        canvas.DrawLine(pen, centerX + bar, y - 8, centerX + bar, y + 5);
                    canvas.DrawLine(pen, centerX - 11, y + 9, centerX + 11, y + 9);
                }
                else if (index == 2)
                {
                    using (var path = RoundedRectangle(new RectangleF(centerX - 11, Y(y - 7), 22, 14), 3))
                        canvas.DrawPath(pen, path);
                    canvas.DrawLine(pen, centerX - 9, Y(y - 2), centerX + 9, Y(y - 2));
                }
                else
                {
                    using (var path = RoundedRectangle(new RectangleF(centerX - 7, Y(y - 10), 14, 20), 3))
                        canvas.DrawPath(pen, path);
                    canvas.FillEllipse(brush, centerX - 1, Y(y + 6), 2, 2);
                }
            }
        }

        private void DrawTransactionGlyph(float centerX, float centerY, bool incoming, bool outgoing)
        {
            Color color = incoming ? Color.FromArgb(22, 125, 49) : outgoing ? Color.FromArgb(190, 22, 40) : Color.FromArgb(90, 90, 90);
            using (var brush = new SolidBrush(color))
            using (var font = new System.Drawing.Font("Segoe UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                canvas.DrawString(incoming ? "+" : outgoing ? "−" : "•", font, brush,
                    new RectangleF(centerX - 12, Y(centerY) - 12, 24, 24), format);
            }
        }

        private void Card(float x, float y, float width, float height, Color color, float radius)
        {
            if (radius <= 0f) { Rect(x, y, width, height, color); return; }
            using (var path = RoundedRectangle(new RectangleF(x, Y(y), width, height), radius))
            using (var brush = new SolidBrush(color)) canvas.FillPath(brush, path);
        }

        private void Rect(float x, float y, float width, float height, Color color)
        {
            using (var brush = new SolidBrush(color)) canvas.FillRectangle(brush, x, Y(y), width, height);
        }

        private void Text(string value, float x, float y, float scale, Color color, bool bold)
        {
            float size = Math.Max(8f, scale * 135f);
            using (var font = new System.Drawing.Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
                canvas.DrawString(value ?? string.Empty, font, brush, x, Y(y));
        }

        private void TextCentered(string value, float x, float y, float width, float height,
            float scale, Color color, bool bold)
        {
            float size = Math.Max(8f, scale * 135f);
            using (var font = new System.Drawing.Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                canvas.DrawString(value ?? string.Empty, font, brush,
                    new RectangleF(x, Y(y), width, height), format);
        }

        private static GraphicsPath RoundedRectangle(RectangleF rectangle, float radius)
        {
            float diameter = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static float Y(float fullScreenY) => fullScreenY;

        private static int ScaleAlpha(byte alpha, float value) =>
            (int)Math.Max(0, Math.Min(255, Math.Round(alpha * Math.Max(0f, Math.Min(1f, value)))));

        private static string FormatAmount(int amount)
        {
            string sign = amount > 0 ? "+ " : amount < 0 ? "− " : string.Empty;
            return sign + "$" + Math.Abs((long)amount).ToString("N2", CurrencyCulture);
        }

        private static string FormatLocalTime(DateTime timestampUtc, DateTime now)
        {
            DateTime local = timestampUtc.ToLocalTime();
            DateTime today = now.ToLocalTime().Date;
            if (local.Date == today) return "Hoje, " + local.ToString("HH:mm", LocalCulture);
            if (local.Date == today.AddDays(-1)) return "Ontem, " + local.ToString("HH:mm", LocalCulture);
            return local.ToString("dd/MM/yyyy, HH:mm", LocalCulture);
        }

        private static string Shorten(string value, int maxLength) =>
            string.IsNullOrEmpty(value) || value.Length <= maxLength ? value : value.Substring(0, maxLength - 1) + "…";
    }
}
