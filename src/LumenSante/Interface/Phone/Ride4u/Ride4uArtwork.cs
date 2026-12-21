using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using LumenSante.Apps.Ride4u;
using static LumenSante.Apps.Ride4u.Ride4uView;

namespace LumenSante.Interface
{
    internal static class Ride4uArtwork
    {
        private static readonly Color Navy = Color.FromArgb(8, 30, 48);
        private static readonly Color Orange = Color.FromArgb(255, 162, 35);
        private static readonly Color Muted = Color.FromArgb(75, 96, 115);
        private static readonly Color Paper = Color.FromArgb(241, 245, 248);
        private static readonly string[] Tabs = { "Loja", "Frota", "Oficina" };
        private static readonly string[] Icons = { "shopping_cart", "directions_car", "build" };

        internal static Bitmap Render(Ride4uView view, Image header,
            IReadOnlyDictionary<string, Image> icons)
        {
            var bitmap = new Bitmap(512, 1024, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            using (var screen = PhoneFrameArtwork.Screen())
            {
                g.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SetClip(screen);
                g.FillRectangle(Brushes.White, 0, 0, 360, 700);
                using (var brush = new SolidBrush(Paper)) g.FillRectangle(brush, 0, 105, 360, NavTop - 105);
                using (var brush = new SolidBrush(Navy)) g.FillRectangle(brush, 0, 0, 360, 105);
                PhoneFrameArtwork.DrawIsland(g);
                if (header != null) g.DrawImage(header, new Rectangle(Inset, 38, 168, 55));
                else Label(g, "Ride4U", Inset, 66, 165, 24, Orange);
                string balance = view.WalletAvailable ? "$" + view.Balance.ToString("N0") : "Indisponível";
                int balanceFontSize = balance.Length > 10 ? 13 : 16;
                float measuredBalanceWidth;
                using (var font = new Font("Segoe UI Semibold", balanceFontSize, FontStyle.Regular, GraphicsUnit.Pixel))
                    measuredBalanceWidth = g.MeasureString(balance, font).Width;
                int balanceWidth = Math.Max(52, Math.Min(96, (int)Math.Ceiling(measuredBalanceWidth) + 4));
                int balanceLeft = 342 - balanceWidth;
                Icon(g, icons, "account_balance_wallet", balanceLeft - 30, 55, 22, Orange);
                Label(g, balance, balanceLeft, 66, balanceWidth, balanceFontSize, Color.White, StringAlignment.Far);

                if (view.Tab == Ride4uTab.Workshop) Workshop(g, view.SelectedVehicle);
                else Vehicles(g, view);
                Actions(g, view, icons);
                for (int i = 0; i < Tabs.Length; i++)
                {
                    int center = i * TabWidth + TabWidth / 2;
                    bool selected = (int)view.Tab == i;
                    Color color = selected ? Navy : Muted;
                    if (selected) Fill(g, new Rectangle(center - 24, NavTop, 48, 4), Orange, 2);
                    Icon(g, icons, Icons[i], center - 12, NavTop + 11, 24, color);
                    Label(g, Tabs[i], center - 55, NavTop + 49, 110, 14, color, StringAlignment.Center);
                }
            }
            return bitmap;
        }

        private static void Vehicles(Graphics g, Ride4uView view)
        {
            bool store = view.Tab == Ride4uTab.Store;
            int count = store ? view.Offers.Length : view.Fleet.Length;
            if (store) StoreCategories(g, view.StoreCategory);
            else Label(g, "Minha frota", Inset, 135, 248, 21, Navy);
            if (count == 0)
            {
                Label(g, store ? "Nenhuma oferta no momento." : "Sua frota está vazia.", Inset, 200, Width, 15, Muted);
                return;
            }
            for (int row = 0; row < Math.Min(Rows, count); row++)
            {
                int top = ListTop + row * RowPitch;
                Fill(g, new Rectangle(Inset, top, Width, RowHeight), Color.White, 12);
                Label(g, "Carregando…", 180, top + RowHeight / 2, 220, 14, Muted, StringAlignment.Center);
            }
        }

        private static void StoreCategories(Graphics g, Ride4uStoreCategory selected)
        {
            string[] labels = { "Carros Usados", "Carros Novos", "Motos" };
            for (int i = 0; i < labels.Length; i++)
            {
                int left = StoreCategoryLeft + i * StoreCategoryWidth;
                bool active = (int)selected == i;
                Color color = active ? Navy : Muted;
                int labelWidth = i == 2 ? 66 : StoreCategoryWidth;
                Label(g, labels[i], left, 140, labelWidth, 12, color, StringAlignment.Center);
                if (active)
                {
                    int underlineLeft = left + (i == 2 ? 5 : 12);
                    int underlineWidth = i == 2 ? 56 : StoreCategoryWidth - 24;
                    Fill(g, new Rectangle(underlineLeft, StoreCategoryBottom - 3, underlineWidth, 3), Orange, 2);
                }
            }
        }

        private static Bitmap Layer(int width, int height, int logicalWidth, int logicalHeight, Action<Graphics> draw)
        {
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.ScaleTransform(width / (float)logicalWidth, height / (float)logicalHeight);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                draw(g);
            }
            return bitmap;
        }

        internal static Bitmap Card(Ride4uOffer offer, Ride4uVehicle car) =>
            Layer(512, 128, Width, RowHeight, g =>
            {
                Fill(g, new Rectangle(0, 0, Width, RowHeight), Color.White, 12);
                Label(g, offer?.Name ?? car.Name, 114, 14, 109, 15, Navy);
                string state = offer != null ? (offer.Used ? "Usado" : "Novo") :
                    car.InService ? "Na oficina" : car.Active ? "Ativo" : car.State;
                Label(g, state, 223, 14, 90, 12, Muted, StringAlignment.Far);
                Label(g, "Motor  " + Percent(offer?.Engine ?? car.Engine), 114, 36, 115, 12, Muted);
                Label(g, "Carroceria  " + Percent(offer?.Body ?? car.Body), 114, 54, 115, 12, Muted);
                Label(g, "$" + (offer?.Price ?? car.SaleValue).ToString("N0"), 230, 45, 83, 15, Navy, StringAlignment.Far);
            });

        internal static Bitmap SelectionBorder() => Layer(512, 128, Width, RowHeight, g =>
            Fill(g, new Rectangle(1, 1, Width - 2, RowHeight - 2), Color.Transparent, 11, true));

        internal static Bitmap Counter(int index, int count) => Layer(128, 64, 76, 32, g =>
            Label(g, $"{index + 1} / {count}", 0, 16, 76, 14, Muted, StringAlignment.Far));

        internal static Bitmap Thumbnail(Image source) => Layer(256, 128, 96, 56, g =>
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Photo(g, source, new Rectangle(0, 0, 96, 56));
        });

        private static void Workshop(Graphics g, Ride4uVehicle car)
        {
            Label(g, "Serviços", Inset, 135, Width, 22, Navy);
            if (car == null)
            {
                Label(g, "Escolha um veículo na Frota.", Inset, 200, Width, 16, Muted);
                return;
            }
            Fill(g, new Rectangle(Inset, ListTop, Width, 183), Color.White, 12);
            Label(g, car.Name, 156, 193, 172, 19, Navy);
            Label(g, car.InService ? "Na oficina" : car.Active ? "Veículo ativo" : "Na frota", 156, 219, 172, 14, Muted);
            Condition(g, "Motor", car.Engine, 260);
            Condition(g, "Carroceria", car.Body, 304);
            Fill(g, new Rectangle(Inset, 358, Width, 117), Color.White, 12);
            Label(g, car.InService ? "Serviço em andamento" : car.Active ? "Reparo presencial" : "Reparo remoto",
                30, 381, 232, 17, Navy);
            if (!car.InService)
                Label(g, "$" + Ride4uVehicle.RepairPrice, 264, 381, 65, 17, Navy, StringAlignment.Far);
            string detail = car.InService ? "O veículo volta à frota assim que o serviço terminar." :
                car.Active ? "Estacione em La Mesa ou East Joshua Road, em Sandy Shores, e saia do veículo." :
                "A oficina recolhe e devolve o veículo. Ele fica fora de uso durante o reparo.";
            Block(g, detail, new RectangleF(30, 394, 300, 49), 14, Muted);
            if (!car.InService) Label(g, "Prazo de 1 a 6 horas", 30, 456, 300, 14, Navy);
        }

        private static void Condition(Graphics g, string name, float value, int y)
        {
            Label(g, name, 30, y, 190, 15, Navy);
            Label(g, Percent(value), 240, y, 90, 15, Navy, StringAlignment.Far);
            Fill(g, new Rectangle(30, y + 14, 300, 6), Paper, 3);
            int width = Math.Min(300, Math.Max(0, (int)Math.Round(value * .3)));
            if (width > 1) Fill(g, new Rectangle(30, y + 14, width, 6), Orange, Math.Min(width / 2f, 3));
        }

        internal static Bitmap FleetButton(string text) => Layer(256, 64, Half, ActionHeight, g =>
        {
            Fill(g, new Rectangle(0, 0, Half, ActionHeight), Orange, 12);
            Label(g, text, 0, ActionHeight / 2, Half, 17, Navy, StringAlignment.Center);
        });

        private static void Actions(Graphics g, Ride4uView view, IReadOnlyDictionary<string, Image> icons)
        {
            void Button(int x, int width, string title, Color background, Color foreground, string icon = null)
            {
                Fill(g, new Rectangle(x, ActionTop, width, ActionHeight), background, 12);
                int offset = icon == null ? 0 : 14;
                if (icon != null) Icon(g, icons, icon, 132, ActionTop + 12, 22, foreground);
                Label(g, title, x + offset, ActionTop + ActionHeight / 2, width, 17, foreground, StringAlignment.Center);
            }

            if (view.Tab == Ride4uTab.Store && view.SelectedOffer != null)
                Button(Inset, Width, "Comprar", Orange, Navy, "shopping_cart");
            else if (view.Tab == Ride4uTab.Fleet && view.SelectedVehicle != null)
            {
                Button(Right, Half, "Vender", Navy, Color.White);
            }
            else if (view.Tab == Ride4uTab.Workshop && view.SelectedVehicle?.InService == false)
                Button(Inset, Width, "Reparar", Orange, Navy);
        }

        private static void Icon(Graphics g, IReadOnlyDictionary<string, Image> icons, string key,
            int x, int y, int size, Color color)
        {
            if (!icons.TryGetValue(key, out var image)) return;
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(new ColorMatrix
                {
                    Matrix00 = 0, Matrix11 = 0, Matrix22 = 0,
                    Matrix40 = color.R / 255f, Matrix41 = color.G / 255f, Matrix42 = color.B / 255f
                });
                g.DrawImage(image, new Rectangle(x, y, size, size), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        private static void Photo(Graphics g, Image image, Rectangle bounds)
        {
            if (image == null) return;
            var state = g.Save();
            using (var clip = PhoneFrameArtwork.Rounded(bounds, 8))
            {
                g.SetClip(clip, CombineMode.Intersect);
                g.DrawImage(image, bounds);
            }
            g.Restore(state);
        }

        private static void Fill(Graphics g, Rectangle bounds, Color color, float radius, bool selected = false)
        {
            using (var path = PhoneFrameArtwork.Rounded(bounds, radius))
            using (var brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
                if (selected) using (var pen = new Pen(Orange, 2)) g.DrawPath(pen, path);
            }
        }

        private static string Percent(float value) => Math.Max(0, Math.Min(100, (int)Math.Round(value / 10f))) + "%";

        private static void Label(Graphics g, string text, int x, int y, int width, int size, Color color,
            StringAlignment alignment = StringAlignment.Near)
        {
            Block(g, text, new RectangleF(x, y - size, width, size * 2), size, color, alignment, false);
        }

        private static void Block(Graphics g, string text, RectangleF bounds, int size, Color color,
            StringAlignment alignment = StringAlignment.Near, bool wrap = true)
        {
            using (var font = new Font(wrap ? "Segoe UI" : "Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat
            {
                Alignment = alignment, LineAlignment = StringAlignment.Center,
                FormatFlags = wrap ? 0 : StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter
            })
                g.DrawString(text ?? "", font, brush, bounds, format);
        }
    }
}
