using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using LumenSante.Academics;
using LumenSante.Apps;
using LumenSante.Apps.Ride4u;
using LumenSante.Interface;

internal static partial class Program
{
    private static void AgendaChecks()
    {
        var day = new DateTime(2026, 12, 21);
        var now = day.AddHours(7);
        var record = new AcademicRecord { DoctorId = "a", Active = "cardiology", Attendance = new Dictionary<string, string>() };
        var state = new AcademicCourseState();
        record.Evaluations.Add(record.Active, state);
        var student = new University(record, _ => throw new Exception("Agenda must not save"), () => now);
        var feed = new AgendaFeed();
        feed.Register("ulsa", student.Schedule);
        feed.Register("events", student.OfficialEvents);
        var car = new Ride4uVehicle { Id = "one", Name = "Blista", ServiceDueTicks = day.AddHours(10).Ticks };
        feed.Register("ride4u", (id, time) => AgendaFeed.Repairs(id, new[] { car }));
        var rows = feed.Read("a", now, out var warning);
        Assert(rows.Length == 26 && rows.Count(e => e.Category == "Provas") == 4 &&
            rows.Count(e => e.Category == "Aulas") == 20 && rows.Any(e => e.Title.Contains("final")) &&
            rows.Where(e => e.Producer == "ulsa").Select(e => e.Start.Date).Distinct().Count() == 14 &&
            rows.Any(e => e.Producer == "events" && e.Location.Length > 0) && warning.Contains("Plantões"),
            "Agenda publishes two separate class sessions per lesson, periodic and final exams, event venue and missing roster");
        var classes = rows.Where(e => e.Category == "Aulas" && e.Start.Date == day).ToArray();
        Assert(classes.Length == 2 && classes[0].Key != classes[1].Key &&
            classes[0].Start == day.AddHours(8) && classes[0].End == day.AddHours(12) &&
            classes[1].Start == day.AddHours(13) && classes[1].End == day.AddHours(17) &&
            classes[0].Title.Contains("Manhã") && classes[1].Title.StartsWith("Reprise"),
            "ULSA morning and afternoon have distinct identities, labels and exact times");
        var grid = new AgendaView { Date = day, Today = day, All = classes, Warning = "" };
        using (var image = AgendaArtwork.Render(grid, day.AddHours(12.5)))
            image.Save(Path.Combine(root, "agenda-classes.png"), System.Drawing.Imaging.ImageFormat.Png);
        var cards = grid.Blocks().ToArray();
        Assert(cards.Length == 2 && cards.All(b => b.h == 4 * grid.HourHeight) &&
            cards[1].y - (cards[0].y + cards[0].h) == grid.HourHeight,
            "Day grid leaves noon to 13:00 free between four-hour classes");
        Assert(student.Schedule("a", day.AddHours(10)).Take(2).Select(e => e.Key).SequenceEqual(classes.Select(e => e.Key)) &&
            !student.Schedule("b", now).Any(), "ULSA keeps both shifts after morning entry closes and isolates doctors");
        record.Attendance.Add(Shift.Schedule[0].Key(day), record.Active);
        Assert(student.Schedule("a", day.AddHours(12)).Single(e => e.Start.Date == day && e.Status == AgendaStatus.Completed).Start.Hour == 8 &&
            student.Count(record.Active) == 1, "Completed attendance retains one credit and no extra booking");
        grid.All = student.Schedule("a", day.AddHours(12)).Where(e => e.Start.Date == day).ToArray();
        Assert(grid.All.Length == 2 && grid.All[1].Status == AgendaStatus.Waived &&
            grid.All[1].Start.Hour == 13 && grid.All[1].Key == classes[1].Key &&
            classes[1].Status == AgendaStatus.Scheduled, "Only confirmed morning attendance strikes out the repeat");
        using (var image = AgendaArtwork.Render(grid, day.AddHours(12.5)))
            image.Save(Path.Combine(root, "agenda-waived.png"), System.Drawing.Imaging.ImageFormat.Png);
        record.Attendance.Clear();
        var late = new DateTime(2013, 12, 19, 23, 29, 0);
        record.Active = "oncology";
        record.Evaluations.Add(record.Active, state);
        record.EnrolledTicks = late.AddDays(-1).Ticks;
        var missed = student.Schedule("a", late).Where(e => e.Start.Date == late.Date).ToArray();
        Assert(missed.Length == 2 && missed.All(e => e.Status == AgendaStatus.Missed) && student.Count(record.Active) == 0,
            "Missed morning and repeat remain on today's calendar at 23:29 without credit");
        record.Attendance.Add(Shift.Schedule[1].Key(late), record.Active);
        using (var history = new AgendaApp())
        {
            var source = new AgendaFeed();
            source.Register("ulsa", student.Schedule);
            history.Open(new PhoneAppContext("a", "A", null, agenda: source, gameNow: late));
            var screen = (AgendaView)history.View;
            var visible = screen.Blocks().Select(b => b.item).ToArray();
            Assert(visible.Length == 2 && visible[0].Start.Hour == 8 && visible[0].Title.StartsWith("Aula 1") &&
                visible[0].Status == AgendaStatus.Closed && visible[1].Title.StartsWith("Reprise") &&
                visible[1].Start.Hour == 13 && visible[1].Status == AgendaStatus.Completed &&
                student.Count(record.Active) == 1 && screen.NeedleY(late).HasValue,
                "Oncology at 23:29 shows morning lesson, credited afternoon repeat and time marker together");
            using (var image = AgendaArtwork.Render(screen, late))
                image.Save(Path.Combine(root, "agenda-oncology.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        record.Attendance.Add(Shift.Schedule[0].Key(late.AddDays(1)), record.Active);
        record.Attendance.Add(Shift.Schedule[0].Key(late.AddDays(7)), record.Active);
        record.Attendance.Add(Shift.Schedule[0].Key(late.AddDays(8)), record.Active + "|assessment");
        state.AssessedLessons = 3;
        using (var calendar = new AgendaApp())
        {
            var source = new AgendaFeed();
            source.Register("ulsa", student.Schedule);
            var clock = new DateTime(2013, 12, 25, 0, 17, 0);
            calendar.Open(new PhoneAppContext("a", "A", null, agenda: source, gameNow: clock));
            AgendaView Page() => (AgendaView)calendar.View;
            void Tap(int x, int y, int scroll = 0) => calendar.HandleInput(new PhoneAppInput(x, y, scroll));
            void CheckDay(DateTime date)
            {
                var expected = Page().OnDay(date).Select(e => e.Key).ToArray();
                var actual = Page().Blocks().Select(b => b.item.Key).ToArray();
                Assert(Page().Mode == AgendaMode.Day && Page().Date == date && actual.SequenceEqual(expected),
                    "Day shows every published event for " + date.ToString("yyyy-MM-dd"));
            }
            CheckDay(clock.Date);
            Assert(Page().Blocks().Count() == 2, "At 00:17 the afternoon repeat also fits the daily grid");
            Tap(24, 103);
            CheckDay(clock.Date.AddDays(-1));
            Assert(!Page().Blocks().Any(), "December 24 has no class in this timetable");
            using (var image = AgendaArtwork.Render(Page(), clock))
                image.Save(Path.Combine(root, "agenda-empty.png"), System.Drawing.Imaging.ImageFormat.Png);
            Tap(27, 62);
            Tap(93, 259);
            Assert(Page().Mode == AgendaMode.Week && Page().OnDay(clock.Date).Count() == 2, "Week shares the two December 25 sessions");
            Tap(93, 250, 1);
            Tap(43 + 3 * 44 + 22, 145);
            CheckDay(clock.Date);
            Assert(!Page().ManualScroll, "Week header opens selected day without inherited scroll");
            using (var image = AgendaArtwork.Render(Page(), clock))
                image.Save(Path.Combine(root, "agenda-dec25.png"), System.Drawing.Imaging.ImageFormat.Png);
            for (int i = 1; i <= 15; i++)
            {
                Tap(325, 103);
                CheckDay(clock.Date.AddDays(i));
            }
            Tap(100, 60);
            Tap(25, 110);
            int dayIndex = (clock.Date.AddDays(1) - Page().MonthFirst).Days;
            Tap(48 + dayIndex % 7 * 44, 185 + dayIndex / 7 * 38);
            CheckDay(clock.Date.AddDays(1));
            Assert(Page().Blocks().Count() == 2, "Month selection restores both December 26 sessions");
        }
        state.AssessedLessons = 0;
        record.Attendance.Clear();
        record.Active = "cardiology";
        Assert(rows.Single(e => e.Producer == "ride4u").Start == day.AddHours(10) &&
            !AgendaFeed.Repairs("a", new[] { new Ride4uVehicle() }).Any(), "Workshop only publishes actual due times");
        state.RecoveryDate = "20261225";
        var recovery = student.Schedule("a", now).Take(5).ToArray();
        Assert(recovery[0].Start == day.AddDays(4).AddHours(8) && recovery[1].Start == day.AddDays(4).AddHours(13) &&
            recovery[4].Start == day.AddDays(6).AddHours(8) &&
            recovery[4].Category == "Provas", "ULSA recovery follows official weekend dates");
        state.RecoveryDate = null;
        var shift = new AgendaEvent("a", "career", "one", "Plantões", "Plantão", day.AddHours(9), day.AddHours(12), "Eclipse");
        feed.Register("career", (id, time) => new[] { shift, shift, null,
            new AgendaEvent(id, "career", "bad", "Plantões", "Invalid", day, day.AddHours(-1)),
            new AgendaEvent(id, "career", "", "Plantões", "Invalid", day, now),
            new AgendaEvent(id, "career", "bad2", "Plantões", " ", day, now),
            new AgendaEvent(id, "career", "bad3", "Plantões", "UTC", DateTime.SpecifyKind(day, DateTimeKind.Utc), now) });
        feed.Register("other", (id, time) => new[] {
            new AgendaEvent(id, "other", "one", "Feriado", "Dia inteiro", day, day.AddDays(1), allDay:true),
            new AgendaEvent(id, "other", "bad", "Feriado", "Invalid", now, day.AddDays(1), allDay:true) });
        bool failed = true;
        feed.Register("broken", (id, time) => failed ? throw new InvalidOperationException() : Array.Empty<AgendaEvent>());
        rows = feed.Read("a", now, out warning);
        Assert(rows.Length == 28 && rows.Count(e => e.Instance == "one") == 3 && warning.Contains("broken") &&
            !warning.Contains("Plantões") && !rows.First().On(day.AddDays(1)), "Agenda validates events, isolates failure and deduplicates per producer");

        using (var icon = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LumenSante", "assets", "phone", "agenda.png")))
            Assert(icon.Width == 256 && icon.Height == 256, "Agenda icon ships with phone assets");
        foreach (float scale in new[] { .75f, 1f, 1.25f })
        {
            var frame = new PhoneFrameLayout(scale);
            float x = frame.Left + 56 * frame.UnitX, y = frame.Top + 345 * frame.UnitY;
            Assert(frame.IsShortcutHovered(4, x, y) && !frame.IsShortcutHovered(0, x, y), "Agenda second row at scale " + scale);
        }
        var app = (AgendaApp)new PhoneAppRegistry().Create("phone-agenda");
        PhoneAppContext Context(string id, int minute) => new PhoneAppContext(id, id, null, agenda: feed, gameNow: now.AddMinutes(minute));
        AgendaView View() => (AgendaView)app.View;
        void Click(int x, int y, int scroll = 0) => app.HandleInput(new PhoneAppInput(x, y, scroll));
        void Save(string name)
        {
            using (var image = AgendaArtwork.Render(View(), now.AddMinutes(24)))
            {
                Assert(image.Width == 512 && image.Height == 1024 && image.GetPixel(0, 0).A == 0, "Agenda safe area " + name);
                image.Save(Path.Combine(root, "agenda-" + name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        failed = false;
        app.Open(Context("a", 0));
        Assert(View().Warning == "", "Recovered producer clears warning");
        Assert(View().Mode == AgendaMode.Day && View().Date == day && View().Days == 1 &&
            View().NeedleY(now) >= AgendaView.GridTop && View().NeedleY(now.AddMinutes(30)) > View().NeedleY(now) &&
            View().NeedleY(now.AddDays(1)) == null && View().NeedleY(day) == null,
            "Agenda opens today with a moving time marker only in the visible interval");
        var durations = new AgendaView { Date = day, All = new[] {
            new AgendaEvent("a", "demo", "1", "Aulas", "Curta", now, now.AddMinutes(20)),
            new AgendaEvent("a", "demo", "2", "Aulas", "Longa", now.AddMinutes(20), now.AddMinutes(100)) } };
        Assert(durations.Blocks().Select(b => b.h).SequenceEqual(new[] { 15, 60 }),
            "Task card heights scale with duration even under half an hour");
        Click(104, 62);
        Click(308, 110);
        Assert(View().Month == new DateTime(2027, 1, 1) && View().Date == day && View().NeedleY(now) == null,
            "Browsing months preserves selected day");
        Click(120, 520);
        Assert(View().Panel == AgendaPanel.Calendar && View().Date == day, "Outside click cancels month picker");
        for (int i = 0; i < 5; i++)
        {
            Click(26, 63);
            if (i == 0) Save("menu");
            Click(91, 116 + 48 * i);
            if (i == 4)
            {
                Assert(View().Panel == AgendaPanel.Month, "Month menu opens compact picker");
                Save("view4");
                Click(100, 200, 1);
                var target = new DateTime(2027, 1, 15);
                int cell = (target - View().MonthFirst).Days;
                Click(48 + cell % 7 * 44, 185 + cell / 7 * 38);
                Assert(View().Panel == AgendaPanel.Calendar && View().Mode == AgendaMode.Day && View().Date == target,
                    "Selecting a date opens just that day across a year boundary");
                Click(310, 64);
                break;
            }
            Assert((int)View().Mode == i, "Agenda switches to " + AgendaView.Modes[i]);
            Save("view" + i);
            if (i == 1)
            {
                var block = View().Blocks().Single(b => b.item.Producer == "career");
                Click(block.x + 4, block.y + 5);
                Assert(View().Selected == shift, "Time grid opens correct overlapping event");
                Save("detail");
                foreach (var status in new[] { AgendaStatus.Cancelled, AgendaStatus.Completed })
                {
                    shift = new AgendaEvent("a", "career", "one", "Plantões", "Plantão", day.AddHours(11), day.AddHours(15),
                        "Hospital", status: status);
                    app.Update(Context("a", (int)status));
                    Assert(View().Selected.Start.Hour == 11 && View().Selected.Status == status &&
                        View().Selected.Location == "Hospital", "Agenda reconciles open shift " + status);
                }
                shift = null;
                app.Update(Context("a", 4));
                Assert(View().Selected == null && View().Panel == AgendaPanel.Calendar, "Removed event closes details");
            }
            if (i == 0)
            {
                Click(150, 220, 1);
                Assert(View().Offset == 1, "Agenda scrolls through events");
            }
            if (i == 3)
            {
                Click(100, 180, 1);
                Assert(View().Hour == 6, "Week scrolls to later times");
            }
            Click(326, 103);
            Assert(View().Date > day, "Agenda advances by view period");
            Click(310, 64);
            Assert(View().Date == day, "Agenda returns to today");
        }
        Click(26, 65);
        Click(90, 482);
        Assert(View().Category == "Provas" && View().Matches.Count() == 4, "Category filters are read-only");
        Click(140, 108);
        Click(242, 62);
        Click(44, 418);
        Save("search");
        Click(105, 603);
        Assert(View().Query == "A" && View().Rows.All(e => e.Title.ToUpperInvariant().Contains("A") ||
            e.Description.ToUpperInvariant().Contains("A") || e.Location.ToUpperInvariant().Contains("A") ||
            e.Category.ToUpperInvariant().Contains("A") || e.Producer.Contains("a")), "Agenda searches via phone keyboard");
        Click(310, 64);
        Click(120, 250);
        Click(120, 600);
        Assert(app.Requested == AgendaTarget.Schedule && AgendaApp.Route(app.Requested).page == "schedule" &&
            AgendaApp.Route((AgendaTarget)999).app == null, "Agenda routes only known destinations");
        app.Unavailable();
        Assert(app.Dialogs.Current != null && app.Requested == AgendaTarget.None, "Unavailable app has safe fallback");
        app.Update(Context("b", 5));
        Assert(View().All.All(e => e.Doctor == "b") && View().Selected == null && app.Dialogs.Current == null,
            "Doctor change clears agenda and navigation");
        app.Close();
        feed.Revoke();
        Assert(app.View == null && !feed.Read("a", now, out _).Any(), "Closing releases snapshots and producer callbacks");
    }
}
