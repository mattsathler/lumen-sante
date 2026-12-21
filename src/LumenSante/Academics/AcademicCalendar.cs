using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LumenSante.Academics
{
    // A dated academic fact or a provisional session. Times are local to the game.
    // Entries are never edited in place: a candidate record may share them until commit.
    internal sealed class AcademicEntry
    {
        public string CourseId { get; set; }
        public long Ticks { get; set; }
        public string Kind { get; set; }
        public int Number { get; set; }
        public string Status { get; set; }
        internal DateTime Time => new DateTime(Ticks);

        public AcademicEntry() { }
        internal AcademicEntry(string course, DateTime time, string kind, int number = 0, string status = "Recorded")
        {
            CourseId = course;
            Ticks = time.Ticks;
            Kind = kind;
            Number = number;
            Status = status;
        }

        internal bool Valid()
        {
            if (Course.Find(CourseId) == null || Ticks <= 0 || Ticks >= DateTime.MaxValue.Date.Ticks) return false;
            if (Status == "Recorded")
                return Number == 0 && (Kind == "Enroll" || Kind == "Pause" || Kind == "Resume" ||
                    Kind == "Withdraw" || Kind == "Restart" || Kind == "LegacyStart" || Kind == "LegacyAbsence");
            if (Status != "Planned" && Status != "Completed" && Status != "Missed") return false;
            if (!Shift.Schedule.Any(s => Time.TimeOfDay == TimeSpan.FromHours(s.Start))) return false;
            switch (Kind)
            {
                case "Lesson": return Number >= 1 && Number <= Course.Find(CourseId).Duration;
                case "Assessment": return (Status == "Completed" && Number == 0) || Number == 3 || Number == 6 || Number == 9 || Number == 10;
                case "Reinforcement": return Number >= 0 && Number <= 2;
                case "RecoveryAssessment": return Number == 0;
                default: return false;
            }
        }

        internal static IEnumerable<AcademicEntry> AttendanceHistory(AcademicRecord data)
        {
            var counts = new Dictionary<string, int>();
            foreach (var pair in data.Attendance.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var parts = pair.Value.Split('|');
                string id = parts[0];
                var day = DateTime.ParseExact(pair.Key.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture);
                var shift = Shift.Schedule.First(s => s.Key(day) == pair.Key);
                counts.TryGetValue(id, out int count);
                string kind;
                if (parts.Length == 1) { kind = "Lesson"; counts[id] = ++count; }
                else if (parts[1] == "assessment") kind = "Assessment";
                else { kind = parts[1] == "recovery" ? "RecoveryAssessment" : "Reinforcement"; count = 0; }
                // A legacy save can contain credits earned out of chronological order.
                if (kind == "Assessment" && count != 3 && count != 6 && count != 9 && count != 10) count = 0;
                yield return new AcademicEntry(id, day.AddHours(shift.Start), kind, count, "Completed");
            }
        }

        internal static void Import(AcademicRecord data)
        {
            data.Calendar.AddRange(AttendanceHistory(data));
            if (data.Active == null) return;
            // Older versions reused this value for enrollment, restart and resume.
            data.Calendar.Add(new AcademicEntry(data.Active, new DateTime(data.EnrolledTicks), "LegacyStart"));
            foreach (string key in data.Notices)
            {
                var day = DateTime.ParseExact(key.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture);
                data.Calendar.Add(new AcademicEntry(data.Active, day, "LegacyAbsence"));
            }
        }
    }

    internal sealed partial class University
    {
        private AcademicEntry SessionEntry(DateTime time, string status)
        {
            var kind = Kind(Active, time.Date);
            int number = kind == SessionKind.Lesson ? Count(Active) + 1 :
                kind == SessionKind.Assessment ? Count(Active) :
                kind == SessionKind.Reinforcement ? record.Evaluation(Active).RecoveryLessons + 1 : 0;
            return new AcademicEntry(Active, time, kind.ToString(), number, status);
        }

        private IEnumerable<AcademicEntry> Plan(DateTime now)
        {
            if (Active == null) yield break;
            var active = Course.Find(Active);
            var state = record.Evaluation(Active);
            int number = Count(Active);
            if (state.RecoveryDate != null)
            {
                var due = DateTime.ParseExact(state.RecoveryDate, "yyyyMMdd", CultureInfo.InvariantCulture);
                for (int i = state.RecoveryLessons; i <= 2; i++)
                {
                    var day = due.AddDays(i);
                    var shift = Shift.Schedule.FirstOrDefault(s => now < s.Deadline(day));
                    if (shift == null || Attended(day)) continue;
                    yield return new AcademicEntry(Active, day.AddHours(shift.Start),
                        i == 2 ? "RecoveryAssessment" : "Reinforcement", i == 2 ? 0 : i + 1, "Planned");
                }
            }
            else if (PendingAssessment(Active))
                yield return new AcademicEntry(Active, NextRegularLesson(now), "Assessment", number, "Planned");

            foreach (var date in Remaining(now))
            {
                yield return new AcademicEntry(Active, date, "Lesson", ++number, "Planned");
                if (number == 3 || number == 6 || number == 9 || number == active.Duration)
                    yield return new AcademicEntry(Active, NextRegularLesson(date.Date.AddHours(17)), "Assessment", number, "Planned");
            }
        }

        // Capture elapsed school days even if a clock jump skipped the notification.
        // Recording history never grants credit, charges an extra penalty or sends a reminder.
        private void ArchiveElapsed(AcademicRecord next, DateTime until)
        {
            if (Active == null) return;
            var first = record.Calendar.FirstOrDefault(e => e.Status == "Planned");
            if (first == null || first.Time.Date > until.Date) return;
            var last = Shift.Schedule.Last();
            var seen = new HashSet<DateTime>(record.Calendar.Where(e => e.CourseId == Active &&
                (e.Status == "Missed" || e.Kind == "LegacyAbsence")).Select(e => e.Time.Date));
            for (var day = first.Time.Date; last.Deadline(day) <= until; day = day.AddDays(1))
            {
                if (record.Evaluation(Active).RecoveryDate != null && day != first.Time.Date) break;
                if ((!Shift.Weekday(day) && record.Evaluation(Active).RecoveryDate == null) ||
                    Attended(day) || seen.Contains(day)) continue;
                next.Calendar.Add(new AcademicEntry(Active, day.AddHours(first.Time.Hour), first.Kind, first.Number, "Missed"));
            }
        }

        private bool CommitCalendar(AcademicRecord next, DateTime now, AcademicEntry entry = null)
        {
            ArchiveElapsed(next, entry?.Kind == "Pause" || entry?.Kind == "Withdraw" ? now : now.Date);
            next.Calendar.RemoveAll(e => e.Status == "Planned");
            if (entry != null) next.Calendar.Add(entry);
            if (next.Active != null)
            {
                var candidate = new University(next, null, clock);
                next.Calendar.AddRange(candidate.Plan(now));
            }
            return Commit(next);
        }

        internal void InitializePlan(DateTime now)
        {
            if (Active != null && !record.Calendar.Any(e => e.Status == "Planned"))
                record.Calendar.AddRange(Plan(now));
        }

        internal bool AdvanceCalendar(DateTime now)
        {
            if (Active == null) return false;
            var first = record.Calendar.FirstOrDefault(e => e.Status == "Planned");
            if (first == null || first.Time.Date >= now.Date) return false;
            return CommitCalendar(record.Copy(), now);
        }
    }
}
