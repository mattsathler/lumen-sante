using System;
using System.Linq;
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
                if (header != null) g.DrawImage(header, 95, 19, 170, 85);
                else Label("Los Santos Health Program", 0, 35, 360, 19, Color.White, true);
                void Tab(string label,int x,int width,bool active)
                {
                    Label(label,x,LshpView.TabTop-8,width,15,active ? Color.White : Color.FromArgb(218,193,228),true);
                    if(active) g.FillRectangle(Brushes.White,x+8,140,width-16,4);
                }
                Tab("Shift",20,88,!view.Settings && !view.Notifications);
                Tab("Notifications",108,140,view.Notifications);
                Tab("Settings",248,92,view.Settings);
                if(view.Notifications)
                {
                    if(view.Notices.Length==0) Label("No patient notifications yet.",16,296,328,17,muted,true);
                    int row=0;
                    foreach(var notice in view.Notices.Skip(view.Scroll).Take(LshpView.VisibleNotices))
                    {
                        int y=154+row++*LshpView.NoticeHeight;
                        Box(18,y,320,88,Color.White);
                        Label(notice.Patient,31,y-9,294,16,ink);
                        Label(notice.Result,31,y+16,294,15,notice.Success ? Color.SeaGreen : Color.Firebrick);
                        Label(notice.Time,31,y+40,294,13,muted);
                    }
                    if(view.Notices.Length>LshpView.VisibleNotices)
                    {
                        int historyThumb=470*LshpView.VisibleNotices/view.Notices.Length;
                        int y=156+view.Scroll*(470-historyThumb)/(view.Notices.Length-LshpView.VisibleNotices);
                        using(var brush=new SolidBrush(accent)) g.FillRectangle(brush,342,y,3,historyThumb);
                    }
                    return bitmap;
                }

                if (!view.Settings)
                {
                    DrawShift(g, view.Shift, ink, muted, accent);
                    return bitmap;
                }

                var fixedFrame = g.Save();
                const int height = LshpView.ContentBottom - LshpView.ContentTop;
                g.SetClip(new Rectangle(0, LshpView.ContentTop, 360, height), CombineMode.Intersect);
                g.TranslateTransform(0, -view.Scroll);
                const int limit = LshpView.LimitTop;
                Label("Patient limit", 22, limit - 54, 240, 17, ink);
                Label("0 – 40", 274, limit - 54, 68, 14, muted, true);
                Box(20, limit, 320, 56, Color.White);
                Label("−", 20, limit, 56, 28, view.Limit == 0 ? Color.Silver : accent, true);
                Label(view.Limit.ToString(), 76, limit, 208, 24, ink, true);
                Label("+", 284, limit, 56, 26, view.Limit == HealthSettings.Maximum ? Color.Silver : accent, true);

                const int clinicQueue = LshpView.ClinicQueueTop;
                Label("Clinic queue", 22, clinicQueue - 50, 240, 17, ink);
                Label("0 – 16", 274, clinicQueue - 50, 68, 14, muted, true);
                Box(20, clinicQueue, 320, 56, Color.White);
                Label("−", 20, clinicQueue, 56, 28, view.ClinicQueueSize == 0 ? Color.Silver : accent, true);
                Label(view.ClinicQueueSize.ToString(), 76, clinicQueue, 208, 24, ink, true);
                Label("+", 284, clinicQueue, 56, 26,
                    view.ClinicQueueSize == HealthSettings.ClinicQueueMaximum ? Color.Silver : accent, true);

                const int frequency = LshpView.FrequencyTop;
                Label("Callout frequency", 22, frequency - 56, 230, 17, ink);
                if (view.Interval.HasValue)
                    Label(view.Interval + " min", 268, frequency - 56, 74, 14, muted, true);
                Box(20, frequency, 320, 56, Color.White);
                string[] choices = { "None", "Low", "Medium", "High" };
                for (int i = 0; i < choices.Length; i++)
                {
                    int x = 20 + 80 * i;
                    bool selected = i == (int)view.Frequency;
                    if (selected) Box(x + 2, frequency + 3, 76, 50, accent);
                    Label(choices[i], x, frequency, 80, 14, selected ? Color.White : muted, true);
                }

                Label("Staff uniforms", 22, LshpView.UniformTop - 50, 310, 17, ink);
                string[] roles = { "Nurses", "Doctors", "Surgeons", "Reception" };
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
                    EditButton(LshpView.MaleLeft, "Male");
                    EditButton(LshpView.FemaleLeft, "Female");
                }
                g.Restore(fixedFrame);
                const int track = height - 20;
                const int thumb = track * height / (height + LshpView.MaxScroll);
                int offset = view.Scroll * (track - thumb) / LshpView.MaxScroll;
                using (var brush = new SolidBrush(accent))
                    g.FillRectangle(brush, 343, LshpView.ContentTop + 10 + offset, 3, thumb);
                Label("Settings saved per doctor", 0, 633, 360, 13, muted, true);
            }
            return bitmap;
        }

        private static void DrawShift(Graphics g, LshpShift shift, Color ink, Color muted, Color accent)
        {
            var green = Color.FromArgb(15, 124, 94);
            var mint = Color.FromArgb(224, 247, 238);
            var lilac = Color.FromArgb(239, 230, 247);
            void Fill(int x, int y, int w, int h, Color color, int radius = 14)
            {
                using (var brush = new SolidBrush(color))
                using (var path = PhoneFrameArtwork.Rounded(new RectangleF(x, y, w, h), radius))
                    g.FillPath(brush, path);
            }
            void Text(string value, int x, int y, int w, int size, Color color,
                StringAlignment align = StringAlignment.Near, bool bold = true)
            {
                using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(color))
                using (var format = new StringFormat(StringFormatFlags.NoWrap) { Alignment = align,
                    Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
                    g.DrawString(value, font, brush, new RectangleF(x, y, w, 32), format);
            }

            if (shift == null)
            {
                Fill(20, 174, 320, 270, Color.White);
                Fill(148, 207, 64, 64, lilac, 32);
                Fill(176, 222, 8, 34, accent, 3);
                Fill(163, 235, 34, 8, accent, 3);
                Text("Off duty", 20, 290, 320, 25, ink, StringAlignment.Center);
                Text("Put on your uniform in the locker", 20, 337, 320, 16, muted, StringAlignment.Center, false);
                Text("room at Eclipse to start a shift.", 20, 359, 320, 16, muted, StringAlignment.Center, false);
                return;
            }

            using (var card = PhoneFrameArtwork.Rounded(new RectangleF(20, 164, 320, 164), 18))
            using (var paint = new LinearGradientBrush(new Rectangle(20, 164, 320, 164), ink, accent, 32f))
                g.FillPath(paint, card);
            var pale = Color.FromArgb(224, 202, 241);
            Text("ECLIPSE HOSPITAL", 38, 174, 166, 12, pale);
            Text(shift.Rank, 38, 202, 190, 20, Color.White);
            Text(shift.End.HasValue ? "TIME LEFT" : "OVERTIME", 212, 174, 100, 12, pale, StringAlignment.Far);
            if (!shift.End.HasValue) Text("Active", 228, 202, 84, 17, Color.White, StringAlignment.Far);
            Text(shift.Points + " pts", 38, 246, 176, 24, Color.White);
            Text("Goal  " + shift.Goal, 207, 248, 105, 15, pale, StringAlignment.Far);
            Fill(38, 291, 284, 8, Color.FromArgb(73, Color.White), 4);
            int width = (int)(284 * Math.Min(1, shift.Points / (double)shift.Goal));
            if (width > 0) Fill(38, 291, Math.Max(8, width), 8, Color.FromArgb(114, 236, 204), 4);

            int total = shift.Tasks.Length;
            int completed = shift.Tasks.Count(task => task.Done >= task.Total);
            Text("Shift tasks", 22, 348, 192, 21, ink);
            Text(completed + " of " + total + " done", 192, 349, 145, 15, muted, StringAlignment.Far);
            for (int i = 0; i < total; i++)
            {
                var task = shift.Tasks[i];
                bool done = task.Done >= task.Total;
                int y = 393 + 81 * i;
                Fill(20, y, 320, 72, Color.White);
                Fill(34, y + 16, 40, 40, done ? mint : lilac, 20);
                if (done)
                {
                    using (var pen = new Pen(green, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawLines(pen, new[] { new Point(46, y + 36), new Point(52, y + 42), new Point(63, y + 30) });
                }
                else Text((i + 1).ToString(), 34, y + 20, 40, 17, accent, StringAlignment.Center);
                Text(LshpShift.TaskName(task), 88, y + 7, 184, 17, ink);
                Text(done ? "Complete" : "Pending", 88, y + 32, 180, 14, done ? green : muted, bold: false);
                Text(task.Done + " / " + task.Total, 265, y + 20, 54, 16, done ? green : accent, StringAlignment.Far);
            }
            if (total > 0 && completed == total)
                Text("All tasks complete", 20, 639, 320, 15, green, StringAlignment.Center);
        }
    }
}
