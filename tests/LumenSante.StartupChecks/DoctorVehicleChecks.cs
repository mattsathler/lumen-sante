using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LumenSante;
using LumenSante.Apps;
using LumenSante.Interface;
using LumenSante.Apps.Ride4u;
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
        public bool TrySpawn(DoctorVehicleRecord record, CharacterLocation location, bool repair, out DoctorVehicleRecord snapshot, out string error, int modelTimeoutMs = 0)
        {
            if (SpawnFails) { snapshot = null; error = SpawnFailure; return false; }
            snapshot = record.Copy(); snapshot.Location = location.Copy(); snapshot.State = DoctorVehicleStates.Available;
            if (repair) { snapshot.EngineHealth = snapshot.BodyHealth = 1000f; }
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
        public bool TryGetModificationOptions(DoctorVehicleRecord record, out LumenSante.Apps.Ride4u.Ride4uModOption[] options, out string error)
            => throw new NotSupportedException();
        public bool TrySetModification(DoctorVehicleRecord record, int type, bool toggle, int value, out string error)
            => throw new NotSupportedException();
        public bool TryRestoreSnapshot(DoctorVehicleRecord record, DoctorVehicleRecord snapshot, out string error)
        { Entities[record.OwnershipToken] = snapshot.Copy(); error = null; return true; }
        public bool EnsureBlip(DoctorVehicleRecord record, bool entityLoaded, string label) { BlipCount++; return true; }
        public void ClearBlip() { ClearBlipCount++; }
        public bool TryStartDelivery(DoctorVehicleRecord record, CharacterLocation target, out string error)
        { FocusUpdates++; error = null; return true; }
        public bool UpdateDelivery(CharacterLocation target, out bool arrived, out string error)
        { arrived = true; error = null; return false; }
        public void CancelDelivery() { FocusCancels++; }
        public string VehicleDisplayName(string modelName) => modelName;
        public bool IsAvailableModel(string modelName) => true;
        public int CurrentPlayerVehicleToken() => PlayerToken;
        public object CaptureDiagnostics(DoctorVehicleRecord record, string label) => new Dictionary<string, object>
        { ["EntityFound"] = Entities.ContainsKey(record.OwnershipToken), ["Label"] = label };
        internal void SetDestroyed(DoctorVehicleRecord record, bool occupied = false)
        { Destroyed = true; Occupied = occupied; }
        internal void RemoveEntity(DoctorVehicleRecord record) => Entities.Remove(record.OwnershipToken);
    }

    private static void Ride4uPreloadChecks(Ride4uService service)
    {
        string assets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LumenSante", "assets");
        int loads = 0;
        int thread = Environment.CurrentManagedThreadId;
        bool sameThread = true;
        var cache = new Ride4uCardCache<string>(assets, root, _ => { }, path =>
        {
            loads++;
            sameThread &= thread == Environment.CurrentManagedThreadId;
            return File.Exists(path) ? path : null;
        });
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!cache.CatalogReady && timer.Elapsed < TimeSpan.FromSeconds(20))
        {
            cache.Tick(service, null);
            System.Threading.Thread.Sleep(1);
        }
        var offers = service.Offers();
        int models = offers.Select(o => o.Model).Distinct().Count();
        Assert(cache.CatalogReady && sameThread && loads == models + 2 * offers.Length &&
            offers.All(o => cache.Photo(o.Model) != null && cache.Row(o.Id) != null),
            $"Ride4U preloads {models} photos and {offers.Length} offer cards before phone open, registering textures on the tick thread");
        int initialLoads = loads;
        string key = null;
        bool stable = true;
        for (int index = 0; index < offers.Length; index++)
        {
            var view = new Ride4uView(Ride4uTab.Store, offers, null, index, null, null,
                Math.Max(0, index - Ride4uView.Rows + 1));
            if (key == null) key = view.RenderKey;
            cache.Tick(service, view);
            stable &= view.RenderKey == key && cache.Counter(index, offers.Length) != null;
        }
        Assert(stable && initialLoads == loads, "Ride4U scroll reuses all catalog textures and the page background");
        using (var header = System.Drawing.Image.FromFile(Path.Combine(assets, "phone", "ride4u_header.png")))
        using (var page = Ride4uArtwork.Render(new Ride4uView(Ride4uTab.Store, offers, null, 0, null, null),
            header, new Dictionary<string, System.Drawing.Image>()))
        using (var g = System.Drawing.Graphics.FromImage(page))
        using (var border = Ride4uArtwork.SelectionBorder())
        {
            g.ScaleTransform(page.Width / 360f, page.Height / 700f);
            for (int i = 0; i < Ride4uView.Rows; i++)
            {
                int top = Ride4uView.ListTop + i * Ride4uView.RowPitch;
                using (var card = System.Drawing.Image.FromFile(cache.Row(offers[i].Id)))
                using (var photo = System.Drawing.Image.FromFile(cache.Photo(offers[i].Model)))
                {
                    g.DrawImage(card, Ride4uView.Inset, top, Ride4uView.Width, Ride4uView.RowHeight);
                    g.DrawImage(photo, 26, top + 8, 96, 56);
                    if (i == 0) g.DrawImage(border, Ride4uView.Inset, top, Ride4uView.Width, Ride4uView.RowHeight);
                }
            }
            page.Save(Path.Combine(root, "ride4u-catalog.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    private static void Ride4uPaymentChecks()
    {
        string directory = Path.Combine(root, "ride4u-payment");
        string id = Guid.NewGuid().ToString("N");
        var wallets = new DoctorWalletStore(directory, _ => { });
        var vehicles = new DoctorVehicleStore(directory, _ => { });
        Assert(wallets.Ensure(id) && wallets.TryCredit(id, 60600 - DoctorWalletStore.InitialBalance) &&
            vehicles.TryReserveInitial(id, 777, out _), "Ride4U payment fixture starts with $60,600 and a Blista");
        var inbox = new PhoneNotificationService();
        inbox.BeginSession(id);
        var service = new Ride4uService(vehicles, new FakeDoctorVehicleRuntime(),
            (owner, amount, text, command) => wallets.TryDebit(owner, amount, text, "ride4u", command),
            (owner, amount, text, command) => wallets.TryCredit(owner, amount, text, "ride4u", command),
            (_, vehicle, location, report) => false, owner => owner == id, inbox, null);
        Ride4uPreloadChecks(service);
        PhoneAppContext Context() => new PhoneAppContext(id, "Teste",
            PhoneWalletSnapshot.Create(wallets.ReadSnapshot(id).Balance, null), notifications: inbox, ride4u: service);
        using (var app = new Ride4uApp())
        {
            app.Open(Context());
            var usedView = (Ride4uView)app.View;
            bool usedCars = usedView.StoreCategory == Ride4uStoreCategory.UsedCars &&
                usedView.Offers.All(offer => offer.Used && !offer.Motorcycle);
            app.HandleInput(new PhoneAppInput(Ride4uView.StoreCategoryLeft + Ride4uView.StoreCategoryWidth + 10,
                Ride4uView.StoreCategoryTop + 10, 0));
            var newView = (Ride4uView)app.View;
            bool newCars = newView.StoreCategory == Ride4uStoreCategory.NewCars &&
                newView.Offers.All(offer => !offer.Used && !offer.Motorcycle);
            app.HandleInput(new PhoneAppInput(Ride4uView.StoreCategoryLeft + Ride4uView.StoreCategoryWidth * 2 + 10,
                Ride4uView.StoreCategoryTop + 10, 0));
            var motorcycleView = (Ride4uView)app.View;
            bool motorcycles = motorcycleView.StoreCategory == Ride4uStoreCategory.Motorcycles &&
                motorcycleView.Offers.Length == 8 && motorcycleView.Offers.All(offer => offer.Motorcycle);
            app.HandleInput(new PhoneAppInput(Ride4uView.StoreCategoryLeft + Ride4uView.StoreCategoryWidth + 10,
                Ride4uView.StoreCategoryTop + 10, 0));
            int oracle = Array.FindIndex(((Ride4uView)app.View).Offers, offer => offer.Model == "oracle");
            Assert(usedCars && newCars && motorcycles, "Ride4U store tabs separate used cars, new cars, and all motorcycles");
            for (int i = 0; i < oracle; i++) app.HandleInput(new PhoneAppInput(50, 200, 1));
            var buy = new PhoneAppInput(100, Ride4uView.ActionTop + 10, 0);
            var sell = new PhoneAppInput(250, Ride4uView.ActionTop + 10, 0);
            var confirm = new PhoneAppInput(250, PhoneModal.ButtonTop + 15, 0);
            app.HandleInput(buy);
            var view = (Ride4uView)app.View;
            Assert(view.SelectedOffer.Model == "oracle" && app.Dialogs.Current.Message.Contains("$400") &&
                inbox.ActiveCount == 0 && wallets.ReadSnapshot(id).Balance == 60600 && vehicles.All().Length == 1,
                "Oracle shows the $400 shortfall in a modal without a push or purchase");
            Assert(!app.HandleInput(buy) && !app.HandleInput(new PhoneAppInput(50, 200, 1)) &&
                !app.HandleInput(new PhoneAppInput(50, 630, 0)) && app.HandleInput(confirm),
                "modal blocks clicks and scrolling behind the alert until acknowledged");
            Assert(!service.Buy(id, view.SelectedOffer.Id, "test-refusal", out string refusal) &&
                refusal.Contains("cancelada") && vehicles.All().Length == 1,
                "Maze Bank refusal cancels the purchase without reporting a pending order");
            wallets.TryCredit(id, 400);
            app.Update(Context());
            app.HandleInput(buy);
            Assert(app.Dialogs.Current.Confirm != null && inbox.ActiveCount == 0 &&
                !app.HandleInput(new PhoneAppInput(180, PhoneModal.ButtonTop + 15, 0)) &&
                app.HandleInput(new PhoneAppInput(80, PhoneModal.ButtonTop + 15, 0)) &&
                app.Dialogs.Current == null && wallets.ReadSnapshot(id).Balance == 61000 && vehicles.All().Length == 1,
                "cancel and the button gap cannot authorize a purchase");
            app.HandleInput(buy);
            using (var modal = PhoneModalArtwork.Render(app.Dialogs.Current, app.Name))
                modal.Save(Path.Combine(root, "ride4u-confirm.png"), System.Drawing.Imaging.ImageFormat.Png);
            app.HandleInput(confirm);
            Assert(new DoctorWalletStore(directory, _ => { }).ReadSnapshot(id).Balance == 0 &&
                new DoctorVehicleStore(directory, _ => { }).All().Count(x => x.Model == "oracle" &&
                    x.State == DoctorVehicleStates.Reserved) == 1,
                "Oracle purchase at exact balance debits $61,000 and persists one vehicle");
            Assert(app.Dialogs.Current.Title == "Compra concluída" && app.Dialogs.Current.Message.Contains("oracle") &&
                inbox.ActiveCount == 0 && app.HandleInput(confirm) && app.TryOpenDestination("fleet"),
                "Ride4U displays one purchase receipt inside the app");
            app.HandleInput(new PhoneAppInput(80, Ride4uView.ListTop + Ride4uView.RowPitch + 10, 0));
            app.HandleInput(sell);
            Assert(app.Dialogs.Current.Destructive && vehicles.All().Length == 2, "sale requires explicit modal confirmation");
            app.HandleInput(confirm);
            service.Update(id, null, DateTime.UtcNow);
            Assert(inbox.ActiveCount == 0 && app.Dialogs.Current.Title == "Venda concluída" &&
                app.Dialogs.Current.Message.Contains("oracle") && wallets.ReadSnapshot(id).Balance > 0 &&
                vehicles.All().Length == 1 && app.Dialogs.Dismiss(), "credited sale uses a modal without duplicate pushes");
            Assert(!inbox.Push("different-doctor", "ride4u", "Serviço concluído", "Fixture", "fleet") && inbox.ActiveCount == 0,
                "a background receipt cannot reach another doctor's phone");
            var repair = vehicles.FindByOwner(id);
            var due = new DateTime(2026, 12, 19, 17, 0, 0);
            repair.PreviousState = repair.State;
            repair.State = DoctorVehicleStates.InService;
            repair.ServiceKind = "repair";
            repair.ServiceCommandId = "repair-test";
            repair.ServicePaid = true;
            repair.ServiceFee = Ride4uVehicle.RepairPrice;
            repair.ServiceDueTicks = due.Ticks;
            Assert(vehicles.Save(repair), "Ride4U schedules the workshop fixture");
            service.Update(id, null, due.AddMinutes(-1));
            Assert(inbox.ActiveCount == 0, "workshop never announces a repair before its deadline");
            service.Update(id, null, due);
            service.Update(id, null, due.AddMinutes(1));
            Assert(inbox.ActiveCount == 1 && inbox.Ordered.Single(n => n.Title == "Serviço concluído").Destination == "fleet",
                "workshop completion sends one push even after a repeated tick");
            inbox.BeginSession(null);
            app.Update(Context());
            app.TryOpenDestination("store");
            for (int i = 0; i < oracle; i++) app.HandleInput(new PhoneAppInput(50, 200, 1));
            app.HandleInput(buy);
            Assert(app.Dialogs.Current?.Message != null && inbox.ActiveCount == 0,
                "unavailable phone session retains modal payment feedback");
        }
        service.Dispose();
    }

    private static void DoctorVehicleChecks()
    {
        Ride4uPaymentChecks();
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
        anaCar.EngineHealth = 725.5f; anaCar.BodyHealth = 810.25f;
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
        Assert(!coordinator.RequestFleetDelivery(bia, biaCar.Id, player) && runtime.Entities.ContainsKey(222) && runtime.DeleteCount == 0,
            "blocked fixed recovery area refuses without deleting the previous owned entity");
        runtime.RecoverySpotFails = false;
        Assert(coordinator.RequestFleetDelivery(bia, biaCar.Id, player) && runtime.SpawnCount == 2 && runtime.DeleteCount == 1 &&
            reloaded.FindByOwner(bia).Id == biaCar.Id && reloaded.FindByOwner(bia).State == DoctorVehicleStates.Available &&
            reloaded.FindByOwner(bia).EngineHealth == 1000f && !coordinator.CanRecover(bia),
            "free recovery reuses the same vehicle identity, repairs it and cannot be repeated as a duplicate");
        coordinator.Update(bia, "Bia", player);

        runtime.Destroyed = false;
        bool simulatedLoss = coordinator.SimulateLoss(bia, "Bia");
        Assert(simulatedLoss && runtime.DeleteCount == 2 &&
            reloaded.FindByOwner(bia).State == DoctorVehicleStates.Lost && coordinator.CanRecover(bia),
            "diagnostic loss safely removes only the unoccupied token-owned entity and retains its record");
        Assert(coordinator.RequestFleetDelivery(bia, biaCar.Id, player) && runtime.SpawnCount == 3 && runtime.DeleteCount == 2 &&
            reloaded.FindByOwner(bia).State == DoctorVehicleStates.Available,
            "simulated loss completes through the normal free recovery flow");

        runtime.SetDestroyed(reloaded.FindByOwner(bia), occupied: true);
        coordinator.Update(bia, "Bia", player);
        Assert(!coordinator.RequestFleetDelivery(bia, biaCar.Id, player) && runtime.Entities.ContainsKey(222) && runtime.DeleteCount == 2,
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
        retry.RequestFleetDelivery(retryOwner, retryStore.ActiveVehicleId(retryOwner), player); // Ride4U retry path for a reservation that exhausted its spot attempts.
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
            ownershipRuntime.SpawnCount == 0 && !ownershipCoordinator.RequestFleetDelivery(ownershipOwner, ownershipStore.ActiveVehicleId(ownershipOwner), player),
            "ownership registration failure blocks unsafe spawn and reports retry unavailable");
        ownershipRuntime.OwnershipReady = true;
        ownershipCoordinator.Update(ownershipOwner, "Ownership", player);
        Assert(ownershipStore.FindByOwner(ownershipOwner)?.State == DoctorVehicleStates.Available && ownershipRuntime.SpawnCount == 1,
            "reserved initial vehicle materializes after ownership registration recovers");
        var first = ownershipStore.FindByOwner(ownershipOwner);
        var used = DoctorVehicleRecord.ReservedBlista(ownershipOwner, 333);
        used.Id = Guid.NewGuid().ToString("N");
        used.EngineHealth = 612;
        Assert(ownershipStore.AddVehicle(used, false) &&
            ownershipCoordinator.RequestFleetDelivery(ownershipOwner, first.Id, player) &&
            ownershipRuntime.SpawnCount == 1 && ownershipRuntime.FocusUpdates == 0,
            "a vehicle within 75 metres stays where it is without starting a driver delivery");
        var outsideDeliveryRange = player.Copy();
        outsideDeliveryRange.X += 76;
        ownershipRuntime.Entities[first.OwnershipToken].Location = outsideDeliveryRange;
        Assert(ownershipCoordinator.RequestFleetDelivery(ownershipOwner, first.Id, player) &&
            ownershipRuntime.FocusUpdates == 1 &&
            !ownershipCoordinator.RequestFleetDelivery(ownershipOwner, used.Id, player),
            "Buscar reuses the active vehicle and blocks a second delivery until arrival");
        ownershipCoordinator.Update(ownershipOwner, "Ownership", player);
        ownershipRuntime.Occupied = true;
        Assert(!ownershipCoordinator.RequestFleetDelivery(ownershipOwner, used.Id, player),
            "Usar refuses to remove an occupied vehicle");
        ownershipRuntime.Occupied = false;
        ownershipRuntime.SpawnFails = true;
        Assert(!ownershipCoordinator.RequestFleetDelivery(ownershipOwner, used.Id, player) &&
            ownershipRuntime.Entities.ContainsKey(first.OwnershipToken) && ownershipStore.ActiveVehicleId(ownershipOwner) == first.Id,
            "failed delivery keeps the original vehicle active and present");
        ownershipRuntime.SpawnFails = false;
        ownershipRuntime.Entities[first.OwnershipToken].BodyHealth = 580;
        Assert(ownershipCoordinator.RequestFleetDelivery(ownershipOwner, used.Id, player) &&
            ownershipRuntime.Entities.Count == 1 && ownershipRuntime.Entities[333].EngineHealth == 612 &&
            ownershipRuntime.FocusUpdates == 2 && ownershipStore.FindById(first.Id).BodyHealth == 580 &&
            new DoctorVehicleStore(ownershipDirectory, logs.Add).ActiveVehicleId(ownershipOwner) == used.Id,
            "Usar checkpoints and removes the old vehicle, dispatches the used car without repairs and persists selection");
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

        const string future = "{\"Version\":4,\"Doctors\":[]}";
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
