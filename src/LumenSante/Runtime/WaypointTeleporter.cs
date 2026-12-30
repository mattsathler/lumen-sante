using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace LumenSante.Runtime
{
    internal sealed class WaypointTeleporter
    {
        private const int TimeoutMs = 15000;
        private static readonly float[] Heights = { 50f, 175f, 325f, 475f, 625f, 775f };
        private readonly Action<string> log;
        private Entity subject;
        private int actor, started, band;
        private Vector3 target, origin, arrival;
        private bool scene, focus, frozen, moved;

        internal bool Busy => subject != null;
        internal WaypointTeleporter(Action<string> log) => this.log = log;

        internal static int ActiveWaypoint()
        {
            if (!Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE)) return 0;
            int sprite = Function.Call<int>(Hash.GET_WAYPOINT_BLIP_ENUM_ID);
            int handle = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, sprite);
            if (handle == 0 && sprite != 8) handle = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, 8);
            return handle != 0 && Function.Call<bool>(Hash.DOES_BLIP_EXIST, handle) ? handle : 0;
        }

        internal string Teleport()
        {
            if (Busy) return "Loading waypoint...";
            try
            {
                var player = Game.Player.Character;
                if (player == null || !player.Exists() || player.IsDead)
                    return Report("Character unavailable.");
                int waypoint = ActiveWaypoint();
                if (waypoint == 0) return Report("Set a map waypoint first.");
                target = Function.Call<Vector3>(Hash.GET_BLIP_INFO_ID_COORD, waypoint);
                if (!Valid(target)) return Report("Invalid waypoint.");
                Entity entity = player;
                if (player.IsInVehicle()) entity = player.CurrentVehicle;
                if (entity == null || !entity.Exists() || entity.IsPositionFrozen)
                    return Report("Cannot move right now.");
                if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) ||
                    Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_ACTIVE)) return Report("Scene loading. Try again.");

                actor = player.Handle;
                origin = entity.Position;
                started = Game.GameTime;
                band = -1;
                subject = entity;
                subject.IsPositionFrozen = true;
                frozen = true;
                return Report("Loading waypoint...");
            }
            catch (Exception error) { return Failed(error); }
        }

        // Keep the entity at its origin while the remote collision data streams.
        internal string Update()
        {
            if (!Busy) return null;
            try
            {
                var player = Game.Player.Character;
                if (player == null || !player.Exists() || player.IsDead || player.Handle != actor ||
                    !subject.Exists() || (subject is Vehicle ? player.CurrentVehicle?.Handle != subject.Handle : player.IsInVehicle()) ||
                    Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
                    return Finish("Teleport cancelled.");

                int elapsed = unchecked(Game.GameTime - started);
                if (elapsed >= TimeoutMs)
                    return Finish(moved ? "Landing failed." : "No ground at waypoint.");

                if (moved)
                {
                    Request(arrival);
                    if (subject.Position.DistanceTo(arrival) > 2f ||
                        !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY,subject.Handle)) return null;
                    if (subject is Vehicle) Function.Call<bool>(Hash.SET_VEHICLE_ON_GROUND_PROPERLY,subject.Handle,5f);
                    moved = false;
                    return Finish("Teleported to waypoint.");
                }

                if (TryFindGround(target.X, target.Y, out float z))
                {
                    arrival = new Vector3(target.X, target.Y, z + 1f);
                    Request(arrival);
                    moved = true;
                    Move(arrival);
                    return null;
                }

                // A waypoint may have Z=0 even on a mountain. Probe successive elevation bands.
                int next = System.Math.Min(elapsed / 2200, Heights.Length - 1);
                var probe = new Vector3(target.X, target.Y, Heights[next]);
                if (band != next)
                {
                    StopScene();
                    if (Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_ACTIVE)) return Finish("Scene busy. Try again.");
                    band = next;
                    Function.Call(Hash.SET_FOCUS_POS_AND_VEL,probe.X,probe.Y,probe.Z,0f,0f,0f);
                    focus = true;
                    scene = Function.Call<bool>(Hash.NEW_LOAD_SCENE_START_SPHERE,probe.X,probe.Y,probe.Z,100f,0);
                }
                Request(probe);
                return null;
            }
            catch (Exception error) { return Failed(error); }
        }

        private static void Request(Vector3 p)
        {
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD,p.X,p.Y,p.Z);
            Function.Call(Hash.REQUEST_ADDITIONAL_COLLISION_AT_COORD,p.X,p.Y,p.Z);
        }

        private void Move(Vector3 p)
        {
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,subject.Handle,p.X,p.Y,p.Z,false,false,false);
        }

        private void StopScene()
        {
            if (scene) Function.Call(Hash.NEW_LOAD_SCENE_STOP);
            scene = false;
        }

        private string Report(string message)
        {
            log?.Invoke($"Waypoint: {message} target={target}, band={band}, moved={moved}");
            return message;
        }

        private string Failed(Exception error)
        {
            log?.Invoke("Waypoint teleport failed: " + error);
            return Finish("Teleport failed.");
        }

        internal void Cancel()
        {
            if (Busy) Finish("Teleport cancelled.");
        }

        private string Finish(string message)
        {
            void Release(Action action)
            {
                try { action(); }
                catch (Exception e) { log?.Invoke("Waypoint cleanup failed: " + e.Message); }
            }
            Report(message);
            if (moved) Release(() => {
                if (subject.Exists() && Game.Player.Character?.Handle == actor && !Game.Player.Character.IsDead)
                {
                    Request(origin);
                    Move(origin);
                }
            });
            Release(StopScene);
            if (focus) Release(() => Function.Call(Hash.CLEAR_FOCUS));
            if (frozen) Release(() => { if (subject.Exists()) subject.IsPositionFrozen = false; });
            subject = null;
            scene = focus = frozen = moved = false;
            return message;
        }

        private static bool TryFindGround(float x, float y, out float groundZ)
        {
            using (var output = new OutputArgument())
            {
                if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x,y,1000f,output,false,false))
                {
                    groundZ = output.GetResult<float>();
                    return groundZ >= -200f && groundZ <= 1000f;
                }
            }
            groundZ = 0;
            return false;
        }

        private static bool Valid(Vector3 point) =>
            !float.IsNaN(point.X) && !float.IsInfinity(point.X) &&
            !float.IsNaN(point.Y) && !float.IsInfinity(point.Y) &&
            !float.IsNaN(point.Z) && !float.IsInfinity(point.Z);
    }
}
