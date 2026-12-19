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
    internal static class CourseArtwork
    {
        private static readonly Color Ink = Color.FromArgb(14, 40, 68);
        private static readonly Color Blue = Color.FromArgb(27, 69, 103);
        private static readonly Color Soft = Color.FromArgb(219, 232, 242);
        private static readonly Color Gray = Color.FromArgb(68, 91, 111);
        private static readonly Color Gold = Color.FromArgb(255, 202, 89);
        private static readonly Color Red = Color.FromArgb(155, 41, 50);
        private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

        internal static Bitmap Render(UlsaView view)
        {
            var image = new Bitmap(512, 1024);
            using (var g = Graphics.FromImage(image))
            using (var screen = PhoneFrameArtwork.Screen())
            {
                g.ScaleTransform(image.Width / 360f, image.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SetClip(screen);

                void Box(float x, float y, float w, float h, Color color, float radius = 13)
                {
                    using (var brush = new SolidBrush(color))
                    {
                        if (radius == 0) g.FillRectangle(brush, x, y, w, h);
                        else using (var path = PhoneFrameArtwork.Rounded(new RectangleF(x, y, w, h), radius))
                            g.FillPath(brush, path);
                    }
                }

                void Text(string value, float x, float center, float size, Color color,
                    bool centered = false, string family = "Segoe UI Semibold")
                {
                    using (var font = new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(color))
                    using (var format = new StringFormat { Alignment = centered ? StringAlignment.Center :
                        StringAlignment.Near, LineAlignment = StringAlignment.Center })
                        g.DrawString(value, font, brush, new PointF(x, center), format);
                }

                void LessonText(string value, int x, int y, int width, int height, int size, Color color, bool bold)
                {
                    using (var brush = new SolidBrush(color))
                    using (var format = new StringFormat { LineAlignment = StringAlignment.Center })
                    {
                        for (; size >= 12; size--)
                        {
                            using (var font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, GraphicsUnit.Pixel))
                            {
                                if (size > 12 && g.MeasureString(value, font, width, format).Height > height) continue;
                                g.DrawString(value, font, brush, new RectangleF(x, y, width, height), format);
                                return;
                            }
                        }
                    }
                }

                void Paragraph(string value, int x, int y, int width, int height, float size = 16)
                {
                    using (var font = new Font("Segoe UI", size, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(Gray))
                        g.DrawString(value, font, brush, new RectangleF(x, y, width, height));
                }

                Box(0, 35, 360, 665, Color.FromArgb(242, 245, 248), 0);
                PortalArtwork.FillBand(g, UlsaView.HeaderHeight - 1, UlsaView.Tabs);
                var course = view.Course;
                int done = view.Progress;
                int courseIndex = course == null ? -1 : Array.FindIndex(Course.Catalog.ToArray(), item => item.Id == course.Id);
                if (course != null)
                {
                    Text(view.OnHold ? "MATRÍCULA TRANCADA" : "EM ANDAMENTO", 18, 113, 12, Gold);
                    Text(course.Title, 16, 138, course.Title.Length > 13 ? 26 : 30, Color.White, false, "Georgia");
                    Text($"{done}/{course.Duration} · Nota {view.Grades[courseIndex]}", 18, 166, 15, Soft);

                    using (var ring = new Pen(Color.FromArgb(52, Color.White), 6))
                    using (var arc = new Pen(Gold, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawEllipse(ring, 271, 111, 60, 60);
                        if (done > 0) g.DrawArc(arc, 271, 111, 60, 60, -90, 360f * done / course.Duration);
                    }
                    Text((100 * done / course.Duration) + "%", 301, 141, 18, Color.White, true);
                    Box(0, UlsaView.Tabs, 360, UlsaView.TabHeight, Color.White, 0);
                    string[] labels = { "Resumo", "Agenda", "Matrícula" };
                    for (int i = 0; i < labels.Length; i++)
                    {
                        bool current = i == 0 ? view.Tab == UlsaTab.Summary : i == 1 ? view.Tab == UlsaTab.Schedule : view.Tab == UlsaTab.Enrollment;
                        Text(labels[i], i * 120 + 60, UlsaView.Tabs + 23, 14, current ? Ink : Gray, true);
                        if (current) Box(i * 120 + 12, UlsaView.Tabs + UlsaView.TabHeight - 4, 96, 4, Gold, 0);
                    }
                }
                else
                {
                    Text("MEU HISTÓRICO", 18, 119, 13, Gold);
                    Text("Habilidades adquiridas", 16, 146, 24, Color.White, false, "Georgia");
                }

                if (view.Tab == UlsaTab.Summary)
                {
                    Box(18, UlsaView.CardTop, 324, 151, Ink);
                    if (view.Failed)
                    {
                        Text("REPROVADO · REINÍCIO NECESSÁRIO", 32, 273, 14, Gold);
                        Text("Nota " + view.Grades[courseIndex], 32, 315, 22, Color.White);
                        Text("Confirme em Matrícula para recomeçar.", 32, 360, 15, Soft);
                    }
                    else if (view.Active == null && !view.OnHold)
                    {
                        Text("FORMAÇÃO CONCLUÍDA", 32, 273, 14, Gold);
                        Text("Nota final " + view.Grades[courseIndex], 32, 315, 22, Color.White);
                        Text("Sua especialização foi registrada.", 32, 360, 15, Soft);
                    }
                    else if (view.OnHold)
                    {
                        Text("AULAS SUSPENSAS", 33, 276, 14, Gold);
                        Text("Progresso preservado", 32, 311, 22, Color.White);
                        Text("Gerenciar matrícula  ›", 33, 363, 17, Soft);
                    }
                    else if (done < course.Duration)
                    {
                        string nextAssessment = view.Assessments[courseIndex];
                        if (nextAssessment != null && (nextAssessment.StartsWith("Prova presencial", StringComparison.Ordinal) ||
                            nextAssessment.StartsWith("Prova de recuperação", StringComparison.Ordinal) ||
                            nextAssessment.StartsWith("Aula de reforço", StringComparison.Ordinal)))
                        {
                            Text("AVALIAÇÃO PRESENCIAL", 32, 273, 13, Gold);
                            Text(nextAssessment + " · " + view.NextEvent.ToString("ddd dd/MM HH'h'", Portuguese), 32, 315, 17, Color.White);
                            Text("Nota atual " + view.Grades[courseIndex], 32, 355, 16, Soft);
                            Text("Compareça ao campus na próxima janela.", 32, 383, 14, Soft);
                        }
                        else
                        {
                            var next = view.Dates[0];
                            var shift = Shift.Schedule.First(s => s.Start == next.Hour);
                            bool open = next.Date == view.Now.Date && shift.Open(view.Now);
                            Text(open ? "ENTRADA ABERTA" : "PRÓXIMA AULA", 32, 273, 13, Gold);
                            Text($"{done + 1:00} / {course.Duration}", 280, 273, 13, Soft);
                            LessonText(course.Lessons[done].Title, 31, 284, 299, 49, 20, Color.White, true);
                            string date = next.Date == view.Now.Date ? "Hoje" : next.ToString("ddd, dd MMM", Portuguese);
                            Text($"{date}   •   {shift.Start:00}h às {shift.End:00}h", 32, 343, 17, Color.White);
                            Text($"Entrada das {shift.Opens / 60:00}h30 às {shift.Closes / 60:00}h30", 32, 373, 15, Soft);
                            Text("›", 315, 341, 24, Gold);
                        }
                    }
                    else
                    {
                        Text((view.Assessments[courseIndex] ?? "Prova presencial") + " · " + view.NextEvent.ToString("ddd dd/MM HH'h'", Portuguese), 32, 290, 16, Color.White);
                        Text("Nota atual " + view.Grades[courseIndex], 32, 332, 17, Gold);
                        Text("Compareça ao campus para a prova.", 32, 370, 15, Soft);
                    }
                    Text("Sobre o curso", 20, 430, 19, Ink);
                    Paragraph(course.Summary, 19, 449, 321, 75, 17);
                    Box(18, 526, 324, 64, Soft);
                    Text("Campus de Richman", 31, 544, 16, Ink);
                    Text("A aula das 13h repete a das 08h.", 31, 570, 15, Gray);
                }
                else if (view.Tab == UlsaTab.Schedule)
                {
                    int remaining = course.Duration - done;
                    int first = view.Page * UlsaView.SchedulePageSize;
                    int pages = Math.Max(1, (remaining + UlsaView.SchedulePageSize - 1) / UlsaView.SchedulePageSize);
                    string upcoming = view.Assessments[courseIndex];
                    Text(remaining == 0 ? "Prova final presencial" : remaining == 1 ? "Última aula" : $"{remaining} aulas restantes", 16, 249, 17, Ink);
                    Text(view.OnHold ? "Datas suspensas" : remaining == 0 ? view.NextEvent.ToString("ddd dd/MM HH'h'", Portuguese) :
                        upcoming != null && upcoming.StartsWith("Aula de reforço", StringComparison.Ordinal) ? upcoming : "Reprise às 13h", 277, 249, 14, Gray, true);
                    for (int row = 0; row < UlsaView.SchedulePageSize && first + row < remaining; row++)
                    {
                        int index = done + first + row;
                        var lesson = course.Lessons[index];
                        int top = 269 + row * 148;
                        Box(14, top, 332, 141, index == done ? Soft : Color.White);
                        Text($"AULA {index + 1:00}", 25, top + 17, 13, Blue);
                        if (!view.OnHold)
                        {
                            var date = view.Dates[first + row];
                            Text(date.ToString("ddd, dd/MM  •  HH'h'", Portuguese), 263, top + 17, 14, Blue, true);
                        }
                        LessonText(lesson.Title, 24, top + 30, 312, 45, 17, Ink, true);
                        LessonText(lesson.Summary, 24, top + 75, 312, 59, 15, Gray, false);
                    }
                    if (view.Page > 0) Text("‹ Anterior", 20, UlsaView.Pager, 16, Blue);
                    Text($"{view.Page + 1} / {pages}", 180, UlsaView.Pager, 15, Gray, true);
                    if (view.Page + 1 < pages) Text("Próxima ›", 260, UlsaView.Pager, 16, Blue);
                }
                else if (view.Tab == UlsaTab.Passives)
                {
                    Text("Todos os cursos", 18, 258, 18, Ink);
                    Text(view.Passives.Length == 1 ? "1 adquirida" : $"{view.Passives.Length} adquiridas", 282, 258, 15, Gray, true);
                    if (view.Passives.Length == 0)
                    {
                        Box(18, 298, 324, 183, Color.White);
                        Text("Nenhuma habilidade adquirida", 180, 350, 17, Ink, true);
                        Paragraph("As habilidades que você adquirir nos cursos da ULSA aparecerão aqui.", 40, 379, 282, 87);
                    }
                    int row = 0;
                    foreach (var passive in view.Passives.Skip(view.Page * UlsaView.PassivePageSize).Take(UlsaView.PassivePageSize))
                    {
                        int y = 282 + row++ * 68;
                        Box(18, y, 324, 64, Color.White);
                        Text(Course.Find(passive.CourseId).Title, 27, y + 13, 13, Blue);
                        Paragraph(passive.Title, 26, y + 23, 299, 41, 14);
                    }
                    if (view.Page > 0) Text("‹ Anterior", 28, UlsaView.Pager, 17, Blue);
                    if ((view.Page + 1) * UlsaView.PassivePageSize < view.Passives.Length)
                        Text("Próxima ›", 246, UlsaView.Pager, 17, Blue);
                }
                else
                {
                    bool canResume = view.Failed ? view.Active == null || view.Active == course.Id : !view.OnHold || view.Active == null;
                    if (view.Pending == EnrollmentAction.None)
                    {
                        Text("Gerenciar matrícula", 17, 266, 21, Ink);
                        Paragraph(!canResume ? "Tranque ou conclua o curso ativo antes de retomar esta matrícula." :
                            view.OnHold ? "Ao retomar, você continua da última aula concluída." :
                            "Ao trancar, você mantém as presenças e pode iniciar outro curso.", 17, 292, 323, 75, 17);
                        Box(18, UlsaView.FirstAction, 324, 53, canResume ? Ink : Soft);
                        Text(view.Failed ? "Reiniciar curso" : view.OnHold ? "Retomar matrícula" : "Trancar matrícula", 180, UlsaView.FirstAction + 26,
                            18, canResume ? Color.White : Gray, true);
                        Box(18, UlsaView.SecondAction, 324, 53, Color.White);
                        Text(view.Failed ? "Curso reprovado" : "Desistir do curso", 180, UlsaView.SecondAction + 26, 18, Red, true);
                        if (view.Error != null) Text(view.Error, 180, 538, 16, Red, true);
                    }
                    else
                    {
                        bool withdraw = view.Pending == EnrollmentAction.Withdraw;
                        bool pause = view.Pending == EnrollmentAction.Pause;
                        bool restart = view.Pending == EnrollmentAction.Restart;
                        Box(18, 258, 324, 235, Color.White);
                        Text(withdraw ? "Desistir do curso?" : restart ? "Reiniciar curso?" : pause ? "Trancar matrícula?" : "Retomar matrícula?",
                            31, 296, 22, withdraw ? Red : Ink);
                        Paragraph(withdraw ? "Seu progresso neste curso será zerado. Se voltar, começará pela primeira aula. Suas habilidades serão mantidas. Esta ação é definitiva." :
                            restart ? "As dez aulas serão zeradas. O curso recomeça com nota B e rating B; habilidades adquiridas serão mantidas." :
                            pause ? "Suas presenças e habilidades ficam salvas. As aulas e os avisos de falta serão suspensos até você retomar a matrícula." :
                            "O cronograma será recalculado com base nas presenças já registradas. Você voltará a receber os avisos de falta.",
                            31, 327, 299, 157, 17);
                        Box(18, UlsaView.Confirm, 153, 50, Color.White);
                        Box(189, UlsaView.Confirm, 153, 50, withdraw ? Red : Ink);
                        Text("Cancelar", 94, UlsaView.Confirm + 25, 17, Ink, true);
                        Text(withdraw ? "Desistir" : restart ? "Reiniciar" : pause ? "Trancar" : "Retomar", 265, UlsaView.Confirm + 25, 17, Color.White, true);
                    }
                }
            }
            return image;
        }
    }
}
