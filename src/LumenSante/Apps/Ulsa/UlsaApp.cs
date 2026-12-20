using System;
using System.Linq;
using LumenSante.Academics;

namespace LumenSante.Apps.Ulsa
{
    internal enum Portal { Home, Catalog, Course, Profile, Notices, Campus, Hours, Menu, History, Events }
    internal enum UlsaTab { Summary, Schedule, Passives, Enrollment }
    internal enum EnrollmentAction { None, Enroll, Pause, Resume, Withdraw, Restart }

    internal sealed class UlsaView : IPhoneAppView
    {
        internal const int Top = 217, Pitch = 55, Button = 506;
        internal const int HeaderHeight = 105;
        internal const int Tabs = 181, TabHeight = 48, FirstAction = 373, SecondAction = 442;
        internal const int CardTop = 249, Pager = 581, NavTop = 605, NavBottom = 675;
        internal int NavIndex
        {
            get
            {
                switch (Screen)
                {
                    case Portal.Course: return Tab == UlsaTab.Schedule && !OnHold ? 2 : 1;
                    case Portal.Catalog: return 1;
                    case Portal.Hours: return 2;
                    case Portal.Events: return 3;
                    case Portal.Profile:
                    case Portal.History: return 4;
                    default: return 0;
                }
            }
        }
        internal static float Transition(long milliseconds)
        {
            float t = Math.Max(0f, Math.Min(1f, milliseconds / 230f));
            return t * t * (3f - 2f * t);
        }

        internal bool EntryOpen => Dates.Length > 0 && Dates[0].Date == Now.Date &&
            Shift.Schedule.Any(s => s.Start == Dates[0].Hour && s.Open(Now));

        internal bool MatchesCalendar(UlsaView other) => other != null &&
            Screen == other.Screen && Tab == other.Tab &&
            Active == other.Active && Course == other.Course && Error == other.Error &&
            Page == other.Page && EntryOpen == other.EntryOpen && NextEvent == other.NextEvent &&
            EventOffer?.OccurrenceId == other.EventOffer?.OccurrenceId && EventOffer?.State == other.EventOffer?.State &&
            Counts.SequenceEqual(other.Counts) && Grades.SequenceEqual(other.Grades) && Assessments.SequenceEqual(other.Assessments) && Paused.SequenceEqual(other.Paused) && FailedCourses.SequenceEqual(other.FailedCourses) &&
            Dates.SequenceEqual(other.Dates);

        internal const int PassivePageSize = 4;
        internal const int SchedulePageSize = 2;
        internal string Active { get; }
        internal string Selected { get; }
        internal int[] Counts { get; }
        internal string[] Grades { get; }
        internal string[] Assessments { get; }
        internal bool[] Paused { get; }
        internal bool[] FailedCourses { get; }
        internal string Error { get; }
        internal Course Course { get; }
        internal int Progress { get; }
        internal bool OnHold { get; }
        internal DateTime Now { get; }
        internal DateTime[] Dates { get; }
        internal DateTime NextEvent { get; }
        internal UlsaTab Tab { get; }
        internal EnrollmentAction Pending { get; }
        internal EarnedPassive[] Passives { get; }
        internal int Page { get; }
        internal Portal Screen { get; }
        internal string Doctor { get; }
        internal int Notice { get; }
        internal int[] Enrollments { get; }
        internal bool Failed { get; }
        internal UlsaEventOffer EventOffer { get; }

        internal UlsaView(IAcademicService service, string selected, string error, string courseId,
            UlsaTab tab = UlsaTab.Summary, EnrollmentAction pending = EnrollmentAction.None, int page = 0,
            Portal screen = Portal.Course, string doctor = null, int notice = 0, IPhoneUlsaEvents events = null)
        {
            Screen = screen;
            Doctor = doctor;
            Notice = notice;
            Active = service?.Active;
            Selected = selected;
            Counts = Course.Catalog.Select(course => service?.Count(course.Id) ?? 0).ToArray();
            Grades = Course.Catalog.Select(course => service?.Grade(course.Id) ?? "B").ToArray();
            Assessments = Course.Catalog.Select(course => service?.NextAssessment(course.Id)).ToArray();
            Paused = Course.Catalog.Select(course => service?.Paused(course.Id) == true).ToArray();
            FailedCourses = Course.Catalog.Select(course => service?.NeedsRestart(course.Id) == true).ToArray();
            Error = error;
            Enrollments = Enumerable.Range(0, Counts.Length)
                .Where(i => Course.Catalog[i].Id == Active || Paused[i] || Counts[i] > 0)
                .OrderByDescending(i => Course.Catalog[i].Id == Active).ThenByDescending(i => Paused[i]).ToArray();
            if (screen == Portal.Home) courseId = Active;
            Course = Course.Find(courseId);
            Now = service?.Now ?? default;
            NextEvent = service?.NextEvent(Now) ?? default;
            OnHold = Course != null && service.Paused(courseId);
            Failed = Course != null && service.NeedsRestart(courseId);
            EventOffer = Active != null && !service.Paused(Active) ? events?.Offer(Now) : null;
            Progress = Course == null ? 0 : service.Count(courseId);
            Dates = Course != null && !OnHold ? service.Remaining(Now) : Array.Empty<DateTime>();
            Tab = tab;
            Pending = pending;
            Page = page;
            Passives = service?.Passives?.ToArray() ?? Array.Empty<EarnedPassive>();
        }
    }

    // Session-local slots keep the calendar pages resident without retaining every game date.
    internal sealed class UlsaCalendarCache<T> where T : class
    {
        private readonly System.Collections.Generic.Dictionary<int, (UlsaView View, T Image)> slots =
            new System.Collections.Generic.Dictionary<int, (UlsaView, T)>();

        internal T Get(UlsaView view, Func<UlsaView, T> create)
        {
            if (view.Screen != Portal.Home && view.Tab != UlsaTab.Schedule) return create(view);
            int slot = view.Screen == Portal.Home ? -1 : view.Page;
            if (slots.TryGetValue(slot, out var cached) && view.MatchesCalendar(cached.View)) return cached.Image;
            var image = create(view);
            if (image != null) slots[slot] = (view, image);
            return image;
        }

        internal void Clear() => slots.Clear();
    }

    internal sealed class UlsaApp : IPhoneApp, IPhoneAppNavigation, IPhoneAppDestination
    {
        public string Id => "ulsa";
        public string Name => "ULSA";
        public IPhoneAppView View { get; private set; }
        private IAcademicService service;
        private IPhoneUlsaEvents events;
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
        private string owner;
        private string selected;
        private string course;
        private UlsaTab tab;
        private EnrollmentAction pending;
        private int page;
        private long minute;
        private Portal screen, parent;
        private string doctor;
        private int notice;

        public void Open(PhoneAppContext context)
        {
            Close();
            doctor = context.DoctorName;
            owner = context.DoctorId;
            events = context.UlsaEvents;
            if (owner.Length > 0 && context.Academics?.DoctorId == owner) service = context.Academics;
            Show(Portal.Home);
            if (service == null) Dialogs.Show("Secretaria indisponível", "Não foi possível consultar sua matrícula. Tente novamente mais tarde.");
        }

        private void Show(Portal destination, Portal from = Portal.Home)
        {
            screen = destination;
            parent = from;
            course = selected = null;
            page = 0;
            pending = EnrollmentAction.None;
            tab = destination == Portal.History ? UlsaTab.Passives : UlsaTab.Summary;
            Refresh();
        }

        private void Navigate(string id, UlsaTab target = UlsaTab.Summary)
        {
            if (id == null) { Show(Portal.Home); return; }
            if (screen != Portal.Course) parent = screen == Portal.Profile ? Portal.Profile :
                screen == Portal.Catalog && service.Paused(id) ? Portal.Catalog : Portal.Home;
            screen = Portal.Course;
            course = id;
            tab = target;
            selected = null;
            page = 0;
            pending = EnrollmentAction.None;
            Refresh();
        }

        private void Refresh(string error = null)
        {
            var view = new UlsaView(service, selected, service == null ? "Secretaria indisponível" : error,
                course, tab, pending, page, screen, doctor, notice, events);
            minute = view.Now.Ticks / TimeSpan.TicksPerMinute;
            View = view;
        }

        public void Update(PhoneAppContext context)
        {
            if (owner != context.DoctorId || service != context.Academics || events != context.UlsaEvents ||
                (service != null && service.DoctorId != owner)) { Close(); return; }
            if (service == null || !(screen == Portal.Home || screen == Portal.Events ||
                (screen == Portal.Course && (tab == UlsaTab.Schedule || tab == UlsaTab.Summary)))) return;
            var now = service.Now;
            if (minute == now.Ticks / TimeSpan.TicksPerMinute) return;
            minute = now.Ticks / TimeSpan.TicksPerMinute;
            var view = (UlsaView)View;
            var currentOffer = events?.Offer(now);
            bool eventChanged = view.EventOffer?.OccurrenceId != currentOffer?.OccurrenceId ||
                view.EventOffer?.State != currentOffer?.State;
            if (view.Now.Date != now.Date || eventChanged || Shift.Schedule.Any(s =>
                s.Open(view.Now) != s.Open(now) || (view.Now < s.Deadline(view.Now)) != (now < s.Deadline(now))))
                Refresh();
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            if (service == null || service.DoctorId != owner) return false;
            var view = (UlsaView)View;
            float x = input.X, y = input.Y;
            if (x < 0 || x >= 360) return false;
            if (y >= UlsaView.NavTop && y < UlsaView.NavBottom)
            {
                if (input.ScrollDirection != 0) return false;
                switch ((int)(x / 72))
                {
                    case 0: Show(Portal.Home); break;
                    case 1: OpenCourse(); break;
                    case 2: OpenCourse(UlsaTab.Schedule); break;
                    case 3: Show(Portal.Events); break;
                    case 4: Show(Portal.Profile); break;
                }
                return true;
            }
            if ((tab == UlsaTab.Passives || tab == UlsaTab.Schedule) &&
                (input.ScrollDirection != 0 || (y >= UlsaView.Pager - 20 && y <= UlsaView.Pager + 20 && (x < 126 || x > 234))))
            {
                int next = page + (input.ScrollDirection != 0 ? input.ScrollDirection : x < 180 ? -1 : 1);
                bool schedule = tab == UlsaTab.Schedule;
                int size = schedule ? UlsaView.SchedulePageSize : UlsaView.PassivePageSize;
                int count = schedule ? view.Course.Duration - view.Progress : view.Passives.Length;
                if (next < 0 || next * size >= count) return false;
                page = next;
                Refresh();
                return true;
            }
            if (input.ScrollDirection != 0) return false;
            if (y < UlsaView.HeaderHeight)
            {
                if (screen != Portal.Home || x >= 60 || y < 35) return false;
                Show(Portal.Menu);
                return true;
            }
            if (screen == Portal.Catalog) return CatalogInput(x, y);
            if (screen != Portal.Course) return PortalInput(view, x, y);
            if (course == null) return false;
            if (y >= UlsaView.Tabs && y < UlsaView.Tabs + UlsaView.TabHeight)
            {
                int selectedTab = (int)(x / 120);
                Navigate(course, selectedTab == 0 ? UlsaTab.Summary : selectedTab == 1 ? UlsaTab.Schedule : UlsaTab.Enrollment);
                return true;
            }
            if (x < 18 || x > 342) return false;
            if (tab == UlsaTab.Summary && y >= UlsaView.CardTop && y < UlsaView.CardTop + 151)
            {
                Navigate(course, view.OnHold ? UlsaTab.Enrollment : UlsaTab.Schedule);
                return true;
            }
            if (tab != UlsaTab.Enrollment) return false;
            if (y >= UlsaView.FirstAction && y <= UlsaView.FirstAction + 53)
            {
                if (view.Failed)
                {
                    if (service.Active != null && service.Active != course) return false;
                    pending = EnrollmentAction.Restart;
                }
                else
                {
                    if (view.OnHold && service.Active != null) return false;
                    pending = view.OnHold ? EnrollmentAction.Resume : EnrollmentAction.Pause;
                }
            }
            else if (y >= UlsaView.SecondAction && y <= UlsaView.SecondAction + 53)
            {
                if (view.Failed) return false;
                pending = EnrollmentAction.Withdraw;
            }
            else return false;
            AskEnrollment(pending, course);
            return true;
        }

        private void OpenCourse(UlsaTab target = UlsaTab.Summary)
        {
            if (service.Active != null) Navigate(service.Active, target);
            else Show(target == UlsaTab.Schedule ? Portal.Hours : Portal.Catalog);
        }

        public bool TryGoBack()
        {
            if (Dialogs.Dismiss()) return true;
            if (screen == Portal.Home || service == null) return false;
            if (selected != null || pending != EnrollmentAction.None)
            {
                selected = null;
                pending = EnrollmentAction.None;
                Refresh();
            }
            else if (screen == Portal.Course && tab != UlsaTab.Summary) Navigate(course);
            else Show(parent);
            return true;
        }

        public bool TryOpenDestination(string destination)
        {
            if (destination == "courses" && service != null) { Show(Portal.Catalog); return true; }
            if (destination == "course" && service != null) { OpenCourse(); return true; }
            if (destination == "history" && service != null) { Show(Portal.History); return true; }
            if (string.Equals(destination, "home", StringComparison.OrdinalIgnoreCase)) { Show(Portal.Home); return true; }
            if (string.Equals(destination, "schedule", StringComparison.OrdinalIgnoreCase)) { OpenCourse(UlsaTab.Schedule); return true; }
            if (string.Equals(destination, "events", StringComparison.OrdinalIgnoreCase)) { Show(Portal.Events); return true; }
            if (string.Equals(destination, "notices", StringComparison.OrdinalIgnoreCase)) { Show(Portal.Notices); return true; }
            return false;
        }

        private bool PortalInput(UlsaView view, float x, float y)
        {
            if (screen == Portal.History) return false;
            if (x < 12 || x > 348) return false;
            switch (screen)
            {
                case Portal.Home:
                    if (y >= 237 && y < 318)
                    {
                        int column = (int)((x - 12) / 85);
                        if ((x - 12) % 85 > 81) return false;
                        if (column == 0) OpenCourse();
                        else if (column == 1) OpenCourse(UlsaTab.Schedule);
                        else if (column == 2 && service.Active != null) OpenCourse(UlsaTab.Enrollment);
                        else Show(column == 2 ? Portal.Profile : Portal.Campus);
                    }
                    else if (y >= 330 && y < 427)
                    {
                        if (service.Active == null && view.Enrollments.Length == Course.Catalog.Count && !view.Paused.Any(p => p))
                            Show(Portal.Profile);
                        else OpenCourse(service.Active == null ? UlsaTab.Summary : UlsaTab.Schedule);
                    }
                    else if (y >= 476 && y < 590)
                    {
                        notice = (int)((y - 476) / 38);
                        Show(Portal.Notices);
                    }
                    else return false;
                    return true;
                case Portal.Menu:
                    if (y < 170) return false;
                    int item = (int)((y - 170) / 65);
                    if (service.Active == null && item > 0) item++;
                    if (item >= 5) return false;
                    switch (item)
                    {
                        case 0: OpenCourse(); break;
                        case 1: OpenCourse(UlsaTab.Schedule); break;
                        case 2: Show(Portal.Profile); break;
                        case 3: Show(Portal.Hours); break;
                        case 4: Show(Portal.Campus); break;
                    }
                    return true;
                case Portal.Profile:
                    if (y >= 536 && y <= 584 && view.Passives.Length > 0)
                    {
                        Show(Portal.History, Portal.Profile);
                        return true;
                    }
                    if (y < 218 || y >= 218 + 60 * view.Enrollments.Length) return false;
                    int index = view.Enrollments[(int)((y - 218) / 60)];
                    string id = Course.Catalog[index].Id;
                    if (id != service.Active && !service.Paused(id) && !service.NeedsRestart(id)) return false;
                    Navigate(id);
                    return true;
                case Portal.Notices:
                    if (y < 505 || y >= 570) return false;
                    notice = (notice + (x < 180 ? 2 : 1)) % 3;
                    Refresh();
                    return true;
                case Portal.Hours:
                case Portal.Campus:
                    if (y < 510 || y >= 575) return false;
                    if (screen == Portal.Campus) Show(Portal.Hours);
                    else OpenCourse();
                    return true;
                default: return false;
            }
        }

        private bool CatalogInput(float x, float y)
        {
            if (x < 18 || x > 342) return false;
            float offset = y - UlsaView.Top;
            if (offset >= 0 && offset < Course.Catalog.Count * UlsaView.Pitch && offset % UlsaView.Pitch < 49)
            {
                var item = Course.Catalog[(int)(offset / UlsaView.Pitch)];
                if (service.Active == item.Id || service.Paused(item.Id)) { Navigate(item.Id); return true; }
                if (service.Active != null || service.Count(item.Id) >= item.Duration) return false;
                if (service.NeedsRestart(item.Id)) { Navigate(item.Id); return true; }
                selected = item.Id;
                Refresh();
                return true;
            }
            if (selected == null || y < UlsaView.Button || y > UlsaView.Button + 46) return false;
            AskEnrollment(EnrollmentAction.Enroll, selected);
            return true;
        }

        private void AskEnrollment(EnrollmentAction action, string id)
        {
            pending = action;
            string name = Course.Find(id).Title;
            string title, body, button;
            switch (action)
            {
                case EnrollmentAction.Pause:
                    title = "Trancar matrícula?"; button = "Trancar";
                    body = $"As aulas e os avisos de {name} serão suspensos. Suas presenças e habilidades serão mantidas.";
                    break;
                case EnrollmentAction.Resume:
                    title = "Retomar matrícula?"; button = "Retomar";
                    body = $"A agenda de {name} será recalculada com as presenças registradas. Os avisos de falta serão reativados.";
                    break;
                case EnrollmentAction.Restart:
                    title = "Reiniciar curso?"; button = "Reiniciar";
                    body = $"Você voltará à primeira aula de {name} com nota e rating B. Suas habilidades serão mantidas.";
                    break;
                case EnrollmentAction.Withdraw:
                    title = "Desistir do curso?"; button = "Desistir";
                    body = $"Você perderá todo o progresso em {name}. As habilidades serão mantidas. Esta ação é definitiva.";
                    break;
                default:
                    title = "Confirmar matrícula"; button = "Matricular";
                    body = $"Deseja iniciar o curso de {name}? As aulas aparecerão na sua agenda.";
                    break;
            }
            Refresh();
            Dialogs.Show(title, body, button, () => ApplyEnrollment(action, id),
                () => { pending = EnrollmentAction.None; Refresh(); },
                action == EnrollmentAction.Withdraw || action == EnrollmentAction.Restart);
        }

        private void ApplyEnrollment(EnrollmentAction action, string id)
        {
            pending = EnrollmentAction.None;
            if (service?.DoctorId != owner) return;
            bool saved = action == EnrollmentAction.Pause ? service.Pause(id) :
                action == EnrollmentAction.Resume ? service.Resume(id) :
                action == EnrollmentAction.Restart ? service.Restart(id) :
                action == EnrollmentAction.Withdraw ? service.Withdraw(id) : service.Enroll(id);
            if (!saved)
            {
                Refresh();
                Dialogs.Show("Falha na matrícula", "Não foi possível salvar a matrícula. Tente novamente.");
                return;
            }
            string title = action == EnrollmentAction.Pause ? "Matrícula trancada" :
                action == EnrollmentAction.Resume ? "Matrícula reativada" :
                action == EnrollmentAction.Restart ? "Curso reiniciado" :
                action == EnrollmentAction.Withdraw ? "Matrícula cancelada" : "Matrícula confirmada";
            Navigate(service.Active);
            Dialogs.Show(title, Course.Find(id).Title);
        }

        public void Back() { service = null; events = null; Dialogs.Clear(); }
        public void Close()
        {
            service = null;
            events = null;
            Dialogs.Clear();
            doctor = owner = selected = course = null;
            notice = 0;
            View = null;
        }
        public void Dispose() => Close();
    }
}
