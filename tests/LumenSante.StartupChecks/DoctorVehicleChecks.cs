using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LumenSante;
using LumenSante.Characters;
using LumenSante.Persistence;
using LumenSante.Runtime;

internal static partial class Program
{
    private sealed class FakeDoctorVehicleRuntime : IDoctorVehicleRuntime
    {
        internal readonly Dictionary<int, DoctorVehicleRecord> Entities = new Dictionary<int, DoctorVehicleRecord>();
        internal int SpawnCount, DeleteCount, BlipCount, ClearBlipCount, FocusUpdates, FocusCancels;
        internal bool SpawnFails, SpotFails, RecoverySpotFails, Occupied, Destroyed;
        internal bool ThrowOnVehicleScan;
        public bool OwnershipReady { get; set; } = true;
        internal int PlayerToken;
        internal CharacterLocation InitialPoint = new CharacterLocation { X = 90, Y = 20, Z = 30, Heading = 90 };
        internal CharacterLocation RecoveryPoint = new CharacterLocation { X = 400, Y = -540, Z = 28, Heading = 180 };
        internal string SpawnFailure = "simulated spawn failure";

        public bool TryFindOwned(DoctorVehicleRecord record, out bool destroyed, out bool occupied, out bool scanComplete)
        {
            if (ThrowOnVehicleScan) throw new InvalidOperationException("simulated native scan failure");
            scanComplete = true; occupied = Occupied; destroyed = Destroyed;
            return Entities.ContainsKey(record.OwnershipToken);
        }
        public bool TryCapture(DoctorVehicleRecord record, out DoctorVehicleRecord snapshot)
        {
            if (!Entities.TryGetValue(record.OwnershipToken, out var entity)) { snapshot = null; return false; }
            snapshot = entity.Copy(); return true;
        }
        public bool TryFindInitialSpot(CharacterLocation near, out CharacterLocation location, out string error)
        { location = SpotFails ? null : InitialPoint.Copy(); error = SpotFails ? "blocked" : null; return location != null; }
        public bool TryFindRestoreSpot(CharacterLocation saved, CharacterLocation player, out CharacterLocation location, out string error)
        { location = RecoverySpotFails ? null : RecoveryPoint.Copy(); error = RecoverySpotFails ? "Ponto ocupado." : null; return location != null; }
        public bool TryFindDeliverySpot(CharacterLocation near, out CharacterLocation location, out string error)
        { location = RecoverySpotFails ? null : RecoveryPoint.Copy(); error = RecoverySpotFails ? "Ponto ocupado." : null; return location != null; }
        public bool IsNear(CharacterLocation point, CharacterLocation reference, float distance)
        {
            if (point == null || reference == null) return false;
            double x = point.X - reference.X, y = point.Y - reference.Y, z = point.Z - reference.Z;
            return Math.Sqrt(x * x + y * y + z * z) <= distance;
        }
        public bool TrySpawn(DoctorVehicleRecord record, CharacterLocation location, bool repair, out DoctorVehicleRecord snapshot, out string error)
        {
            if (SpawnFails) { snapshot = null; error = SpawnFailure; return false; }
            snapshot = record.Copy(); snapshot.Location = location.Copy(); snapshot.State = DoctorVehicleStates.Available;
            if (repair) { snapshot.EngineHealth = snapshot.BodyHealth = snapshot.TankHealth = 1000f; }
            Entities[snapshot.OwnershipToken] = snapshot.Copy();
            SpawnCount++; error = null; return true;
        }
        public bool TryDeleteOwned(DoctorVehicleRecord record, out bool occupied, out string error)
        {
            occupied = Occupied; error = occupied ? "occupied" : null;
            if (occupied) return false;
            if (Entities.Remove(record.OwnershipToken)) DeleteCount++;
            return true;
        }
        public bool EnsureBlip(DoctorVehicleRecord record, bool entityLoaded, string label) { BlipCount++; return true; }
        public void ClearBlip() { ClearBlipCount++; }
        public bool TryStartDelivery(DoctorVehicleRecord record, CharacterLocation target, out string error)
        { FocusUpdates++; error = null; return true; }
        public bool UpdateDelivery(CharacterLocation target, out bool arrived, out string error)
        { arrived = true; error = null; return false; }
        public void CancelDelivery() { FocusCancels++; }
        public string VehicleDisplayName(string modelName) => modelName;
        public int CurrentPlayerVehicleToken() => PlayerToken;
        public object CaptureDiagnostics(DoctorVehicleRecord record, string label) => new Dictionary<string, object>
        { ["EntityFound"] = Entities.ContainsKey(record.OwnershipToken), ["Label"] = label };
        internal void SetDestroyed(DoctorVehicleRecord record, bool occupied = false)
        { Destroyed = true; Occupied = occupied; }
        internal void RemoveEntity(DoctorVehicleRecord record) => Entities.Remove(record.OwnershipToken);
    }

    private static void DoctorVehicleChecks()
    {
        string directory = Path.Combine(root, "doctor-vehicles");
        var logs = new List<string>();
        var store = new DoctorVehicleStore(directory, logs.Add);
        string ana = Guid.NewGuid().ToString("N"), bia = Guid.NewGuid().ToString("N");
        Assert(store.TryReserveInitial(ana, 111, out var anaCar) && anaCar.Model == "blista" &&
            anaCar.State == DoctorVehicleStates.Reserved && anaCar.Location == null,
            "first Blista ownership is durably reserved before a spawn location exists");
        Assert(store.TryReserveInitial(ana, 999, out var sameAnaCar) && sameAnaCar.Id == anaCar.Id && sameAnaCar.OwnershipToken == 111,
            "repeated initial grant keeps the same vehicle ID and ownership token");
        Assert(store.TryReserveInitial(bia, 222, out var biaCar) && biaCar.Id != anaCar.Id && biaCar.OwnerId == bia,
            "initial vehicles are isolated by stable doctor ID");

        anaCar.Location = new CharacterLocation { X = 12, Y = 34, Z = 56, Heading = 78 };
        anaCar.State = DoctorVehicleStates.Available;
        anaCar.Plate = "LS12345";
        anaCar.PrimaryColor = 12; anaCar.HasCustomPrimary = true;
        anaCar.CustomPrimaryRed = 11; anaCar.CustomPrimaryGreen = 22; anaCar.CustomPrimaryBlue = 33;
        anaCar.ModIndices[4] = 3; anaCar.ModVariations[4] = true; anaCar.ToggleMods[0] = true;
        anaCar.EngineHealth = 725.5f; anaCar.BodyHealth = 810.25f; anaCar.TankHealth = 940.75f;
        Assert(store.Save(anaCar), "vehicle checkpoint accepts validated position and customization snapshot");
        var reloaded = new DoctorVehicleStore(directory, logs.Add);
        var savedAna = reloaded.FindByOwner(ana);
        Assert(savedAna != null && savedAna.Id == anaCar.Id && savedAna.OwnershipToken == 111 &&
            savedAna.Location.X == 12 && savedAna.Location.Heading == 78 && savedAna.Plate == "LS12345" &&
            savedAna.ModIndices[4] == 3 && savedAna.ModVariations[4] && savedAna.ToggleMods[0] &&
            Math.Abs(savedAna.EngineHealth - 725.5f) < .01f && Math.Abs(savedAna.BodyHealth - 810.25f) < .01f,
            "vehicle identity, location, colors, modifications, plate and mechanical state survive reload");
        Assert(!reloaded.Save(new DoctorVehicleRecord { Id = savedAna.Id, OwnerId = savedAna.OwnerId, Model = "blista", OwnershipToken = 111,
            State = DoctorVehicleStates.Available, Location = new CharacterLocation { X = float.NaN, Y = 0, Z = 0, Heading = 0 } }),
            "invalid vehicle coordinates are rejected without replacing the record");

        var runtime = new FakeDoctorVehicleRuntime();
        runtime.Entities[111] = savedAna.Copy();
        runtime.PlayerToken = 111;
        var coordinator = new DoctorVehicleCoordinator(reloaded, runtime, logs.Add, _ => { });
        var player = new CharacterLocation { X = 90, Y = 20, Z = 30, Heading = 0 };
        coordinator.Update(ana, "Ana", player);
        Assert(runtime.SpawnCount == 0 && runtime.Entities.ContainsKey(111),
            "active existing doctor adopts only an entity carrying its exact ownership token");
        runtime.Entities[111].Location = new CharacterLocation { X = 14, Y = 35, Z = 57, Heading = 79 };
        runtime.PlayerToken = 0;
        coordinator.Update(ana, "Ana", player);
        Assert(reloaded.FindByOwner(ana).Location.X == 14 && reloaded.FindByOwner(ana).Location.Heading == 79,
            "leaving the owned vehicle forces a location checkpoint");

        coordinator.Update(bia, "Bia", player);
        var savedBia = reloaded.FindByOwner(bia);
        Assert(savedBia != null && savedBia.Id == biaCar.Id && runtime.Entities.ContainsKey(222) &&
            runtime.ClearBlipCount > 0 && reloaded.FindByOwner(ana).Id == anaCar.Id,
            "switching doctors keeps separate vehicle records and releases the previous marker");

        runtime.SetDestroyed(biaCar);
        coordinator.Update(bia, "Bia", player);
        Assert(reloaded.FindByOwner(bia).State == DoctorVehicleStates.Destroyed && coordinator.CanRecover(bia),
            "destroyed owned entity is persisted as recoverable");
        runtime.RecoverySpotFails = true;
        Assert(!coordinator.TryRecover(bia, "Bia", player) && runtime.Entities.ContainsKey(222) && runtime.DeleteCount == 0,
            "blocked fixed recovery area refuses without deleting the previous owned entity");
        runtime.RecoverySpotFails = false;
        Assert(coordinator.TryRecover(bia, "Bia", player) && runtime.SpawnCount == 2 && runtime.DeleteCount == 1 &&
            reloaded.FindByOwner(bia).Id == biaCar.Id && reloaded.FindByOwner(bia).State == DoctorVehicleStates.Available &&
            reloaded.FindByOwner(bia).EngineHealth == 1000f && !coordinator.CanRecover(bia),
            "free recovery reuses the same vehicle identity, repairs it and cannot be repeated as a duplicate");
        coordinator.Update(bia, "Bia", player);

        runtime.Destroyed = false;
        bool simulatedLoss = coordinator.SimulateLoss(bia, "Bia");
        Assert(simulatedLoss && runtime.DeleteCount == 2 &&
            reloaded.FindByOwner(bia).State == DoctorVehicleStates.Lost && coordinator.CanRecover(bia),
            "diagnostic loss safely removes only the unoccupied token-owned entity and retains its record");
        Assert(coordinator.TryRecover(bia, "Bia", player) && runtime.SpawnCount == 3 && runtime.DeleteCount == 2 &&
            reloaded.FindByOwner(bia).State == DoctorVehicleStates.Available,
            "simulated loss completes through the normal free recovery flow");

        runtime.SetDestroyed(reloaded.FindByOwner(bia), occupied: true);
        coordinator.Update(bia, "Bia", player);
        Assert(!coordinator.TryRecover(bia, "Bia", player) && runtime.Entities.ContainsKey(222) && runtime.DeleteCount == 2,
            "occupied owned entity blocks recovery without deletion");
        Assert(coordinator.RetireOwner(bia) && reloaded.FindByOwner(bia) == null &&
            reloaded.All().Any(x => x.Id == biaCar.Id && x.State == DoctorVehicleStates.Retired),
            "profile deletion retires its vehicle record without exposing it as active");
        Assert(coordinator.RestoreOwner(bia) && reloaded.FindByOwner(bia).State == DoctorVehicleStates.Destroyed,
            "failed profile deletion can roll vehicle retirement back to its previous state");
        Assert(coordinator.RetireOwner(bia) && reloaded.FindByOwner(bia) == null,
            "retrying profile deletion keeps the vehicle isolated in a tombstone");
        runtime.Occupied = true;
        coordinator.Update(null, null, null);
        Assert(reloaded.All().Any(x => x.Id == biaCar.Id && x.State == DoctorVehicleStates.Retired),
            "retired occupied entity remains tombstoned until safe cleanup");
        runtime.Occupied = false;
        coordinator.Update(null, null, null);
        Assert(reloaded.FindById(biaCar.Id) == null && !runtime.Entities.ContainsKey(222),
            "retired vehicle cleanup removes only its token-owned entity after it is unoccupied");
        coordinator.Dispose();

        string retryDirectory = Path.Combine(root, "vehicle-spawn-retry");
        var retryStore = new DoctorVehicleStore(retryDirectory, logs.Add);
        var retryRuntime = new FakeDoctorVehicleRuntime { SpawnFails = true, SpotFails = true };
        string retryOwner = Guid.NewGuid().ToString("N");
        var retry = new DoctorVehicleCoordinator(retryStore, retryRuntime, logs.Add, _ => { });
        retry.Update(retryOwner, "Retry", player);
        Assert(retryStore.FindByOwner(retryOwner)?.State == DoctorVehicleStates.Reserved && retryRuntime.SpawnCount == 0 &&
            retryRuntime.Entities.Count == 0,
            "missing safe initial parking spot leaves the durable grant pending without creating an entity");
        retryRuntime.SpotFails = false;
        retry.TryRecover(retryOwner, "Retry", player); // F6 retry path for a reservation that exhausted its spot attempts.
        retry.Update(retryOwner, "Retry", player);
        Assert(retryStore.FindByOwner(retryOwner)?.State == DoctorVehicleStates.Reserved && retryRuntime.SpawnCount == 0 &&
            retryRuntime.Entities.Count == 0,
            "model or spawn failure keeps the durable reservation without claiming an active entity");
        retry.Dispose();

        string ownershipDirectory = Path.Combine(root, "vehicle-ownership-unavailable");
        var ownershipStore = new DoctorVehicleStore(ownershipDirectory, logs.Add);
        var ownershipRuntime = new FakeDoctorVehicleRuntime { OwnershipReady = false };
        string ownershipOwner = Guid.NewGuid().ToString("N");
        var ownershipNotices = new List<string>();
        var ownershipCoordinator = new DoctorVehicleCoordinator(ownershipStore, ownershipRuntime, logs.Add, ownershipNotices.Add);
        ownershipCoordinator.Update(ownershipOwner, "Ownership", player);
        Assert(ownershipStore.FindByOwner(ownershipOwner)?.State == DoctorVehicleStates.Reserved &&
            ownershipRuntime.SpawnCount == 0 && !ownershipCoordinator.TryRecover(ownershipOwner, "Ownership", player),
            "ownership registration failure blocks unsafe spawn and reports retry unavailable");
        ownershipRuntime.OwnershipReady = true;
        ownershipCoordinator.Update(ownershipOwner, "Ownership", player);
        Assert(ownershipStore.FindByOwner(ownershipOwner)?.State == DoctorVehicleStates.Available && ownershipRuntime.SpawnCount == 1,
            "reserved initial vehicle materializes after ownership registration recovers");
        ownershipCoordinator.Dispose();

        string scanFailureDirectory = Path.Combine(root, "vehicle-scan-failure");
        var scanFailureStore = new DoctorVehicleStore(scanFailureDirectory, logs.Add);
        var scanFailureRuntime = new FakeDoctorVehicleRuntime { ThrowOnVehicleScan = true };
        string scanFailureOwner = Guid.NewGuid().ToString("N");
        var scanFailureCoordinator = new DoctorVehicleCoordinator(scanFailureStore, scanFailureRuntime, logs.Add, _ => { });
        scanFailureCoordinator.Update(scanFailureOwner, "ScanFailure", player);
        Assert(scanFailureStore.FindByOwner(scanFailureOwner)?.State == DoctorVehicleStates.Reserved && scanFailureRuntime.SpawnCount == 0,
            "native vehicle scan exception is contained without aborting coordinator or losing reservation");
        scanFailureRuntime.ThrowOnVehicleScan = false;
        scanFailureCoordinator.Update(scanFailureOwner, "ScanFailure", player);
        Assert(scanFailureStore.FindByOwner(scanFailureOwner)?.State == DoctorVehicleStates.Available && scanFailureRuntime.SpawnCount == 1,
            "vehicle coordination resumes after transient native scan error");
        scanFailureCoordinator.Dispose();

        var backupStore = new DoctorVehicleStore(directory, logs.Add);
        backupStore.TryReserveInitial(Guid.NewGuid().ToString("N"), 333, out _);
        string path = Path.Combine(directory, "doctor-vehicles.json");
        File.WriteAllText(path, "{broken");
        var recovered = new DoctorVehicleStore(directory, logs.Add);
        Assert(recovered.Writable && recovered.FindByOwner(ana) != null &&
            Directory.GetFiles(directory, "*.invalid-*").Length == 1,
            "corrupt vehicle file recovers the last valid backup and preserves the invalid original");

        const string future = "{\"Version\":3,\"Vehicles\":[]}";
        File.WriteAllText(path, future);
        var protectedStore = new DoctorVehicleStore(directory, logs.Add);
        Assert(!protectedStore.Writable && !protectedStore.TryReserveInitial(Guid.NewGuid().ToString("N"), 444, out _) &&
            File.ReadAllText(path) == future,
            "future vehicle schema is read-only and is not overwritten");

        string writeFailure = Path.Combine(root, "vehicle-write-failure"); Directory.CreateDirectory(writeFailure);
        Directory.CreateDirectory(Path.Combine(writeFailure, "doctor-vehicles.json.tmp"));
        var blockedStore = new DoctorVehicleStore(writeFailure, logs.Add);
        Assert(!blockedStore.TryReserveInitial(Guid.NewGuid().ToString("N"), 555, out _) && blockedStore.All().Length == 0,
            "failed durable grant does not enter memory and cannot spawn an uncommitted vehicle");

        string incomplete = Path.Combine(root, "vehicle-incomplete"); Directory.CreateDirectory(incomplete);
        File.WriteAllText(Path.Combine(incomplete, "doctor-vehicles.json"), "{\"Version\":1}");
        Assert(!new DoctorVehicleStore(incomplete, logs.Add).Writable,
            "incomplete vehicle document is protected instead of silently resetting ownership");
    }
}
