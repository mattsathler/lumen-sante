using System;
using System.Drawing;
using System.IO;
using System.Linq;
using LumenSante.Academics;
using LumenSante.Apps;
using LumenSante.Apps.Ulsa;
using LumenSante.Interface;
using LumenSante.Persistence;

internal static partial class Program
{
    private static void CourseManagementChecks(string folder, string header)
    {
        const string cardio = "cardiology";
        const string other = "oncology";
        var monday = new DateTime(2026, 12, 14);
        var now = monday.AddHours(8).AddMinutes(30);
        string v2Id = Guid.NewGuid().ToString("N");
        string v2Path = Path.Combine(folder, "lsu", v2Id + ".json");
        string v2 = "{\"Version\":2,\"DoctorId\":\"" + v2Id + "\",\"Active\":\"cardiology\",\"EnrolledTicks\":1," +
            "\"Attendance\":{\"20261214-8\":\"cardiology\"},\"Notices\":[],\"Paused\":[],\"PastSessions\":[],\"Passives\":[]}";
        Directory.CreateDirectory(Path.GetDirectoryName(v2Path));
        File.WriteAllText(v2Path, v2);
        var v2University = new AcademicStore(folder, Console.WriteLine).Select(v2Id, () => now);
        Assert(v2University != null && v2University.Count(cardio) == 1 && v2University.Grade(cardio) == "B" &&
            File.ReadAllText(v2Path) == v2 && v2University.Finish(cardio, Shift.Schedule[0], monday.AddDays(1).AddHours(8), monday.AddDays(1).AddHours(12)) &&
            File.ReadAllText(v2Path).Contains("\"Version\":5") && File.ReadAllText(v2Path).Contains("\"Evaluations\"") &&
            File.ReadAllText(v2Path).Contains("\"EventTransactions\""),
            "ULSA v2 migration keeps existing lessons and writes v5 evaluation and event state on the next commit");
        string id = Guid.NewGuid().ToString("N");
        string path = Path.Combine(folder, "lsu", id + ".json");
        string v1 = "{\"Version\":1,\"DoctorId\":\"" + id + "\",\"Active\":\"cardiology\",\"EnrolledTicks\":1," +
            "\"Attendance\":{\"20261211-8\":\"cardiology\"},\"Notices\":[]}";
        File.WriteAllText(path, v1);
        University Load() => new AcademicStore(folder, Console.WriteLine).Select(id, () => now);
        var service = Load();
        var app = new UlsaApp();
        PhoneAppContext Context() => new PhoneAppContext(id, "Lara Monteiro", null, null, service);
        UlsaView View() => (UlsaView)app.View;
        bool Click(int x, int y) => app.HandleInput(new PhoneAppInput(x, y, 0));
        int[] homeHeader = null;
        void Preview(string name)
        {
            using (var logo = Image.FromFile(header))
            using (var campus = Image.FromFile(Path.Combine(Path.GetDirectoryName(header), "ulsa_campus.png")))
            using (var bitmap = UlsaArtwork.Render(View(), logo, campus))
            {
                int navy = PortalArtwork.Navy.ToArgb();
                // Compare the entire logo and island, excluding only the Home menu button.
                bool homeScreen = View().Screen == Portal.Home;
                var pixels = new int[bitmap.Width * 150];
                for (int y = 0; y < 150; y++)
                for (int x = 0; x < bitmap.Width; x++)
                    pixels[y * bitmap.Width + x] = homeScreen && x >= 16 && x < 65 && y >= 78 && y < 125 ?
                        navy : bitmap.GetPixel(x, y).ToArgb();
                if (homeHeader == null) homeHeader = pixels;
                Assert(homeHeader.SequenceEqual(pixels) && new[] { 0, 511 }.All(x =>
                    bitmap.GetPixel(x, 100).ToArgb() == navy && bitmap.GetPixel(x, 920).ToArgb() == navy),
                    "ULSA consistent header and full-width bars: " + name);
                Assert(bitmap.GetPixel(120, 25).B > 40 && bitmap.GetPixel(229, 25).B < 10 &&
                    bitmap.GetPixel(110, 898).B > 40, "ULSA header behind island and footer: " + name);
                bitmap.Save(Path.Combine(folder, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        app.Open(Context());
        Assert(Course.Catalog.All(c => c.Duration == 10 && !string.IsNullOrWhiteSpace(c.Summary) &&
            c.Lessons.Select(l => l.Title).Distinct().Count() == 10), "ULSA five course summaries with ten distinct lesson topics each");
        Assert(File.ReadAllText(path) == v1 && View().Progress == 1 && View().Dates.Length == 9 &&
            View().Dates[0] == monday.AddHours(8) && View().Dates[5] == monday.AddDays(9).AddHours(8),
            "ULSA v1 opens without rewrite, agenda keeps grace period and skips weekends");
        Preview("home");
        var cache = new UlsaCalendarCache<object>();
        int renders = 0;
        object Texture() => cache.Get(View(), _ => { renders++; return new object(); });
        object home = Texture();
        Assert(Click(180, 635) && View().Tab == UlsaTab.Schedule, "ULSA schedule opens from home");
        object schedule = Texture();
        bool stable = true;
        for (int i = 0; i < 12; i++)
        {
            stable &= Click(35, 635) && View().Screen == Portal.Home && Texture() == home;
            app.Update(Context());
            stable &= Texture() == home && Click(180, 635) && View().Tab == UlsaTab.Schedule && Texture() == schedule;
            app.Update(Context());
            stable &= Texture() == schedule;
        }
        Assert(stable && home != schedule && renders == 2, "ULSA rapid home and agenda visits keep one texture per destination");
        Assert(Click(290, 581) && View().Page == 1 && Texture() != schedule &&
            Click(49, 581) && Texture() == schedule && Click(35, 635), "ULSA keeps agenda pagination separate from home");
        now = monday.AddHours(7);
        app.Update(Context());
        Assert(!View().EntryOpen && Texture() != home, "ULSA cache updates the entry window even on the same lesson");
        now = monday.AddHours(8).AddMinutes(30);
        app.Update(Context());
        home = Texture();
        now = now.AddMinutes(1);
        app.Update(Context());
        Assert(View().Dates[0] == monday.AddHours(13) && View().Screen == Portal.Home, "ULSA home updates the replay time without leaving the portal");
        Assert(Texture() != home && Click(178, 638) && Texture() != schedule &&
            View().Dates[0] == monday.AddHours(13) && Click(35, 635), "ULSA cache refreshes both destinations for the afternoon replay");
        var replay = Texture();
        cache.Clear();
        Assert(Texture() != replay, "ULSA cache releases textures on app exit");
        now = now.AddMinutes(-1);
        app.Update(Context());
        Assert(View().Screen == Portal.Home && !app.TryGoBack() && !Click(328, 70) && !Click(278, 458) && Click(248, 638) &&
            View().Screen == Portal.Events && app.TryGoBack() && View().Screen == Portal.Home,
            "ULSA Events footer navigation and home boundary");
        Assert(Click(57, 480) && View().Screen == Portal.Notices && View().Notice == 0 &&
            Click(300, 535) && View().Notice == 1 &&
            Click(70, 530) && View().Notice == 0 && app.TryGoBack(), "ULSA home news navigation and notice wraparound");
        Assert(Click(57, 566) && View().Notice == 2 && Click(270, 530) && View().Notice == 0,
            "ULSA direct bulletin link and wraparound");
        Preview("news");
        Click(309, 532);
        Click(309, 532);
        Preview("news-library");
        Assert(Click(36, 639) && Click(30, 68) && View().Screen == Portal.Menu &&
            Click(100, 458) && View().Screen == Portal.Campus, "ULSA campus opens from menu");
        Preview("campus");
        Assert(Click(180, 539) &&
            View().Screen == Portal.Hours && Click(180, 537) && View().Screen == Portal.Course &&
            View().Course.Id == cardio, "ULSA menu, campus and class times lead to active course");
        Assert(!Click(40, 67) && !Click(328, 70) && !Click(180, 70) && Click(35, 638) && View().Screen == Portal.Home && Click(155, 365) &&
            View().Tab == UlsaTab.Schedule && app.TryGoBack() && View().Tab == UlsaTab.Summary &&
            app.TryGoBack() && View().Screen == Portal.Home, "ULSA next class and nested back navigation");
        Assert(Click(211, 272) && View().Tab == UlsaTab.Enrollment && Click(105, 398) && app.TryGoBack() &&
            View().Pending == EnrollmentAction.None && service.Active == cardio &&
            Click(35, 638) && Click(34, 272) && View().Screen == Portal.Course,
            "ULSA management shortcut cancels pending action and returns to course from home");
        Preview("cardiology");
        Assert(UlsaView.Transition(0) == 0f && UlsaView.Transition(115) == .5f &&
            UlsaView.Transition(230) == 1f && UlsaView.Transition(600) == 1f, "ULSA navigation indicator has bounded timing");
        Assert(View().NavIndex == 1 && Click(178, 638) && View().Tab == UlsaTab.Schedule &&
            View().NavIndex == 2 && Click(112, 635) && View().Tab == UlsaTab.Summary &&
            Click(247, 640) && View().Screen == Portal.Events && app.TryGoBack() &&
            Click(321, 643) && View().Screen == Portal.Profile && Click(108, 645) &&
            Click(34, 641) && View().Screen == Portal.Home && Click(44, 270),
            "ULSA course footer routes all five shortcuts independently of paging");
        Assert(Click(90, 350) && View().Tab == UlsaTab.Schedule, "ULSA next class opens schedule");
        now = now.AddMinutes(1);
        app.Update(Context());
        Assert(View().Dates[0] == monday.AddHours(13), "ULSA agenda refreshes for replay while app stays open");
        Preview("schedule");
        var lessons = Course.Catalog.SelectMany(c => c.Lessons).ToArray();
        Assert(lessons.Length == 50 && lessons.Select(l => l.Id).Distinct().Count() == 50 &&
            lessons[1].Id == "cardiology-02" && lessons[1].Title == "Fisiologia e hemodinâmica" &&
            lessons[49].Title == "Integração e interpretação endocrinológica" &&
            lessons.All(l => !string.IsNullOrWhiteSpace(l.Summary)), "ULSA embedded curriculum has all 50 IDs, titles and summaries");
        using (var surface = new Bitmap(512, 1024))
        using (var graphics = Graphics.FromImage(surface))
        using (var title = new Font("Segoe UI Semibold", 12, GraphicsUnit.Pixel))
        using (var body = new Font("Segoe UI", 12, GraphicsUnit.Pixel))
        {
            graphics.ScaleTransform(512f / 360f, 1024f / 700f);
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Assert(lessons.All(l => graphics.MeasureString(l.Title, title, 299).Height <= 49 &&
                graphics.MeasureString(l.Title, title, 312).Height <= 45 &&
                graphics.MeasureString(l.Summary, body, 312).Height <= 59),
                "ULSA all lesson titles and summaries fit the phone at the minimum font size");
        }
        Assert(!Click(48, 581) && Click(292, 581) && View().Page == 1 &&
            app.HandleInput(new PhoneAppInput(50, 355, 1)) && Click(295, 581) && Click(290, 581) &&
            View().Page == 4 && !Click(290, 581), "ULSA agenda pages through remaining lessons up to the last single item");
        Preview("last-lesson");
        Assert(Click(50, 581) && View().Page == 3 && Click(132, 204) && View().Page == 0,
            "ULSA agenda supports previous and tab reset");
        now = monday.AddHours(13).AddMinutes(31);
        app.Update(Context());
        Assert(View().Dates[0] == monday.AddDays(1).AddHours(8), "ULSA agenda rolls to next day after both windows");
        Assert(Click(221, 204) && View().Passives.Length == 0, "ULSA empty earned list");
        Preview("empty");
        Assert(Click(320, 204) && Click(135, 398) && service.Active == cardio && Click(60, PhoneModal.ButtonTop + 15) &&
            service.Active == cardio && View().Pending == EnrollmentAction.None, "ULSA cancel pause preserves enrollment");
        Assert(Click(135, 398) && Click(250, PhoneModal.ButtonTop + 15) && service.Active == null && View().Paused[0] &&
            File.ReadAllText(path + ".bak") == v1, "ULSA confirmed pause migrates with previous backup");
        service = Load();
        app.Open(Context());
        Assert(service.Paused(cardio) && service.Count(cardio) == 1 && !service.Enroll(cardio) &&
            !service.Missed(now) && !service.CanEnter(Shift.Schedule[0], monday.AddHours(8), true),
            "ULSA paused course keeps progress without attendance or missed alerts");
        Preview("home-paused");
        Assert(Click(30, 65) && Click(150, 245) && View().Screen == Portal.Profile &&
            Click(170, 235) && View().OnHold && app.TryGoBack() && View().Screen == Portal.Profile &&
            app.TryGoBack() && View().Screen == Portal.Home, "ULSA paused enrollment returns to its profile then home");
        Assert(Click(45, 277) && View().Screen == Portal.Catalog, "ULSA catalog accessible after pause");
        Preview("catalog");
        Assert(Click(180, 640) && View().Screen == Portal.Hours && Click(109, 635) &&
            View().Screen == Portal.Catalog, "ULSA catalog footer opens hours and courses without enrollment");
        Assert(Click(75, 290) && Click(110, 530) && Click(250, PhoneModal.ButtonTop + 15) &&
            app.Dialogs.Dismiss() && service.Active == other && !service.Resume(cardio),
            "ULSA allows another course and blocks concurrent resume");
        Assert(!Click(40, 65) && Click(325, 635) && View().Screen == Portal.Profile &&
            View().Enrollments.Length == 2, "ULSA profile shows only existing enrollments");
        Preview("profile");
        Assert(Click(80, 300) && View().OnHold && View().Dates.Length == 0 &&
            Click(288, 204) && !Click(90, 398), "ULSA inactive enrollment cannot displace active course");
        Preview("paused");
        Assert(service.Pause(other) && service.Paused(cardio) && service.Paused(other), "ULSA multiple paused courses");
        app.Open(Context());
        Assert(Click(45, 277) && Click(70, 240) && Click(100, 350) && Click(100, 398) && Click(260, PhoneModal.ButtonTop + 15) &&
            service.Active == cardio && View().Progress == 1 && !service.Missed(now), "ULSA resume restores progress without retroactive absence");
        now = monday.AddDays(1).AddHours(8);
        var requirement = new AcademicRequirement { CourseId = cardio, RequiredLessons = 2 };
        Assert(!service.Acquire("fixture", "Teste", requirement) &&
            service.Finish(cardio, Shift.Schedule[0], now, now.AddHours(4)) &&
            service.Acquire("fixture", "Teste", requirement) && !service.Acquire("fixture", "Teste", requirement),
            "ULSA acquired list requires explicit eligible award, duplicate blocked");
        app.Open(Context());
        Assert(Click(45, 277) && Click(317, 204) && Click(134, 468) && View().Pending == EnrollmentAction.Withdraw &&
            service.Count(cardio) == 2, "ULSA withdrawal requires explicit confirmation");
        Preview("withdraw");
        Assert(Click(60, PhoneModal.ButtonTop + 15) && service.Active == cardio && Click(90, 468) && Click(250, PhoneModal.ButtonTop + 15),
            "ULSA withdrawal supports cancel then confirm");
        service = Load();
        app.Open(Context());
        Assert(service.Active == null && service.Paused(other) && service.Count(cardio) == 0 &&
            Click(320, 638) && Click(175, 555) && View().Screen == Portal.History && View().Passives.Single().Id == "fixture" && service.Enroll(cardio) &&
            !service.CanEnter(Shift.Schedule[1], now.AddHours(5), true), "ULSA withdrawal resets only course, keeps earned passives and daily lock");
        Preview("earned");
        File.AppendAllText(path, " ");
        Assert(!service.Withdraw(cardio) && !service.Pause(cardio) && service.Active == cardio &&
            !service.Withdraw(other) && service.Paused(other), "ULSA write failure cannot publish enrollment changes");
        app.Dispose();
        Assert(new AcademicStore(folder, Console.WriteLine).Select(Guid.NewGuid().ToString("N"), () => now)
            .Passives.Count == 0, "ULSA earned passives isolated across doctors");
    }
}
