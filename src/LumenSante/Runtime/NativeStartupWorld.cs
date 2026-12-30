using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.Chrono;
using GTA.UI;
using LumenSante.Startup;

namespace LumenSante.Runtime
{
    internal sealed class NativeStartupWorld : IStartupWorld, IEditorReturnWorld
    {
        private bool ownsSwitch, ownsFade, ownsFocus;
        private int skyCamera, arrivalCamera;
        private bool returnRendering, returnDescending;
        private readonly System.Diagnostics.Stopwatch returnClock = new System.Diagnostics.Stopwatch();
        internal NativeStartupWorld(bool returnFromEditor = false) { ownsFade = returnFromEditor; }
        private readonly Dictionary<int, bool> frozen = new Dictionary<int, bool>();
        private Ped Player => Game.Player.Character;
        public int PlayerHandle => Player != null && Player.Exists() ? Player.Handle : 0;
        public bool PlayerAlive => PlayerHandle != 0 && !Player.IsDead;
        public bool Paused => Game.IsPaused || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE);
        public bool Interrupted => Function.Call<bool>(Hash.GET_IS_LOADING_SCREEN_ACTIVE) || Game.IsCutsceneActive || Game.IsMissionActive;
        public bool Switching => Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) ||
            (returnDescending && arrivalCamera != 0 &&
                (returnClock.ElapsedMilliseconds < 3000 || Function.Call<bool>(Hash.IS_CAM_INTERPOLATING, arrivalCamera)));
        public bool AtAltitude => Function.Call<bool>(Hash.IS_SWITCH_TO_MULTI_FIRSTPART_FINISHED) && Switching;
        public bool Dark => Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
        public bool Visible => Function.Call<bool>(Hash.IS_SCREEN_FADED_IN);
        public bool CollisionReady => PlayerAlive && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, PlayerHandle);
        public DateTime GameTime
        {
            get => UniversityRuntime.Now();
            set => GameClock.Now = GameClockDateTime.FromSystemDateTime(value);
        }
        public bool CanSaveClock => PlayerAlive && !Interrupted && !Switching;
        public bool Ready => ReadyExceptCollision && CollisionReady;
        public bool ReadyExceptCollision => PlayerAlive && !Interrupted && !Game.IsPaused && !Switching && Visible &&
            Player.IsOnFoot && !Function.Call<bool>(Hash.GET_IS_LOADING_SCREEN_ACTIVE) &&
            !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) &&
            Function.Call<bool>(Hash.IS_PLAYER_PLAYING, Game.Player.Handle) &&
            Function.Call<bool>(Hash.IS_PLAYER_CONTROL_ON, Game.Player.Handle);

        internal static bool TryClearWantedLevel()
        {
            var player = Game.Player;
            var ped = player.Character;
            if (ped == null || !ped.Exists() || Function.Call<bool>(Hash.GET_IS_LOADING_SCREEN_ACTIVE) ||
                !Function.Call<bool>(Hash.IS_PLAYER_PLAYING, player.Handle)) return false;

            Function.Call(Hash.CLEAR_PLAYER_WANTED_LEVEL, player.Handle);
            return true;
        }

        public CharacterLocation Capture()
        {
            var p = Player.Position;
            return new CharacterLocation { X = p.X, Y = p.Y, Z = p.Z, Heading = Player.Heading };
        }

        public void Ascend()
        {
            if (Switching) throw new InvalidOperationException("Another player switch is active.");
            Freeze();
            ownsSwitch = true;
            Function.Call(Hash.SWITCH_TO_MULTI_FIRSTPART, PlayerHandle, 0, 1);
        }

        public void FadeOut() { ownsFade = true; Function.Call(Hash.DO_SCREEN_FADE_OUT, 500); }
        public void FadeIn() { if (ownsFade) Function.Call(Hash.DO_SCREEN_FADE_IN, 700); }

        private void Freeze()
        {
            if (!frozen.ContainsKey(PlayerHandle)) frozen.Add(PlayerHandle, Player.IsPositionFrozen);
            Player.IsPositionFrozen = true;
        }

        public void Move(CharacterLocation position)
        {
            Freeze();
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, PlayerHandle, position.X, position.Y, position.Z, false, false, false);
            Function.Call(Hash.SET_ENTITY_HEADING, PlayerHandle, position.Heading);
            if (skyCamera != 0)
            {
                Function.Call(Hash.SET_CAM_COORD, skyCamera, position.X, position.Y, position.Z + 650f);
                Function.Call(Hash.POINT_CAM_AT_COORD, skyCamera, position.X, position.Y, position.Z);
            }
        }

        public void BeginReturnFromSky()
        {
            Freeze();
            ownsFade = true;
            skyCamera = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", true);
            if (skyCamera == 0) throw new InvalidOperationException("Sky return camera unavailable.");
            var position = Capture();
            Function.Call(Hash.SET_CAM_COORD, skyCamera, position.X, position.Y, position.Z + 650f);
            Function.Call(Hash.POINT_CAM_AT_COORD, skyCamera, position.X, position.Y, position.Z);
            Function.Call(Hash.SET_CAM_FOV, skyCamera, 50f);
            returnRendering = true;
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
        }

        public void FrameReturnFromSky()
        {
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);
        }

        public void RequestCollision(CharacterLocation position)
        {
            ownsFocus = true;
            Function.Call(Hash.SET_FOCUS_POS_AND_VEL, position.X, position.Y, position.Z, 0f, 0f, 0f);
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, position.X, position.Y, position.Z);
        }

        public void Descend()
        {
            if (skyCamera != 0)
            {
                arrivalCamera = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", false);
                if (arrivalCamera == 0) throw new InvalidOperationException("Arrival camera unavailable.");
                var position = Capture();
                double heading = position.Heading * Math.PI / 180;
                Function.Call(Hash.SET_CAM_COORD, arrivalCamera, position.X + (float)Math.Sin(heading) * 3.2f,
                    position.Y - (float)Math.Cos(heading) * 3.2f, position.Z + 1.5f);
                Function.Call(Hash.POINT_CAM_AT_COORD, arrivalCamera, position.X, position.Y, position.Z + 1f);
                Function.Call(Hash.SET_CAM_FOV, arrivalCamera, 50f);
                Function.Call(Hash.SET_CAM_ACTIVE_WITH_INTERP, arrivalCamera, skyCamera, 3000, 1, 1);
                returnClock.Restart();
                returnDescending = true;
                return;
            }
            ownsSwitch = true;
            if (Switching) Function.Call(Hash.SWITCH_TO_MULTI_SECONDPART, PlayerHandle);
            else Function.Call(Hash.START_PLAYER_SWITCH, PlayerHandle, PlayerHandle, 64, 1);
        }

        public void Cleanup(bool reveal)
        {
            var errors = new List<Exception>();
            if (returnRendering) Attempt(errors, () => { Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 350, true, false); returnRendering = false; });
            if (arrivalCamera != 0) Attempt(errors, () => { Function.Call(Hash.DESTROY_CAM, arrivalCamera, false); arrivalCamera = 0; });
            if (skyCamera != 0) Attempt(errors, () => { Function.Call(Hash.DESTROY_CAM, skyCamera, false); skyCamera = 0; });
            if (arrivalCamera == 0 && skyCamera == 0) { returnDescending = false; returnClock.Stop(); }
            // Release every resource even when one native fails. Keep failed leases for retry.
            if (ownsSwitch) Attempt(errors, () => { Function.Call(Hash.STOP_PLAYER_SWITCH); ownsSwitch = false; });
            if (ownsFocus) Attempt(errors, () => { Function.Call(Hash.CLEAR_FOCUS); ownsFocus = false; });
            foreach (var item in new Dictionary<int, bool>(frozen))
            {
                Attempt(errors, () =>
                {
                    if (Function.Call<bool>(Hash.DOES_ENTITY_EXIST, item.Key))
                        Function.Call(Hash.FREEZE_ENTITY_POSITION, item.Key, item.Value);
                    frozen.Remove(item.Key);
                });
            }
            if (reveal && ownsFade) Attempt(errors, () => { Function.Call(Hash.DO_SCREEN_FADE_IN, 0); ownsFade = false; });
            if (errors.Count > 0) throw new AggregateException("Startup resource cleanup failed.", errors);
        }

        public void ReleasePlayerMovement()
        {
            if (!PlayerAlive) throw new InvalidOperationException("Cannot release a missing player ped.");
            Function.Call(Hash.FREEZE_ENTITY_POSITION, PlayerHandle, false);
            Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
        }

        private static void Attempt(List<Exception> errors, Action release)
        {
            try { release(); }
            catch (Exception error) { errors.Add(error); }
        }

        public void Notify(string message) => Notification.PostTicker(message, false, false);
    }
}
