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
                DateTimeStyles.None, out var date) && Weekday(date) && Schedule.Any(s => s.Key(date) == key);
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

        internal int Count(string course) => Attendance.Values.Count(id => id == course);
        internal bool Completed(Course course) => Count(course.Id) == course.Duration;
        internal bool Valid(string doctor)
        {
            if (Paused == null || Paused.Any(id => id == Active || Course.Find(id) == null) ||
                Paused.Distinct().Count() != Paused.Count || PastSessions == null ||
                PastSessions.Any(key => !Shift.ValidKey(key)) || PastSessions.Distinct().Count() != PastSessions.Count ||
                Passives == null || Passives.Any(p => p == null || !p.Valid()) ||
                Passives.Select(p => p.Id).Distinct().Count() != Passives.Count) return false;
            if (Version != 2 || DoctorId != doctor || Attendance == null || Notices == null ||
                PastSessions.Any(Attendance.ContainsKey) || !Attendance.All(p => Shift.ValidKey(p.Key) && Course.Find(p.Value) != null) ||
                !Notices.All(Shift.ValidKey) || Notices.Distinct().Count() != Notices.Count) return false;
            if (Active == null ? EnrolledTicks != 0 :
                Course.Find(Active) == null || EnrolledTicks <= 0 || EnrolledTicks > DateTime.MaxValue.Ticks) return false;
            return Course.Catalog.All(c => (c.Id == Active || Paused.Contains(c.Id)) ? Count(c.Id) < c.Duration :
                Count(c.Id) == 0 || Completed(c));
        }

        internal AcademicRecord Copy() => new AcademicRecord
        {
            Version = Version, DoctorId = DoctorId, Active = Active, EnrolledTicks = EnrolledTicks,
            Attendance = new Dictionary<string, string>(Attendance), Notices = new List<string>(Notices),
            Paused = new List<string>(Paused), PastSessions = new List<string>(PastSessions),
            Passives = new List<EarnedPassive>(Passives)
        };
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
        IReadOnlyList<EarnedPassive> Passives { get; }
    }

    internal sealed class University : IAcademicService
    {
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

        internal bool Acquire(string id, string title, AcademicRequirement requirement)
        {
            if (!Eligible(requirement) || record.Passives.Any(p => p.Id == id)) return false;
            var next = record.Copy();
            next.Passives.Add(new EarnedPassive { Id = id, Title = title, CourseId = requirement.CourseId });
            return Commit(next);
        }

        public bool Enroll(string id) => !Paused(id) && Start(id);
        public bool Resume(string id) => Paused(id) && Start(id);
        private bool Start(string id)
        {
            var course = Course.Find(id);
            if (record == null || Active != null || course == null || record.Completed(course)) return false;
            var next = record.Copy();
            next.Paused.Remove(id);
            next.Active = id;
            next.EnrolledTicks = clock().Ticks;
            next.Notices.Clear();
            return Commit(next);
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
            return Commit(next);
        }

        public bool Withdraw(string course)
        {
            if (course == null || (course != Active && !Paused(course))) return false;
            var next = record.Copy();
            if (course == Active) EndEnrollment(next);
            next.Paused.Remove(course);
            // Preserve the daily lock without counting these sessions towards a new enrollment.
            foreach (string key in record.Attendance.Keys.Where(k => record.Attendance[k] == course))
            {
                next.Attendance.Remove(key);
                next.PastSessions.Add(key);
            }
            return Commit(next);
        }

        public DateTime[] Remaining(DateTime now)
        {
            if (Active == null) return Array.Empty<DateTime>();
            var dates = new DateTime[Course.Find(Active).Duration - Count(Active)];
            int index = 0;
            for (var day = now.Date; index < dates.Length; day = day.AddDays(1))
            {
                if (!Shift.Weekday(day) || Attended(day)) continue;
                // The current showing remains available throughout the entry grace period.
                var shift = Shift.Schedule.FirstOrDefault(s => now < s.Deadline(day));
                if (shift != null) dates[index++] = day.AddHours(shift.Start);
            }
            return dates;
        }

        // Existing v1 files contain shift keys. Keep all earned credits, but lock both
        // showings as soon as either key exists, including after a course change.
        internal bool Attended(DateTime day) => record != null &&
            Shift.Schedule.Any(shift => record.Attendance.ContainsKey(shift.Key(day)) ||
                record.PastSessions.Contains(shift.Key(day)));

        internal DateTime NextTestLesson(DateTime now)
        {
            for (var day = now.Date; ; day = day.AddDays(1))
            {
                if (!Shift.Weekday(day) || Attended(day)) continue;
                foreach (var shift in Shift.Schedule)
                {
                    var start = day.AddHours(shift.Start);
                    if (start > now) return start;
                }
            }
        }

        internal bool CanEnter(Shift shift, DateTime now, bool atDoor) => atDoor && Active != null &&
            shift != null && shift.Open(now) && !Attended(now);

        internal bool Finish(string course, Shift shift, DateTime entered, DateTime ended)
        {
            if (course != Active || !CanEnter(shift, entered, true) || ended.Date != entered.Date ||
                ended.Hour != shift.End || ended.Minute != 0) return false;
            var next = record.Copy();
            next.Attendance.Add(shift.Key(entered), course);
            if (next.Completed(Course.Find(course))) EndEnrollment(next);
            return Commit(next);
        }

        internal bool Missed(DateTime now)
        {
            var shift = Shift.Schedule.Last();
            if (Active == null || !Shift.Weekday(now) || now < shift.Deadline(now) ||
                record.EnrolledTicks >= shift.Deadline(now).Ticks) return false;
            string key = shift.Key(now);
            if (Attended(now) || record.Notices.Contains(key)) return false;
            var next = record.Copy();
            next.Notices.Add(key);
            return Commit(next);
        }

        private bool Commit(AcademicRecord next)
        {
            if (!save(next)) return false;
            record = next;
            return true;
        }
    }
}
