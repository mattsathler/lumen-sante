using System;
using GTA;
using GTA.Chrono;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using LumenSante.Academics;
using LumenSante.Apps;

namespace LumenSante.Runtime
{
    internal sealed class UniversityRuntime : IDisposable, IPhoneUlsaEvents
    {
        private static readonly Vector3 Entrance = new Vector3(-1635f, 181f, 61f);
        private const float EntranceHeading = 105f;
        private readonly StoryBlipVisibility blips;
        private readonly Action<string> log;
        private readonly PhoneNotificationService notifications;
        private readonly Func<string, string, int, string, bool> debitEvent;
        private readonly Func<string, string, int, string, bool> refundEvent;
        private Blip marker;
        private Blip eventMarker;
        private string mappedOccurrence;
        private University student;
        private DateTime lastCheck;
        private DateTime lastEventRecovery;
        private string lastCourse;
        private Shift lesson;
        private UlsaEventOffer activeEvent;
        private DateTime entered;
        private string course;
        private int started;
        private int camera;
        private bool rendering;
        private Ped frozen;
        private Vector3 origin;
        private enum Phase { LeavingDoor, Framing, Timelapse, LeavingHorizon, Returning }
        private Phase phase;
        private DateTime clockStart;
        private const int FadeMs = 300;
        private const int TimelapseMs = 6000;

        internal UniversityRuntime(StoryBlipVisibility blips, Action<string> log, PhoneNotificationService notifications,
            Func<string, string, int, string, bool> debitEvent, Func<string, string, int, string, bool> refundEvent)
        {
            this.blips = blips;
            this.log = log;
            this.notifications = notifications;
            this.debitEvent = debitEvent;
            this.refundEvent = refundEvent;
        }

        internal static DateTime Now()
        {
            var now = GameClock.Now;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);
        }

        internal bool Busy => lesson != null || activeEvent != null || rendering || frozen != null || camera != 0;

        public UlsaEventOffer Offer(DateTime now) => student?.EventOffer(now);

        internal void PrepareDoctorChange(string nextDoctorId)
        {
            if (student?.DoctorId == nextDoctorId) return;
            Cancel();
            RemoveEventMarker();
        }

        internal void Update(University current, bool available)
        {
            try
            {
                if (student != current)
                {
                    Cancel();
                    student = current;
                    lastCheck = default;
                    lastEventRecovery = default;
                }
                if (current == null || current.DoctorId == null)
                {
                    Cancel();
                    RemoveMarker();
                    RemoveEventMarker();
                    return;
                }
                var recoveryNow = Now();
                if (recoveryNow.Ticks / TimeSpan.TicksPerMinute != lastEventRecovery.Ticks / TimeSpan.TicksPerMinute)
                {
                    lastEventRecovery = recoveryNow;
                    current.AdvanceCalendar(recoveryNow);
                    current.RecoverEventTransactions(debitEvent, refundEvent, activeEvent?.OccurrenceId);
                }
                var now = Now();
                if (activeEvent == null)
                {
                    var mapOffer = current.EventOffer(now);
                    if (mapOffer == null || current.Active != mapOffer.CourseId ||
                        now < mapOffer.MapVisibleAt) RemoveEventMarker();
                    else if (!EnsureEventMarker(mapOffer)) RemoveEventMarker();
                }
                if (!available || Game.IsPaused || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
                {
                    Cancel();
                    return;
                }
                var player = Game.Player.Character;
                if (Busy)
                {
                    if ((lesson == null && activeEvent == null) || player.Handle != frozen?.Handle || player.IsDead ||
                        student.Active != course || now.Date != entered.Date || player.Position.DistanceTo(origin) > 2f ||
                        (camera != 0 && !Function.Call<bool>(Hash.DOES_CAM_EXIST, camera)) ||
                        Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendPauseAlternate) ||
                        Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendPause))
                        Cancel();
                    else Animate(now);
                    return;
                }

                if (marker == null || !marker.Exists())
                {
                    marker = World.CreateBlip(Entrance);
                    blips.Register(marker);
                    marker.Sprite = BlipSprite.Rucksack;
                    marker.Color = BlipColor.Blue;
                    marker.DisplayType = BlipDisplayType.BothMapSelectable;
                    marker.Name = "ULSA - University of San Andreas, Los Santos";
                    marker.IsShortRange = false;
                }

                if (now.Ticks / TimeSpan.TicksPerMinute != lastCheck.Ticks / TimeSpan.TicksPerMinute ||
                    lastCourse != current.Active)
                {
                    lastCheck = now;
                    lastCourse = current.Active;
                    if (current.Missed(now))
                        notifications?.Publish(new PhoneNotification("ulsa:" + current.DoctorId + ":" + current.Active + ":" +
                            now.ToString("yyyyMMdd") + ":missed", "ulsa", "ULSA", "Aula perdida",
                            "Você perdeu a aula de hoje. Frequência mantida.", now, PhoneNotificationCategory.Academic,
                            PhoneNotificationPriority.High, "notices"));
                }

                var offer = current.EventOffer(now);
                if (offer != null && player.IsOnFoot && player.Position.DistanceTo(new Vector3((float)offer.X, (float)offer.Y, (float)offer.Z)) <= 3.5f)
                {
                    if (!offer.IsAvailable(now))
                    {
                        Screen.ShowHelpTextThisFrame("Próximo evento: " + offer.StartsAt.ToString("dd/MM HH'h'", System.Globalization.CultureInfo.InvariantCulture) + ". Consulte os detalhes no app ULSA.");
                        return;
                    }
                    string payment = offer.Price == 0 ? "gratuito" : "$" + offer.Price;
                    Screen.ShowHelpTextThisFrame("Pressione ~INPUT_CONTEXT~ para participar de " + offer.Title + " · " + payment + ". Interrupção reembolsa.");
                    if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.Context) &&
                        !player.IsPositionFrozen && Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING))
                    {
                        if (!current.BeginEvent(offer, now, debitEvent, refundEvent))
                        {
                            Push("Inscrição não confirmada", offer.Price > 0 ?
                                "Confira o saldo do Maze Bank e tente novamente durante o evento." :
                                "Não foi possível registrar sua participação.", "events");
                            return;
                        }
                        BeginEvent(player, offer, now);
                    }
                    return;
                }

                if (player.Position.DistanceTo(Entrance) > 3f || !player.IsOnFoot) return;
                if (current.Attended(now))
                {
                    Screen.ShowHelpTextThisFrame("Você já assistiu à aula de hoje na ULSA.");
                    return;
                }
                foreach (var shift in Shift.Schedule)
                {
                    if (!current.CanEnter(shift, now, true)) continue;
                    Screen.ShowHelpTextThisFrame("Pressione ~INPUT_CONTEXT~ para iniciar " + current.SessionTitle(now) + " na ULSA.");
                    if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.Context) &&
                        !player.IsPositionFrozen && Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING))
                        Begin(player, shift, now);
                    return;
                }
                Screen.ShowHelpTextThisFrame(current.Active == null ? "Faça sua matrícula no app ULSA." :
                    "Fora do horário de entrada. Consulte o app ULSA.");
            }
            catch (Exception error)
            {
                Cancel();
                log("ULSA runtime failed: " + error.Message);
            }
        }

        private void Begin(Ped player, Shift shift, DateTime now)
        {
            lesson = shift;
            activeEvent = null;
            entered = now;
            course = student.Active;
            Enter(Phase.LeavingDoor);
            origin = player.Position;
            frozen = player;
            frozen.IsPositionFrozen = true;
            log($"ULSA horizon transition started at {now:yyyy-MM-dd HH:mm}, target {shift.End}h.");
        }

        private void BeginEvent(Ped player, UlsaEventOffer offer, DateTime now)
        {
            lesson = null;
            activeEvent = offer;
            entered = now;
            course = offer.CourseId;
            Enter(Phase.LeavingDoor);
            origin = player.Position;
            frozen = player;
            frozen.IsPositionFrozen = true;
            RemoveEventMarker();
            log($"ULSA event transition started: {offer.EventId}, {now:yyyy-MM-dd HH:mm}, {offer.DurationHours}h, price {offer.Price}.");
        }

        private void Enter(Phase next)
        {
            phase = next;
            started = Game.GameTime;
        }

        private void ShowHorizon()
        {
            camera = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", false);
            if (camera == 0 || !Function.Call<bool>(Hash.DOES_CAM_EXIST, camera))
                throw new InvalidOperationException("ULSA camera unavailable.");
            // Classes use the Richman view; events frame the actual venue from above.
            var focus = activeEvent == null ? Entrance :
                new Vector3((float)activeEvent.X, (float)activeEvent.Y, (float)activeEvent.Z);
            if (activeEvent == null)
            {
                Function.Call(Hash.SET_CAM_COORD, camera, focus.X, focus.Y, focus.Z + 49f);
                Function.Call(Hash.POINT_CAM_AT_COORD, camera, -220f, -805f, 166f);
            }
            else
            {
                Function.Call(Hash.SET_CAM_COORD, camera, focus.X - 35f, focus.Y - 52f, focus.Z + 58f);
                Function.Call(Hash.POINT_CAM_AT_COORD, camera, focus.X, focus.Y, focus.Z);
            }
            Function.Call(Hash.SET_CAM_FOV, camera, 43f);
            Function.Call(Hash.SET_CAM_ACTIVE, camera, true);
            rendering = true;
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
        }

        private static void Shade(float opacity)
        {
            // Frame only, so cancellation cannot leave a global fade behind.
            if (opacity > 0f)
                Function.Call(Hash.DRAW_RECT, .5f, .5f, 1f, 1f, 0, 0, 0, (int)(255 * opacity), false);
        }

        private void Animate(DateTime now)
        {
            // Frame-scoped input only. Leave streaming focus, visibility and ped tasks untouched.
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.ENABLE_CONTROL_ACTION, 0, (int)Control.FrontendPause, true);
            Function.Call(Hash.ENABLE_CONTROL_ACTION, 0, (int)Control.FrontendPauseAlternate, true);
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            int elapsed = unchecked(Game.GameTime - started);
            var target = activeEvent == null ? entered.Date.AddHours(lesson.End) : entered.AddHours(activeEvent.DurationHours);
            if (elapsed < 0 || elapsed > TimelapseMs + 1500 || now < entered || now >= target.AddMinutes(1))
            { Cancel(); return; }
            float fade = System.Math.Min(1f, elapsed / (float)FadeMs);
            switch (phase)
            {
                case Phase.LeavingDoor:
                    Shade(fade);
                    if (elapsed < FadeMs) return;
                    ShowHorizon();
                    Enter(Phase.Framing);
                    return;
                case Phase.Framing:
                    if (!Function.Call<bool>(Hash.IS_CAM_RENDERING, camera))
                    {
                        Shade(1f);
                        if (elapsed > 1000) Cancel();
                        return;
                    }
                    Shade(1f - fade);
                    if (elapsed < FadeMs) return;
                    if (now >= target) { Cancel(); return; }
                    clockStart = now;
                    Enter(Phase.Timelapse);
                    return;
                case Phase.Timelapse:
                    if (!Function.Call<bool>(Hash.IS_CAM_RENDERING, camera)) { Cancel(); return; }
                    double t = System.Math.Min(1d, elapsed / (double)TimelapseMs);
                    double progress = t * t * (3 - 2 * t);
                    var frame = clockStart.AddSeconds((int)((target - clockStart).TotalSeconds * progress));
                    if (frame > now)
                        Function.Call(Hash.SET_CLOCK_TIME, frame.Hour, frame.Minute, frame.Second);
                    // Confirm the actual clock on a subsequent tick.
                    if (elapsed >= TimelapseMs && now >= target) Enter(Phase.LeavingHorizon);
                    return;
                case Phase.LeavingHorizon:
                    Shade(fade);
                    if (elapsed < FadeMs) return;
                    StopCamera();
                    if (rendering || camera != 0) { Cancel(); return; }
                    Enter(Phase.Returning);
                    return;
                case Phase.Returning:
                    Shade(1f - fade);
                    if (elapsed < FadeMs) return;
                    break;
            }
            var completed = lesson;
            var completedEvent = activeEvent;
            string sessionTitle = completedEvent == null ? student.SessionTitle(entered) : completedEvent.Title;
            lesson = null;
            activeEvent = null;
            Release();
            if (Busy) return;
            if (completedEvent != null)
            {
                bool eventSaved = student.CompleteEvent(completedEvent.OccurrenceId, now);
                bool refunded = !eventSaved && student.InterruptEvent(completedEvent.OccurrenceId, refundEvent);
                RemoveEventMarker();
                log($"ULSA event transition finished, rating saved={eventSaved}, refund settled={refunded}.");
                Push(eventSaved ? "Evento concluído" : "Evento não registrado",
                    eventSaved ? completedEvent.Title + ". Seu rating aumentou." :
                    completedEvent.Price == 0 ? "Não foi possível registrar sua participação." :
                    refunded ? $"O Maze Bank devolveu ${completedEvent.Price:N0}." :
                    "O reembolso será processado automaticamente.", "events");
                return;
            }
            bool saved = student.Finish(course, completed, entered, now);
            log("ULSA transition finished, attendance saved=" + saved);
            string subject = Course.Find(course)?.Title ?? course;
            if (!saved) Push("Registro acadêmico", "Não foi possível salvar a atividade.", "course");
            else if (student.NeedsRestart(course))
                Push("Reprovação em " + subject, "Reinicie o curso após a " + sessionTitle + ".", "courses");
            else if (student.Active == null)
                Push("Curso concluído", subject + " · Nota final " + student.Grade(course) + ".", "history");
            else if (sessionTitle.StartsWith("prova", StringComparison.Ordinal))
                Push("Resultado da " + sessionTitle, subject + " · Nota " + student.Grade(course) + ".", "course");
            else Push("Presença registrada", subject + " · " + sessionTitle + ".", "schedule");
        }

        private void Push(string title, string message, string destination) =>
            notifications?.Push(student?.DoctorId, "ulsa", title, message, destination);

        internal void AdvanceTestClock(string doctorId)
        {
            if (Busy || doctorId == null || student?.DoctorId != doctorId || student.Active == null)
            {
                Notify("Para testar, matricule-se e aguarde o fim de qualquer aula em andamento.");
                return;
            }
            try
            {
                var target = student.NextTestReminder(Now());
                GameClock.Now = GameClockDateTime.FromSystemDateTime(target);
                if (Now().Ticks / TimeSpan.TicksPerMinute != target.Ticks / TimeSpan.TicksPerMinute)
                    throw new InvalidOperationException("Game clock did not reach the requested lesson.");
                log($"ULSA test clock advanced to {target:yyyy-MM-dd HH:mm}.");
                Notify($"Teste: {target:dd/MM HH:mm}. Use ~INPUT_CONTEXT~ na entrada da ULSA.");
            }
            catch (Exception error)
            {
                log("ULSA test clock failed: " + error.Message);
                Notify("Não foi possível ajustar o relógio.");
            }
        }

        internal bool ShiftTestDay(int days)
        {
            if ((days != -1 && days != 1) || Busy)
            {
                if (Busy) Notify("Feche a atividade ULSA antes de ajustar o relógio de teste.");
                return false;
            }
            DateTime before = Now();
            return ApplyTestClock(before, before.AddDays(days), "shift-day");
        }

        internal bool SetTestTime(int hour, int minute)
        {
            if (hour < 0 || hour > 23 || minute < 0 || minute > 59)
            {
                Notify("Escolha uma hora entre 00:00 e 23:59.");
                return false;
            }
            if (Busy)
            {
                Notify("Feche a atividade ULSA antes de ajustar o relógio de teste.");
                return false;
            }
            DateTime before = Now();
            var target = new DateTime(before.Year, before.Month, before.Day, hour, minute, before.Second);
            return ApplyTestClock(before, target, "set-time");
        }

        private bool ApplyTestClock(DateTime before, DateTime target, string operation)
        {
            try
            {
                GameClock.Now = GameClockDateTime.FromSystemDateTime(target);
                DateTime actual = Now();
                if (actual.Date != target.Date || actual.Hour != target.Hour || actual.Minute != target.Minute)
                    throw new InvalidOperationException("Game clock did not reach the requested date and time.");
                log("ULSA test clock " + operation + " from " + before.ToString("yyyy-MM-dd HH:mm:ss") + " to " +
                    actual.ToString("yyyy-MM-dd HH:mm:ss") + ".");
                return true;
            }
            catch (Exception error)
            {
                log("ULSA test clock adjustment failed: " + error);
                Notify("Não foi possível ajustar o relógio de teste.");
                return false;
            }
        }

        internal void ShowLocation()
        {
            var player = Game.Player.Character;
            if (player == null || !player.Exists()) return;
            var p = player.Position;
            string coordinates = FormattableString.Invariant($"X={p.X:F3} Y={p.Y:F3} Z={p.Z:F3} H={player.Heading:F2}");
            log("ULSA F7 " + coordinates);
            Notify(coordinates.Replace(" ", "~n~"));
        }

        internal void LogLocation()
        {
            var position = Game.Player.Character.Position;
            log($"ULSA {Now():yyyy-MM-dd HH:mm} entrance={Entrance}, heading={EntranceHeading}, player={position}, distance={position.DistanceTo(Entrance):F1}, busy={Busy}");
        }

        internal void Cancel()
        {
            if (!Busy) return;
            var interruptedEvent = activeEvent;
            lesson = null;
            activeEvent = null;
            Release();
            log($"ULSA interrupted during {phase} after {unchecked(Game.GameTime - started)} ms without credit.");
            if (interruptedEvent != null)
            {
                bool refunded = student?.InterruptEvent(interruptedEvent.OccurrenceId, refundEvent) == true;
                RemoveEventMarker();
                log("ULSA event interrupted, refund settled=" + refunded + ".");
                Push("Evento interrompido", interruptedEvent.Price == 0 ? "Participação cancelada." :
                    refunded ? $"O Maze Bank devolveu ${interruptedEvent.Price:N0}." :
                    "O reembolso será processado automaticamente.", "events");
            }
        }

        private void StopCamera()
        {
            if (rendering) Attempt(() =>
            {
                Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false);
                rendering = false;
            });
            if (camera != 0) Attempt(() =>
            {
                Function.Call(Hash.DESTROY_CAM, camera, false);
                camera = 0;
            });
        }

        private void Release()
        {
            StopCamera();
            if (frozen != null) Attempt(() =>
            {
                if (frozen.Exists()) frozen.IsPositionFrozen = false;
                frozen = null;
            });
        }

        private void Attempt(Action action)
        {
            try { action(); }
            catch (Exception error) { log("ULSA cleanup failed: " + error.Message); }
        }

        private void RemoveMarker()
        {
            if (marker == null) return;
            blips.Unregister(marker);
            if (marker.Exists()) marker.Delete();
            marker = null;
        }

        private bool EnsureEventMarker(UlsaEventOffer offer)
        {
            if (offer == null) return false;
            if (eventMarker != null && eventMarker.Exists() && mappedOccurrence == offer.OccurrenceId) return true;
            RemoveEventBlip();
            mappedOccurrence = offer.OccurrenceId;
            try
            {
                eventMarker = World.CreateBlip(new Vector3((float)offer.X, (float)offer.Y, (float)offer.Z));
                if (eventMarker == null || !eventMarker.Exists()) throw new InvalidOperationException("Event map marker could not be created.");
                blips.Register(eventMarker);
                eventMarker.Sprite = BlipSprite.HealthHeart;
                eventMarker.Color = BlipColor.Yellow;
                eventMarker.DisplayType = BlipDisplayType.BothMapSelectable;
                eventMarker.Name = "ULSA · " + offer.Title;
                eventMarker.IsShortRange = false;
                return true;
            }
            catch (Exception error)
            {
                log("ULSA event blip failed: " + error.Message);
                RemoveEventMarker();
                return false;
            }
        }

        private void RemoveEventMarker()
        {
            RemoveEventBlip();
            mappedOccurrence = null;
        }

        private void RemoveEventBlip()
        {
            if (eventMarker == null) return;
            var previous = eventMarker;
            eventMarker = null;
            try
            {
                blips.Unregister(previous);
                if (previous.Exists()) previous.Delete();
            }
            catch (Exception error) { log("ULSA event blip cleanup failed: " + error.Message); }
        }

        private static void Notify(string message) => Notification.PostTicker("ULSA: " + message, false, false);

        public void Dispose()
        {
            Cancel();
            Attempt(RemoveMarker);
            Attempt(RemoveEventMarker);
            student?.Invalidate();
        }
    }
}
