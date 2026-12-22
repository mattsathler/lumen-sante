using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using LumenSante.Apps;

namespace LumenSante.Interface
{
    internal static class AgendaArtwork
    {
        private static readonly Color Ink = Color.FromArgb(36, 46, 60), Blue = Color.FromArgb(26, 101, 216),
            Muted = Color.FromArgb(87, 101, 119), Light = Color.FromArgb(231, 240, 255),
            Line = Color.FromArgb(222, 228, 236), White = Color.White;
        private static Color Accent(string category)
        {
            switch (category)
            {
                case "Eventos": return Color.FromArgb(117, 74, 183);
                case "Provas": return Color.FromArgb(193, 58, 76);
                case "Oficina": return Color.FromArgb(175, 85, 16);
                case "Plantões": return Color.FromArgb(0, 125, 103);
                default: return Blue;
            }
        }
        private static Color Tone(AgendaEvent e) => e.Status == AgendaStatus.Cancelled || e.Status == AgendaStatus.Missed || e.Status == AgendaStatus.Declined || e.Status == AgendaStatus.Waived
            ? Muted : Accent(e.Category);
        private static string State(AgendaEvent e) => new[] { "Agendado", "Concluído", "Cancelado", "Em andamento", "Recusado", "Entrada encerrada", "Já cursada de manhã", "Falta" }[(int)e.Status];
        private static string Time(AgendaEvent e) => e.AllDay ? "Dia inteiro" :
            e.Start.ToString("HH:mm") + (e.Start == e.End ? "" : " – " + e.End.ToString("HH:mm"));
        private static string Date(DateTime day, string pattern) => day.ToString(pattern, AgendaView.Pt).TrimEnd('.');

        internal static Bitmap Needle(int days)
        {
            int width = 308 / days;
            var image = new Bitmap(512, 32);
            using (var g = Graphics.FromImage(image))
            using (var red = new SolidBrush(Color.FromArgb(236, 42, 64)))
            {
                g.ScaleTransform(512f / (width + 5), 2f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillRectangle(Brushes.White, 5, 6, width, 4);
                g.FillEllipse(Brushes.White, 0, 3, 10, 10);
                g.FillRectangle(red, 5, 7, width, 2);
                g.FillEllipse(red, 1, 4, 8, 8);
            }
            return image;
        }

        internal static Bitmap Render(AgendaView v, DateTime? previewTime = null)
        {
            var bitmap = new Bitmap(512, 1024);
            using (var g = Graphics.FromImage(bitmap))
            using (var screen = PhoneFrameArtwork.Screen())
            using (var pen = new Pen(Line))
            {
                g.ScaleTransform(512f / 360, 1024f / 700);
                g.SetClip(screen);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                void Box(int x, int y, int w, int h, Color color, int radius = 9)
                {
                    using (var brush = new SolidBrush(color))
                    {
                        if (Math.Min(w, h) < 5 || radius == 0) g.FillRectangle(brush, x, y, w, h);
                        else using (var path = PhoneFrameArtwork.Rounded(new RectangleF(x, y, w, h), Math.Min(radius, Math.Min(w, h) / 2)))
                            g.FillPath(brush, path);
                    }
                }
                void Text(string text, int x, int y, int w, int h, int size, Color color,
                    bool bold = false, bool center = false, bool wrap = false, bool strike = false)
                {
                    using (var font = new Font("Segoe UI", size, (bold ? FontStyle.Bold : FontStyle.Regular) |
                        (strike ? FontStyle.Strikeout : FontStyle.Regular), GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(color))
                    using (var format = new StringFormat { Alignment = center ? StringAlignment.Center : StringAlignment.Near,
                        LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter,
                        FormatFlags = wrap ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap })
                        g.DrawString(text, font, brush, new RectangleF(x, y, w, h), format);
                }
                void Center(string label, int x, int y, int w, int h, int size, Color color) =>
                    Text(label, x, y, w, h, size, color, true, true);
                Box(0, 0, 360, 700, White, 0);
                Box(0, 0, 360, 38, Ink, 0);
                PhoneFrameArtwork.DrawIsland(g);
                bool calendar = v.Panel == AgendaPanel.Calendar || v.Panel == AgendaPanel.Month;
                if (calendar)
                {
                    for (int i = 0; i < 3; i++) Box(19, 56 + 7 * i, 22, 2, Ink);
                    Text(AgendaView.Pt.TextInfo.ToTitleCase(Date(v.Date, "MMMM")) + " " + v.Date.Year + " ▾",
                        57, 39, 163, 49, 18, Ink, true);
                    using (var lens = new Pen(Ink, 2.4f))
                    {
                        g.DrawEllipse(lens, 232, 54, 15, 15);
                        g.DrawLine(lens, 245, 67, 252, 74);
                    }
                    Box(273, 46, 71, 35, Light, 17);
                    Center("Hoje", 273, 46, 71, 35, 15, Blue);
                    Center("‹", 7, 83, 43, 44, 28, Ink);
                    Center("›", 310, 83, 43, 44, 28, Ink);
                    string caption = v.Query != "" || v.Category != null ? (v.Category ?? "Busca") + "  " + v.Query + "  ×" :
                        AgendaView.Modes[(int)v.Mode] + "   ·   " + Date(v.Date, "ddd dd MMM");
                    Center(caption, 50, 89, 260, 38, 15, Blue);
                    g.DrawLine(pen, 0, 128, 360, 128);
                    Center(v.Warning, 12, 652, 336, 23, 12, Muted);
                }
                else
                {
                    Center("‹", 8, 37, 44, 48, 30, Ink);
                    Text(v.Panel == AgendaPanel.Search ? "Buscar na agenda" : v.Panel == AgendaPanel.Menu ? "Agenda" : "Detalhes",
                        58, 39, 283, 49, 20, Ink, true);
                    g.DrawLine(pen, 0, 89, 360, 89);
                }

                if (v.Panel == AgendaPanel.Detail)
                {
                    var e = v.Selected;
                    Box(22, 114, 15, 15, Tone(e), 5);
                    Text(e.Category + "   ·   " + State(e), 48, 100, 290, 42, 15, Tone(e), true);
                    Text(e.Title, 23, 144, 314, 84, 23, Ink, true, false, true, e.Status == AgendaStatus.Waived);
                    Text(Date(e.Start, "dddd, dd MMM yyyy"), 24, 241, 312, 32, 17, Ink, true);
                    var last = e.AllDay ? e.End.AddDays(-1) : e.End;
                    Text(Time(e) + (last.Date > e.Start.Date ? " · até " + Date(last, "dd MMM yyyy") : ""),
                        24, 276, 312, 31, 16, Muted, strike: e.Status == AgendaStatus.Waived);
                    Text(e.Location == "" ? "Local não informado" : e.Location, 24, 316, 312, 55, 16, Ink, false, false, true);
                    g.DrawLine(pen, 24, 385, 336, 385);
                    Text(e.Description, 24, 393, 312, 174, 16, Muted, false, false, true);
                    var route = AgendaApp.Route(e.Target);
                    if (route.app != null)
                    {
                        Box(24, 590, 312, 54, Light, 26);
                        Center(route.app == "lshp" ? "Abrir LSHP" : route.app == "ride4u" ? "Abrir Ride4U" : "Abrir ULSA", 24, 590, 312, 54, 16, Blue);
                    }
                    else Center("Sem destino disponível", 24, 590, 312, 54, 14, Muted);
                }
                else if (v.Panel == AgendaPanel.Search)
                {
                    Box(17, 110, 326, 54, Light, 24);
                    Text(v.Query == "" ? "Evento, curso ou local" : v.Query, 33, 110, 294, 54, 17, Ink);
                    Center(v.Matches.Count() + " resultados", 25, 173, 310, 53, 16, Blue);
                    Center("Pesquisa em todas as datas", 20, 222, 320, 40, 14, Muted);
                    for (int r = 0; r < 4; r++)
                    {
                        string row = AgendaView.Keys[r];
                        for (int i = 0; i < row.Length; i++)
                        {
                            int x = 180 - row.Length * 17 + 34 * i, y = 304 + r * 48;
                            Box(x + 2, y + 2, 30, 43, Light);
                            Center(row[i].ToString(), x, y, 34, 48, 16, Ink);
                        }
                    }
                    Center("Limpar", 0, 500, 100, 50, 15, Blue);
                    Box(100, 500, 160, 50, Light);
                    Center("Espaço", 100, 500, 160, 50, 15, Ink);
                    Center("Apagar", 260, 500, 100, 50, 15, Blue);
                    Box(24, 573, 312, 58, Blue, 28);
                    Center("Ver resultados", 24, 573, 312, 58, 17, White);
                }
                else if (v.Panel == AgendaPanel.Menu)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        int y = 96 + 48 * i;
                        if ((int)v.Mode == i) Box(10, y + 2, 340, 44, Light, 22);
                        int columns = new[] { 1, 1, 3, 5, 4 }[i];
                        int rows = i == 0 || i == 4 ? 3 : 1;
                        for (int a = 0; a < columns; a++)
                            for (int b = 0; b < rows; b++)
                                Box(28 + a * 25 / columns, y + 14 + b * 21 / rows, 25 / columns - 2, 21 / rows - 2, Blue, 2);
                        Text(AgendaView.Modes[i], 72, y, 250, 48, 17, Ink, true);
                    }
                    Text("FILTRAR POR CATEGORIA", 25, 339, 310, 37, 13, Muted, true);
                    int row = 0;
                    foreach (var cat in new string[] { null }.Concat(v.Categories.Skip(v.FilterOffset).Take(5)))
                    {
                        int y = 377 + row++ * 44;
                        Box(29, y + 13, 18, 18, Accent(cat), 9);
                        Text(cat ?? "Todas", 72, y, 216, 44, 16, Ink);
                        if (cat == v.Category) Center("✓", 291, y, 46, 44, 21, Blue);
                    }
                }
                else if (v.Mode == AgendaMode.List)
                {
                    var items = v.Rows;
                    if (items.Length == 0) Center("Nenhum compromisso", 18, 295, 324, 84, 19, Muted);
                    int row = 0;
                    DateTime previous = default;
                    foreach (var e in items.Skip(v.Offset).Take(6))
                    {
                        int y = 130 + row++ * 86;
                        if (previous != e.Start.Date)
                        {
                            previous = e.Start.Date;
                            bool today = previous == v.Today;
                            Center(Date(previous, "ddd").ToUpperInvariant(), 6, y + 4, 59, 21, 12, today ? Blue : Muted);
                            if (today) Box(19, y + 26, 33, 33, Blue, 16);
                            Center(previous.Day.ToString(), 6, y + 24, 59, 36, 20, today ? White : Ink);
                            Center(Date(previous, "MMM"), 6, y + 57, 59, 20, 12, Muted);
                        }
                        Box(69, y + 5, 276, 76, Tone(e), 11);
                        bool waived = e.Status == AgendaStatus.Waived;
                        Text(e.Title, 80, y + 8, 254, 37, 15, White, true, false, true, waived);
                        Text(Time(e), 80, y + 46, 100, 28, 14, White, strike: waived);
                        Text(e.Status == AgendaStatus.Scheduled ? e.Category : State(e), 182, y + 46, 152, 28, 13, White);
                    }
                    if (items.Length > 6) Box(351, 133 + v.Offset * 510 / items.Length, 3, 3060 / items.Length, Line);
                }
                else
                {
                    int width = 308 / v.Days;
                    for (int i = 0; i < v.Days; i++)
                    {
                        int x = 43 + i * width;
                        var day = v.First.AddDays(i);
                        Center(Date(day, "ddd"), x, 129, width, 17, 11, Muted);
                        Center(day.Day.ToString(), x, 144, width, 23, 16, day == v.Today ? Blue : Ink);
                        g.DrawLine(pen, x, 166, x, 652);
                    }
                    Center("Dia", 2, 170, 39, 27, 11, Muted);
                    int firstHour = v.GridHour, hours = v.VisibleHours;
                    double hourHeight = v.HourHeight;
                    for (int i = 0; i < hours; i++)
                    {
                        int y = AgendaView.GridTop + (int)Math.Round(i * hourHeight);
                        Center((firstHour + i).ToString("00") + "h", 1, y - 10, 40, 20, 12, Muted);
                        g.DrawLine(pen, 43, y, 351, y);
                    }
                    if (v.Mode == AgendaMode.Day && !v.OnDay(v.Date).Any())
                    {
                        Box(59, 376, 276, 54, Light, 18);
                        Center(v.Query == "" && v.Category == null ? "Sem compromissos neste dia" : "Sem resultados neste dia",
                            59, 376, 276, 54, 15, Muted);
                    }
                    foreach (var b in v.Blocks())
                    {
                        bool waived = b.item.Status == AgendaStatus.Waived;
                        Box(b.x + 1, b.y, b.w, b.h, Tone(b.item), 5);
                        if (b.h <= 14 || b.w <= 12) continue;
                        if (b.w < 65)
                        {
                            string label = b.item.Category;
                            if (b.w < 36) label = label.Substring(0, 1);
                            else if (label.Length > 6) label = label.Substring(0, 4) + ".";
                            Text(label, b.x + 1, b.y, b.w, Math.Min(36, b.h), 10, White, true, true, strike: waived);
                        }
                        else if (b.w >= 160 && b.h >= 65)
                        {
                            Text(b.item.Title, b.x + 10, b.y + 5, b.w - 17, 28, 16, White, true, strike: waived);
                            Text(Time(b.item), b.x + 10, b.y + 33, b.w - 17, 24, 14, White, strike: waived);
                            if (b.h >= 94) Text(waived || b.item.Status == AgendaStatus.Missed ? State(b.item) : b.item.Location, b.x + 10, b.y + 57, b.w - 17, 25, 14, White);
                        }
                        else
                            Text(b.item.Title + (b.item.AllDay ? "" : "  " + Time(b.item)),
                                b.x + 3, b.y, b.w - 5, Math.Min(85, b.h), 13, White, true, false, true, waived);
                    }
                }
                if (previewTime.HasValue && v.NeedleY(previewTime.Value) is float needleY)
                {
                    int width = 308 / v.Days;
                    using (var needle = Needle(v.Days))
                        g.DrawImage(needle, 38 + (previewTime.Value.Date - v.First).Days * width, needleY - 8, width + 5, 16);
                }
                if (v.Panel == AgendaPanel.Month)
                {
                    Box(0, 88, 360, 612, Color.FromArgb(76, 24, 32, 48), 0);
                    Box(14, 88, 332, 317, White, 18);
                    Center("‹", 22, 89, 48, 43, 27, Blue);
                    Center("›", 290, 89, 48, 43, 27, Blue);
                    Center(AgendaView.Pt.TextInfo.ToTitleCase(Date(v.Month, "MMMM yyyy")), 75, 89, 210, 44, 17, Ink);
                    var events = v.Matches.ToArray();
                    for (int i = 0; i < 42; i++)
                    {
                        int x = AgendaView.MonthLeft + i % 7 * AgendaView.CellWidth;
                        int y = AgendaView.MonthTop + i / 7 * AgendaView.CellHeight;
                        var day = v.MonthFirst.AddDays(i);
                        if (i < 7) Center(Date(day, "ddd").ToUpperInvariant(), x, 132, 44, 30, 11, Muted);
                        if (day == v.Date || day == v.Today)
                            Box(x + 7, y, 30, 30, day == v.Date ? Blue : Light, 15);
                        Center(day.Day.ToString(), x, y, 44, 30, 14, day == v.Date ? White :
                            day == v.Today ? Blue : day.Month == v.Month.Month ? Ink : Color.SlateGray);
                        var colors = events.Where(e => e.On(day)).Select(Tone).Distinct().Take(3).ToArray();
                        for (int j = 0; j < colors.Length; j++)
                            Box(x + 20 + j * 6 - (colors.Length - 1) * 3, y + 31, 4, 4, colors[j]);
                    }
                }
            }
            return bitmap;
        }
    }
}
