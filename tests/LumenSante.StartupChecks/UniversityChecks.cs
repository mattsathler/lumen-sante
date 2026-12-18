using System;
using System.Drawing;
using System.IO;
using System.Linq;
using LumenSante.Academics;
using LumenSante.Apps;
using LumenSante.Apps.Ulsa;
using LumenSante.Characters;
using LumenSante.Interface;
using LumenSante.Persistence;
using LumenSante.Runtime;

internal static partial class Program
{
    private static void UniversityChecks()
    {
        string folder = Path.Combine(root, "university");
        Directory.CreateDirectory(folder);
        var profiles = new CharacterProfileStore(folder, Console.WriteLine);
        var a = CharacterProfile.Create(Location(10));
        var b = CharacterProfile.Create(Location(20));
        Assert(profiles.Save(a) && profiles.Save(b), "ULSA starts from existing v1 doctors");
        string profilePath = Path.Combine(folder, "characters.json");
        string profilesBefore = File.ReadAllText(profilePath);
        string path = Path.Combine(folder, "lsu", a.Id + ".json");
        var monday = new DateTime(2026, 12, 14);
        DateTime Clock() => monday.AddHours(7);
        AcademicStore Reload() => new AcademicStore(folder, Console.WriteLine);
        var store = Reload();
        var student = store.Select(a.Id, Clock);
        Assert(!File.Exists(path) && student.Active == null && Course.Catalog.Select(c => c.Id)
            .SequenceEqual(new[] { "cardiology", "oncology", "neurology", "pulmonology", "endocrinology" }),
            "ULSA lazy migration and five distinct courses");
        foreach (var c in Course.Catalog)
            Assert(Reload().Select(Guid.NewGuid().ToString("N"), Clock).Enroll(c.Id), "ULSA direct enrollment " + c.Id);
        var access = new PhoneAcademics(student);
        access.Revoke();
        Assert(access.DoctorId == null && !access.Enroll("oncology"), "ULSA rejects a retained phone session");
        var app = new PhoneAppRegistry().Create("ulsa");
        PhoneAppContext Context(University service) =>
            new PhoneAppContext(service?.DoctorId ?? a.Id, "Fixture", null, null, service);
        var courses = new PhoneAppInput(45, 280, 0);
        var row = new PhoneAppInput(80, 240, 0);
        var confirm = new PhoneAppInput(80, 530, 0);
        app.Open(Context(null));
        Assert(((UlsaView)app.View).Error != null && !app.HandleInput(row), "ULSA handles missing service");
        app.Open(Context(student));
        Assert(((UlsaView)app.View).Screen == Portal.Home && app.HandleInput(courses) &&
            ((UlsaView)app.View).Screen == Portal.Catalog && !app.HandleInput(new PhoneAppInput(280, 166, 0)),
            "ULSA home without enrollment opens catalog without a passives shortcut");
        app.HandleInput(row);
        app.Back();
        Assert(!app.HandleInput(confirm) && student.Active == null, "ULSA back cancels selection");
        app.Close();
        app.Open(Context(student));
        app.Update(Context(student));
        Assert(app.HandleInput(courses) && app.HandleInput(row) && app.HandleInput(confirm) && student.Active == "cardiology" &&
            !student.Enroll("oncology") && !app.HandleInput(confirm), "ULSA confirms one enrollment");
        Assert(app is IPhoneAppDestination destination && destination.TryOpenDestination("schedule") &&
            ((UlsaView)app.View).Tab == UlsaTab.Schedule && destination.TryOpenDestination("notices") &&
            ((UlsaView)app.View).Screen == Portal.Notices,
            "ULSA notification destinations open only recognized schedule and notice routes");
        app.Update(Context(Reload().Select(b.Id, Clock)));
        Assert(app.View == null && !app.HandleInput(row), "ULSA invalidates on profile change");
        app.Dispose();

        Assert(student.NextTestLesson(Clock()) == monday.AddHours(8) &&
            student.NextTestLesson(monday.AddHours(12)) == monday.AddHours(13) &&
            student.NextTestLesson(monday.AddDays(4).AddHours(17)) == monday.AddDays(7).AddHours(8) &&
            student.NextTestLesson(monday.AddDays(6)) == monday.AddDays(7).AddHours(8) &&
            student.Count(student.Active) == 0, "ULSA test clock targets next weekday shift without granting attendance");
        var morning = Shift.Schedule[0];
        var afternoon = Shift.Schedule[1];
        foreach (var shift in Shift.Schedule)
        {
            DateTime start = monday.AddMinutes(shift.Opens);
            Assert(!student.CanEnter(shift, start.AddSeconds(-1), true) && student.CanEnter(shift, start, true) &&
                student.CanEnter(shift, start.AddMinutes(60), true) && !student.CanEnter(shift, start.AddMinutes(61), true) &&
                !student.CanEnter(shift, start, false) && !student.CanEnter(shift, start.AddDays(5), true) &&
                !student.CanEnter(shift, start.AddDays(6), true), "ULSA boundaries and door " + shift.Start);
            Assert(!student.Finish(student.Active, shift, start, start) &&
                !student.Finish(student.Active, shift, start.AddHours(2), monday.AddHours(shift.End)) &&
                student.Count(student.Active) == 0, "ULSA no partial or late credit");
        }
        var noticeStudent = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        Assert(noticeStudent.Enroll("cardiology"), "ULSA notification fixture enrollment");
        var noticeQueue = new PhoneNotificationService();
        noticeQueue.BeginSession(noticeStudent.DoctorId);
        var producer = new UlsaNotificationProducer();
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(15));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(16));
        Assert(noticeQueue.ActiveCount == 1 && noticeQueue.Ordered[0].Id.EndsWith(":before", StringComparison.Ordinal),
            "ULSA emits one 15-minute reminder through the shared queue");
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(30));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(13).AddMinutes(30));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(13).AddMinutes(31));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(15));
        Assert(noticeQueue.ActiveCount == 3 && !noticeStudent.Attended(monday) &&
            noticeQueue.Ordered.Any(item => item.Id.EndsWith(":open", StringComparison.Ordinal)) &&
            noticeQueue.Ordered.Any(item => item.Id.EndsWith(":missed", StringComparison.Ordinal)),
            "ULSA replays and clock recalculation do not duplicate start or missed notices");
        string noticeRecord = Path.Combine(folder, "lsu", noticeStudent.DoctorId + ".json");
        string savedNoticeState = File.ReadAllText(noticeRecord);
        string missedId = noticeQueue.Ordered.Single(item => item.Id.EndsWith(":missed", StringComparison.Ordinal)).Id;
        Assert(noticeQueue.Dismiss(missedId) && File.ReadAllText(noticeRecord) == savedNoticeState,
            "dismissing a phone notice changes no persisted ULSA attendance or enrollment data");
        Assert(!student.Missed(monday.AddHours(9)) && student.NextTestLesson(monday.AddHours(9)) == monday.AddHours(13),
            "ULSA skipping morning leaves the afternoon replay available");
        var requirement = new AcademicRequirement { CourseId = "cardiology", RequiredLessons = 3 };
        for (int i = 0; i < 10; i++)
        {
            var day = monday.AddDays(i + 2 * (i / 5));
            var shift = Shift.Schedule[i % 2];
            var entry = day.AddHours(shift.Start);
            var end = day.AddHours(shift.End);
            Assert(student.Finish("cardiology", shift, entry, end), "ULSA credit " + (i + 1));
            student = Reload().Select(a.Id, Clock);
            var other = shift == morning ? afternoon : morning;
            Assert(!student.CanEnter(other, day.AddHours(other.Start), true) &&
                !student.Finish("cardiology", other, day.AddHours(other.Start), day.AddHours(other.End)) &&
                student.NextTestLesson(end).Date > day, "ULSA locks both daily showings after reload " + (i + 1));
            Assert(student.Count("cardiology") == i + 1 && !student.Finish("cardiology", shift, entry, end) &&
                !student.Missed(day.AddHours(17)) && student.Eligible(requirement) == (i >= 2) &&
                !student.Eligible(new AcademicRequirement { CourseId = "oncology", RequiredLessons = 1 }) &&
                (student.Active == null) == (i == 9), "ULSA reload, unique session and eligibility " + (i + 1));
        }
        Assert(!student.Enroll("cardiology") && student.Enroll("endocrinology") &&
            !student.CanEnter(morning, monday.AddDays(11).AddHours(8), true) && student.Eligible(requirement),
            "ULSA graduation retained across courses, no shared shift");
        Assert(student.NextTestLesson(Clock()) == monday.AddDays(14).AddHours(8),
            "ULSA test clock skips credited shifts after a game clock rewind");
        var missed = monday.AddDays(14).AddHours(13).AddMinutes(31);
        Assert(!student.Missed(missed.AddHours(-5)) && !student.Missed(missed.AddMinutes(-1)) &&
            student.CanEnter(afternoon, missed.AddMinutes(-1), true) && student.Missed(missed) &&
            !Reload().Select(a.Id, Clock).Missed(missed) && student.Count(student.Active) == 0,
            "ULSA reports a single absence only after the replay window closes");

        string header = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LumenSante", "assets", "phone", "ulsa_header.png");
        CourseManagementChecks(folder, header);
        using (var logo = Image.FromFile(header))
        using (var headerCopy = new Bitmap(logo, 756, 252))
        using (var page = UlsaArtwork.Render(new UlsaView(student, null, null, student.Active), headerCopy))
        {
            HudTextureFiles.SaveGenerated(page, folder);
            page.Save(Path.Combine(folder, "preview.png"), System.Drawing.Imaging.ImageFormat.Png);
            Assert(page.Width == 512 && page.Height == 1024, "ULSA phone artwork with packaged header");
        }
        Assert(File.ReadAllText(profilePath) == profilesBefore && File.Exists(path + ".bak"), "ULSA preserves profiles and creates backup");
        string valid = File.ReadAllText(path);
        foreach (string invalid in new[] { valid.Replace("\"Version\":2", "\"Version\":3"), valid.Insert(1, "\"Extra\":42,") })
        {
            File.WriteAllText(path, invalid);
            Assert(Reload().Select(a.Id, Clock) == null && File.ReadAllText(path) == invalid, "ULSA protects unsupported fields and versions");
        }
        File.WriteAllText(path, "{broken");
        store = Reload();
        student = store.Select(a.Id, Clock);
        Assert(student.Count("cardiology") == 10 && student.Active == "endocrinology", "ULSA recovers valid backup");
        string before = File.ReadAllText(path);
        // A pre-ULSA file can have two earned credits on a single date.
        string legacy = before.Replace(afternoon.Key(monday.AddDays(1)), afternoon.Key(monday));
        File.WriteAllText(path, legacy);
        var existing = Reload().Select(a.Id, Clock);
        Assert(legacy != before && existing.Count("cardiology") == 10 && existing.Attended(monday) &&
            !existing.CanEnter(afternoon, monday.AddHours(13), true), "ULSA preserves legacy same-day credits");
        File.WriteAllText(path, before);
        File.WriteAllText(path, before + " ");
        Assert(!student.Finish(student.Active, morning, monday.AddDays(14).AddHours(8), monday.AddDays(14).AddHours(12)) &&
            student.Count(student.Active) == 0, "ULSA failed write never credits in memory");
        var second = store.Select(b.Id, Clock);
        Assert(student.DoctorId == null && second.Active == null && second.Enroll("oncology") &&
            second.Finish("oncology", morning, monday.AddHours(8), monday.AddHours(12)), "ULSA isolated second doctor");
        Assert(profiles.Delete(a.Id), "ULSA profile removed");
        store.Delete(a.Id);
        Assert(!Directory.GetFiles(Path.GetDirectoryName(path), a.Id + "*").Any() &&
            Reload().Select(b.Id, Clock).Count("oncology") == 1, "ULSA deletes only selected doctor including backups");
        var blocked = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        File.WriteAllText(Path.Combine(folder, "lsu", blocked.DoctorId + ".json"), "external");
        app = new UlsaApp();
        app.Open(Context(blocked));
        Assert(app.HandleInput(courses) && app.HandleInput(row) && app.HandleInput(confirm) && ((UlsaView)app.View).Error != null &&
            blocked.Active == null, "ULSA UI rejects failed enrollment");
        app.Dispose();
    }
}
