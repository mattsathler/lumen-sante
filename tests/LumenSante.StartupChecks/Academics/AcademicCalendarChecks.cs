using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using LumenSante.Academics;
using LumenSante.Apps;
using LumenSante.Persistence;

internal static partial class Program
{
    private static void AcademicCalendarChecks()
    {
        string folder = Path.Combine(root, "calendar");
        string id = Guid.NewGuid().ToString("N");
        string path = Path.Combine(folder, "lsu", id + ".json");
        const string course = "oncology";
        var monday = new DateTime(2013, 12, 23);
        var now = monday.AddHours(7);
        var json = new JavaScriptSerializer();
        University Load() => new AcademicStore(folder, Console.WriteLine).Select(id, () => now);
        AcademicRecord Disk() => json.Deserialize<AcademicRecord>(File.ReadAllText(path));
        var student = Load();
        AgendaEvent[] Read() => student.Schedule(id, now).ToArray();
        Assert(student.Enroll(course) && Disk().Version == 5 &&
            Disk().Calendar.Count(e => e.Status == "Planned") == 14 &&
            Disk().Calendar.Single(e => e.Kind == "Enroll").Time == now,
            "ULSA stores the entire provisional course and enrollment together");
        now = monday.AddHours(14);
        Assert(student.Missed(now) && !student.Missed(now), "Calendar commits missed lesson once");
        student = Load();
        var missed = Read().Where(e => e.Status == AgendaStatus.Missed).ToArray();
        Assert(missed.Length == 2 && missed.All(e => e.Start.Date == monday && e.Title.Contains("Aula 1")) &&
            Read().Any(e => e.Start == monday.AddDays(1).AddHours(8) && e.Title.Contains("Aula 1")),
            "Both missed slots survive reload and the next day repeats the same lesson");
        now = monday.AddDays(1).AddHours(12);
        Assert(student.Finish(course, Shift.Schedule[0], now.AddHours(-4), now) && student.Pause(course),
            "ULSA records attendance then pause");
        student = Load();
        Assert(student.Paused(course) && !Read().Any(e => e.Status == AgendaStatus.Scheduled) &&
            Read().Count(e => e.Status == AgendaStatus.Missed) == 2 &&
            Read().Any(e => e.Title.StartsWith("Trancamento")) &&
            Read().Any(e => e.Status == AgendaStatus.Waived), "Pause removes projections but keeps history and waived repeat");
        now = monday.AddDays(4).AddHours(7);
        Assert(student.Resume(course), "Resume calendar after two inactive school days");
        student = Load();
        Assert(Read().Any(e => e.Title.StartsWith("Retomada") && e.Start == now) &&
            !Read().Any(e => e.Start.Date == monday.AddDays(2) || e.Start.Date == monday.AddDays(3)) &&
            Read().Any(e => e.Start == now.Date.AddHours(8) && e.Title.StartsWith("Aula 2")),
            "Resume does not manufacture classes during pause or discard earlier absence");
        int rating = Disk().Evaluations[course].Rating;
        now = monday.AddDays(8).AddHours(7);
        Assert(student.AdvanceCalendar(now) && !student.AdvanceCalendar(now) &&
            Disk().Calendar.Where(e => e.Status == "Missed").Select(e => e.Time.Date)
                .SequenceEqual(new[] { monday, monday.AddDays(4), monday.AddDays(7) }) &&
            Disk().Evaluations[course].Rating == rating && student.Count(course) == 1,
            "Clock jump archives missed weekdays only, without extra credit or rating changes");
        student = Load();
        Assert(student.Withdraw(course) && student.Count(course) == 0 &&
            Load().Schedule(id, now).Any(e => e.Title.StartsWith("Aula 1") && e.Status == AgendaStatus.Completed) &&
            !Read().Any(e => e.Status == AgendaStatus.Scheduled), "Withdrawal retains completed lessons without restoring credits");
        Assert(student.Enroll(course) && Read().Any(e => e.Start == now.Date.AddHours(8) && e.Title.StartsWith("Aula 1")),
            "New enrollment starts from lesson one");
        string saved = File.ReadAllText(path);
        File.WriteAllText(path, saved + " ");
        Assert(!student.Pause(course) && student.Active == course && Read().Count(e => e.Title.StartsWith("Trancamento")) == 1,
            "Rejected academic write leaves calendar unchanged");
        File.WriteAllText(path, saved);
        var other = Guid.NewGuid().ToString("N");
        Assert(!new AcademicStore(folder, Console.WriteLine).Select(other, () => now).Schedule(other, now).Any(),
            "Calendar is isolated between doctors");

        File.WriteAllText(path, "{broken");
        var backup = Load();
        Assert(backup != null && backup.Active == null && backup.Schedule(id, now)
            .Count(e => e.Status == AgendaStatus.Missed) == 6, "Calendar and academic state recover together from backup");

        var examId = Guid.NewGuid().ToString("N");
        now = monday.AddHours(7);
        var exams = new AcademicStore(folder, Console.WriteLine).Select(examId, () => now);
        Assert(exams.Enroll(course), "Enrollment for missed assessment");
        for (int i = 0; i < 3; i++)
        {
            now = monday.AddDays(i).AddHours(12);
            Assert(exams.Finish(course, Shift.Schedule[0], now.AddHours(-4), now), "Attendance before missed assessment " + i);
        }
        now = monday.AddDays(3).AddHours(14);
        Assert(exams.Missed(now), "Missed assessment recorded");
        exams = new AcademicStore(folder, Console.WriteLine).Select(examId, () => now);
        var assessments = exams.Schedule(examId, now).Where(e => e.Category == "Provas").ToArray();
        Assert(assessments.Single(e => e.Status == AgendaStatus.Missed).Start.Date == now.Date &&
            assessments.Any(e => e.Start.Date == now.Date.AddDays(1) && e.Status == AgendaStatus.Scheduled) &&
            exams.Count(course) == 3, "Missed assessment remains visible alongside its new date");
        now = monday.AddDays(8).AddHours(7);
        var raw = json.Deserialize<Dictionary<string, object>>(saved);
        raw.Remove("Calendar");
        raw["Version"] = 4;
        raw["Attendance"] = new Dictionary<string, string> { ["20131219-13"] = course, ["20131220-8"] = course };
        raw["PastSessions"] = new string[0];
        raw["Notices"] = new[] { "20131225-13" };
        raw["EnrolledTicks"] = monday.AddDays(1).AddHours(14).Ticks;
        string legacy = json.Serialize(raw);
        File.WriteAllText(path, legacy);
        student = Load();
        Assert(File.ReadAllText(path) == legacy && student.Count(course) == 2 &&
            Read().Single(e => e.Status == AgendaStatus.Missed).Start.Date == monday.AddDays(2) &&
            !Read().Any(e => e.Start.Date == monday || (e.Start.Date == monday.AddDays(1) && e.Category == "Aulas")),
            "v4 imports known notices and attendance without fabricating December 23 or 24 sessions");
        Assert(student.Pause(course) && File.ReadAllText(path + ".bak") == legacy &&
            Load().Schedule(id, now).Any(e => e.Status == AgendaStatus.Missed),
            "v4 first successful write keeps original backup and preserves notice after pause");
        var unsupported = File.ReadAllText(path).Replace("\"Calendar\":[{", "\"Calendar\":[{\"Future\":1,");
        File.WriteAllText(path, unsupported);
        Assert(Load() == null && File.ReadAllText(path) == unsupported, "Future calendar fields are protected against rollback");
    }
}
