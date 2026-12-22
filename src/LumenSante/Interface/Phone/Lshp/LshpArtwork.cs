using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using LumenSante.Apps;
using LumenSante.Persistence;

namespace LumenSante.Interface
{
    internal static class LshpArtwork
    {
        internal static Bitmap Render(LshpView view, Image header)
        {
            var bitmap = new Bitmap(512, 1024);
            var ink = Color.FromArgb(43, 13, 64);
            var accent = Color.FromArgb(113, 35, 133);
            var muted = Color.FromArgb(111, 99, 122);
            using (var g = Graphics.FromImage(bitmap))
            using (var screen = PhoneFrameArtwork.Screen())
            using (var gradient = new LinearGradientBrush(new Rectangle(0, 0, 360, 150), ink, accent, 20f))
            {
                g.ScaleTransform(bitmap.Width / 360f, bitmap.Height / 700f);
                g.SetClip(screen);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                void Box(int x, int y, int width, int height, Color color)
                {
                    using (var path = PhoneFrameArtwork.Rounded(new RectangleF(x,y,width,height), 14))
                    using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
                }
                void Label(string text, int x, int y, int width, int size, Color color, bool center = false)
                {
                    using (var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(color))
                    using (var format = new StringFormat { LineAlignment = StringAlignment.Center,
                        Alignment = center ? StringAlignment.Center : StringAlignment.Near })
                        g.DrawString(text, font, brush, new RectangleF(x, y, width, 56), format);
                }
                using (var background = new SolidBrush(Color.FromArgb(246, 243, 249)))
                    g.FillRectangle(background, 0, 0, 360, 700);
                g.FillRectangle(gradient, 0, 0, 360, 144);
                PhoneFrameArtwork.DrawIsland(g);
                if (header != null) g.DrawImage(header, 76, 37, 208, 104);
                else Label("Los Santos Health Program", 0, 60, 360, 20, Color.White, true);
                const int limit = LshpView.LimitTop;
                Label("Pacientes simultâneos", 22, limit - 54, 240, 17, ink);
                Label("0 – 40", 274, limit - 54, 68, 14, muted, true);
                Box(20, limit, 320, 56, Color.White);
                Label("−", 20, limit, 56, 28, view.Limit == 0 ? Color.Silver : accent, true);
                Label(view.Limit.ToString(), 76, limit, 208, 24, ink, true);
                Label("+", 284, limit, 56, 26, view.Limit == HealthSettings.Maximum ? Color.Silver : accent, true);

                const int frequency = LshpView.FrequencyTop;
                Label("Frequência de callouts", 22, frequency - 56, 230, 17, ink);
                if (view.Interval.HasValue)
                    Label(view.Interval + " min", 268, frequency - 56, 74, 14, muted, true);
                Box(20, frequency, 320, 56, Color.White);
                string[] choices = { "Nenhuma", "Baixa", "Média", "Alta" };
                for (int i = 0; i < choices.Length; i++)
                {
                    int x = 20 + 80 * i;
                    bool selected = i == (int)view.Frequency;
                    if (selected) Box(x + 2, frequency + 3, 76, 50, accent);
                    Label(choices[i], x, frequency, 80, 14, selected ? Color.White : muted, true);
                }

                Label("Uniformes da equipe", 22, LshpView.UniformTop - 50, 310, 17, ink);
                string[] roles = { "Enfermeiros", "Médicos", "Cirurgiões", "Recepção" };
                for (int i = 0; i < roles.Length; i++)
                {
                    int y = LshpView.UniformTop + i * LshpView.Pitch;
                    Box(20, y, 320, 56, Color.White);
                    Label(roles[i], 32, y, 114, 16, ink);
                    void EditButton(int left, string label)
                    {
                        Box(left, y + 5, LshpView.ButtonWidth, 46, Color.FromArgb(244, 235, 249));
                        Label(label, left, y, LshpView.ButtonWidth, 14, accent, true);
                    }
                    EditButton(LshpView.MaleLeft, "Masculino");
                    EditButton(LshpView.FemaleLeft, "Feminino");
                }
                Label("Preferências salvas por médico", 0, 647, 360, 13, muted, true);
            }
            return bitmap;
        }
    }
}
