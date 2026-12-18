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
    internal sealed class UniversityRuntime : IDisposable
    {
        private static readonly Vector3 Entrance = new Vector3(-1635f, 181f, 61f);
        private const float EntranceHeading = 105f;
        private readonly StoryBlipVisibility blips;
        private readonly Action<string> log;
        private readonly PhoneNotificationService notifications;
        private Blip marker;
        private University student;
        private DateTime lastCheck;
        private string lastCourse;
        private Shift lesson;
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

        internal UniversityRuntime(StoryBlipVisibility blips, Action<string> log, PhoneNotificationService notifications)
        {
            this.blips = blips;
            this.log = log;
            this.notifications = notifications;
        }

        internal static DateTime Now()
        {
            var now = GameClock.Now;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);
        }

        internal bool Busy => lesson != null || rendering || frozen != null || camera != 0;

        internal void Update(University current, bool available)
        {
            try
            {
                if (student != current)
                {
                    Cancel();
                    student = current;
                    lastCheck = default;
                }
                if (current == null || current.DoctorId == null)
                {
                    Cancel();
                    RemoveMarker();
                    return;
                }
                if (!available || Game.IsPaused || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
                {
                    Cancel();
                    return;
                }
                var player = Game.Player.Character;
                var now = Now();
                if (Busy)
                {
                    if (lesson == null || player.Handle != frozen?.Handle || player.IsDead ||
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
            entered = now;
            course = student.Active;
            Enter(Phase.LeavingDoor);
            origin = player.Position;
            frozen = player;
            frozen.IsPositionFrozen = true;
            log($"ULSA horizon transition started at {now:yyyy-MM-dd HH:mm}, target {shift.End}h.");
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
            // Fixed view from above Richman towards downtown Los Santos.
            Function.Call(Hash.SET_CAM_COORD, camera, Entrance.X, Entrance.Y, Entrance.Z + 49f);
            Function.Call(Hash.POINT_CAM_AT_COORD, camera, -220f, -805f, 166f);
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
            var target = entered.Date.AddHours(lesson.End);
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
            string sessionTitle = student.SessionTitle(entered);
            lesson = null;
            Release();
            if (Busy) return;
            bool saved = student.Finish(course, completed, entered, now);
            log("ULSA transition finished, attendance saved=" + saved);
            Notify(!saved ? "Não foi possível salvar o registro acadêmico." : student.NeedsRestart(course) ?
                "Reprovação em " + sessionTitle + ". Reinicie o curso no app ULSA." : student.Active == null ?
                "Curso concluído! Nota final " + student.Grade(course) + "." :
                sessionTitle.StartsWith("prova", StringComparison.Ordinal) ? "Resultado da " + sessionTitle + ": nota " + student.Grade(course) + "." :
                sessionTitle == "aula de reforço" ? "Aula de reforço registrada." : "Presença registrada.");
        }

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
            lesson = null;
            Release();
            log($"ULSA interrupted during {phase} after {unchecked(Game.GameTime - started)} ms without credit.");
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

        private static void Notify(string message) => Notification.PostTicker("ULSA: " + message, false, false);

        public void Dispose()
        {
            Cancel();
            Attempt(RemoveMarker);
            student?.Invalidate();
        }
    }
}
