using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LumenSante.Apps;
using LumenSante.Persistence;

namespace LumenSante
{
    internal sealed class DutyDay
    {
        public long Day, In, Out;
        public bool BeforeEnrollment, Overtime;
        public int Hour, Notices, Rank;
        internal DateTime Start => new DateTime(Day).AddHours(Hour);
        internal DateTime End => Start.AddHours(Rank >= 6 ? 6 : 8);
        internal DutyDay Copy() => (DutyDay)MemberwiseClone();
        internal bool Valid() => Rank >= 0 && Rank < 8 && Day > 0 && Day < DateTime.MaxValue.Ticks - 2*TimeSpan.TicksPerDay &&
            Day % TimeSpan.TicksPerDay == 0 && (Hour == 0 || Hour == 6 || Hour == 14 || Hour == 22) &&
            Notices >= 0 && Notices <= 3 && (!BeforeEnrollment || (In == 0 && Notices == 0)) &&
            (Hour != 0 || (In == 0 && Out == 0 && Notices == 0)) &&
            (!Overtime || In>0 && (Out==0 || Out>=End.Ticks)) &&
            (In == 0 ? Out == 0 : In >= Start.Ticks && In < End.Ticks &&
                (Out == 0 || (Out >= In && Out<DateTime.MaxValue.Ticks && (Overtime || Out<=End.Ticks))));
    }

    internal sealed class ExtraDuty
    {
        public long In, Out;
        internal bool Valid() => In > 0 && In < DateTime.MaxValue.Ticks &&
            (Out == 0 || (Out >= In && Out < DateTime.MaxValue.Ticks));
    }

    internal sealed class DutyBook
    {
        public int Version;
        public string Owner;
        public List<DutyDay> Days;
        public List<ExtraDuty> Extras = new List<ExtraDuty>();
        internal bool Valid(string id) => (Version == 1 || Version == 2) &&
            Extras != null && Extras.All(e => e != null && e.Valid()) &&
            Owner == id && Days != null && Days.All(d => d != null && d.Valid()) &&
            Extras.Count(e => e.Out == 0) + Days.Count(d => d.In != 0 && d.Out == 0) <= 1 &&
            Days.Select(d => d.Day).Distinct().Count() == Days.Count;
    }

    internal sealed class DutySchedule
    {
        readonly string root;
        DutyStore<DutyBook> store;
        internal DutyBook Book => store.Data;
        internal int Rank;
        internal string Owner => store?.Data.Owner;
        internal DutySchedule(string directory) => root = Path.Combine(directory, "duty");
        internal void Select(string id)
        {
            if (Owner == id) return;
            store = null;
            if (id == null) return;
            if (!Guid.TryParseExact(id, "N", out _)) throw new ArgumentException("Perfil inválido");
            store = new DutyStore<DutyBook>(Path.Combine(root, id + ".json"),
                () => new DutyBook { Version = 2, Owner = id, Days = new List<DutyDay>() },
                b => b != null && b.Valid(id), maxVersion: 2);
        }

        internal static bool Compatible(DateTime start, AgendaEvent[] events, int hours = 8)
        {
            bool Overlap(AgendaEvent e) => e.Start < start.AddHours(hours) && e.End > start;
            return !events.Any(e => e.Category != "Aulas" && Overlap(e)) &&
                !events.Where(e => e.Category == "Aulas").GroupBy(e => e.Start.Date).Any(g => g.All(Overlap));
        }

        internal void Update(DateTime now, IEnumerable<AgendaEvent> academic, PhoneNotificationService phone)
        {
            var events = academic.Where(e => e.Doctor == Owner && e.Status == AgendaStatus.Scheduled).ToArray();
            var days = store.Data.Days.ToDictionary(d => d.Day, d => d.Copy());
            bool changed = false;
            var monday = now.Date.AddDays(-(((int)now.DayOfWeek + 6)%7));
            for (var week = monday; week < now.Date.AddDays(28); week = week.AddDays(7))
            {
                int rank = week > monday || !days.ContainsKey(week.Ticks) ? Rank : days[week.Ticks].Rank;
                int duration = rank >= 6 ? 6 : 8;
                int count = rank == 6 || rank < 3 ? 5 : 4;
                int[] hours = rank < 3 ? new[] {14,22,6} : rank < 5 ? new[] {14,6} : new[] {6,14};
                if (rank < 3 && week > monday)
                {
                    int rotation = (week-monday).Days / 7 % 3;
                    hours = hours.Skip(rotation).Concat(hours.Take(rotation)).ToArray();
                }
                var dates = Enumerable.Range(0,7).Select(i => week.AddDays(i)).ToArray();
                var old = dates.Select(d => days.TryGetValue(d.Ticks, out var row) ? row : null).ToArray();
                if (old.All(d => d != null && d.Rank == rank && (d.BeforeEnrollment || d.Hour == 0 || d.Start <= now || Compatible(d.Start, events, duration)))) continue;
                // Prefer preserving published days, then afternoon shifts and weekends off.
                var options = from hour in hours
                              from off in Enumerable.Range(0,count+1).Reverse()
                              let plan = dates.Select((date,i) => new DutyDay { Day = date.Ticks,
                                  Rank = rank, Hour = i >= off && i < off+7-count ? 0 : hour }).ToArray()
                              where plan.All(d => d.Hour == 0 || Compatible(d.Start, events, duration))
                              where plan[0].Hour == 0 || !days.ContainsKey(week.AddDays(-1).Ticks) ||
                                  days[week.AddDays(-1).Ticks].Hour != 22 || hour != 6
                              where plan[6].Hour == 0 || !days.ContainsKey(week.AddDays(7).Ticks) ||
                                  days[week.AddDays(7).Ticks].Hour != 6 || hour != 22
                              where Enumerable.Range(0,7).All(i => old[i] == null || old[i].Hour == plan[i].Hour ||
                                  (old[i].Start > now && old[i].In == 0 && plan[i].Start >= now.Date &&
                                   (plan[i].Hour == 0 || plan[i].Start > now)))
                              orderby Enumerable.Range(0,7).Count(i => old[i] != null && old[i].Rank == rank && old[i].Hour != plan[i].Hour)
                              select plan;
                var chosen = options.FirstOrDefault();
                for (int i = 0; i < 7; i++)
                {
                    var row = old[i];
                    if (chosen != null && (row == null || row.Rank != rank || row.Hour != chosen[i].Hour))
                    {
                        chosen[i].BeforeEnrollment = row == null && chosen[i].End <= now;
                        days[dates[i].Ticks] = chosen[i];
                        changed = true;
                    }
                    else if (chosen == null && (row == null || (row.Hour != 0 && row.Start > now && !Compatible(row.Start, events,duration))))
                    {
                        // A late academic change cannot rewrite attendance or past days off.
                        var slot = new DutyDay { Rank = rank, Day = dates[i].Ticks };
                        slot.Hour = hours.FirstOrDefault(h => dates[i].AddHours(h) > now &&
                            Compatible(dates[i].AddHours(h), events, duration) &&
                            (!days.TryGetValue(dates[i].AddDays(-1).Ticks, out var prev) || prev.Hour == 0 ||
                             prev.End.AddHours(8) <= dates[i].AddHours(h)) &&
                            (!days.TryGetValue(dates[i].AddDays(1).Ticks, out var next) || next.Hour == 0 ||
                             dates[i].AddHours(h+duration+8) <= next.Start));
                        days[slot.Day] = slot;
                        changed = true;
                    }
                }
            }
            var extras = store.Data.Extras.ToList();
            var active = extras.FirstOrDefault(e => e.Out == 0);
            if (active != null)
            {
                var next = days.Values.Where(d => d.Hour != 0 && !d.BeforeEnrollment && d.In == 0 &&
                    d.Start.Ticks > active.In && d.Start <= now).OrderBy(d => d.Start).FirstOrDefault();
                if (next != null)
                {
                    extras[extras.IndexOf(active)] = new ExtraDuty { In = active.In, Out = next.Start.Ticks };
                    next.In = next.Start.Ticks;
                    changed = true;
                }
            }
            foreach (var day in days.Values.Where(d => d.Hour != 0 && !d.BeforeEnrollment))
            {
                if (day.In != 0 && day.Out == 0 && !day.Overtime && now >= day.End)
                {
                    day.Overtime = true;
                    changed = true;
                }
                if (day.In != 0 || phone?.DoctorId != Owner) continue;
                var elapsed = (now - day.Start).TotalMinutes;
                int bit = elapsed >= -30 && elapsed < -29 ? 1 : elapsed >= 0 && elapsed < 1 ? 2 : 0;
                if (bit == 0 || (day.Notices & bit) != 0) continue;
                if (phone.Publish(new PhoneNotification("duty/" + Owner + "/" + day.Start.Ticks + "/" + bit,
                    "phone-agenda", "Eclipse", bit == 1 ? "Shift starts in 30 minutes" : "Your shift has started",
                    $"Shift runs from {day.Start:HH:mm} to {day.End:HH:mm}. Put on your uniform in the third-floor locker room.",
                    now, PhoneNotificationCategory.Hospital, PhoneNotificationPriority.High, null)))
                {
                    day.Notices |= bit;
                    changed = true;
                }
            }
            if (changed) Save(days.Values, extras);
        }

        void Save(IEnumerable<DutyDay> days, List<ExtraDuty> extras = null) => store.Save(new DutyBook {
            Version = 2, Owner = Owner, Extras = extras ?? store.Data.Extras,
            Days = days.OrderBy(d => d.Day).ToList() });
        internal DutyDay Current(DateTime now) => store?.Data.Days.FirstOrDefault(d => !d.BeforeEnrollment && d.Hour != 0 && d.Start <= now && d.End > now);
        internal bool Extra => store?.Data.Extras.Any(e => e.Out == 0) == true ||
            store?.Data.Days.Any(d=>d.Overtime && d.Out==0)==true;
        internal bool Working => Extra || store?.Data.Days.Any(d => d.In > 0 && d.Out == 0) == true;
        internal DutyDay LastRegularStart(long ticks) => Book.Days.LastOrDefault(day =>
            !day.BeforeEnrollment && day.Hour != 0 && day.Start.Ticks <= ticks);
        internal bool IsRegular(DateTime now)
        {
            var day = Current(now);
            return day != null && day.In == 0;
        }

        internal string Leave(DateTime now)
        {
            var book = store.Data;
            var extra = book.Extras.FirstOrDefault(e => e.Out == 0);
            if (extra != null)
            {
                var closed = new ExtraDuty { In = extra.In, Out = Math.Max(now.Ticks,extra.In) };
                Save(book.Days,book.Extras.Select(e => e == extra ? closed : e).ToList());
                return "Overtime ended.";
            }
            var day = book.Days.FirstOrDefault(d => d.In != 0 && d.Out == 0);
            if (day == null) return "No active shift.";
            var copy = day.Copy();
            copy.Out = Math.Max(day.In,now.Ticks);
            copy.Overtime=copy.Out>=day.End.Ticks;
            Save(book.Days.Select(d => d == day ? copy : d));
            return "Shift ended.";
        }

        internal string Enter(DateTime now, bool dressed)
        {
            if (Working) return "Already clocked in.";
            if (!dressed) return "Put on your uniform in the third-floor locker room.";
            if (!IsRegular(now))
            {
                var extras = new List<ExtraDuty>(store.Data.Extras) { new ExtraDuty { In = now.Ticks } };
                Save(store.Data.Days,extras);
                return "Overtime started. Clock out in the locker room.";
            }
            var day = Current(now);
            var copy = day.Copy();
            copy.In = now.Ticks;
            Save(store.Data.Days.Select(d => d == day ? copy : d));
            return now > day.Start.AddMinutes(30)
                ? $"Late clock-in. Overtime starts at {day.End:HH:mm}."
                : $"Clocked in. Overtime starts at {day.End:HH:mm}.";
        }

        internal IEnumerable<AgendaEvent> Events(string id, DateTime now)
        {
            if (Owner == null) throw new InvalidOperationException("Schedule unavailable.");
            if (id != Owner) yield break;
            int index = 0;
            foreach (var extra in store.Data.Extras)
            {
                var start = new DateTime(extra.In);
                var end = extra.Out == 0 ? now : new DateTime(extra.Out);
                yield return new AgendaEvent(id,"career",id + "/extra/" + index++, "Shifts","Overtime",
                    start,end <= start ? start.AddSeconds(1) : end,"Eclipse Hospital",
                    extra.Out == 0 ? "Clock out in the locker room on the third floor." : $"Clocked out at {end:HH:mm}.",
                    extra.Out == 0 ? AgendaStatus.Started : AgendaStatus.Completed,AgendaTarget.Hospital);
            }
            foreach (var day in store.Data.Days.Where(d => !d.BeforeEnrollment && d.Hour != 0 && d.Start < now.Date.AddDays(28)))
            {
                if(day.Overtime)
                {
                    var stop=day.Out==0 ? now : new DateTime(day.Out);
                    yield return new AgendaEvent(id,"career",id+"/overtime/"+day.Day,"Shifts","Overtime",
                        day.End,stop<=day.End ? day.End.AddSeconds(1) : stop,"Eclipse Hospital",
                        day.Out==0 ? "Clock out in the locker room." : $"Clocked out at {stop:HH:mm}.",
                        day.Out==0 ? AgendaStatus.Started : AgendaStatus.Completed,AgendaTarget.Hospital);
                }
                var status = day.Out != 0 || day.Overtime ? AgendaStatus.Completed : day.In != 0 ? AgendaStatus.Started :
                    now >= day.End ? AgendaStatus.Missed : AgendaStatus.Scheduled;
                yield return new AgendaEvent(id,"career", id + "/" + day.Start.Ticks,"Shifts","Medical shift",
                    day.Start,day.Out == 0 || day.Overtime ? day.End : new DateTime(Math.Max(day.Out,day.Start.Ticks + 1)),"Eclipse Hospital",
                    day.Overtime ? $"Overtime from {day.End:HH:mm}." :
                    day.Out != 0 ? $"Clocked in at {new DateTime(day.In):HH:mm}. Clocked out at {new DateTime(day.Out):HH:mm}." :
                    day.In != 0 ? "Clock out in the locker room." : now >= day.End ? "Missed shift." :
                    "Put on your uniform in the third-floor locker room during your shift. Arrivals more than 30 minutes late count as late clock-ins.",
                    status,AgendaTarget.Hospital);
            }
        }
    }
}
