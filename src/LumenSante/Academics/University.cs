using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;

namespace LumenSante.Academics
{
    internal sealed class Lesson
    {
        internal readonly string Id;
        internal readonly string Title;
        internal readonly string Summary;

        private Lesson(string id, string title, string summary)
        {
            Id = id;
            Title = title;
            Summary = summary;
        }

        // The product document is embedded at build time. No files are read from the game directory.
        private static readonly string[] Rows = ReadRows();

        private static string[] ReadRows()
        {
            using (var stream = typeof(Lesson).Assembly.GetManifestResourceStream("ULSA.Curriculum.md"))
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd().Split('\n').Select(line => line.Trim()).ToArray();
        }

        internal static IReadOnlyList<Lesson> ForCourse(string id, string title)
        {
            int start = Array.IndexOf(Rows, "## " + title);
            var lessons = new List<Lesson>();
            foreach (var row in Rows.Skip(start + 1).TakeWhile(line => !line.StartsWith("## ")))
            {
                if (!row.StartsWith("|")) continue;
                var cells = row.Trim('|').Split('|').Select(cell => cell.Trim()).ToArray();
                if (!int.TryParse(cells[0], out int number)) continue;
                string expected = id + "-" + (lessons.Count + 1).ToString("00", CultureInfo.InvariantCulture);
                if (cells.Length != 4 || number != lessons.Count + 1 || cells[1] != "`" + expected + "`" ||
                    cells[2].Length == 0 || cells[3].Length == 0)
                    throw new InvalidDataException("Invalid ULSA lesson: " + expected);
                lessons.Add(new Lesson(expected, cells[2], cells[3]));
            }
            if (lessons.Count != 10) throw new InvalidDataException("Expected ten ULSA lessons for " + title);
            return lessons.AsReadOnly();
        }
    }

    internal sealed class Course
    {
        internal readonly string Id;
        internal readonly string Title;
        internal readonly string Summary;
        internal readonly IReadOnlyList<Lesson> Lessons;
        internal int Duration => Lessons.Count;

        private Course(string id, string title, string summary)
        {
            Id = id;
            Title = title;
            Summary = summary;
            Lessons = Lesson.ForCourse(id, title);
        }

        internal static readonly IReadOnlyList<Course> Catalog = Array.AsReadOnly(new[]
        {
            new Course("cardiology", "Cardiologia", "Estude o coração e a circulação, do ritmo cardíaco às doenças das válvulas."),
            new Course("oncology", "Oncologia", "Explore a origem dos tumores, a evolução da doença e o acompanhamento do paciente."),
            new Course("neurology", "Neurologia", "Conheça o sistema nervoso e a relação entre estruturas cerebrais, movimento e memória."),
            new Course("pulmonology", "Pneumologia", "Entenda a respiração, as trocas gasosas e as principais doenças das vias aéreas."),
            new Course("endocrinology", "Endocrinologia", "Estude os hormônios e o papel das glândulas no crescimento e no metabolismo.")
        });

        internal static Course Find(string id) => Catalog.FirstOrDefault(c => c.Id == id);
    }

    internal sealed class Shift
    {
        internal readonly int Start;
        internal readonly int End;
        internal int Opens => Start * 60 - 30;
        internal int Closes => Start * 60 + 30;
        private Shift(int start, int end) { Start = start; End = end; }

        internal static readonly IReadOnlyList<Shift> Schedule = Array.AsReadOnly(new[]
        {
            new Shift(8, 12), new Shift(13, 17)
        });

        internal static bool Weekday(DateTime now) =>
            now.DayOfWeek != DayOfWeek.Saturday && now.DayOfWeek != DayOfWeek.Sunday;

        internal DateTime Deadline(DateTime day) => day.Date.AddMinutes(Closes + 1);
        internal bool Open(DateTime now) => Weekday(now) && now.TimeOfDay.TotalMinutes >= Opens && now < Deadline(now);
        internal string Key(DateTime date) => date.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + Start;
        internal static bool ValidKey(string key) => key != null && key.Length >= 10 &&
            DateTime.TryParseExact(key.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) && Schedule.Any(s => s.Key(date) == key);
    }

    internal sealed class AcademicRecord
    {
        public int Version { get; set; }
        public string DoctorId { get; set; }
        public string Active { get; set; }
        public long EnrolledTicks { get; set; }
        public Dictionary<string, string> Attendance { get; set; }
        public List<string> Notices { get; set; }
        public List<string> Paused { get; set; } = new List<string>();
        public List<string> PastSessions { get; set; } = new List<string>();
        public List<EarnedPassive> Passives { get; set; } = new List<EarnedPassive>();
        public Dictionary<string, AcademicCourseState> Evaluations { get; set; } = new Dictionary<string, AcademicCourseState>();
        public List<AcademicEntry> Calendar { get; set; } = new List<AcademicEntry>();
        public List<UlsaEventTransaction> EventTransactions { get; set; } = new List<UlsaEventTransaction>();

        internal int Count(string course) => Attendance.Values.Count(id => id == course);
        internal AcademicCourseState Evaluation(string course) => Evaluations != null && Evaluations.TryGetValue(course, out var state) ? state : null;
        internal bool Completed(Course course) => Evaluation(course.Id)?.Completed == true;
        internal bool Valid(string doctor)
        {
            if (Paused == null || Paused.Any(id => id == Active || Course.Find(id) == null) ||
                Paused.Distinct().Count() != Paused.Count || PastSessions == null ||
                PastSessions.Any(key => !Shift.ValidKey(key)) || PastSessions.Distinct().Count() != PastSessions.Count ||
                Passives == null || Passives.Any(p => p == null || !p.Valid()) ||
                Passives.Select(p => p.Id).Distinct().Count() != Passives.Count) return false;
            if (Calendar == null || Calendar.Any(e => e == null || !e.Valid() ||
                    (e.Status == "Planned" && e.CourseId != Active))) return false;
            if (Version != 5 || DoctorId != doctor || Attendance == null || Notices == null ||
                PastSessions.Any(Attendance.ContainsKey) || !Attendance.All(p => Shift.ValidKey(p.Key) &&
                    (Course.Find(p.Value) != null || (p.Value != null && p.Value.Contains("|") && Course.Find(p.Value.Split('|')[0]) != null &&
                        (p.Value.EndsWith("|assessment", StringComparison.Ordinal) || p.Value.EndsWith("|recovery", StringComparison.Ordinal) || p.Value.EndsWith("|reinforcement", StringComparison.Ordinal))))) ||
                !Notices.All(Shift.ValidKey) || Notices.Distinct().Count() != Notices.Count || EventTransactions == null ||
                EventTransactions.Any(item => item == null || !item.Valid()) ||
                EventTransactions.Select(item => item.OccurrenceId).Distinct(StringComparer.Ordinal).Count() != EventTransactions.Count) return false;
            if (Evaluations == null || Evaluations.Count != Course.Catalog.Count ||
                Course.Catalog.Any(c => !Evaluations.ContainsKey(c.Id)) ||
                Evaluations.Any(p => Course.Find(p.Key) == null || p.Value == null || !p.Value.Valid())) return false;
            if (Active == null ? EnrolledTicks != 0 :
                Course.Find(Active) == null || EnrolledTicks <= 0 || EnrolledTicks > DateTime.MaxValue.Ticks) return false;
            return Course.Catalog.All(c =>
            {
                var state = Evaluation(c.Id);
                if ((state.Completed && (Count(c.Id) != c.Duration || state.AssessedLessons != c.Duration || state.Grade < 3)) ||
                    (state.Failed && (state.Completed || c.Id == Active || state.RecoveryDate != null)) ||
                    (state.RecoveryDate == null && state.RecoveryLessons != 0) ||
                    (state.RecoveryDate != null && c.Id != Active && !Paused.Contains(c.Id))) return false;
                return (c.Id == Active || Paused.Contains(c.Id)) ? Count(c.Id) <= c.Duration :
                    Count(c.Id) == 0 || Completed(c) || state.Failed;
            });
        }

        internal AcademicRecord Copy() => new AcademicRecord
        {
            Version = Version, Calendar = new List<AcademicEntry>(Calendar), DoctorId = DoctorId, Active = Active, EnrolledTicks = EnrolledTicks,
            Attendance = new Dictionary<string, string>(Attendance), Notices = new List<string>(Notices),
            Paused = new List<string>(Paused), PastSessions = new List<string>(PastSessions),
            Passives = new List<EarnedPassive>(Passives),
            Evaluations = (Evaluations ?? new Dictionary<string, AcademicCourseState>()).ToDictionary(p => p.Key, p => p.Value.Copy()),
            EventTransactions = (EventTransactions ?? new List<UlsaEventTransaction>()).Select(item => item.Copy()).ToList()
        };
    }

    internal sealed class AcademicCourseState
    {
        public int Rating { get; set; } = 3;
        public int Grade { get; set; } = 3;
        public int AssessedLessons { get; set; }
        public int RecoveryAttempt { get; set; }
        public int RecoveryLessons { get; set; }
        public string RecoveryDate { get; set; }
        public bool Failed { get; set; }
        public bool Completed { get; set; }
        public bool RestartOffered { get; set; }

        internal bool Valid() => Rating >= 0 && Rating <= 5 && Grade >= 0 && Grade <= 5 &&
            (AssessedLessons == 0 || AssessedLessons == 3 || AssessedLessons == 6 || AssessedLessons == 9 || AssessedLessons == 10) &&
            RecoveryAttempt >= 0 && RecoveryAttempt <= 2 && RecoveryLessons >= 0 && RecoveryLessons <= 2 &&
            (RecoveryDate == null || (RecoveryDate.Length == 8 && DateTime.TryParseExact(RecoveryDate, "yyyyMMdd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))) && !(Failed && Completed);

        internal AcademicCourseState Copy() => new AcademicCourseState { Rating = Rating, Grade = Grade,
            AssessedLessons = AssessedLessons, RecoveryAttempt = RecoveryAttempt, RecoveryLessons = RecoveryLessons,
            RecoveryDate = RecoveryDate, Failed = Failed, Completed = Completed, RestartOffered = RestartOffered };
    }

    internal sealed class EarnedPassive
    {
        public string Id { get; set; }
        public string CourseId { get; set; }
        public string Title { get; set; }

        internal bool Valid() => !string.IsNullOrWhiteSpace(Id) && Course.Find(CourseId) != null &&
            !string.IsNullOrWhiteSpace(Title) && Title.Length <= 60 && !Title.Any(char.IsControl);
    }

    internal sealed class AcademicRequirement
    {
        public string CourseId { get; set; }
        public int RequiredLessons { get; set; }
    }

    internal interface IAcademicService
    {
        string DoctorId { get; }
        string Active { get; }
        int Count(string course);
        bool Enroll(string course);
        bool Paused(string course);
        bool Pause(string course);
        bool Resume(string course);
        bool Withdraw(string course);
        DateTime Now { get; }
        DateTime[] Remaining(DateTime now);
        DateTime NextEvent(DateTime now);
        IReadOnlyList<EarnedPassive> Passives { get; }
        string Grade(string course);
        string NextAssessment(string course);
        bool NeedsRestart(string course);
        bool Restart(string course);
    }

    internal sealed partial class University : IAcademicService
    {
        private enum SessionKind { Lesson, Assessment, Reinforcement, RecoveryAssessment }
        private static readonly string[] Grades = { "F", "D", "C", "B", "A", "A+" };
        private AcademicRecord record;
        private readonly Func<AcademicRecord, bool> save;
        private readonly Func<DateTime> clock;
        internal University(AcademicRecord record, Func<AcademicRecord, bool> save, Func<DateTime> clock)
        {
            this.record = record;
            this.save = save;
            this.clock = clock;
        }

        public string DoctorId => record?.DoctorId;
        public string Active => record?.Active;
        public int Count(string course) => record?.Count(course) ?? 0;
        internal void Invalidate() => record = null;
        internal bool Eligible(AcademicRequirement requirement) => requirement != null &&
            Course.Find(requirement.CourseId) != null && requirement.RequiredLessons > 0 &&
            Count(requirement.CourseId) >= requirement.RequiredLessons;

        public DateTime Now => clock();
        public bool Paused(string id) => record?.Paused.Contains(id) == true;
        public IReadOnlyList<EarnedPassive> Passives => record?.Passives.AsReadOnly();
        private AcademicCourseState State(string id)
        {
            if (record == null || Course.Find(id) == null) return null;
            if (!record.Evaluations.TryGetValue(id, out var state)) record.Evaluations[id] = state = new AcademicCourseState();
            return state;
        }
        public string Grade(string id) => State(id) == null ? "B" : Grades[State(id).Grade];
        public bool NeedsRestart(string id) => State(id)?.Failed == true;
        private SessionKind Kind(string id, DateTime date)
        {
            var state = State(id);
            if (state == null) return SessionKind.Lesson;
            if (state.RecoveryDate != null)
            {
                DateTime due = DateTime.ParseExact(state.RecoveryDate, "yyyyMMdd", CultureInfo.InvariantCulture);
                int offset = (date.Date - due.Date).Days;
                if (state.RecoveryLessons < 2 && offset == state.RecoveryLessons) return SessionKind.Reinforcement;
                if (offset == 2) return SessionKind.RecoveryAssessment;
                return SessionKind.Lesson;
            }
            int count = Count(id);
            return (count == 3 || count == 6 || count == 9 || count == 10) && state.AssessedLessons < count
                ? SessionKind.Assessment : SessionKind.Lesson;
        }
        internal string SessionTitle(DateTime date)
        {
            if (Active == null) return null;
            switch (Kind(Active, date))
            {
                case SessionKind.Assessment: return Count(Active) >= 10 ? "prova final" : "prova periódica";
                case SessionKind.Reinforcement: return "aula de reforço";
                case SessionKind.RecoveryAssessment: return "prova de recuperação";
                default: return "aula";
            }
        }
        internal bool IsAssessment(DateTime date)
        {
            if (Active == null) return false;
            SessionKind kind = Kind(Active, date);
            return kind == SessionKind.Assessment || kind == SessionKind.RecoveryAssessment;
        }
        internal bool IsRecoverySession(DateTime date) => Active != null &&
            record.Evaluation(Active)?.RecoveryDate != null && Kind(Active, date) != SessionKind.Lesson;
        public string NextAssessment(string id)
        {
            if (id == null) return null;
            var state = State(id);
            if (state == null || state.Failed || state.Completed) return state?.Failed == true ? "Reprovado · reinicie o curso" : null;
            if (state.RecoveryDate != null) return state.RecoveryLessons < 2 ?
                "Aula de reforço " + (state.RecoveryLessons + 1) + "/2" : "Prova de recuperação · tentativa " + (state.RecoveryAttempt + 1) + "/2";
            int count = Count(id);
            if ((count == 3 || count == 6 || count == 9 || count == 10) && state.AssessedLessons < count)
                return count == 10 ? "Prova final presencial" : "Prova presencial · aula " + count;
            int next = count < 3 ? 3 : count < 6 ? 6 : count < 9 ? 9 : 10;
            return "Prova após a aula " + next;
        }

        public bool Restart(string id)
        {
            if (id == null || record == null || !NeedsRestart(id) || (Active != null && Active != id)) return false;
            var next = record.Copy();
            foreach (string key in next.Attendance.Keys.Where(k => next.Attendance[k] == id || next.Attendance[k].StartsWith(id + "|", StringComparison.Ordinal)).ToArray())
            { next.Attendance.Remove(key); next.PastSessions.Add(key); }
            next.Paused.Remove(id);
            next.Active = id;
            next.EnrolledTicks = clock().Ticks;
            next.Notices.Clear();
            next.Evaluations[id] = new AcademicCourseState();
            var now = new DateTime(next.EnrolledTicks);
            return CommitCalendar(next, now, new AcademicEntry(id, now, "Restart"));
        }

        internal bool Acquire(string id, string title, AcademicRequirement requirement)
        {
            if (!Eligible(requirement) || record.Passives.Any(p => p.Id == id)) return false;
            var next = record.Copy();
            next.Passives.Add(new EarnedPassive { Id = id, Title = title, CourseId = requirement.CourseId });
            return Commit(next);
        }

        public bool Enroll(string id) => !Paused(id) && !NeedsRestart(id) && Start(id);
        public bool Resume(string id) => Paused(id) && Start(id);
        private bool Start(string id)
        {
            var course = Course.Find(id);
            if (record == null || Active != null || course == null || record.Completed(course)) return false;
            var next = record.Copy();
            next.Paused.Remove(id);
            if (!next.Evaluations.ContainsKey(id)) next.Evaluations[id] = new AcademicCourseState();
            next.Active = id;
            next.EnrolledTicks = clock().Ticks;
            next.Notices.Clear();
            var state = next.Evaluations[id];
            if (state.RecoveryDate != null)
            {
                var due = DateTime.ParseExact(state.RecoveryDate, "yyyyMMdd", CultureInfo.InvariantCulture);
                if (due.AddDays(state.RecoveryLessons) < clock().Date)
                    state.RecoveryDate = clock().Date.AddDays(1 - state.RecoveryLessons).ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            }
            return CommitCalendar(next, new DateTime(next.EnrolledTicks),
                new AcademicEntry(id, new DateTime(next.EnrolledTicks), Paused(id) ? "Resume" : "Enroll"));
        }

        private static void EndEnrollment(AcademicRecord next)
        {
            next.Active = null;
            next.EnrolledTicks = 0;
            next.Notices.Clear();
        }

        public bool Pause(string course)
        {
            if (Active == null || Active != course) return false;
            var next = record.Copy();
            next.Paused.Add(course);
            EndEnrollment(next);
            var now = clock();
            return CommitCalendar(next, now, new AcademicEntry(course, now, "Pause"));
        }

        public bool Withdraw(string course)
        {
            if (course == null || (course != Active && !Paused(course))) return false;
            var next = record.Copy();
            if (course == Active) EndEnrollment(next);
            next.Paused.Remove(course);
            next.Evaluations[course] = new AcademicCourseState();
            // Preserve the daily lock without counting these sessions towards a new enrollment.
            foreach (string key in record.Attendance.Keys.Where(k => record.Attendance[k] == course || record.Attendance[k].StartsWith(course + "|", StringComparison.Ordinal)))
            {
                next.Attendance.Remove(key);
                next.PastSessions.Add(key);
            }
            var now = clock();
            return CommitCalendar(next, now, new AcademicEntry(course, now, "Withdraw"));
        }

        public DateTime[] Remaining(DateTime now)
        {
            if (Active == null) return Array.Empty<DateTime>();
            int remaining = Course.Find(Active).Duration - Count(Active);
            if (remaining <= 0) return Array.Empty<DateTime>();
            var dates = new List<DateTime>(remaining);
            DateTime cursor = now;
            var state = record.Evaluation(Active);
            if (state.RecoveryDate != null)
            {
                var due = DateTime.ParseExact(state.RecoveryDate, "yyyyMMdd", CultureInfo.InvariantCulture);
                cursor = due.AddDays(2).AddHours(17);
            }
            else if (PendingAssessment(Active)) cursor = NextTestLesson(now).Date.AddHours(17);
            int assessed = state.AssessedLessons;
            int attended = Count(Active);
            while (dates.Count < remaining)
            {
                DateTime next = NextRegularLesson(cursor);
                dates.Add(next);
                cursor = next.Date.AddHours(17);
                attended++;
                if ((attended == 3 || attended == 6 || attended == 9) && assessed < attended)
                {
                    DateTime exam = NextRegularLesson(cursor);
                    cursor = exam.Date.AddHours(17);
                    assessed = attended;
                }
            }
            return dates.ToArray();
        }

        private bool PendingAssessment(string id)
        {
            var state = record.Evaluation(id);
            int count = Count(id);
            return state != null && (count == 3 || count == 6 || count == 9 || count == 10) && state.AssessedLessons < count;
        }

        private DateTime NextRegularLesson(DateTime after)
        {
            for (var day = after.Date; ; day = day.AddDays(1))
            {
                if (!Shift.Weekday(day) || Attended(day)) continue;
                foreach (var shift in Shift.Schedule)
                {
                    if (after < shift.Deadline(day)) return day.AddHours(shift.Start);
                }
            }
        }

        public DateTime NextEvent(DateTime now) => Active == null ? default : NextTestLesson(now);

        // Existing v1 files contain shift keys. Keep all earned credits, but lock both
        // showings as soon as either key exists, including after a course change.
        internal bool Attended(DateTime day) => record != null &&
            Shift.Schedule.Any(shift => record.Attendance.ContainsKey(shift.Key(day)) ||
                record.PastSessions.Contains(shift.Key(day)));

        internal DateTime NextTestLesson(DateTime now)
        {
            for (var day = now.Date; ; day = day.AddDays(1))
            {
                bool recoveryDay = Active != null && record.Evaluation(Active)?.RecoveryDate != null && Kind(Active, day) != SessionKind.Lesson;
                if ((!Shift.Weekday(day) && !recoveryDay) || Attended(day)) continue;
                foreach (var shift in Shift.Schedule)
                {
                    var start = day.AddHours(shift.Start);
                    if (start > now && (record.Evaluation(Active).RecoveryDate == null || Kind(Active, day) != SessionKind.Lesson)) return start;
                }
            }
        }

        internal DateTime NextTestReminder(DateTime now)
        {
            DateTime start = NextTestLesson(now);
            DateTime reminder = start.AddMinutes(IsAssessment(start.Date) ? -30 : -10);
            return reminder >= now ? reminder : start;
        }

        internal bool CanEnter(Shift shift, DateTime now, bool atDoor)
        {
            if (!atDoor || Active == null || shift == null || Attended(now) ||
                NeedsRestart(Active) || record.Evaluation(Active).Completed) return false;
            bool recovery = record.Evaluation(Active).RecoveryDate != null && Kind(Active, now.Date) != SessionKind.Lesson;
            bool open = shift.Open(now) || (recovery && now.TimeOfDay.TotalMinutes >= shift.Opens && now < shift.Deadline(now));
            return open && (record.Evaluation(Active).RecoveryDate == null || recovery);
        }

        internal bool Finish(string course, Shift shift, DateTime entered, DateTime ended)
        {
            if (course != Active || !CanEnter(shift, entered, true) || ended.Date != entered.Date ||
                ended.Hour != shift.End || ended.Minute != 0) return false;
            var next = record.Copy();
            var state = next.Evaluations[course];
            SessionKind kind = Kind(course, entered.Date);
            string value = kind == SessionKind.Assessment ? course + "|assessment" :
                kind == SessionKind.Reinforcement ? course + "|reinforcement" :
                kind == SessionKind.RecoveryAssessment ? course + "|recovery" : course;
            next.Attendance.Add(shift.Key(entered), value);
            state.Rating = Math.Min(5, state.Rating + 1);
            if (kind == SessionKind.Assessment || kind == SessionKind.RecoveryAssessment)
            {
                int previous = state.Grade;
                int result = Math.Max(previous - 2, Math.Min(previous + 2, state.Rating));
                state.Grade = result;
                if (kind == SessionKind.Assessment) state.AssessedLessons = Count(course);
                if (kind == SessionKind.RecoveryAssessment) state.RecoveryAttempt++;
                state.RecoveryLessons = 0;
                if (result <= 1 || (result == 2 && state.RecoveryAttempt >= 2))
                { state.Failed = true; state.RestartOffered = true; state.RecoveryDate = null; EndEnrollment(next); }
                else if (result == 2)
                { state.RecoveryDate = entered.Date.AddDays(3).ToString("yyyyMMdd", CultureInfo.InvariantCulture); }
                else
                {
                    state.RecoveryDate = null;
                    state.RecoveryAttempt = 0;
                    if (Count(course) >= 10) { state.Completed = true; EndEnrollment(next); }
                }
            }
            else if (kind == SessionKind.Reinforcement)
            {
                state.RecoveryLessons++;
            }
            else if (Count(course) + 1 >= Course.Find(course).Duration)
            {
                // Keep the enrollment active for the final in-person assessment.
            }
            return CommitCalendar(next, ended, SessionEntry(entered.Date.AddHours(shift.Start), "Completed"));
        }

        internal UlsaEventOffer EventOffer(DateTime now)
        {
            if (record == null || Active == null || NeedsRestart(Active) || record.Evaluation(Active).Completed) return null;
            DateTime monday = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            for (int weekOffset = 0; weekOffset < 3; weekOffset++)
            {
                var offer = UlsaEventCatalog.ForWeek(Active, monday.AddDays(weekOffset * 7));
                var transaction = record.EventTransactions.FirstOrDefault(item => item.OccurrenceId == offer.OccurrenceId);
                if (transaction != null && transaction.State != "Declined") continue;
                if (now > offer.WindowCloses) continue;
                string state = transaction?.State == "Declined" ? "Declined" :
                    offer.IsAvailable(now) ? "Available" : "Upcoming";
                return UlsaEventCatalog.ForWeek(Active, monday.AddDays(weekOffset * 7), state);
            }
            return null;
        }

        internal bool BeginEvent(UlsaEventOffer offer, DateTime now,
            Func<string, string, int, string, bool> debit, Func<string, string, int, string, bool> refund)
        {
            if (record == null || offer == null || offer.CourseId != Active || NeedsRestart(Active) ||
                record.Evaluation(Active).Completed || !offer.IsAvailable(now)) return false;
            var currentOffer = EventOffer(now);
            if (currentOffer == null || currentOffer.OccurrenceId != offer.OccurrenceId) return false;
            var prior = record.EventTransactions.FirstOrDefault(item => item.OccurrenceId == offer.OccurrenceId);
            if (prior != null && prior.State != "Declined") return false;

            var pending = new UlsaEventTransaction
            {
                OccurrenceId = offer.OccurrenceId, EventId = offer.EventId, CourseId = offer.CourseId,
                State = "Debiting", ScheduledTicks = offer.StartsAt.Ticks, DurationHours = offer.DurationHours,
                Price = offer.Price
            };
            var prepared = record.Copy();
            if (prior == null) prepared.EventTransactions.Add(pending);
            else
            {
                int index = prepared.EventTransactions.FindIndex(item => item.OccurrenceId == offer.OccurrenceId);
                prepared.EventTransactions[index] = pending;
            }
            if (!Commit(prepared)) return false;

            if (offer.Price > 0 && (debit == null || !debit(DoctorId, offer.OccurrenceId, offer.Price, offer.Title)))
            {
                SetEventState(offer.OccurrenceId, "Declined", 0);
                return false;
            }

            if (SetEventState(offer.OccurrenceId, "Started", now.Ticks)) return true;
            // The charge may have reached the wallet even if the academic write failed.
            RecoverEventTransactions(debit, refund);
            return false;
        }

        internal bool CompleteEvent(string occurrenceId, DateTime ended)
        {
            var transaction = record?.EventTransactions.FirstOrDefault(item => item.OccurrenceId == occurrenceId);
            if (transaction == null || transaction.State != "Started" || transaction.CourseId != Active ||
                new DateTime(transaction.StartedTicks).AddHours(transaction.DurationHours) > ended) return false;
            var next = record.Copy();
            var completed = next.EventTransactions.First(item => item.OccurrenceId == occurrenceId);
            completed.State = "Completed";
            var state = next.Evaluations[transaction.CourseId];
            state.Rating = Math.Min(5, state.Rating + 1);
            return Commit(next);
        }

        internal bool InterruptEvent(string occurrenceId, Func<string, string, int, string, bool> refund)
        {
            var transaction = record?.EventTransactions.FirstOrDefault(item => item.OccurrenceId == occurrenceId);
            if (transaction == null || (transaction.State != "Started" && transaction.State != "RefundPending")) return false;
            if (transaction.State == "Started" && !SetEventState(occurrenceId, "RefundPending", transaction.StartedTicks)) return false;
            return FinishEventRefund(occurrenceId, refund);
        }

        internal void RecoverEventTransactions(Func<string, string, int, string, bool> debit,
            Func<string, string, int, string, bool> refund, string ignoreOccurrenceId = null)
        {
            if (record?.EventTransactions == null) return;
            foreach (string occurrenceId in record.EventTransactions
                .Where(item => item.State == "Debiting" || item.State == "Started" || item.State == "RefundPending")
                .Where(item => item.OccurrenceId != ignoreOccurrenceId)
                .Select(item => item.OccurrenceId).ToArray())
            {
                var transaction = record.EventTransactions.FirstOrDefault(item => item.OccurrenceId == occurrenceId);
                if (transaction == null) continue;
                if (transaction.State == "Debiting")
                {
                    if (transaction.Price > 0 && (debit == null || !debit(DoctorId, occurrenceId, transaction.Price,
                        UlsaEventCatalog.Find(transaction.EventId).Title)))
                    {
                        SetEventState(occurrenceId, "Declined", 0);
                        continue;
                    }
                    if (!SetEventState(occurrenceId, "RefundPending", transaction.StartedTicks)) continue;
                }
                FinishEventRefund(occurrenceId, refund);
            }
        }

        private bool FinishEventRefund(string occurrenceId, Func<string, string, int, string, bool> refund)
        {
            var transaction = record?.EventTransactions.FirstOrDefault(item => item.OccurrenceId == occurrenceId);
            if (transaction == null || transaction.State != "RefundPending") return false;
            if (transaction.Price > 0)
            {
                string title = UlsaEventCatalog.Find(transaction.EventId).Title;
                if (refund == null || !refund(DoctorId, occurrenceId, transaction.Price, title)) return false;
            }
            return SetEventState(occurrenceId, "Refunded", transaction.StartedTicks);
        }

        private bool SetEventState(string occurrenceId, string state, long startedTicks)
        {
            var transaction = record?.EventTransactions.FirstOrDefault(item => item.OccurrenceId == occurrenceId);
            if (transaction == null) return false;
            var next = record.Copy();
            var updated = next.EventTransactions.First(item => item.OccurrenceId == occurrenceId);
            updated.State = state;
            updated.StartedTicks = startedTicks;
            return Commit(next);
        }

        private bool HasSession(DateTime date) => record.Evaluation(Active).RecoveryDate == null
            ? Shift.Weekday(date) : IsRecoverySession(date);

        internal bool Missed(DateTime now)
        {
            var shift = Shift.Schedule.Last();
            if (Active == null || !HasSession(now.Date) || now < shift.Deadline(now) ||
                record.EnrolledTicks >= shift.Deadline(now).Ticks) return false;
            string key = shift.Key(now);
            if (Attended(now) || record.Notices.Contains(key)) return false;
            var next = record.Copy();
            next.Notices.Add(key);
            if (record.Active != null)
            {
                var state = next.Evaluations[record.Active];
                state.Rating = Math.Max(0, state.Rating - 1);
                if (state.RecoveryDate != null)
                    state.RecoveryDate = now.Date.AddDays(1 - state.RecoveryLessons).ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            }
            var missed = SessionEntry(now.Date.AddHours(Shift.Schedule[0].Start), "Missed");
            return CommitCalendar(next, now, missed);
        }

        private bool Commit(AcademicRecord next)
        {
            next.Version = 5;
            if (!save(next)) return false;
            record = next;
            return true;
        }
    }
}
