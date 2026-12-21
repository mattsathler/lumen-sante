using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using LumenSante.Academics;
using LumenSante.Apps.Ulsa;

namespace LumenSante.Interface
{
    internal static class PortalArtwork
    {
        internal static readonly Color Navy = Color.FromArgb(5, 34, 61);
        private static readonly Color Blue = Color.FromArgb(18, 62, 98);
        private static readonly Color Muted = Color.FromArgb(67, 90, 110);
        private static readonly Color Gold = Color.FromArgb(255, 193, 48);
        private static readonly Color Paper = Color.FromArgb(242, 245, 249);
        private static readonly Color White = Color.White;
        private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");

        private static readonly (string Section, string Title, string Body)[] News =
        {
            ("Estacionamento", "O gramado não é uma vaga",
                "A Reitoria agradece ao dono do Blista que estacionou no jardim de Anatomia. A turma já identificou quatro tipos de pneu e nenhuma espécie de grama. O guincho fará a próxima aula."),
            ("Alimentação", "O mistério do prato do dia",
                "O bandejão encerrou a parceria com o Cluckin’ Bell depois que uma amostra do almoço foi aceita no programa de iniciação científica. A partir de segunda, ela recebe bolsa."),
            ("Biblioteca", "Silêncio até no Lifeinvader",
                "A sala de estudos ganhou isolamento acústico. Agora você pode ignorar seus colegas com a mesma qualidade que já oferece a eles no Lifeinvader. Chamadas no viva-voz continuam sendo uma prova oral para a qual ninguém se inscreveu.")
        };

        private enum Icon { Home, Cap, Calendar, Event, Person, Form, Campus, Menu }

        private static void DrawIcon(Graphics g, Icon icon, float x, float y, float size, Color color)
        {
            var state = g.Save();
            g.TranslateTransform(x - size / 2, y - size / 2);
            g.ScaleTransform(size / 24, size / 24);
            using (var p = new Pen(color, 1.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                switch (icon)
                {
                    case Icon.Home:
                        g.DrawLines(p, new[] { new Point(2, 11), new Point(12, 2), new Point(22, 11) });
                        g.DrawLines(p, new[] { new Point(5, 9), new Point(5, 21), new Point(10, 21), new Point(10, 14),
                            new Point(14, 14), new Point(14, 21), new Point(19, 21), new Point(19, 9) });
                        break;
                    case Icon.Cap:
                        g.DrawPolygon(p, new[] { new Point(1, 8), new Point(12, 3), new Point(23, 8), new Point(12, 13) });
                        g.DrawLines(p, new[] { new Point(5, 10), new Point(5, 17), new Point(12, 20), new Point(19, 17), new Point(19, 10) });
                        g.DrawLine(p, 22, 9, 22, 15);
                        break;
                    case Icon.Calendar:
                        g.DrawRectangle(p, 3, 5, 18, 16);
                        g.DrawLine(p, 3, 10, 21, 10);
                        g.DrawLine(p, 7, 2, 7, 7);
                        g.DrawLine(p, 17, 2, 17, 7);
                        g.DrawLine(p, 7, 15, 11, 15);
                        break;
                    case Icon.Event:
                        g.DrawRectangle(p, 3, 5, 18, 16);
                        g.DrawLine(p, 3, 10, 21, 10);
                        g.DrawLine(p, 7, 2, 7, 7);
                        g.DrawLine(p, 17, 2, 17, 7);
                        g.DrawEllipse(p, 10, 13, 4, 4);
                        break;
                    case Icon.Person:
                        g.DrawEllipse(p, 8, 2, 8, 8);
                        g.DrawArc(p, 4, 13, 16, 16, 180, 180);
                        break;
                    case Icon.Form:
                        g.DrawRectangle(p, 5, 3, 14, 18);
                        g.DrawLine(p, 9, 8, 15, 8);
                        g.DrawLine(p, 9, 12, 15, 12);
                        g.DrawLine(p, 9, 16, 12, 16);
                        break;
                    case Icon.Campus:
                        g.DrawPolygon(p, new[] { new Point(2, 8), new Point(12, 2), new Point(22, 8) });
                        for (int i = 6; i <= 18; i += 4) g.DrawLine(p, i, 11, i, 17);
                        g.DrawLine(p, 3, 20, 21, 20);
                        break;
                    case Icon.Menu:
                        for (int i = 6; i <= 18; i += 6) g.DrawLine(p, 3, i, 21, i);
                        break;
                }
            }
            g.Restore(state);
        }

        internal static void FillBand(Graphics g, int top, int bottom)
        {
            // Extend past the screen clip so antialiasing cannot expose the paper at either edge.
            using (var brush = new SolidBrush(Navy))
                g.FillRectangle(brush, -1, top, 362, bottom - top);
        }

        internal static void DrawHeader(Graphics g, UlsaView view, Image header)
        {
            FillBand(g, 0, UlsaView.HeaderHeight);
            if (view.Screen == Portal.Home) DrawIcon(g, Icon.Menu, 28, 70, 23, White);
            if (header != null) g.DrawImage(header, new Rectangle(78, 36, 204, 68));
            else
            {
                using (var font = new Font("Segoe UI Semibold", 23, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(Gold))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("ULSA", font, brush, new PointF(180, 70), format);
            }
        }

        internal static Bitmap Render(UlsaView view, Image campus)
        {
            var bitmap = new Bitmap(512, 1024);
            using (var g = Graphics.FromImage(bitmap))
            using (var clip = PhoneFrameArtwork.Screen())
            {
                g.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SetClip(clip);

                void Box(int x, int y, int w, int h, Color color, int radius = 0)
                {
                    using (var fill = new SolidBrush(color))
                    {
                        if (radius == 0) g.FillRectangle(fill, x, y, w, h);
                        else using (var path = PhoneFrameArtwork.Rounded(new RectangleF(x, y, w, h), radius))
                            g.FillPath(fill, path);
                    }
                }

                void Label(string text, int x, int y, int size, Color color, bool center = false, string face = "Segoe UI Semibold")
                {
                    using (var font = new Font(face, size, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(color))
                    using (var format = new StringFormat { Alignment = center ? StringAlignment.Center : StringAlignment.Near,
                        LineAlignment = StringAlignment.Center })
                        g.DrawString(text, font, brush, new PointF(x, y), format);
                }

                void Body(string text, int x, int y, int w, int h, int size, Color color, bool bold = false)
                {
                    using (var font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(color))
                    using (var format = new StringFormat { Trimming = StringTrimming.EllipsisWord, FormatFlags = StringFormatFlags.LineLimit })
                        g.DrawString(text, font, brush, new RectangleF(x, y, w, h), format);
                }

                void Banner()
                {
                    Box(0, 105, 360, 120, Blue);
                    if (campus != null) g.DrawImage(campus, new Rectangle(0, 105, 360, 120));
                    using (var shade = new LinearGradientBrush(new Rectangle(0, 105, 236, 120), Navy, Color.FromArgb(0, Navy), 0f) { WrapMode = WrapMode.TileFlipX })
                        g.FillRectangle(shade, 0, 105, 236, 120);
                    Box(0, 222, 360, 3, Gold);
                }

                Portal screen = view.Screen;
                bool active = view.Active != null;
                string courses = active ? "Meu curso" : "Cursos";
                string agenda = active ? "Agenda" : "Horários";
                Box(0, 35, 360, 665, Paper);

                if (screen == Portal.Home)
                {
                    Banner();
                    Label("Boas-vindas à", 16, 130, 18, White);
                    Label("ULSA", 13, 165, 38, Gold, false, "Georgia");
                    Label("Campus de Richman", 16, 201, 14, White);
                    string[] names = { courses, agenda, active ? "Matrícula" : "Perfil", "Campus" };
                    Icon[] icons = { Icon.Cap, Icon.Calendar, active ? Icon.Form : Icon.Person, Icon.Campus };
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 12 + 85 * i;
                        Box(x, 240, 81, 79, Color.FromArgb(220, 226, 233), 13);
                        Box(x, 237, 81, 79, i == 0 ? Navy : White, 13);
                        DrawIcon(g, icons[i], x + 40, 263, 28, i == 0 ? Gold : Navy);
                        Label(names[i], x + 40, 295, 14, i == 0 ? White : Navy, true);
                    }

                    Box(12, 330, 336, 97, Blue, 14);
                    if (active)
                    {
                        var next = view.Dates[0];
                        Box(23, 346, 53, 64, Gold, 10);
                        Label(next.ToString("dd"), 49, 366, 23, Navy, true);
                        Label(next.ToString("MMM", Pt).TrimEnd('.').ToUpper(Pt), 49, 392, 14, Navy, true);
                        Label($"{view.Course.Title}   •   {view.Progress}/{view.Course.Duration}", 86, 348, 14, Gold);
                        Body(view.Course.Lessons[view.Progress].Title, 86, 359, 235, 43, 15, White, true);
                        Label(view.EntryOpen ? $"Entrada até {next.Hour:00}h30" : $"Próxima aula às {next.Hour:00}h", 86, 409, 14, White);
                    }
                    else
                    {
                        Label(view.Enrollments.Length == Course.Catalog.Count && !view.Paused.Any(p => p) ?
                            "Formação concluída" : "Especializações em Medicina", 24, 355, 19, Gold);
                        Body(view.Error ?? (view.Enrollments.Length == Course.Catalog.Count && !view.Paused.Any(p => p) ?
                            "Você concluiu os cinco cursos da ULSA. Consulte seu histórico no perfil." : view.Paused.Any(v => v) ? "Retome uma matrícula ou escolha uma nova especialização." :
                            "Explore os cursos do campus e faça sua matrícula pelo celular."), 24, 374, 290, 45, 15, White);
                    }
                    Label("›", 325, 375, 25, Gold);
                    Box(12, 440, 336, 150, White, 14);
                    Box(12, 451, 4, 19, Gold);
                    Label("Comunicados", 24, 458, 18, Navy);
                    for (int i = 0; i < News.Length; i++)
                    {
                        int y = 476 + 38 * i;
                        Box(25, y, 310, 1, Paper);
                        Box(26, y + 16, 6, 6, Gold, 3);
                        Label(News[i].Title, 40, y + 18, 15, Navy);
                        Label("›", 323, y + 16, 18, Muted);
                    }
                }
                else if (screen == Portal.Notices)
                {
                    var news = News[view.Notice];
                    Label("Comunicados", 17, 141, 24, Navy);
                    Label($"{view.Notice + 1} / {News.Length}", 289, 141, 16, Muted);
                    Box(14, 174, 332, 310, White, 14);
                    Label(news.Section.ToUpper(Pt), 28, 203, 14, Blue);
                    Box(29, 219, 36, 3, Gold);
                    Label(news.Title, 26, 250, 20, Navy);
                    Body(news.Body, 27, 280, 303, 190, 17, Muted);
                    Label("‹  Anterior", 23, 536, 17, Blue);
                    Label("Próximo  ›", 247, 536, 17, Blue);
                }
                else if (screen == Portal.Events)
                {
                    Label("Eventos", 17, 141, 24, Navy);
                    var offer = view.EventOffer;
                    if (offer == null)
                    {
                        Box(14, 174, 332, 184, White, 14);
                        Label(view.Active == null ? "Matrícula necessária" : "Sem evento disponível", 28, 207, 20, Navy);
                        Body(view.Active == null ? "Matricule-se em uma especialização para receber o evento semanal da ULSA." :
                            "Retome a matrícula ativa para consultar os eventos do curso.", 28, 237, 298, 92, 16, Muted);
                    }
                    else
                    {
                        Box(14, 174, 332, 420, White, 14);
                        Label("PRÓXIMO EVENTO", 28, 201, 13, Blue);
                        Label(offer.CourseTitle, 28, 225, 15, Muted);
                        Body(offer.Title, 28, 242, 302, 66, 19, Navy, true);
                        string date = offer.StartsAt.Date == view.Now.Date ? "Hoje" : offer.StartsAt.ToString("ddd, dd/MM", Pt);
                        Label(date + "  •  " + offer.StartsAt.ToString("HH'h'", Pt), 28, 321, 17, Blue);
                        Body(offer.Venue + " · " + offer.Region, 28, 346, 302, 40, 15, Navy, true);
                        Body(offer.Summary, 28, 394, 302, 78, 15, Muted);
                        Box(28, 481, 304, 1, Paper);
                        Label(offer.DurationHours + "h de atividade", 28, 505, 16, Muted);
                        Label(offer.Price == 0 ? "Gratuito" : "$" + offer.Price, 278, 505, 17,
                            offer.Price == 0 ? Color.FromArgb(13, 109, 84) : Navy);
                        Label("Marcador ativo no mapa e no minimapa", 28, 537, 14, Blue);
                        Body("Compareça ao local no horário indicado.", 28, 557, 302, 28, 14, Muted);
                    }
                }
                else if (screen == Portal.Profile)
                {
                    Label("Perfil acadêmico", 17, 135, 23, Navy);
                    Body(view.Doctor, 18, 158, 324, 51, 18, Blue, true);
                    if (view.Enrollments.Length == 0)
                        Body("Seu histórico aparecerá aqui após a matrícula. Acesse Cursos para começar.", 18, 245, 320, 135, 18, Muted);
                    int row = 0;
                    foreach (int i in view.Enrollments)
                    {
                        var item = Course.Catalog[i];
                        int y = 218 + 60 * row++;
                        Box(14, y, 332, 55, White, 10);
                        Label(item.Title, 25, y + 26, 17, Navy);
                        string state = view.FailedCourses[i] ? "Reprovado" : view.Paused[i] ? "Trancado" : item.Id == view.Active ? "Ativo" : "Concluído";
                        Label($"{state} · {view.Grades[i]} · {view.Counts[i]}/{item.Duration}", 255, y + 26, 13, Blue, true);
                        if (item.Id == view.Active || view.Paused[i] || view.FailedCourses[i]) Label("›", 322, y + 24, 20, Navy);
                    }
                    if (view.Passives.Length > 0) Label("Habilidades adquiridas  ›", 180, 560, 17, Blue, true);
                }
                else if (screen == Portal.Menu)
                {
                    Label("Portal da ULSA", 16, 137, 23, Navy);
                    string[] menu = active ? new[] { courses, "Minha agenda", "Perfil acadêmico", "Horários de entrada", "Campus de Richman" } :
                        new[] { courses, "Perfil acadêmico", "Horários de entrada", "Campus de Richman" };
                    for (int i = 0; i < menu.Length; i++)
                    {
                        int y = 170 + 65 * i;
                        Box(14, y, 332, 59, White, 11);
                        Label(menu[i], 27, y + 29, 17, Navy);
                        Label("›", 315, y + 27, 23, Blue);
                    }
                }
                else if (screen == Portal.Campus)
                {
                    Banner();
                    Label("Richman", 16, 164, 27, White, false, "Georgia");
                    Label("Campus de Richman", 18, 266, 22, Navy);
                    Box(18, 301, 324, 167, White, 13);
                    Label("ENDEREÇO", 32, 326, 14, Blue);
                    Box(33, 343, 37, 3, Gold);
                    Label("Richman Street", 31, 373, 22, Navy);
                    Label("Richman, Los Santos", 31, 406, 17, Muted);
                    Label("San Andreas", 31, 432, 17, Muted);
                    Box(16, 510, 328, 61, Navy, 12);
                    Label("Ver horários de entrada  ›", 180, 540, 17, White, true);
                }
                else if (screen == Portal.Hours)
                {
                    Label("Segunda a sexta", 18, 146, 23, Navy);
                    int y = 196;
                    foreach (var shift in Shift.Schedule)
                    {
                        Box(14, y, 332, 100, White, 12);
                        Label($"{shift.Start:00}h às {shift.End:00}h", 28, y + 27, 21, Navy);
                        Label($"Entrada das {shift.Opens / 60:00}h30 às {shift.Closes / 60:00}h30", 28, y + 69, 17, Blue);
                        y += 113;
                    }
                    Body("A aula da tarde repete a da manhã. Cada dia vale uma presença.", 18, 426, 322, 80, 17, Muted);
                    Box(16, 510, 328, 61, Navy, 12);
                    Label(courses + "  ›", 180, 540, 17, White, true);
                }

            }
            return bitmap;
        }

        internal static void DrawNavigation(Graphics g, UlsaView view, bool drawIndicator)
        {
            FillBand(g, UlsaView.NavTop, 700);
            Icon[] nav = { Icon.Home, Icon.Cap, Icon.Calendar, Icon.Event, Icon.Person };
            bool active = view.Active != null;
            string[] titles = { "Início", active ? "Curso" : "Cursos", active ? "Agenda" : "Horários", "Eventos", "Perfil" };
            using (var font = new Font("Segoe UI Semibold", 14, GraphicsUnit.Pixel))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            for (int i = 0; i < nav.Length; i++)
            {
                int x = 36 + 72 * i;
                bool current = i == view.NavIndex;
                var color = current ? Gold : White;
                DrawIcon(g, nav[i], x, 627, 22, color);
                using (var brush = new SolidBrush(color))
                {
                    g.DrawString(titles[i], font, brush, new PointF(x, 655), format);
                    if (current && drawIndicator) g.FillRectangle(brush, x - 13, 669, 26, 3);
                }
            }
        }
    }
}
