using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LumenSante.Apps;

namespace LumenSante.Academics
{
    internal sealed partial class University
    {
        internal IEnumerable<AgendaEvent> Schedule(string doctor, DateTime now)
        {
            if (DoctorId != doctor) yield break;
            var entries = record.Calendar;
            var history = entries.Where(e => e.Status != "Planned");
            if (!entries.Any(e => e.Status == "Completed"))
                history = history.Concat(AcademicEntry.AttendanceHistory(record));

            int index = 0;
            foreach (var entry in history)
            {
                if (entry.Status == "Recorded")
                {
                    bool absence = entry.Kind == "LegacyAbsence";
                    yield return new AgendaEvent(doctor, "ulsa", "record/" + index++, absence ? "Faltas" : "Matrículas",
                        ChangeTitle(entry.Kind) + " · " + Course.Find(entry.CourseId).Title,
                        entry.Time, absence ? entry.Time.AddDays(1) : entry.Time, "Campus ULSA",
                        absence ? "Aviso antigo sem identificação da sessão." : "",
                        absence ? AgendaStatus.Missed : AgendaStatus.Completed, AgendaTarget.History, absence);
                }
                else foreach (var item in SessionCards(entry, now)) yield return item;
            }
            if (Active == null) yield break;
            var planned = entries.Where(e => e.Status == "Planned").ToArray();
            var lastEntry = Shift.Schedule.Last().Deadline(now.Date);
            bool closed = now >= lastEntry;
            if (closed && !Attended(now.Date) && record.EnrolledTicks < lastEntry.Ticks &&
                HasSession(now.Date) &&
                !entries.Any(e => e.CourseId == Active && e.Time.Date == now.Date &&
                    (e.Status == "Missed" || e.Kind == "LegacyAbsence")))
            {
                var elapsed = SessionEntry(now.Date.AddHours(Shift.Schedule[0].Start), "Missed");
                foreach (var item in SessionCards(elapsed, now)) yield return item;
            }

            // Before the next academic tick the last entry window may already have closed.
            var schedule = planned.Length == 0 || planned[0].Time.Date < now.Date ||
                (closed && planned[0].Time.Date == now.Date) ? Plan(now) : planned;
            foreach (var entry in schedule)
                foreach (var item in SessionCards(entry, now)) yield return item;
        }

        private static string ChangeTitle(string kind)
        {
            switch (kind)
            {
                case "Enroll": return "Matrícula";
                case "Resume": return "Retomada";
                case "Pause": return "Trancamento";
                case "Withdraw": return "Desistência";
                case "Restart": return "Reinício";
                case "LegacyAbsence": return "Ausência registrada";
                default: return "Início do período registrado";
            }
        }

        private IEnumerable<AgendaEvent> SessionCards(AcademicEntry entry, DateTime now)
        {
            var course = Course.Find(entry.CourseId);
            var day = entry.Time.Date;
            bool planned = entry.Status == "Planned";
            bool missed = entry.Status == "Missed";
            var target = planned ? AgendaTarget.Schedule : AgendaTarget.History;
            string key = course.Id + "/" + day.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            if (entry.Kind == "Assessment" || entry.Kind == "RecoveryAssessment")
            {
                var slot = planned ? Shift.Schedule.FirstOrDefault(s => now < s.Deadline(day)) :
                    Shift.Schedule.First(s => s.Start == entry.Time.Hour);
                if (slot == null) yield break;
                var title = entry.Kind == "Assessment" ? Exam(entry.Number) : "Prova de recuperação";
                yield return new AgendaEvent(DoctorId, "ulsa", key + "/exam", "Provas",
                    title + " · " + course.Title, day.AddHours(slot.Start), day.AddHours(slot.End),
                    "Campus ULSA", status: planned ? AgendaStatus.Scheduled : missed ? AgendaStatus.Missed :
                    AgendaStatus.Completed, target: target);
                yield break;
            }

            var lesson = entry.Kind == "Lesson" && entry.Number <= course.Duration ? course.Lessons[entry.Number - 1] : null;
            string name = entry.Kind == "Lesson" ? "Aula " + entry.Number :
                entry.Number == 0 ? "Reforço" : "Reforço " + entry.Number;
            foreach (var slot in Shift.Schedule)
            {
                string label = slot == Shift.Schedule[0] ? name + " · Manhã" : "Reprise · " + name;
                var status = missed ? AgendaStatus.Missed : planned ?
                    (now >= slot.Deadline(day) ? AgendaStatus.Closed : AgendaStatus.Scheduled) :
                    slot.Start == entry.Time.Hour ? AgendaStatus.Completed :
                    slot.Start > entry.Time.Hour ? AgendaStatus.Waived : AgendaStatus.Closed;
                yield return new AgendaEvent(DoctorId, "ulsa", key + "/" + slot.Start, "Aulas",
                    label + " · " + course.Title, day.AddHours(slot.Start), day.AddHours(slot.End),
                    "Campus ULSA", lesson == null ? "" : lesson.Title + " · " + lesson.Summary, status, target);
            }
        }

        private static string Exam(int number) => number == 0 ? "Prova" : number == 10 ? "Prova final" : "Prova periódica " + number;

        internal IEnumerable<AgendaEvent> OfficialEvents(string doctor, DateTime now)
        {
            if (DoctorId != doctor) yield break;
            foreach (var tx in record.EventTransactions)
            {
                var offer = UlsaEventCatalog.ForWeek(tx.CourseId, new DateTime(tx.ScheduledTicks), tx.State);
                if (offer?.OccurrenceId == tx.OccurrenceId) yield return Activity(offer);
            }
            var current = EventOffer(now);
            if (current != null) yield return Activity(current);
        }

        private AgendaEvent Activity(UlsaEventOffer offer)
        {
            var status = offer.State == "Completed" ? AgendaStatus.Completed :
                offer.State == "Declined" ? AgendaStatus.Declined :
                offer.State == "Started" ? AgendaStatus.Started :
                offer.State == "Refunded" || offer.State == "RefundPending" ? AgendaStatus.Cancelled : AgendaStatus.Scheduled;
            return new AgendaEvent(DoctorId, "events", offer.OccurrenceId, "Eventos", offer.Title, offer.StartsAt,
                offer.StartsAt.AddHours(offer.DurationHours), offer.Venue + " · " + offer.Region,
                offer.Summary, status, AgendaTarget.Events);
        }
    }
}
