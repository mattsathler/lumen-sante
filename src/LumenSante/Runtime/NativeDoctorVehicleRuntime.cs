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
using LumenSante.Apps.Ride4u;

namespace LumenSante.Runtime
{
    // All entity, model, collision, focus and blip operations run on the SHVDN script thread.
    internal sealed class NativeDoctorVehicleRuntime : IDoctorVehicleRuntime
    {
        private const string OwnershipDecorator = "lumen_sante_vehicle_token";
        private readonly StoryBlipVisibility blips;
        private readonly Action<string> log;
        private readonly Dictionary<int, Vehicle> entityHandles = new Dictionary<int, Vehicle>();
        private readonly Dictionary<string, string> vehicleDisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> tracedStages = new HashSet<string>();
        private Blip currentBlip;
        private int currentBlipToken;
        private bool decoratorReady;
        private bool decoratorFailed;
        private DateTime nextEntityScan;
        private bool latestEntityScanComplete;
        private CharacterLocation playerPosition;
        private Ped deliveryDriver;
        private Vehicle deliveryVehicle;
        private DateTime deliveryStarted;
        private DateTime nextDeliveryTask;
        private CharacterLocation deliveryTarget;
        private bool deliveryDropoffStarted;
        private bool deliveryDriverWanderStarted;
        private bool deliveryDropoffArrived;
        private string deliveryDropoffError;
        private DateTime nextDriverExitTask;
        private DateTime deliveryDriverWanderStartedAt;

        internal NativeDoctorVehicleRuntime(StoryBlipVisibility blips, Action<string> log)
        {
            this.blips = blips; this.log = log;
            // Decorators must be registered before the game locks the global decorator table.
            // Register during script construction, before Plugin Start finishes its transition.
            EnsureDecorator();
        }

        internal bool DecoratorReady => EnsureDecorator();
        public bool OwnershipReady => EnsureDecorator();

        public bool IsAvailableModel(string modelName)
        {
            try
            {
                var model = new Model(Function.Call<int>(Hash.GET_HASH_KEY, modelName));
                return model.IsInCdImage && model.IsValid && model.IsVehicle;
            }
            catch { return false; }
        }

        public string VehicleDisplayName(string modelName)
        {
            if (string.IsNullOrWhiteSpace(modelName)) return null;
            if (vehicleDisplayNames.TryGetValue(modelName, out string cached)) return cached;
            string displayName = null;
            try
            {
                int hash = Function.Call<int>(Hash.GET_HASH_KEY, modelName);
                string label = Function.Call<string>((Hash)0xB215AAC32D25D019, hash);
                if (!string.IsNullOrWhiteSpace(label) && label != "NULL")
                {
                    string localized = Function.Call<string>((Hash)0x7B5280EBA9840C72, label);
                    if (!string.IsNullOrWhiteSpace(localized) && localized != "NULL" && localized != label)
                        displayName = localized;
                }
            }
            catch (Exception error) { log("Could not resolve vehicle display name for " + modelName + ": " + error.Message); }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                string words = modelName.Replace('_', ' ');
                displayName = char.ToUpperInvariant(words[0]) + words.Substring(1);
            }
            vehicleDisplayNames[modelName] = displayName;
            return displayName;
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
                if (DateTime.UtcNow < nextEntityScan)
                {
                    scanComplete = latestEntityScanComplete;
                    return false;
                }
                nextEntityScan = DateTime.UtcNow.AddSeconds(1);
                latestEntityScanComplete = false;
                TraceStage("entity scan begin");
                var candidates = World.GetAllVehicles();
                TraceStage("entity scan returned");
                foreach (var candidate in candidates)
                {
                    // The scan throttle is shared by the fleet, so index every owned vehicle.
                    if (candidate == null || !candidate.Exists() ||
                        !Function.Call<bool>(Hash.DECOR_EXIST_ON, candidate.Handle, OwnershipDecorator)) continue;
                    int token = Function.Call<int>(Hash.DECOR_GET_INT, candidate.Handle, OwnershipDecorator);
                    entityHandles[token] = candidate;
                    if (token == record.OwnershipToken) vehicle = candidate;
                }
                latestEntityScanComplete = true;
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
                if (!result.Valid())
                {
                    log("Vehicle snapshot rejected: state=" + result.State + ", plateStyle=" + result.PlateStyle +
                        ", tint=" + result.WindowTint + ", wheelType=" + result.WheelType +
                        ", livery=" + result.Livery + ", engine=" + result.EngineHealth +
                        ", body=" + result.BodyHealth + ".");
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

        public bool TryFindRestoreSpot(CharacterLocation saved, CharacterLocation player, out CharacterLocation location, out string error)
        {
            location = null;
            if (saved == null || !saved.IsValid) { error = "Invalid saved vehicle location."; return false; }
            if (player == null || !player.IsValid) { error = "Player location unavailable."; return false; }

            // Called only after the exact saved position failed to materialize. Keep a small
            // distance from the original point so this fallback does not repeat that attempt.
            return FindStreetSpot(new Vector3(saved.X, saved.Y, saved.Z), player, 12f, 40f, 35f,
                out location, out error, 5f);
        }

        public bool TryFindDeliverySpot(CharacterLocation near, out CharacterLocation location, out string error)
        {
            location = null;
            error = "Nenhuma via livre foi encontrada nas quadras próximas.";
            if (near == null || !near.IsValid) { error = "Posição do médico indisponível."; return false; }

            var anchor = new Vector3(near.X, near.Y, near.Z);
            // Keep the car far enough away to make the driver visibly collect and deliver it,
            // while limiting the trip to nearby blocks. Search only road nodes with clear space.
            foreach (float offset in new[] { 75f, 100f, 125f, 150f, 175f })
            {
                for (int i = 0; i < 8; i++)
                {
                    double angle = 2 * Math.PI * i / 8;
                    var probe = new Vector3(anchor.X + (float)Math.Cos(angle) * offset,
                        anchor.Y + (float)Math.Sin(angle) * offset, anchor.Z);
                    float roadHeading = 0;
                    var road = World.GetNextPositionOnStreetWithHeading(probe, out roadHeading, true);
                    float distance = Distance(road, near);
                    if (road == Vector3.Zero || distance < 70f || distance > 190f) continue;
                    if (!SafePoint(road, near, 65f, out var safe, out roadHeading, out _)) continue;
                    location = new CharacterLocation { X = safe.X, Y = safe.Y, Z = safe.Z, Heading = roadHeading };
                    error = null;
                    return true;
                }
            }
            return false;
        }

        public bool IsNear(CharacterLocation point, CharacterLocation reference, float distance) => point != null && reference != null && Distance(point, reference) <= distance;

        public bool TrySpawn(DoctorVehicleRecord record, CharacterLocation location, bool repair, out DoctorVehicleRecord snapshot, out string error, int modelTimeoutMs = 0)
        {
            snapshot = null;
            if (!EnsureDecorator()) { error = "Registro de propriedade de veículo indisponível."; return false; }
            if (location == null || !location.IsValid) { error = "Coordenadas inválidas."; return false; }
            var candidate = new Vector3(location.X, location.Y, location.Z);
            if (!SafePoint(candidate, CurrentPlayerLocation(), 6f, out candidate, out _, out error)) return false;
            float heading = location.Heading;
            var model = new Model(Function.Call<int>(Hash.GET_HASH_KEY, record.Model));
            if (!model.IsInCdImage || !model.IsValid || !model.IsVehicle) { error = "Modelo " + record.Model + " indisponível."; return false; }
            if (!model.Request(modelTimeoutMs) || !model.IsLoaded) { error = "Modelo do veículo aguardando carregamento."; return false; }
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

        public bool TryStartDelivery(DoctorVehicleRecord record, CharacterLocation target, out string error)
        {
            error = null;
            if (deliveryDriver != null && deliveryDriver.Exists())
            { error = "Já existe um motorista atendendo a uma chamada."; return false; }
            if (target == null || !target.IsValid || !TryGetHandle(record.OwnershipToken, out var vehicle) || !vehicle.Exists())
            { error = "Veículo ou destino indisponível."; return false; }
            if (vehicle.IsDead || vehicle.IsConsideredDestroyed)
            { error = "O veículo está destruído."; return false; }
            if (IsOccupied(vehicle))
            { error = "O veículo está ocupado."; return false; }

            var model = new Model("a_m_y_business_01");
            if (!model.IsInCdImage || !model.IsValid || !model.IsPed || !model.Request(1000) || !model.IsLoaded)
            { model.MarkAsNoLongerNeeded(); error = "O modelo do motorista não está disponível."; return false; }

            Ped driver = null;
            try
            {
                TraceStage("delivery ped creation begin");
                driver = World.CreatePed(model, vehicle.Position);
                TraceStage("delivery ped creation returned");
                if (driver == null || !driver.Exists())
                    throw new InvalidOperationException("O jogo não criou o motorista.");
                Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, driver.Handle, true, true);
                driver.IsPersistent = true;
                driver.KeepTaskWhenMarkedAsNoLongerNeeded = true;
                TraceStage("delivery driver warp begin");
                Function.Call(Hash.SET_PED_INTO_VEHICLE, driver.Handle, vehicle.Handle, (int)VehicleSeat.Driver);
                TraceStage("delivery driver warp returned");
                if (!driver.Exists() || !driver.IsInVehicle() || driver.CurrentVehicle == null ||
                    driver.CurrentVehicle.Handle != vehicle.Handle)
                    throw new InvalidOperationException("O motorista não conseguiu assumir o volante.");

                deliveryDriver = driver;
                deliveryVehicle = vehicle;
                deliveryStarted = DateTime.UtcNow;
                nextDeliveryTask = DateTime.MinValue;
                deliveryDropoffStarted = false;
                deliveryDriverWanderStarted = false;
                deliveryDropoffArrived = false;
                deliveryDropoffError = null;
                nextDriverExitTask = DateTime.MinValue;
                deliveryDriverWanderStartedAt = DateTime.MinValue;
                deliveryTarget = target.Copy();
                vehicle.IsPersistent = true;
                AssignDeliveryRoute(target);
                error = null;
                log("Driver entered owned vehicle " + record.Id + " and received a delivery route.");
                return true;
            }
            catch (Exception failure)
            {
                if (ReferenceEquals(deliveryDriver, driver)) ClearDeliveryDriver();
                else if (driver != null) { try { if (driver.Exists()) driver.Delete(); } catch { } }
                error = failure.Message;
                log("Starting vehicle delivery failed: " + failure);
                return false;
            }
            finally { model.MarkAsNoLongerNeeded(); }
        }

        public bool UpdateDelivery(CharacterLocation target, out bool arrived, out string error)
        {
            arrived = false;
            error = null;
            if (deliveryDriver == null) return false;
            try
            {
                if (deliveryDropoffStarted)
                    return UpdateDriverDropoff(out arrived, out error);

                if (!deliveryDriver.Exists() || deliveryVehicle == null || !deliveryVehicle.Exists())
                { error = "O motorista ou o veículo deixou de existir."; ClearDeliveryDriver(); return false; }
                if (deliveryDriver.IsDead || deliveryVehicle.IsDead || deliveryVehicle.IsConsideredDestroyed)
                { error = "O motorista ou o veículo foi incapacitado."; ClearDeliveryDriver(); return false; }
                if (deliveryDriver.IsInVehicle() && deliveryDriver.CurrentVehicle != null &&
                    deliveryDriver.CurrentVehicle.Handle != deliveryVehicle.Handle)
                    return BeginDriverDropoff(false, "O motorista deixou o veículo.", out arrived, out error);

                var player = Game.Player.Character;
                if (player != null && player.Exists() && player.IsInVehicle() && player.CurrentVehicle != null &&
                    player.CurrentVehicle.Handle == deliveryVehicle.Handle)
                    return BeginDriverDropoff(true, null, out arrived, out error);

                if (target == null || !target.IsValid)
                { error = "A posição do médico ficou indisponível."; ClearDeliveryDriver(); return false; }
                if (Distance(deliveryVehicle.Position, target) <= 14f)
                    return BeginDriverDropoff(true, null, out arrived, out error);
                if ((DateTime.UtcNow - deliveryStarted).TotalSeconds > 120)
                    return BeginDriverDropoff(false, "O trajeto excedeu o tempo limite; o veículo foi deixado onde parou.", out arrived, out error);
                if (!deliveryDriver.IsInVehicle())
                    return BeginDriverDropoff(false, "O motorista saiu do veículo.", out arrived, out error);

                if ((DateTime.UtcNow >= nextDeliveryTask && Distance(deliveryTarget, target) >= 12f))
                {
                    deliveryTarget = target.Copy();
                    AssignDeliveryRoute(target);
                }
                return true;
            }
            catch (Exception failure)
            {
                error = failure.Message;
                log("Vehicle delivery update failed: " + failure);
                ClearDeliveryDriver();
                return false;
            }
        }

        private bool BeginDriverDropoff(bool arrived, string error, out bool arrivedResult, out string errorResult)
        {
            deliveryDropoffStarted = true;
            deliveryDropoffArrived = arrived;
            deliveryDropoffError = error;
            nextDriverExitTask = DateTime.MinValue;
            deliveryDriverWanderStarted = false;
            deliveryDriverWanderStartedAt = DateTime.MinValue;
            log("Vehicle reached its handoff point; keeping the driver managed until he is clear of the vehicle.");
            return UpdateDriverDropoff(out arrivedResult, out errorResult);
        }

        private bool UpdateDriverDropoff(out bool arrived, out string error)
        {
            arrived = false;
            error = null;
            if (deliveryDriver == null || !deliveryDriver.Exists() || deliveryVehicle == null || !deliveryVehicle.Exists())
            {
                error = deliveryDropoffError ?? "O motorista ou o veículo deixou de existir durante a saída.";
                ClearDeliveryDriver();
                return false;
            }

            if (deliveryDriver.IsInVehicle())
            {
                if (DateTime.UtcNow >= nextDriverExitTask)
                {
                    var occupiedVehicle = deliveryDriver.CurrentVehicle;
                    if (occupiedVehicle != null && occupiedVehicle.Exists())
                        Function.Call(Hash.TASK_LEAVE_VEHICLE, deliveryDriver.Handle, occupiedVehicle.Handle, 0);
                    nextDriverExitTask = DateTime.UtcNow.AddSeconds(3);
                }
                return true;
            }

            if (!deliveryDriverWanderStarted)
            {
                deliveryDriver.KeepTaskWhenMarkedAsNoLongerNeeded = true;
                Function.Call(Hash.TASK_WANDER_STANDARD, deliveryDriver.Handle, deliveryDriver.Heading, 10);
                deliveryDriverWanderStarted = true;
                deliveryDriverWanderStartedAt = DateTime.UtcNow;
                log("Delivery driver is walking away before being released as an ambient ped.");
                return true;
            }

            // Keep the ped script-owned until he is far enough away that ambient vehicle
            // behavior cannot immediately put him back into the car he just delivered.
            if (deliveryDriver.Position.DistanceTo(deliveryVehicle.Position) < 20f &&
                (DateTime.UtcNow - deliveryDriverWanderStartedAt).TotalSeconds < 45)
                return true;

            arrived = deliveryDropoffArrived;
            error = deliveryDropoffError;
            ReleaseDeliveryDriver();
            return false;
        }

        public void CancelDelivery() => ClearDeliveryDriver();

        private void AssignDeliveryRoute(CharacterLocation target)
        {
            TraceStage("delivery route begin");
            deliveryDriver.Task.DriveTo(deliveryVehicle,
                new Vector3(target.X, target.Y, target.Z), 8f,
                VehicleDrivingFlags.DrivingModeStopForVehicles, 12f);
            TraceStage("delivery route returned");
            nextDeliveryTask = DateTime.UtcNow.AddSeconds(5);
        }

        private void ClearDeliveryDriver()
        {
            var driver = deliveryDriver;
            deliveryDriver = null;
            deliveryVehicle = null;
            deliveryTarget = null;
            nextDeliveryTask = DateTime.MinValue;
            deliveryDropoffStarted = false;
            deliveryDriverWanderStarted = false;
            deliveryDropoffArrived = false;
            deliveryDropoffError = null;
            nextDriverExitTask = DateTime.MinValue;
            deliveryDriverWanderStartedAt = DateTime.MinValue;
            if (driver == null) return;
            try { if (driver.Exists()) driver.Delete(); }
            catch (Exception error) { log("Delivery driver cleanup failed: " + error.Message); }
        }

        private void ReleaseDeliveryDriver()
        {
            var driver = deliveryDriver;
            var vehicle = deliveryVehicle;
            deliveryDriver = null;
            deliveryVehicle = null;
            deliveryTarget = null;
            nextDeliveryTask = DateTime.MinValue;
            deliveryDropoffStarted = false;
            deliveryDriverWanderStarted = false;
            deliveryDropoffArrived = false;
            deliveryDropoffError = null;
            nextDriverExitTask = DateTime.MinValue;
            deliveryDriverWanderStartedAt = DateTime.MinValue;
            if (driver == null) return;
            try
            {
                if (!driver.Exists()) return;
                driver.KeepTaskWhenMarkedAsNoLongerNeeded = true;
                driver.IsPersistent = false;
                Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, driver.Handle, false, false);
                driver.MarkAsNoLongerNeeded();
                log("Delivery driver released as an ambient ped after drop-off.");
            }
            catch (Exception error) { log("Could not release delivery driver as an ambient ped: " + error.Message); }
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

        public bool TryGetModificationOptions(DoctorVehicleRecord record, out Ride4uModOption[] options, out string error)
        {
            options = Array.Empty<Ride4uModOption>();
            error = null;
            if (!TryGetHandle(record.OwnershipToken, out var vehicle) || vehicle.Model.Hash != Function.Call<int>(Hash.GET_HASH_KEY, record.Model))
            { error = "O veículo precisa estar materializado para listar as modificações deste modelo."; return false; }
            try
            {
                vehicle.Mods.InstallModKit();
                var result = new List<Ride4uModOption>();
                foreach (VehicleModType type in Enum.GetValues(typeof(VehicleModType)))
                {
                    int slot = (int)type;
                    if (slot < 0 || slot >= record.ModIndices.Length) continue;
                    VehicleMod mod = vehicle.Mods[type];
                    if (mod == null || mod.Count <= 0) continue;
                    result.Add(new Ride4uModOption
                    {
                        Type = slot, Current = mod.Index, Count = mod.Count,
                        Label = type.ToString(), CurrentName = mod.LocalizedName, Toggle = false,
                        Values = Enumerable.Range(-1, mod.Count + 1).ToArray()
                    });
                }
                int toggleSlot = 0;
                foreach (VehicleToggleModType toggle in Enum.GetValues(typeof(VehicleToggleModType)))
                {
                    result.Add(new Ride4uModOption
                    {
                        Type = toggleSlot, Current = vehicle.Mods[toggle].IsInstalled ? 1 : 0,
                        Count = 2, Label = toggle.ToString(), CurrentName = vehicle.Mods[toggle].IsInstalled ? "Instalado" : "Não instalado",
                        Toggle = true, Values = new[] { 0, 1 }
                    });
                    toggleSlot++;
                }
                int liveries = vehicle.Mods.LiveryCount;
                if (liveries > 1)
                    result.Add(new Ride4uModOption { Type = 100, Current = vehicle.Mods.Livery, Count = liveries,
                        CurrentName = "Livery " + (vehicle.Mods.Livery + 1), Label = "Livery", Toggle = false,
                        Values = Enumerable.Range(0, liveries).ToArray() });
                AddEnumOption(result, 101, "Cor primária", (int)vehicle.Mods.PrimaryColor, Enum.GetValues(typeof(VehicleColor)).Cast<VehicleColor>().Select(x => (int)x), vehicle.Mods.PrimaryColor.ToString());
                AddEnumOption(result, 102, "Cor secundária", (int)vehicle.Mods.SecondaryColor, Enum.GetValues(typeof(VehicleColor)).Cast<VehicleColor>().Select(x => (int)x), vehicle.Mods.SecondaryColor.ToString());
                AddEnumOption(result, 103, "Pearlescent", (int)vehicle.Mods.PearlescentColor, Enum.GetValues(typeof(VehicleColor)).Cast<VehicleColor>().Select(x => (int)x), vehicle.Mods.PearlescentColor.ToString());
                AddEnumOption(result, 104, "Cor das rodas", (int)vehicle.Mods.RimColor, Enum.GetValues(typeof(VehicleColor)).Cast<VehicleColor>().Select(x => (int)x), vehicle.Mods.RimColor.ToString());
                AddEnumOption(result, 105, "Tipo de rodas", (int)vehicle.Mods.WheelType, Enum.GetValues(typeof(VehicleWheelType)).Cast<VehicleWheelType>().Select(x => (int)x), vehicle.Mods.WheelType.ToString());
                AddEnumOption(result, 106, "Película", (int)vehicle.Mods.WindowTint, Enum.GetValues(typeof(VehicleWindowTint)).Cast<VehicleWindowTint>().Select(x => (int)x), vehicle.Mods.WindowTint.ToString());
                options = result.ToArray();
                return true;
            }
            catch (Exception failure) { error = failure.Message; return false; }
        }

        public bool TrySetModification(DoctorVehicleRecord record, int type, bool toggle, int value, out string error)
        {
            error = null;
            if (!TryGetHandle(record.OwnershipToken, out var vehicle) || vehicle.Model.Hash != Function.Call<int>(Hash.GET_HASH_KEY, record.Model))
            { error = "O veículo não está disponível para prévia."; return false; }
            try
            {
                vehicle.Mods.InstallModKit();
                if (toggle)
                {
                    var toggles = (VehicleToggleModType[])Enum.GetValues(typeof(VehicleToggleModType));
                    if (type < 0 || type >= toggles.Length || (value != 0 && value != 1))
                    { error = "Opção de modificação inválida."; return false; }
                    vehicle.Mods[toggles[type]].IsInstalled = value == 1;
                }
                else if (type == 100)
                {
                    if (value < 0 || value >= vehicle.Mods.LiveryCount) { error = "Livery indisponível."; return false; }
                    vehicle.Mods.Livery = value;
                }
                else if (type == 101 || type == 102 || type == 103 || type == 104)
                {
                    if (!Enum.IsDefined(typeof(VehicleColor), value)) { error = "Cor indisponível."; return false; }
                    if (type == 101) vehicle.Mods.PrimaryColor = (VehicleColor)value;
                    else if (type == 102) vehicle.Mods.SecondaryColor = (VehicleColor)value;
                    else if (type == 103) vehicle.Mods.PearlescentColor = (VehicleColor)value;
                    else vehicle.Mods.RimColor = (VehicleColor)value;
                }
                else if (type == 105)
                {
                    if (!Enum.IsDefined(typeof(VehicleWheelType), value)) { error = "Tipo de roda indisponível."; return false; }
                    vehicle.Mods.WheelType = (VehicleWheelType)value;
                }
                else if (type == 106)
                {
                    if (!Enum.IsDefined(typeof(VehicleWindowTint), value)) { error = "Película indisponível."; return false; }
                    vehicle.Mods.WindowTint = (VehicleWindowTint)value;
                }
                else
                {
                    if (!Enum.IsDefined(typeof(VehicleModType), type)) { error = "Categoria de modificação inválida."; return false; }
                    VehicleMod mod = vehicle.Mods[(VehicleModType)type];
                    if (mod == null || value < -1 || value >= mod.Count) { error = "Opção indisponível para este modelo."; return false; }
                    mod.Index = value;
                }
                return true;
            }
            catch (Exception failure) { error = failure.Message; return false; }
        }

        public bool TryRestoreSnapshot(DoctorVehicleRecord record, DoctorVehicleRecord snapshot, out string error)
        {
            error = null;
            if (record == null || snapshot == null || record.OwnershipToken != snapshot.OwnershipToken ||
                !TryGetHandle(record.OwnershipToken, out var vehicle))
            { error = "O veículo não está disponível para desfazer a prévia."; return false; }
            try { Apply(vehicle, snapshot, false); return true; }
            catch (Exception failure) { error = failure.Message; return false; }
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
            float maxAnchorDistance, float radius, out CharacterLocation location, out string error,
            float minAnchorDistance = 0f)
        {
            location = null;
            error = "Nenhuma vaga segura foi encontrada.";
            var anchorLocation = new CharacterLocation { X = anchor.X, Y = anchor.Y, Z = anchor.Z };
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
                    float anchorDistance = road == Vector3.Zero ? float.MaxValue : Distance(road, anchorLocation);
                    if (anchorDistance > maxAnchorDistance || anchorDistance < minAnchorDistance)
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
            if (repair) vehicle.IsUndriveable = false;
        }

        private static void AddEnumOption(List<Ride4uModOption> destination, int type, string label, int current, IEnumerable<int> values, string currentName)
        {
            int[] choices = values.Distinct().OrderBy(x => x).ToArray();
            if (choices.Length == 0) return;
            destination.Add(new Ride4uModOption
            { Type = type, Current = current, Count = choices.Length, Label = label, CurrentName = currentName,
                Toggle = false, Values = choices });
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
