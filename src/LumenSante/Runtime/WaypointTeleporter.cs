using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace LumenSante.Runtime
{
    internal sealed class WaypointTeleporter
    {
        private const int WaypointBlipSprite = 8;
        private static readonly float[] GroundProbeHeights = { 1000f, 750f, 500f, 300f, 150f, 75f, 40f, 20f };
        private readonly Action<string> log;

        internal WaypointTeleporter(Action<string> log) => this.log = log;

        internal string Teleport()
        {
            try
            {
                Ped player = Game.Player.Character;
                if (player == null || !player.Exists() || player.IsDead)
                    return "Personagem indisponível para teleporte.";

                int waypoint = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, WaypointBlipSprite);
                if (waypoint == 0 || !Function.Call<bool>(Hash.DOES_BLIP_EXIST, waypoint))
                    return "Marque um waypoint no mapa antes de teleportar.";

                Vector3 target = Function.Call<Vector3>(Hash.GET_BLIP_INFO_ID_COORD, waypoint);
                if (!Valid(target) || !TryFindGround(target.X, target.Y, out float groundZ))
                    return "Não foi possível encontrar um piso no waypoint.";

                Entity destination = player;
                if (player.IsInVehicle())
                {
                    Vehicle vehicle = player.CurrentVehicle;
                    if (vehicle != null && vehicle.Exists()) destination = vehicle;
                }

                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, target.X, target.Y, groundZ);
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, destination.Handle,
                    target.X, target.Y, groundZ + 1f, false, false, false);
                if (destination is Vehicle)
                    Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, destination.Handle);
                log?.Invoke("Teleported player to map waypoint at " + target.X.ToString("0.0") + ", " +
                    target.Y.ToString("0.0") + ", " + groundZ.ToString("0.0") + ".");
                return "Teleportado até o waypoint.";
            }
            catch (Exception error)
            {
                log?.Invoke("Waypoint teleport failed: " + error);
                return "Falha ao teleportar até o waypoint.";
            }
        }

        private static bool TryFindGround(float x, float y, out float groundZ)
        {
            foreach (float probeZ in GroundProbeHeights)
            {
                using (var output = new OutputArgument())
                {
                    bool found = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD,
                        x, y, probeZ, output, false, false);
                    if (!found) continue;
                    float result = output.GetResult<float>();
                    if (float.IsNaN(result) || float.IsInfinity(result) || result < -200f || result > 2000f) continue;
                    groundZ = result;
                    return true;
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
