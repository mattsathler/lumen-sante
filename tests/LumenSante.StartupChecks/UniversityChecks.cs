using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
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
        int SavedRating(string file, string course)
        {
            var raw = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(file));
            var evaluations = (Dictionary<string, object>)raw["Evaluations"];
            var state = (Dictionary<string, object>)evaluations[course];
            return Convert.ToInt32(state["Rating"]);
        }
        var monday = new DateTime(2026, 12, 14);
        DateTime Clock() => monday.AddHours(7);
        AcademicStore Reload() => new AcademicStore(folder, Console.WriteLine);
        var store = Reload();
        var student = store.Select(a.Id, Clock);
        Assert(!File.Exists(path) && student.Active == null && Course.Catalog.Select(c => c.Id)
            .SequenceEqual(new[] { "cardiology", "oncology", "neurology", "pulmonology", "endocrinology" }),
            "ULSA lazy migration and five distinct courses");
        Assert(Course.Catalog.All(c => student.Grade(c.Id) == "B"), "ULSA starts all five courses at grade B");
        foreach (var c in Course.Catalog)
            Assert(Reload().Select(Guid.NewGuid().ToString("N"), Clock).Enroll(c.Id), "ULSA direct enrollment " + c.Id);
        var access = new PhoneAcademics(student);
        access.Revoke();
        Assert(access.DoctorId == null && !access.Enroll("oncology"), "ULSA rejects a retained phone session");
        var app = new PhoneAppRegistry().Create("ulsa");
        var enrollmentInbox = new PhoneNotificationService(Clock);
        enrollmentInbox.BeginSession(student.DoctorId);
        PhoneAppContext Context(University service) =>
            new PhoneAppContext(service?.DoctorId ?? a.Id, "Fixture", null, null, service, enrollmentInbox);
        var courses = new PhoneAppInput(45, 280, 0);
        var row = new PhoneAppInput(80, 240, 0);
        var confirm = new PhoneAppInput(80, 530, 0);
        var accept = new PhoneAppInput(250, PhoneModal.ButtonTop + 15, 0);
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
        Assert(app.HandleInput(courses) && app.HandleInput(row) && app.HandleInput(confirm) && student.Active == null &&
            app.HandleInput(accept) && student.Active == "cardiology" &&
            !student.Enroll("oncology") && !app.HandleInput(confirm) && Course.Catalog.All(c => SavedRating(path, c.Id) == 3),
            "ULSA confirms one enrollment with rating B across all five courses");
        Assert(enrollmentInbox.ActiveCount == 0 && app.Dialogs.Current.Title == "Matrícula confirmada" &&
            app.HandleInput(accept) && ((UlsaView)app.View).Course.Id == "cardiology",
            "ULSA enrollment opens a result modal without duplicate pushes");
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
            student.NextTestReminder(Clock()) == monday.AddHours(7).AddMinutes(50) &&
            student.NextTestReminder(monday.AddHours(7).AddMinutes(55)) == monday.AddHours(8) &&
            student.Count(student.Active) == 0, "ULSA test clock targets the next reminder or session without granting attendance");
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
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(49));
        Assert(noticeQueue.ActiveCount == 0, "ULSA does not send a class reminder before its ten-minute lead time");
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(50));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(51));
        Assert(noticeQueue.ActiveCount == 1 && noticeQueue.Ordered[0].Title == "Aula da ULSA em 10 minutos" &&
            noticeQueue.Ordered[0].Id.EndsWith(":lesson:08", StringComparison.Ordinal),
            "ULSA emits one ten-minute morning lesson reminder through the shared queue");
        var lateNoticeStudent = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        Assert(lateNoticeStudent.Enroll("cardiology"), "ULSA late reminder fixture enrollment");
        var lateNoticeQueue = new PhoneNotificationService();
        lateNoticeQueue.BeginSession(lateNoticeStudent.DoctorId);
        producer.Update(lateNoticeStudent, true, lateNoticeQueue, monday.AddHours(8).AddMinutes(1));
        Assert(lateNoticeQueue.ActiveCount == 0, "ULSA does not deliver a reminder after its session has started");
        var attendedNoticeStudent = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        Assert(attendedNoticeStudent.Enroll("cardiology"), "ULSA attended reminder fixture enrollment");
        var attendedNoticeQueue = new PhoneNotificationService();
        attendedNoticeQueue.BeginSession(attendedNoticeStudent.DoctorId);
        producer.Update(attendedNoticeStudent, true, attendedNoticeQueue, monday.AddHours(7).AddMinutes(50));
        Assert(attendedNoticeStudent.Finish("cardiology", morning, monday.AddHours(8), monday.AddHours(12)),
            "ULSA morning attendance follows its push reminder");
        producer.Update(attendedNoticeStudent, true, attendedNoticeQueue, monday.AddHours(12).AddMinutes(50));
        Assert(attendedNoticeQueue.ActiveCount == 1 && attendedNoticeQueue.Ordered.All(item => item.Id.EndsWith(":lesson:08", StringComparison.Ordinal)),
            "ULSA suppresses the afternoon replay reminder after attendance");
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(12).AddMinutes(50));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(12).AddMinutes(51));
        Assert(noticeQueue.ActiveCount == 2 && noticeQueue.Ordered.Any(item => item.Id.EndsWith(":lesson:13", StringComparison.Ordinal)),
            "ULSA emits one ten-minute afternoon lesson reminder");
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(13).AddMinutes(30));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(13).AddMinutes(31));
        producer.Update(noticeStudent, true, noticeQueue, monday.AddHours(7).AddMinutes(50));
        var noticedReload = Reload().Select(noticeStudent.DoctorId, Clock);
        Assert(noticeQueue.ActiveCount == 3 && !noticeStudent.Attended(monday) &&
            SavedRating(Path.Combine(folder, "lsu", noticeStudent.DoctorId + ".json"), "cardiology") == 2 &&
            !noticedReload.Missed(monday.AddHours(13).AddMinutes(31)) &&
            noticeQueue.Ordered.Any(item => item.Id.EndsWith(":lesson:08", StringComparison.Ordinal)) &&
            noticeQueue.Ordered.Any(item => item.Id.EndsWith(":lesson:13", StringComparison.Ordinal)) &&
            noticeQueue.Ordered.Any(item => item.Id.EndsWith(":missed", StringComparison.Ordinal)),
            "ULSA replays and clock recalculation do not duplicate either lesson or missed notice");
        string noticeRecord = Path.Combine(folder, "lsu", noticeStudent.DoctorId + ".json");
        string savedNoticeState = File.ReadAllText(noticeRecord);
        string missedId = noticeQueue.Ordered.Single(item => item.Id.EndsWith(":missed", StringComparison.Ordinal)).Id;
        Assert(noticeQueue.Dismiss(missedId) && File.ReadAllText(noticeRecord) == savedNoticeState,
            "dismissing a phone notice changes no persisted ULSA attendance or enrollment data");
        Assert(!student.Missed(monday.AddHours(9)) && student.NextTestLesson(monday.AddHours(9)) == monday.AddHours(13),
            "ULSA skipping morning leaves the afternoon replay available");
        var examNoticeStudent = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        Assert(examNoticeStudent.Enroll("cardiology"), "ULSA exam notification fixture enrollment");
        for (int i = 1; i <= 3; i++)
        {
            var day = monday.AddDays(i);
            Assert(examNoticeStudent.Finish("cardiology", morning, day.AddHours(8), day.AddHours(12)),
                "ULSA exam notification fixture lesson " + i);
        }
        DateTime examNoticeDate = monday.AddDays(4);
        Assert(examNoticeStudent.NextTestReminder(examNoticeDate.AddHours(7)) == examNoticeDate.AddHours(7).AddMinutes(30),
            "ULSA test clock targets thirty minutes before a scheduled assessment");
        var examNoticeQueue = new PhoneNotificationService();
        examNoticeQueue.BeginSession(examNoticeStudent.DoctorId);
        producer.Update(examNoticeStudent, true, examNoticeQueue, examNoticeDate.AddHours(7).AddMinutes(29));
        Assert(examNoticeQueue.ActiveCount == 0 && examNoticeStudent.IsAssessment(examNoticeDate),
            "ULSA assessment reminder waits until thirty minutes before the session");
        producer.Update(examNoticeStudent, true, examNoticeQueue, examNoticeDate.AddHours(7).AddMinutes(30));
        producer.Update(examNoticeStudent, true, examNoticeQueue, examNoticeDate.AddHours(12).AddMinutes(30));
        producer.Update(examNoticeStudent, true, examNoticeQueue, examNoticeDate.AddHours(12).AddMinutes(31));
        Assert(examNoticeQueue.ActiveCount == 2 && examNoticeQueue.Ordered.All(item => item.Title == "Prova da ULSA em 30 minutos") &&
            examNoticeQueue.Ordered.Any(item => item.Id.EndsWith(":assessment:08", StringComparison.Ordinal)) &&
            examNoticeQueue.Ordered.Any(item => item.Id.EndsWith(":assessment:13", StringComparison.Ordinal)),
            "ULSA sends one thirty-minute exam reminder for both available shifts");
        var requirement = new AcademicRequirement { CourseId = "cardiology", RequiredLessons = 3 };
        DateTime lessonDay = monday.AddDays(2);
        for (int i = 0; i < 10; i++)
        {
            var day = lessonDay;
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
                student.Active == "cardiology", "ULSA reload, unique session and eligibility " + (i + 1));
            if (i == 0) Assert(SavedRating(path, "cardiology") == 4,
                "ULSA attendance changes rating once and survives a same-day reload");
            if (i == 2) Assert(SavedRating(path, "cardiology") == 5,
                "ULSA internal rating caps at A+ after attendance");
            lessonDay = day.AddDays(1);
            if (lessonDay.DayOfWeek == DayOfWeek.Saturday) lessonDay = lessonDay.AddDays(2);
            if (i == 2 || i == 5 || i == 8 || i == 9)
            {
                if (i == 9)
                {
                    foreach (var absence in new[] { lessonDay, lessonDay.AddDays(1), lessonDay.AddDays(2) })
                        Assert(student.Missed(absence.AddHours(13).AddMinutes(31)), "ULSA final assessment rating boundary absence " + absence.ToString("yyyyMMdd"));
                    lessonDay = lessonDay.AddDays(3);
                }
                var examShift = morning;
                var examEnd = lessonDay.AddHours(examShift.End);
                Assert(student.SessionTitle(lessonDay.AddHours(examShift.Start)) == (i == 9 ? "prova final" : "prova periódica") &&
                    student.Finish("cardiology", examShift, lessonDay.AddHours(examShift.Start), examEnd),
                    "ULSA in-person assessment after lesson " + (i + 1));
                student = Reload().Select(a.Id, Clock);
                if (i == 2) Assert(student.Grade("cardiology") == "A+", "ULSA published grade rises by no more than two levels from B");
                lessonDay = lessonDay.AddDays(1);
                if (lessonDay.DayOfWeek == DayOfWeek.Saturday) lessonDay = lessonDay.AddDays(2);
            }
        }
        Assert(student.Active == null && student.Grade("cardiology") == "B" && !student.Enroll("cardiology") && student.Enroll("endocrinology") &&
            !student.CanEnter(morning, monday.AddDays(11).AddHours(8), true) && student.Eligible(requirement),
            "ULSA graduation retained across courses, no shared shift");
        Assert(student.NextTestLesson(Clock()) == monday.AddHours(8),
            "ULSA test clock permits the next uncredited weekday after a rewind");

        var recoveryStudent = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        Assert(recoveryStudent.Enroll("cardiology"), "ULSA recovery fixture enrollment");
        for (int i = 1; i <= 3; i++)
        {
            var day = monday.AddDays(i);
            Assert(recoveryStudent.Finish("cardiology", morning, day.AddHours(8), day.AddHours(12)),
                "ULSA recovery fixture lesson " + i);
        }
        foreach (int offset in new[] { 4, 7, 8, 9 })
            Assert(recoveryStudent.Missed(monday.AddDays(offset).AddHours(13).AddMinutes(31)),
                "ULSA rating decreases once after both windows, day " + offset);
        var examDate = monday.AddDays(10);
        Assert(recoveryStudent.SessionTitle(examDate.AddHours(8)) == "prova periódica" &&
            recoveryStudent.Finish("cardiology", morning, examDate.AddHours(8), examDate.AddHours(12)) &&
            recoveryStudent.Grade("cardiology") == "C" && recoveryStudent.NextAssessment("cardiology").StartsWith("Aula de reforço", StringComparison.Ordinal),
            "ULSA C grade schedules recovery three calendar days after an in-person exam");
        var reinforcement1 = examDate.AddDays(3);
        var reinforcement2 = reinforcement1.AddDays(1);
        var recoveryExam = reinforcement1.AddDays(2);
        var recoveryNoticeQueue = new PhoneNotificationService();
        recoveryNoticeQueue.BeginSession(recoveryStudent.DoctorId);
        producer.Update(recoveryStudent, true, recoveryNoticeQueue, reinforcement1.AddHours(7).AddMinutes(50));
        Assert(recoveryNoticeQueue.ActiveCount == 1 && recoveryNoticeQueue.Ordered[0].Title == "Aula da ULSA em 10 minutos",
            "ULSA sends the regular lesson reminder for a weekend recovery reinforcement");
        Assert(recoveryStudent.SessionTitle(reinforcement1) == "aula de reforço", "ULSA identifies first recovery reinforcement");
        Assert(recoveryStudent.CanEnter(morning, reinforcement1.AddHours(8), true), "ULSA opens recovery session at the regular time on day three");
        Assert(
            recoveryStudent.Finish("cardiology", morning, reinforcement1.AddHours(8), reinforcement1.AddHours(12)), "ULSA first reinforcement session opens on calendar day three");
        Assert(recoveryStudent.SessionTitle(reinforcement2) == "aula de reforço" &&
            recoveryStudent.Finish("cardiology", morning, reinforcement2.AddHours(8), reinforcement2.AddHours(12)), "ULSA second reinforcement session opens on the following day");
        producer.Update(recoveryStudent, true, recoveryNoticeQueue, recoveryExam.AddHours(7).AddMinutes(30));
        Assert(recoveryStudent.SessionTitle(recoveryExam) == "prova de recuperação" && recoveryNoticeQueue.ActiveCount == 2 &&
            recoveryNoticeQueue.Ordered.Any(item => item.Title == "Prova da ULSA em 30 minutos") &&
            recoveryStudent.Finish("cardiology", morning, recoveryExam.AddHours(8), recoveryExam.AddHours(12)) &&
            recoveryStudent.Grade("cardiology") == "A", "ULSA recovery exam occurs on the third day and updates the grade");

        var failedStudent = Reload().Select(Guid.NewGuid().ToString("N"), Clock);
        Assert(failedStudent.Enroll("neurology"), "ULSA failed-course fixture enrollment");
        for (int i = 1; i <= 3; i++)
        {
            var day = monday.AddDays(i);
            Assert(failedStudent.Finish("neurology", morning, day.AddHours(8), day.AddHours(12)), "ULSA failure fixture lesson " + i);
        }
        foreach (int offset in new[] { 4, 7, 8, 9, 10 })
            Assert(failedStudent.Missed(monday.AddDays(offset).AddHours(13).AddMinutes(31)), "ULSA failure fixture absence " + offset);
        Assert(SavedRating(Path.Combine(folder, "lsu", failedStudent.DoctorId + ".json"), "neurology") == 0,
            "ULSA internal rating bottoms out at F after repeated absences");
        var failedExam = monday.AddDays(11);
        Assert(failedStudent.Finish("neurology", morning, failedExam.AddHours(8), failedExam.AddHours(12)) &&
            failedStudent.NeedsRestart("neurology") && failedStudent.Active == null && !failedStudent.Enroll("neurology") &&
            failedStudent.Restart("neurology") && failedStudent.Active == "neurology" && failedStudent.Count("neurology") == 0 &&
            failedStudent.Grade("neurology") == "B", "ULSA D/F fails without graduation and confirmed restart resets course to B");

        string secondRecoveryId = Guid.NewGuid().ToString("N");
        var secondRecoveryDate = monday.AddDays(5);
        var secondRecoveryRecord = new AcademicRecord
        {
            Version = 4, DoctorId = secondRecoveryId, Active = "cardiology", EnrolledTicks = monday.Ticks,
            Attendance = Enumerable.Range(1, 3).ToDictionary(i => morning.Key(monday.AddDays(i)), i => "cardiology"),
            Notices = new System.Collections.Generic.List<string>(), Paused = new System.Collections.Generic.List<string>(),
            PastSessions = new System.Collections.Generic.List<string>(), Passives = new System.Collections.Generic.List<EarnedPassive>(),
            Evaluations = Course.Catalog.ToDictionary(c => c.Id, c => new AcademicCourseState())
        };
        secondRecoveryRecord.Evaluations["cardiology"] = new AcademicCourseState
        { Rating = 1, Grade = 2, AssessedLessons = 3, RecoveryAttempt = 1, RecoveryLessons = 2,
            RecoveryDate = secondRecoveryDate.AddDays(-2).ToString("yyyyMMdd") };
        var secondRecovery = new University(secondRecoveryRecord, value => value.Valid(secondRecoveryId), () => monday.AddDays(5).AddHours(7));
        var weekendRecoveryQueue = new PhoneNotificationService();
        weekendRecoveryQueue.BeginSession(secondRecoveryId);
        producer.Update(secondRecovery, true, weekendRecoveryQueue, secondRecoveryDate.AddHours(7).AddMinutes(30));
        Assert(secondRecovery.IsAssessment(secondRecoveryDate) && secondRecovery.NextTestReminder(monday.AddDays(4).AddHours(7)) == secondRecoveryDate.AddHours(7).AddMinutes(30) &&
            weekendRecoveryQueue.ActiveCount == 1 && weekendRecoveryQueue.Ordered[0].Title == "Prova da ULSA em 30 minutos",
            "ULSA test clock and phone reminder support a weekend recovery exam");
        Assert(secondRecovery.Finish("cardiology", morning, secondRecoveryDate.AddHours(8), secondRecoveryDate.AddHours(12)) &&
            secondRecovery.NeedsRestart("cardiology") && secondRecovery.Active == null,
            "ULSA C on the second recovery attempt fails and offers restart without graduation");

        string finalRecoveryId = Guid.NewGuid().ToString("N");
        int[] classDays = { 1, 2, 3, 4, 7, 8, 9, 10, 11, 14 };
        var finalRecoveryRecord = new AcademicRecord
        {
            Version = 4, DoctorId = finalRecoveryId, Active = "cardiology", EnrolledTicks = monday.Ticks,
            Attendance = classDays.ToDictionary(i => morning.Key(monday.AddDays(i)), i => "cardiology"),
            Notices = new System.Collections.Generic.List<string>(), Paused = new System.Collections.Generic.List<string>(),
            PastSessions = new System.Collections.Generic.List<string>(), Passives = new System.Collections.Generic.List<EarnedPassive>(),
            Evaluations = Course.Catalog.ToDictionary(c => c.Id, c => new AcademicCourseState())
        };
        finalRecoveryRecord.Evaluations["cardiology"] = new AcademicCourseState { Rating = 1, Grade = 3, AssessedLessons = 9 };
        AcademicRecord persistedFinalRecovery = finalRecoveryRecord;
        var finalRecovery = new University(finalRecoveryRecord, value =>
        { if (!value.Valid(finalRecoveryId)) return false; persistedFinalRecovery = value; return true; }, () => monday.AddDays(15).AddHours(7));
        var finalExam = monday.AddDays(15);
        Assert(finalRecovery.Finish("cardiology", morning, finalExam.AddHours(8), finalExam.AddHours(12)) &&
            finalRecovery.Grade("cardiology") == "C" && finalRecovery.Active == "cardiology" &&
            !finalRecovery.NeedsRestart("cardiology"), "ULSA C on final exam schedules recovery without graduation");
        var finalRecoveryStart = finalExam.AddDays(3);
        Assert(finalRecovery.Finish("cardiology", morning, finalRecoveryStart.AddHours(8), finalRecoveryStart.AddHours(12)) &&
            finalRecovery.Finish("cardiology", morning, finalRecoveryStart.AddDays(1).AddHours(8), finalRecoveryStart.AddDays(1).AddHours(12)) &&
            finalRecovery.Finish("cardiology", morning, finalRecoveryStart.AddDays(2).AddHours(8), finalRecoveryStart.AddDays(2).AddHours(12)) &&
            finalRecovery.Active == null && finalRecovery.Grade("cardiology") == "A" && persistedFinalRecovery.Valid(finalRecoveryId),
            "ULSA recovery after final exam completes and persists graduation only at B or higher");
        string excellentFinalId = Guid.NewGuid().ToString("N");
        var excellentRecord = finalRecoveryRecord.Copy();
        excellentRecord.DoctorId = excellentFinalId;
        excellentRecord.Evaluations["cardiology"] = new AcademicCourseState { Rating = 5, Grade = 3, AssessedLessons = 9 };
        var excellentStudent = new University(excellentRecord, value => value.Valid(excellentFinalId), () => monday.AddDays(15).AddHours(7));
        Assert(excellentStudent.Finish("cardiology", morning, finalExam.AddHours(8), finalExam.AddHours(12)) &&
            excellentStudent.Active == null && excellentStudent.Grade("cardiology") == "A+",
            "ULSA final assessment accepts A+ and records graduation");

        var missedDay = lessonDay.AddDays(1);
        while (missedDay.DayOfWeek == DayOfWeek.Saturday || missedDay.DayOfWeek == DayOfWeek.Sunday) missedDay = missedDay.AddDays(1);
        var missed = missedDay.AddHours(13).AddMinutes(31);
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
        foreach (string invalid in new[] { valid.Replace("\"Version\":4", "\"Version\":5"), valid.Insert(1, "\"Extra\":42,") })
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
        string legacy = before.Replace(morning.Key(monday.AddDays(2)), afternoon.Key(monday.AddDays(2)));
        File.WriteAllText(path, legacy);
        var existing = Reload().Select(a.Id, Clock);
        Assert(legacy != before && existing.Count("cardiology") == 10 && existing.Attended(monday.AddDays(2)) &&
            !existing.CanEnter(afternoon, monday.AddDays(2).AddHours(13), true), "ULSA preserves legacy same-day credits");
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
        Assert(app.HandleInput(courses) && app.HandleInput(row) && app.HandleInput(confirm) && app.HandleInput(accept) && app.Dialogs.Current.Title == "Falha na matrícula" &&
            blocked.Active == null, "ULSA UI rejects failed enrollment");
        app.Dispose();
    }
}
