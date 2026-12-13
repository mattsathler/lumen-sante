using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using LumenSante;
using LumenSante.Characters;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    // All entity, model, collision, focus and blip operations run on the SHVDN script thread.
    internal sealed class NativeDoctorVehicleRuntime : IDoctorVehicleRuntime
    {
        private const string OwnershipDecorator = "lumen_sante_vehicle_token";
        // Pillbox Hill Medical Center south lot anchor; the road node around it remains game-validated.
        private static readonly Vector3 RecoveryAnchor = new Vector3(381.5923f, -547.0934f, 27.73928f);
        private const float RecoverySearchRadius = 32f;
        private readonly StoryBlipVisibility blips;
        private readonly Action<string> log;
        private readonly Dictionary<int, Vehicle> entityHandles = new Dictionary<int, Vehicle>();
        private readonly HashSet<string> tracedStages = new HashSet<string>();
        private Blip currentBlip;
        private int currentBlipToken;
        private bool decoratorReady;
        private bool decoratorFailed;
        private DateTime nextEntityScan;
        private bool recoveryFocus;
        private DateTime recoveryFocusStarted;
        private CharacterLocation playerPosition;

        internal NativeDoctorVehicleRuntime(StoryBlipVisibility blips, Action<string> log)
        {
            this.blips = blips; this.log = log;
            // Decorators must be registered before the game locks the global decorator table.
            // Register during script construction, before Plugin Start finishes its transition.
            EnsureDecorator();
        }

        internal bool DecoratorReady => EnsureDecorator();
        public bool OwnershipReady => EnsureDecorator();

        public void UpdateRecoveryStreaming()
        {
            if (!recoveryFocus) return;
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, RecoveryAnchor.X, RecoveryAnchor.Y, RecoveryAnchor.Z);
            if ((DateTime.UtcNow - recoveryFocusStarted).TotalSeconds > 20)
            {
                log("Recovery location streaming timed out; focus released.");
                CancelRecoveryStreaming();
            }
        }

        public void CancelRecoveryStreaming()
        {
            if (!recoveryFocus) return;
            Function.Call(Hash.CLEAR_FOCUS);
            recoveryFocus = false;
        }

        public int CurrentPlayerVehicleToken()
        {
            try
            {
                var ped = Game.Player.Character;
                if (ped == null || !ped.Exists() || !ped.IsInVehicle()) return 0;
                var vehicle = ped.CurrentVehicle;
                if (vehicle == null || !vehicle.Exists() || !EnsureDecorator() ||
                    !Function.Call<bool>(Hash.DECOR_EXIST_ON, vehicle.Handle, OwnershipDecorator)) return 0;
                return Function.Call<int>(Hash.DECOR_GET_INT, vehicle.Handle, OwnershipDecorator);
            }
            catch (Exception error) { log("Could not inspect player vehicle ownership: " + error.Message); return 0; }
        }

        public object CaptureDiagnostics(DoctorVehicleRecord record, string label)
        {
            var report = new Dictionary<string, object>
            {
                ["DecoratorRegistered"] = EnsureDecorator(), ["ScanComplete"] = false,
                ["EntityFound"] = false, ["BlipFound"] = false
            };
            try
            {
                bool exists = TryFindOwned(record, out bool destroyed, out bool occupied, out bool complete);
                report["ScanComplete"] = complete;
                report["EntityFound"] = exists;
                report["Destroyed"] = exists && destroyed;
                report["Occupied"] = exists && occupied;
                if (exists && TryGetHandle(record.OwnershipToken, out var vehicle))
                {
                    var p = vehicle.Position;
                    report["EntityHandle"] = vehicle.Handle;
                    report["EntityModelHash"] = "0x" + unchecked((uint)vehicle.Model.Hash).ToString("X8");
                    report["EntityX"] = p.X; report["EntityY"] = p.Y; report["EntityZ"] = p.Z;
                    report["EntityHeading"] = vehicle.Heading;
                    report["EntityEngineHealth"] = vehicle.EngineHealth;
                    report["EntityBodyHealth"] = vehicle.BodyHealth;
                }
                Blip marker = currentBlipToken == record.OwnershipToken && currentBlip != null && currentBlip.Exists()
                    ? currentBlip : World.GetAllBlips().FirstOrDefault(x => x != null && x.Exists() &&
                        x.Sprite == BlipSprite.PersonalVehicleCar && x.Name == label &&
                        (record.Location == null || Distance(x.Position, record.Location) < 3f));
                if (marker != null && marker.Exists())
                {
                    var p = marker.Position;
                    report["BlipFound"] = true; report["BlipHandle"] = marker.Handle;
                    report["BlipSprite"] = (int)marker.Sprite; report["BlipColor"] = (int)marker.Color;
                    report["BlipDisplay"] = Function.Call<int>(Hash.GET_BLIP_INFO_ID_DISPLAY, marker.Handle);
                    report["BlipRegisteredAsOwned"] = blips.IsOwned(marker);
                    report["BlipX"] = p.X; report["BlipY"] = p.Y; report["BlipZ"] = p.Z;
                }
            }
            catch (Exception error) { report["Error"] = error.GetType().Name + ": " + error.Message; }
            return report;
        }

        public bool TryFindOwned(DoctorVehicleRecord record, out bool destroyed, out bool occupied, out bool scanComplete)
        {
            destroyed = false; occupied = false; scanComplete = false;
            if (!EnsureDecorator()) return false;
            Vehicle vehicle = null;
            if (entityHandles.TryGetValue(record.OwnershipToken, out var cached))
            {
                if (cached.Exists() && HasOwnership(cached, record.OwnershipToken)) vehicle = cached;
                else entityHandles.Remove(record.OwnershipToken);
            }
            if (vehicle == null)
            {
                if (DateTime.UtcNow < nextEntityScan) return false;
                nextEntityScan = DateTime.UtcNow.AddSeconds(1);
                TraceStage("entity scan begin");
                var candidates = World.GetAllVehicles();
                TraceStage("entity scan returned");
                foreach (var candidate in candidates)
                {
                    if (candidate == null || !candidate.Exists() || !HasOwnership(candidate, record.OwnershipToken)) continue;
                    vehicle = candidate;
                    entityHandles[record.OwnershipToken] = candidate;
                    break;
                }
            }
            scanComplete = true;
            if (vehicle == null) return false;
            int expectedModel = Function.Call<int>(Hash.GET_HASH_KEY, record.Model);
            destroyed = vehicle.IsDead || vehicle.IsConsideredDestroyed || vehicle.Model.Hash != expectedModel;
            occupied = IsOccupied(vehicle);
            return true;
        }

        public bool TryCapture(DoctorVehicleRecord record, out DoctorVehicleRecord snapshot)
        {
            snapshot = null;
            if (!TryGetHandle(record.OwnershipToken, out var vehicle) || vehicle.Model.Hash != Function.Call<int>(Hash.GET_HASH_KEY, record.Model)) return false;
            try
            {
                var result = record.Copy();
                var p = vehicle.Position;
                result.Location = new CharacterLocation { X = p.X, Y = p.Y, Z = p.Z, Heading = vehicle.Heading };
                // A captured live entity is no longer a location-less reservation.
                if (result.State == DoctorVehicleStates.Reserved) result.State = DoctorVehicleStates.Available;
                result.Plate = vehicle.Mods.LicensePlate;
                result.PlateStyle = (int)vehicle.Mods.LicensePlateStyle;
                result.PrimaryColor = (int)vehicle.Mods.PrimaryColor;
                result.SecondaryColor = (int)vehicle.Mods.SecondaryColor;
                result.PearlescentColor = (int)vehicle.Mods.PearlescentColor;
                result.RimColor = (int)vehicle.Mods.RimColor;
                result.WheelType = (int)vehicle.Mods.WheelType;
                result.WindowTint = (int)vehicle.Mods.WindowTint;
                result.Livery = vehicle.Mods.Livery;
                result.HasCustomPrimary = vehicle.Mods.IsPrimaryColorCustom;
                Color primary = vehicle.Mods.CustomPrimaryColor;
                result.CustomPrimaryRed = primary.R; result.CustomPrimaryGreen = primary.G; result.CustomPrimaryBlue = primary.B;
                result.HasCustomSecondary = vehicle.Mods.IsSecondaryColorCustom;
                Color secondary = vehicle.Mods.CustomSecondaryColor;
                result.CustomSecondaryRed = secondary.R; result.CustomSecondaryGreen = secondary.G; result.CustomSecondaryBlue = secondary.B;
                foreach (VehicleMod mod in vehicle.Mods.ToArray())
                {
                    int slot = (int)mod.Type;
                    if (slot < 0 || slot >= result.ModIndices.Length) continue;
                    result.ModIndices[slot] = mod.Index;
                    result.ModVariations[slot] = mod.Variation;
                }
                int toggleSlot = 0;
                foreach (VehicleToggleModType toggle in Enum.GetValues(typeof(VehicleToggleModType)))
                {
                    if (toggleSlot < result.ToggleMods.Length) result.ToggleMods[toggleSlot] = vehicle.Mods[toggle].IsInstalled;
                    toggleSlot++;
                }
                result.EngineHealth = vehicle.EngineHealth;
                result.BodyHealth = vehicle.BodyHealth;
                result.TankHealth = vehicle.PetrolTankHealth;
                if (!result.Valid())
                {
                    log("Vehicle snapshot rejected: state=" + result.State + ", plateStyle=" + result.PlateStyle +
                        ", tint=" + result.WindowTint + ", wheelType=" + result.WheelType +
                        ", livery=" + result.Livery + ", engine=" + result.EngineHealth +
                        ", body=" + result.BodyHealth + ", tank=" + result.TankHealth + ".");
                    return false;
                }
                snapshot = result;
                return true;
            }
            catch (Exception error) { log("Vehicle snapshot failed: " + error.Message); return false; }
        }

        public bool TryFindInitialSpot(CharacterLocation near, out CharacterLocation location, out string error)
        {
            playerPosition = CurrentPlayerLocation();
            return FindStreetSpot(new Vector3(near.X, near.Y, near.Z), near, 12f, 70f, 40f, out location, out error);
        }

        public bool TryFindRecoverySpot(out CharacterLocation location, out string error)
        {
            location = null;
            var player = CurrentPlayerLocation();
            if (player == null) { error = "Personagem indisponível."; return false; }
            if (Distance(player, new CharacterLocation { X = RecoveryAnchor.X, Y = RecoveryAnchor.Y, Z = RecoveryAnchor.Z }) > 250f)
            {
                if (!recoveryFocus)
                {
                    Function.Call(Hash.SET_FOCUS_POS_AND_VEL, RecoveryAnchor.X, RecoveryAnchor.Y, RecoveryAnchor.Z, 0f, 0f, 0f);
                    recoveryFocus = true;
                    recoveryFocusStarted = DateTime.UtcNow;
                    log("Requested streaming for the fixed Pillbox Hill recovery point.");
                    error = "LOADING: A área do ponto seguro está carregando; a recuperação continuará em alguns segundos.";
                    return false;
                }
                if ((DateTime.UtcNow - recoveryFocusStarted).TotalSeconds < 4)
                { error = "LOADING: A área do ponto seguro está carregando; a recuperação continuará em alguns segundos."; return false; }
            }
            if (!FindStreetSpot(RecoveryAnchor, player, 7f, RecoverySearchRadius, 16f, out location, out error))
            {
                if (recoveryFocus) CancelRecoveryStreaming();
                error = "Ponto seguro ocupado ou indisponível. " + error;
                return false;
            }
            return true;
        }

        public bool IsNear(CharacterLocation point, CharacterLocation reference, float distance) => point != null && reference != null && Distance(point, reference) <= distance;

        public bool TrySpawn(DoctorVehicleRecord record, CharacterLocation location, bool repair, out DoctorVehicleRecord snapshot, out string error)
        {
            snapshot = null;
            if (!EnsureDecorator()) { error = "Registro de propriedade de veículo indisponível."; return false; }
            if (location == null || !location.IsValid) { error = "Coordenadas inválidas."; return false; }
            var candidate = new Vector3(location.X, location.Y, location.Z);
            if (!SafePoint(candidate, CurrentPlayerLocation(), 6f, out candidate, out float heading, out error)) return false;
            var model = new Model(Function.Call<int>(Hash.GET_HASH_KEY, record.Model));
            if (!model.IsInCdImage || !model.IsValid || !model.IsVehicle) { error = "Modelo " + record.Model + " indisponível."; return false; }
            if (!model.Request(0) || !model.IsLoaded) { error = "Modelo do Blista aguardando carregamento."; return false; }
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, candidate.X, candidate.Y, candidate.Z);
            TraceStage("vehicle creation begin");
            var vehicle = World.CreateVehicle(model, candidate, heading);
            TraceStage("vehicle creation returned");
            if (vehicle == null || !vehicle.Exists()) { error = "O jogo não criou o veículo."; model.MarkAsNoLongerNeeded(); return false; }
            try
            {
                bool tagged = Function.Call<bool>(Hash.DECOR_SET_INT, vehicle.Handle, OwnershipDecorator, record.OwnershipToken);
                if (!tagged || !HasOwnership(vehicle, record.OwnershipToken))
                    throw new InvalidOperationException("Não foi possível gravar o identificador de propriedade na entidade.");
                Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, vehicle.Handle, true, true);
                vehicle.IsPersistent = true;
                vehicle.Heading = heading;
                if (!vehicle.PlaceOnGround()) throw new InvalidOperationException("O veículo não encontrou um piso válido.");
                TraceStage("vehicle customization begin");
                Apply(vehicle, record, repair);
                TraceStage("vehicle customization returned");
                entityHandles[record.OwnershipToken] = vehicle;
                if (!TryCapture(record, out snapshot)) throw new InvalidOperationException("Não foi possível confirmar o estado do veículo criado.");
                TraceStage("vehicle snapshot captured");
                snapshot.State = DoctorVehicleStates.Available;
                error = null;
                return true;
            }
            catch (Exception failure)
            {
                try { if (vehicle.Exists()) vehicle.Delete(); } catch { }
                entityHandles.Remove(record.OwnershipToken);
                error = failure.Message;
                log("Vehicle materialization failed for " + record.Id + ": " + failure);
                return false;
            }
            finally { model.MarkAsNoLongerNeeded(); }
        }

        public bool TryDeleteOwned(DoctorVehicleRecord record, out bool occupied, out string error)
        {
            occupied = false; error = null;
            if (!TryGetHandle(record.OwnershipToken, out var vehicle)) return true;
            occupied = IsOccupied(vehicle);
            if (occupied) { error = "Entity has occupants."; return false; }
            try
            {
                if (currentBlipToken == record.OwnershipToken) ClearBlip();
                vehicle.Delete();
                entityHandles.Remove(record.OwnershipToken);
                if (vehicle.Exists()) { error = "The owned vehicle remained after deletion."; return false; }
                return true;
            }
            catch (Exception failure) { error = failure.Message; log("Owned vehicle deletion failed: " + failure); return false; }
        }

        public bool EnsureBlip(DoctorVehicleRecord record, bool entityLoaded, string label)
        {
            TraceStage("blip update begin");
            Blip attached = null;
            if (entityLoaded && TryGetHandle(record.OwnershipToken, out var vehicle))
            {
                attached = vehicle.AttachedBlips.FirstOrDefault(x => x != null && x.Exists() &&
                    x.Sprite == BlipSprite.PersonalVehicleCar && x.Name == label);
                if (attached == null) attached = vehicle.AddBlip();
            }
            else
            {
                CharacterLocation point = record.Location;
                if (point == null || !point.IsValid || record.State == DoctorVehicleStates.Reserved)
                {
                    ClearBlip();
                    return false;
                }
                attached = World.GetAllBlips().FirstOrDefault(x => x != null && x.Exists() &&
                    x.Sprite == BlipSprite.PersonalVehicleCar && x.Name == label && Distance(x.Position, point) < 2f);
                if (attached == null) attached = World.CreateBlip(new Vector3(point.X, point.Y, point.Z));
                attached.Position = new Vector3(point.X, point.Y, point.Z);
            }
            if (attached == null || !attached.Exists()) return false;
            if (currentBlip != null && currentBlip.Exists() && currentBlip.Handle != attached.Handle) ClearBlip();
            currentBlip = attached;
            currentBlipToken = record.OwnershipToken;
            currentBlip.Sprite = BlipSprite.PersonalVehicleCar;
            currentBlip.Color = record.State == DoctorVehicleStates.Destroyed || record.State == DoctorVehicleStates.Lost
                ? BlipColor.Red : BlipColor.Blue;
            currentBlip.DisplayType = BlipDisplayType.BothMapSelectable;
            currentBlip.Name = label;
            currentBlip.IsShortRange = false;
            blips.Register(currentBlip);
            TraceStage("blip update returned");
            return true;
        }

        public void ClearBlip()
        {
            if (currentBlip != null)
            {
                try { blips.Unregister(currentBlip); if (currentBlip.Exists()) currentBlip.Delete(); }
                catch (Exception error) { log("Owned vehicle blip cleanup failed: " + error.Message); }
            }
            currentBlip = null;
            currentBlipToken = 0;
        }

        private bool FindStreetSpot(Vector3 anchor, CharacterLocation avoidPlayer, float minPlayerDistance,
            float maxAnchorDistance, float radius, out CharacterLocation location, out string error)
        {
            location = null;
            error = "Nenhuma vaga segura foi encontrada.";
            var offsets = new[] { 0f, 5f, 9f, 14f, 20f, 27f, 35f };
            foreach (float offset in offsets)
            {
                if (offset > radius) continue;
                int samples = offset == 0 ? 1 : 8;
                for (int i = 0; i < samples; i++)
                {
                    double angle = 2 * Math.PI * i / samples;
                    var probe = new Vector3(anchor.X + (float)Math.Cos(angle) * offset,
                        anchor.Y + (float)Math.Sin(angle) * offset, anchor.Z);
                    float heading = 0;
                    var road = World.GetNextPositionOnStreetWithHeading(probe, out heading, true);
                    if (road == Vector3.Zero || Distance(road, new CharacterLocation { X = anchor.X, Y = anchor.Y, Z = anchor.Z }) > maxAnchorDistance)
                        continue;
                    if (!SafePoint(road, avoidPlayer, minPlayerDistance, out var safe, out heading, out _)) continue;
                    location = new CharacterLocation { X = safe.X, Y = safe.Y, Z = safe.Z, Heading = heading };
                    error = null;
                    return true;
                }
            }
            return false;
        }

        private bool SafePoint(Vector3 probe, CharacterLocation avoidPlayer, float minPlayerDistance,
            out Vector3 safe, out float heading, out string error)
        {
            safe = probe; heading = 0; error = "A área está ocupada ou sem piso.";
            if (!probe.X.Equals(probe.X) || !probe.Y.Equals(probe.Y) || !probe.Z.Equals(probe.Z)) return false;
            var player = Game.Player.Character;
            if (player == null || !player.Exists()) { error = "Personagem indisponível."; return false; }
            if (player.Position.DistanceTo(probe) < minPlayerDistance) return false;
            if (avoidPlayer != null && Distance(probe, avoidPlayer) < minPlayerDistance) return false;
            using (var ground = new OutputArgument())
            {
                // Native signature: x, y, z, float* groundZ, bool includeWater, bool p5.
                // The output pointer must precede the flags; passing false here is a null write target.
                TraceStage("ground query begin");
                bool foundGround = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, probe.X, probe.Y, probe.Z + 30f, ground, false, false);
                TraceStage("ground query returned");
                if (!foundGround) return false;
                float z = ground.GetResult<float>();
                if (Math.Abs(z - probe.Z) > 8f) return false;
                safe.Z = z + .25f;
            }
            var groundProbe = new Vector3(probe.X, probe.Y, safe.Z);
            float roadHeading = 0;
            var road = World.GetNextPositionOnStreetWithHeading(groundProbe, out roadHeading, true);
            if (road == Vector3.Zero || road.DistanceTo(groundProbe) > 6f) return false;
            foreach (var vehicle in World.GetNearbyVehicles(groundProbe, 8f))
                if (vehicle != null && vehicle.Exists() && vehicle.Position.DistanceTo(groundProbe) < 6.5f) return false;
            foreach (var ped in World.GetNearbyPeds(groundProbe, 8f))
                if (ped != null && ped.Exists() && !ped.IsDead && ped.Position.DistanceTo(groundProbe) < 7f) return false;
            foreach (var prop in World.GetNearbyProps(groundProbe, 4f))
                if (prop != null && prop.Exists() && prop.Position.DistanceTo(groundProbe) < 2.2f) return false;
            heading = roadHeading;
            return true;
        }

        private static void Apply(Vehicle vehicle, DoctorVehicleRecord record, bool repair)
        {
            vehicle.Mods.InstallModKit();
            vehicle.Mods.PrimaryColor = (VehicleColor)record.PrimaryColor;
            vehicle.Mods.SecondaryColor = (VehicleColor)record.SecondaryColor;
            vehicle.Mods.PearlescentColor = (VehicleColor)record.PearlescentColor;
            vehicle.Mods.RimColor = (VehicleColor)record.RimColor;
            if (Enum.IsDefined(typeof(VehicleWheelType), record.WheelType)) vehicle.Mods.WheelType = (VehicleWheelType)record.WheelType;
            if (Enum.IsDefined(typeof(VehicleWindowTint), record.WindowTint)) vehicle.Mods.WindowTint = (VehicleWindowTint)record.WindowTint;
            if (record.Livery >= -1 && record.Livery < vehicle.Mods.LiveryCount) vehicle.Mods.Livery = record.Livery;
            if (!string.IsNullOrWhiteSpace(record.Plate)) vehicle.Mods.LicensePlate = record.Plate;
            if (Enum.IsDefined(typeof(LicensePlateStyle), record.PlateStyle)) vehicle.Mods.LicensePlateStyle = (LicensePlateStyle)record.PlateStyle;
            if (record.HasCustomPrimary) vehicle.Mods.CustomPrimaryColor = Color.FromArgb(record.CustomPrimaryRed, record.CustomPrimaryGreen, record.CustomPrimaryBlue);
            if (record.HasCustomSecondary) vehicle.Mods.CustomSecondaryColor = Color.FromArgb(record.CustomSecondaryRed, record.CustomSecondaryGreen, record.CustomSecondaryBlue);
            foreach (VehicleMod mod in vehicle.Mods.ToArray())
            {
                int slot = (int)mod.Type;
                if (slot < 0 || slot >= record.ModIndices.Length) continue;
                int index = record.ModIndices[slot];
                if (index >= -1 && index < mod.Count)
                {
                    mod.Index = index;
                    mod.Variation = record.ModVariations[slot];
                }
            }
            int toggleSlot = 0;
            foreach (VehicleToggleModType toggle in Enum.GetValues(typeof(VehicleToggleModType)))
            {
                if (toggleSlot < record.ToggleMods.Length) vehicle.Mods[toggle].IsInstalled = record.ToggleMods[toggleSlot];
                toggleSlot++;
            }
            vehicle.EngineHealth = repair ? 1000f : record.EngineHealth;
            vehicle.BodyHealth = repair ? 1000f : record.BodyHealth;
            vehicle.PetrolTankHealth = repair ? 1000f : record.TankHealth;
            if (repair) vehicle.IsUndriveable = false;
        }

        private void TraceStage(string stage)
        {
            // Each boundary is flushed by the logger once per script load, never per frame.
            if (tracedStages.Add(stage)) log("Vehicle native stage: " + stage);
        }

        private bool EnsureDecorator()
        {
            if (decoratorReady) return true;
            if (decoratorFailed) return false;
            bool restoreLock = false;
            bool wasLocked = false;
            try
            {
                wasLocked = DecoratorInterface.IsLocked;
                restoreLock = wasLocked;
                if (wasLocked) DecoratorInterface.IsLocked = false;
                if (!DecoratorInterface.IsRegisteredAsType(OwnershipDecorator, DecoratorType.Int))
                    DecoratorInterface.Register(OwnershipDecorator, DecoratorType.Int);
                decoratorReady = DecoratorInterface.IsRegisteredAsType(OwnershipDecorator, DecoratorType.Int);
                if (!decoratorReady) throw new InvalidOperationException("Ownership decorator could not be registered as an integer.");
                return true;
            }
            catch (Exception error)
            {
                decoratorFailed = true;
                log("Vehicle ownership decorator unavailable: " + error);
                return false;
            }
            finally
            {
                if (restoreLock)
                {
                    try { DecoratorInterface.IsLocked = true; }
                    catch (Exception error) { log("Could not restore the decorator registration lock: " + error.Message); }
                }
            }
        }

        private bool HasOwnership(Vehicle vehicle, int token)
        {
            try { return EnsureDecorator() && Function.Call<bool>(Hash.DECOR_EXIST_ON, vehicle.Handle, OwnershipDecorator) &&
                Function.Call<int>(Hash.DECOR_GET_INT, vehicle.Handle, OwnershipDecorator) == token; }
            catch (Exception error) { log("Vehicle ownership check failed: " + error.Message); return false; }
        }

        private bool TryGetHandle(int token, out Vehicle vehicle)
        {
            vehicle = null;
            if (!entityHandles.TryGetValue(token, out var candidate)) return false;
            if (!candidate.Exists() || !HasOwnership(candidate, token)) { entityHandles.Remove(token); return false; }
            vehicle = candidate;
            return true;
        }

        private static bool IsOccupied(Vehicle vehicle)
        {
            try { return vehicle.Occupants.Any(ped => ped != null && ped.Exists()); }
            catch { return true; }
        }

        private static CharacterLocation CurrentPlayerLocation()
        {
            var ped = Game.Player.Character;
            if (ped == null || !ped.Exists()) return null;
            var p = ped.Position;
            return new CharacterLocation { X = p.X, Y = p.Y, Z = p.Z, Heading = ped.Heading };
        }

        private static float Distance(Vector3 point, CharacterLocation other) =>
            point.DistanceTo(new Vector3(other.X, other.Y, other.Z));
        private static float Distance(CharacterLocation left, CharacterLocation right) =>
            new Vector3(left.X, left.Y, left.Z).DistanceTo(new Vector3(right.X, right.Y, right.Z));
    }
}
