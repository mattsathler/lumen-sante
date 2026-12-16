using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using LumenSante.Academics;
using LumenSante.Apps.Ulsa;

namespace LumenSante.Interface
{
    internal static class UlsaArtwork
    {
        internal static Bitmap Render(UlsaView view, Image header, Image campus = null, bool drawIndicator = true)
        {
            var image = view.Screen == Portal.Course || view.Screen == Portal.History
                ? CourseArtwork.Render(view)
                : view.Screen == Portal.Catalog ? Catalog(view) : PortalArtwork.Render(view, campus);
            using (var g = Graphics.FromImage(image))
            using (var clip = PhoneFrameArtwork.Screen())
            {
                g.ScaleTransform(image.Width / 360f, image.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SetClip(clip);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                PortalArtwork.DrawHeader(g, view, header);
                PhoneFrameArtwork.DrawIsland(g);
                PortalArtwork.DrawNavigation(g, view, drawIndicator);
            }
            return image;
        }

        private static Bitmap Catalog(UlsaView view)
        {
            var bitmap = new Bitmap(512, 1024);
            using (var g = Graphics.FromImage(bitmap))
            using (var clip = PhoneFrameArtwork.Screen())
            using (var navy = new SolidBrush(PortalArtwork.Navy))
            using (var gold = new SolidBrush(Color.FromArgb(247, 199, 100)))
            using (var paper = new SolidBrush(Color.FromArgb(246, 244, 240)))
            using (var muted = new SolidBrush(Color.FromArgb(78, 93, 111)))
            using (var green = new SolidBrush(Color.FromArgb(13, 109, 84)))
            {
                g.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SetClip(clip);
                g.FillRectangle(paper, 0, 35, 360, 665);
                g.FillRectangle(gold, 0, UlsaView.HeaderHeight, 360, 4);

                void Label(string value, float x, float y, float size, Brush color, StringAlignment align = StringAlignment.Near)
                {
                    using (var font = new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var format = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center })
                        g.DrawString(value, font, color, new PointF(x, y), format);
                }

                bool graduated = Course.Catalog.Select((c, i) => view.Counts[i] == c.Duration).All(done => done);
                Label("Especializações", 18, 148, 22, navy);
                Label(view.Error ?? (graduated ? "Todas as formações concluídas" : view.Paused.Any(p => p) ?
                    "Escolha um curso ou retome a matrícula" : "Escolha um curso para se matricular"), 18, 182, 16, muted);

                for (int i = 0; i < Course.Catalog.Count; i++)
                {
                    var course = Course.Catalog[i];
                    bool selected = course.Id == view.Selected;
                    bool done = view.Counts[i] == course.Duration;
                    int top = UlsaView.Top + i * UlsaView.Pitch;
                    using (var row = PhoneFrameArtwork.Rounded(new RectangleF(18, top, 324, 49), 10))
                        g.FillPath(selected ? gold : Brushes.White, row);
                    Label(course.Title, 29, top + 24, 17, navy);
                    string progress = view.Counts[i] + "/" + course.Duration;
                    Label(done ? "Concluído  " + progress : view.Paused[i] ? "Trancado  " + progress : selected ? "Selecionado" :
                        course.Duration + " aulas", 331, top + 24, 15,
                        done ? green : selected ? navy : muted, StringAlignment.Far);
                }
                if (view.Selected != null)
                {
                    using (var button = PhoneFrameArtwork.Rounded(new RectangleF(18, UlsaView.Button, 324, 46), 12))
                        g.FillPath(navy, button);
                    Label("Confirmar matrícula", 180, UlsaView.Button + 23, 18, Brushes.White, StringAlignment.Center);
                }
                else Label("Uma aula por dia • Richman", 180, 528, 17, navy, StringAlignment.Center);

                Label("Segunda a sexta   •   08h ou 13h", 180, 574, 16, muted, StringAlignment.Center);
            }
            return bitmap;
        }
    }
}
