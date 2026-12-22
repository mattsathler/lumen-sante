using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LumenSante.Apps
{
    internal enum AgendaMode { List, Day, Three, Week }
    internal enum AgendaPanel { Calendar, Menu, Search, Detail, Month }

    internal sealed class AgendaView : IPhoneAppView
    {
        internal static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");
        internal static readonly string[] Modes = { "Agenda", "Dia", "3 dias", "Semana", "Mês" };
        internal static readonly string[] Keys = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        internal AgendaMode Mode = AgendaMode.Day;
        internal AgendaPanel Panel;
        internal DateTime Date, Today, Month;
        internal const int MonthLeft = 26, MonthTop = 166, CellWidth = 44, CellHeight = 38;
        internal DateTime MonthFirst => Month.AddDays(-(int)Month.DayOfWeek);
        internal const int GridTop = 202, GridBottom = 652;
        internal bool ManualScroll;
        internal IEnumerable<AgendaEvent> OnDay(DateTime date) => Matches.Where(e => e.On(date));

        // Use the selected day's events, independent of the hour scrolled to in another view.
        private (int first, int last) GridRange()
        {
            if (Mode != AgendaMode.Day || ManualScroll) return (Hour, Hour + 10);
            int first = Date == Today ? Hour : 24;
            int last = Date == Today ? Hour + 10 : 0;
            foreach (var item in OnDay(Date))
            {
                if (item.AllDay) continue;
                first = Math.Min(first, Math.Max(0, (int)(item.Start - Date).TotalHours));
                var end = (item.End - Date).TotalHours;
                if (item.Start == item.End) end += .5;
                last = Math.Max(last, (int)Math.Ceiling(Math.Min(24, end)));
            }
            if (first == 24) return (7, 17);
            if (Date != Today) first = Math.Max(0, Math.Min(first - 1, 14));
            return (first, Math.Max(first + 10, last));
        }
        internal int GridHour => GridRange().first;
        internal int VisibleHours
        {
            get
            {
                var range = GridRange();
                return range.last - range.first;
            }
        }
        internal double HourHeight => (GridBottom - GridTop) / (double)VisibleHours;
        internal float? NeedleY(DateTime now)
        {
            if (Panel != AgendaPanel.Calendar || Mode == AgendaMode.List ||
                now.Date < First || now.Date >= First.AddDays(Days)) return null;
            float y = GridTop + (float)((now.TimeOfDay.TotalHours - GridHour) * HourHeight);
            return y >= GridTop && y < GridBottom ? y : (float?)null;
        }
        internal string Query = "", Category, Warning;
        internal int Offset, FilterOffset, Hour = 7;
        internal AgendaEvent[] All = Array.Empty<AgendaEvent>();
        internal AgendaEvent Selected;
        internal AgendaView Copy() => (AgendaView)MemberwiseClone();
        internal int Days => Mode == AgendaMode.Week ? 7 : Mode == AgendaMode.Three ? 3 : 1;
        internal DateTime First => Mode == AgendaMode.Week ? Date.AddDays(-(int)Date.DayOfWeek) : Date;
        internal string[] Categories => new[] { "Aulas", "Provas", "Eventos", "Oficina", "Plantões" }
            .Concat(All.Select(e => e.Category)).Distinct().ToArray();
        internal IEnumerable<AgendaEvent> Matches => All.Where(e => (Category == null || Category == e.Category) && (Query.Length == 0 ||
            Pt.CompareInfo.IndexOf(e.Title + " " + e.Location + " " + e.Description + " " + e.Category + " " + e.Producer,
                Query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0));
        internal AgendaEvent[] Rows => Matches.Where(e => Query != "" || e.Start >= Date || e.On(Date)).ToArray();

        // All-day strip and time grid use the same bounds for painting and hit testing.
        internal IEnumerable<(AgendaEvent item, int x, int y, int w, int h)> Blocks()
        {
            int width = 308 / Days;
            int firstHour = GridHour;
            double scale = HourHeight;
            for (int column = 0; column < Days; column++)
            {
                DateTime day = First.AddDays(column);
                var items = OnDay(day).ToArray();
                foreach (bool allDay in new[] { true, false })
                {
                    int Position(DateTime time) => GridTop + (int)Math.Round(((time - day).TotalHours - firstHour) * scale);
                    int Top(AgendaEvent e) => allDay ? 169 : Position(e.Start);
                    int Bottom(AgendaEvent e) => allDay ? 198 : e.Start == e.End ? Top(e) + 24 :
                        Math.Max(Top(e) + 1, Position(e.End));
                    var visible = items.Where(e => e.AllDay == allDay && Bottom(e) > (allDay ? 168 : GridTop) && Top(e) < GridBottom).ToArray();
                    int start = 0;
                    while (start < visible.Length)
                    {
                        int end = start + 1, bottom = Bottom(visible[start]);
                        while (end < visible.Length && Top(visible[end]) < bottom)
                            bottom = Math.Max(bottom, Bottom(visible[end++]));
                        int lane = Math.Max(1, width / (end - start));
                        for (int i = start; i < end; i++)
                        {
                            var e = visible[i];
                            int y = Math.Max(allDay ? 169 : GridTop, Top(e));
                            yield return (e, 43 + column * width + lane * (i - start), y,
                                Math.Max(1, lane - 2), Math.Min(GridBottom, Bottom(e)) - y);
                        }
                        start = end;
                    }
                }
            }
        }
    }

    internal sealed class AgendaApp : IPhoneApp, IPhoneAppNavigation
    {
        public string Id => "phone-agenda";
        public string Name => "Agenda";
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
        private AgendaView view;
        public IPhoneAppView View => view;
        private string doctor, previousQuery;
        private long lastRead;
        private DateTime lastTime;
        internal AgendaTarget Requested { get; private set; }

        public void Open(PhoneAppContext context)
        {
            Close();
            doctor = context.DoctorId;
            view = new AgendaView { Today = context.GameNow.Date, Date = context.GameNow.Date, Hour = FocusHour(context.GameNow) };
            Update(context);
        }

        public void Update(PhoneAppContext context)
        {
            if (view == null) return;
            if (context.DoctorId != doctor) { Open(context); return; }
            long tick = System.Diagnostics.Stopwatch.GetTimestamp();
            var now = context.GameNow;
            if (lastRead != 0 && tick - lastRead < System.Diagnostics.Stopwatch.Frequency &&
                lastTime.Ticks / TimeSpan.TicksPerMinute == now.Ticks / TimeSpan.TicksPerMinute) return;
            lastRead = tick;
            lastTime = now;
            var items = context.Agenda.Read(doctor, now, out var warning);
            if (view.Warning == warning && view.Today == now.Date && items.Length == view.All.Length &&
                items.Zip(view.All, (a, b) => a.Same(b)).All(equal => equal)) return;
            view = view.Copy();
            if (view.Date == view.Today)
            {
                if (view.Today != now.Date) { view.ManualScroll = false; view.Hour = FocusHour(now); }
                view.Date = now.Date;
            }
            view.Today = now.Date;
            view.All = items;
            view.Warning = warning;
            if (view.Selected != null)
            {
                view.Selected = items.FirstOrDefault(e => e.Key == view.Selected.Key);
                if (view.Selected == null) view.Panel = AgendaPanel.Calendar;
            }
            Clamp();
        }

        private void Clamp()
        {
            view.Offset = Math.Max(0, Math.Min(view.Offset, view.Rows.Length - 6));
            view.FilterOffset = Math.Max(0, Math.Min(view.FilterOffset, view.Categories.Length - 5));
            view.Hour = Math.Max(0, Math.Min(14, view.Hour));
        }

        internal static (string app, string page) Route(AgendaTarget target)
        {
            switch (target)
            {
                case AgendaTarget.Schedule: return ("ulsa", "schedule");
                case AgendaTarget.Events: return ("ulsa", "events");
                case AgendaTarget.History: return ("ulsa", "history");
                case AgendaTarget.Hospital: return ("lshp", null);
                case AgendaTarget.Workshop: return ("ride4u", "workshop");
                default: return (null, null);
            }
        }

        internal void Unavailable()
        {
            Requested = AgendaTarget.None;
            Dialogs.Show("Agenda", "Destino indisponível.");
        }

        private static int FocusHour(DateTime now) => Math.Max(0, Math.Min(14, now.Hour - 2));

        private void OpenDay(DateTime date)
        {
            view.Mode = AgendaMode.Day;
            view.Panel = AgendaPanel.Calendar;
            view.Date = date;
            view.Hour = FocusHour(lastTime);
            view.ManualScroll = false;
            view.Offset = 0;
        }

        private void OpenMonth()
        {
            view.Month = view.Date.AddDays(1 - view.Date.Day);
            view.Panel = AgendaPanel.Month;
        }

        private void Move(int step)
        {
            if (view.Panel == AgendaPanel.Month)
            {
                var month = view.Month.AddMonths(step);
                if (month.Year > 1 && month.Year < 9999) view.Month = month;
                return;
            }
            if ((view.Date.Year <= 1 && step < 0) || (view.Date.Year >= 9999 && step > 0)) return;
            var date = view.Date.AddDays(step * view.Days);
            if (date.Year <= 1 || date.Year >= 9999) return;
            if (view.Mode == AgendaMode.Day) { OpenDay(date); return; }
            view.Date = date;
            view.ManualScroll = false;
            view.Offset = 0;
        }

        private void Select(AgendaEvent item)
        {
            if (item == null) return;
            view.Selected = item;
            view.Panel = AgendaPanel.Detail;
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (view == null) return false;
            int x = (int)input.X, y = (int)input.Y, scroll = input.ScrollDirection;
            if (scroll == 0 && (x < 0 || x >= 360 || y < 40 || y >= 676)) return false;
            view = view.Copy();
            if (scroll != 0)
            {
                if (view.Panel == AgendaPanel.Menu) view.FilterOffset += scroll;
                else if (view.Panel == AgendaPanel.Month) Move(scroll);
                else if (view.Panel != AgendaPanel.Calendar) return false;
                else if (view.Mode == AgendaMode.List) view.Offset += scroll;
                else
                {
                    view.Hour = view.GridHour + scroll;
                    view.ManualScroll = true;
                }
                Clamp();
                return true;
            }
            if (view.Panel == AgendaPanel.Month)
            {
                if (y >= 89 && y < 135 && (x < 75 || x >= 285)) Move(x < 75 ? -1 : 1);
                else if (x >= AgendaView.MonthLeft && x < AgendaView.MonthLeft + 7 * AgendaView.CellWidth &&
                    y >= AgendaView.MonthTop && y < AgendaView.MonthTop + 6 * AgendaView.CellHeight)
                {
                    var chosen = view.MonthFirst.AddDays((y - AgendaView.MonthTop) / AgendaView.CellHeight * 7 +
                        (x - AgendaView.MonthLeft) / AgendaView.CellWidth);
                    if (chosen.Year < 2 || chosen.Year > 9998) return false;
                    view.Query = "";
                    OpenDay(chosen);
                }
                else if (y < 89 || y >= 405 || x < 14 || x >= 346) TryGoBack();
                return true;
            }
            if (view.Panel != AgendaPanel.Calendar && y < 91 && x < 55) return TryGoBack();
            if (view.Panel == AgendaPanel.Detail)
            {
                if (y >= 590 && y < 644 && x >= 24 && x < 336 && view.Selected.Target != AgendaTarget.None)
                {
                    Requested = view.Selected.Target;
                    if (Route(Requested).app == null) Unavailable();
                }
            }
            else if (view.Panel == AgendaPanel.Menu)
            {
                if (y >= 96 && y < 336)
                {
                    if (y >= 288) { OpenMonth(); return true; }
                    view.Mode = (AgendaMode)((y - 96) / 48);
                    if (view.Mode == AgendaMode.Day) OpenDay(view.Date);
                    view.Panel = AgendaPanel.Calendar;
                    view.Offset = 0;
                }
                else if (y >= 377 && y < 641)
                {
                    int index = (y - 377) / 44;
                    view.Category = index == 0 ? null : view.Categories.ElementAtOrDefault(view.FilterOffset + index - 1);
                    view.Panel = AgendaPanel.Calendar;
                    view.Offset = 0;
                }
            }
            else if (view.Panel == AgendaPanel.Search)
            {
                if (y >= 304 && y < 496)
                {
                    var row = AgendaView.Keys[(y - 304) / 48];
                    int left = 180 - row.Length * 17;
                    if (x >= left && x < 360 - left && view.Query.Length < 24) view.Query += row[(x - left) / 34];
                }
                else if (y >= 500 && y < 550)
                {
                    if (x < 100) view.Query = "";
                    else if (x >= 260) view.Query = view.Query.Substring(0, Math.Max(0, view.Query.Length - 1));
                    else if (view.Query.Length < 24) view.Query += " ";
                }
                else if (y >= 573 && y < 631)
                {
                    view.Mode = AgendaMode.List;
                    view.Panel = AgendaPanel.Calendar;
                }
                view.Offset = 0;
            }
            else if (y < 89)
            {
                if (x < 54) view.Panel = AgendaPanel.Menu;
                else if (x < 213) OpenMonth();
                else if (x < 270) { previousQuery = view.Query; view.Panel = AgendaPanel.Search; }
                else { view.Date = view.Today; view.ManualScroll = false; view.Hour = FocusHour(lastTime); view.Query = ""; view.Offset = 0; }
            }
            else if (y < 130)
            {
                if (x < 55 || x >= 305) { view.Query = ""; Move(x < 55 ? -1 : 1); }
                else if (view.Query != "" || view.Category != null) { view.Query = ""; view.Category = null; view.Offset = 0; }
                else view.Panel = AgendaPanel.Menu;
            }
            else if (view.Mode == AgendaMode.List)
            {
                if (y < 646) Select(view.Rows.ElementAtOrDefault(view.Offset + (y - 130) / 86));
            }
            else if (y < 169 && x >= 43 && x < 351)
            {
                OpenDay(view.First.AddDays(Math.Min(view.Days - 1, (x - 43) / (308 / view.Days))));
            }
            else Select(view.Blocks().FirstOrDefault(b => x >= b.x && x < b.x + b.w && y >= b.y && y < b.y + b.h).item);
            return true;
        }

        public bool TryGoBack()
        {
            if (view == null || view.Panel == AgendaPanel.Calendar) return false;
            view = view.Copy();
            if (view.Panel == AgendaPanel.Search) view.Query = previousQuery;
            view.Selected = null;
            view.Panel = AgendaPanel.Calendar;
            Requested = AgendaTarget.None;
            return true;
        }
        public void Back() => TryGoBack();
        public void Close()
        {
            view = null;
            doctor = previousQuery = null;
            lastRead = 0;
            Requested = AgendaTarget.None;
            Dialogs.Clear();
        }
        public void Dispose() => Close();
    }
}
