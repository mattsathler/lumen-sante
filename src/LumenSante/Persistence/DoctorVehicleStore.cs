using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using LumenSante.Characters;

namespace LumenSante.Persistence
{
    internal static class DoctorVehicleStates
    {
        internal const string Reserved = "Reserved";
        internal const string Available = "Available";
        internal const string Lost = "Lost";
        internal const string Destroyed = "Destroyed";
        internal const string Retired = "Retired";
    }

    internal sealed class DoctorVehicleRecord
    {
        public string Id { get; set; }
        public string OwnerId { get; set; }
        public string Model { get; set; }
        public int OwnershipToken { get; set; }
        public string State { get; set; }
        public string PreviousState { get; set; }
        public CharacterLocation Location { get; set; }
        public string Plate { get; set; }
        public int PlateStyle { get; set; }
        public int PrimaryColor { get; set; }
        public int SecondaryColor { get; set; }
        public int PearlescentColor { get; set; }
        public int RimColor { get; set; }
        public int WheelType { get; set; }
        public int WindowTint { get; set; }
        public int Livery { get; set; }
        public int[] ModIndices { get; set; }
        public bool[] ModVariations { get; set; }
        public bool[] ToggleMods { get; set; }
        public bool HasCustomPrimary { get; set; }
        public int CustomPrimaryRed { get; set; }
        public int CustomPrimaryGreen { get; set; }
        public int CustomPrimaryBlue { get; set; }
        public bool HasCustomSecondary { get; set; }
        public int CustomSecondaryRed { get; set; }
        public int CustomSecondaryGreen { get; set; }
        public int CustomSecondaryBlue { get; set; }
        public float EngineHealth { get; set; }
        public float BodyHealth { get; set; }
        public float TankHealth { get; set; }

        internal DoctorVehicleRecord Copy() => new DoctorVehicleRecord
        {
            Id = Id, OwnerId = OwnerId, Model = Model, OwnershipToken = OwnershipToken, State = State, PreviousState = PreviousState,
            Location = Location?.Copy(), Plate = Plate, PlateStyle = PlateStyle, PrimaryColor = PrimaryColor,
            SecondaryColor = SecondaryColor, PearlescentColor = PearlescentColor, RimColor = RimColor,
            WheelType = WheelType, WindowTint = WindowTint, Livery = Livery,
            ModIndices = ModIndices == null ? null : (int[])ModIndices.Clone(),
            ModVariations = ModVariations == null ? null : (bool[])ModVariations.Clone(),
            ToggleMods = ToggleMods == null ? null : (bool[])ToggleMods.Clone(),
            HasCustomPrimary = HasCustomPrimary, CustomPrimaryRed = CustomPrimaryRed,
            CustomPrimaryGreen = CustomPrimaryGreen, CustomPrimaryBlue = CustomPrimaryBlue,
            HasCustomSecondary = HasCustomSecondary, CustomSecondaryRed = CustomSecondaryRed,
            CustomSecondaryGreen = CustomSecondaryGreen, CustomSecondaryBlue = CustomSecondaryBlue,
            EngineHealth = EngineHealth, BodyHealth = BodyHealth, TankHealth = TankHealth
        };

        internal bool Valid(bool allowRetired = true)
        {
            bool validLocation = Location != null && Location.IsValid;
            return Guid.TryParse(Id, out var id) && Id == id.ToString("N") &&
                Guid.TryParse(OwnerId, out var owner) && OwnerId == owner.ToString("N") &&
                !string.IsNullOrWhiteSpace(Model) && Model.Length <= 64 && Model.All(c => char.IsLetterOrDigit(c) || c == '_') &&
                OwnershipToken > 0 &&
                (State == DoctorVehicleStates.Reserved && Location == null ||
                 State == DoctorVehicleStates.Available && validLocation ||
                 State == DoctorVehicleStates.Lost && validLocation ||
                 State == DoctorVehicleStates.Destroyed && validLocation ||
                 allowRetired && State == DoctorVehicleStates.Retired &&
                    (PreviousState == DoctorVehicleStates.Reserved && Location == null ||
                     (PreviousState == DoctorVehicleStates.Available || PreviousState == DoctorVehicleStates.Lost || PreviousState == DoctorVehicleStates.Destroyed) && validLocation)) &&
                (Plate == null || Plate.Length <= 8) && PlateStyle >= 0 && PlateStyle < 16 &&
                PrimaryColor >= 0 && PrimaryColor < 256 && SecondaryColor >= 0 && SecondaryColor < 256 &&
                PearlescentColor >= 0 && PearlescentColor < 256 && RimColor >= 0 && RimColor < 256 &&
                WheelType >= 0 && WheelType < 32 && WindowTint >= 0 && WindowTint < 16 &&
                Livery >= -1 && Livery < 256 && ModIndices != null && ModIndices.Length == 50 &&
                ModIndices.All(x => x >= -1 && x < 10000) && ModVariations != null && ModVariations.Length == 50 &&
                ToggleMods != null && ToggleMods.Length == 6 &&
                ColorChannel(CustomPrimaryRed) && ColorChannel(CustomPrimaryGreen) && ColorChannel(CustomPrimaryBlue) &&
                ColorChannel(CustomSecondaryRed) && ColorChannel(CustomSecondaryGreen) && ColorChannel(CustomSecondaryBlue) &&
                Finite(EngineHealth) && EngineHealth >= -4000 && EngineHealth <= 1000 &&
                Finite(BodyHealth) && BodyHealth >= 0 && BodyHealth <= 1000 &&
                Finite(TankHealth) && TankHealth >= -4000 && TankHealth <= 1000;
        }

        private static bool ColorChannel(int value) => value >= 0 && value <= 255;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static DoctorVehicleRecord ReservedBlista(string ownerId, int token) => new DoctorVehicleRecord
        {
            Id = Guid.NewGuid().ToString("N"), OwnerId = ownerId, Model = "blista", OwnershipToken = token,
            State = DoctorVehicleStates.Reserved, PlateStyle = 0, Livery = -1,
            ModIndices = Enumerable.Repeat(-1, 50).ToArray(), ModVariations = new bool[50],
            ToggleMods = new bool[6], BodyHealth = 1000, EngineHealth = 1000, TankHealth = 1000
        };
    }

    internal sealed class DoctorVehicleStore
    {
        private sealed class OwnerVehicles
        {
            public string OwnerId { get; set; }
            public string ActiveVehicleId { get; set; }
            public List<DoctorVehicleRecord> Vehicles { get; set; } = new List<DoctorVehicleRecord>();
        }

        private sealed class Document
        {
            public int Version { get; set; } = 2;
            public List<OwnerVehicles> Doctors { get; set; } = new List<OwnerVehicles>();
        }

        private sealed class LegacyDocument
        {
            public int Version { get; set; }
            public List<DoctorVehicleRecord> Vehicles { get; set; } = new List<DoctorVehicleRecord>();
        }

        private readonly string path;
        private readonly Action<string> log;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };
        private Document data = new Document();
        internal string Error { get; private set; }
        internal bool Writable { get; private set; } = true;

        internal DoctorVehicleStore(string directory, Action<string> log)
        {
            path = Path.Combine(directory, "doctor-vehicles.json");
            this.log = log;
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return;
            bool future, migrated;
            var loaded = Read(path, out future, out migrated);
            if (future) { Block("Unsupported vehicle schema."); return; }
            if (loaded != null)
            {
                data = loaded;
                if (migrated && !Commit(Copy()))
                { Writable = false; log("Vehicle collection migration could not be persisted; the original file is preserved and the store is read-only."); }
                return;
            }
            loaded = Read(path + ".bak", out future, out migrated);
            if (loaded == null || future) { Block("No valid vehicle file or backup. Originals preserved."); return; }
            data = loaded;
            try
            {
                if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                File.Copy(path + ".bak", path);
                log("Vehicle store recovered from backup.");
                if (migrated && !Commit(Copy()))
                { Writable = false; log("Recovered vehicle collection migration could not be persisted; the store is read-only."); }
            }
            catch (Exception error) { Block("Vehicle backup recovery failed: " + error.Message); }
        }

        internal DoctorVehicleRecord FindByOwner(string ownerId)
        {
            var owner = FindOwner(data, ownerId);
            return owner == null ? null : owner.Vehicles.FirstOrDefault(x =>
                x.Id == owner.ActiveVehicleId && x.State != DoctorVehicleStates.Retired)?.Copy();
        }

        internal string ActiveVehicleId(string ownerId) => FindOwner(data, ownerId)?.ActiveVehicleId;

        internal DoctorVehicleRecord[] FindAllByOwner(string ownerId) => FindOwner(data, ownerId)?.Vehicles
            .Select(x => x.Copy()).ToArray() ?? new DoctorVehicleRecord[0];

        internal DoctorVehicleRecord FindById(string id) => data.Doctors.SelectMany(x => x.Vehicles).FirstOrDefault(x => x.Id == id)?.Copy();
        internal DoctorVehicleRecord FindByToken(int token) => data.Doctors.SelectMany(x => x.Vehicles).FirstOrDefault(x => x.OwnershipToken == token)?.Copy();
        internal DoctorVehicleRecord[] All() => data.Doctors.SelectMany(x => x.Vehicles).Select(x => x.Copy()).ToArray();

        internal bool TryReserveInitial(string ownerId, int ownershipToken, out DoctorVehicleRecord vehicle)
        {
            vehicle = FindByOwner(ownerId);
            if (vehicle != null) return true;
            if (!ValidId(ownerId) || ownershipToken <= 0 || data.Doctors.SelectMany(x => x.Vehicles).Any(x => x.OwnershipToken == ownershipToken))
            { Error = "Invalid doctor ID or vehicle ownership token."; return false; }
            var next = Copy();
            vehicle = DoctorVehicleRecord.ReservedBlista(ownerId, ownershipToken);
            var owner = FindOwner(next, ownerId);
            if (owner == null)
            {
                owner = new OwnerVehicles { OwnerId = ownerId };
                next.Doctors.Add(owner);
            }
            owner.Vehicles.Add(vehicle.Copy());
            owner.ActiveVehicleId = vehicle.Id;
            if (!Commit(next)) { vehicle = null; return false; }
            return true;
        }

        internal bool AddVehicle(DoctorVehicleRecord vehicle, bool makeActive)
        {
            if (vehicle == null || !vehicle.Valid() || !ValidId(vehicle.OwnerId))
            { Error = "Vehicle record is invalid."; return false; }
            var next = Copy();
            if (next.Doctors.SelectMany(x => x.Vehicles).Any(x => x.Id == vehicle.Id || x.OwnershipToken == vehicle.OwnershipToken))
            { Error = "Vehicle identity or ownership token already exists."; return false; }
            var owner = FindOwner(next, vehicle.OwnerId);
            if (owner == null)
            {
                owner = new OwnerVehicles { OwnerId = vehicle.OwnerId };
                next.Doctors.Add(owner);
            }
            owner.Vehicles.Add(vehicle.Copy());
            if (makeActive || string.IsNullOrEmpty(owner.ActiveVehicleId)) owner.ActiveVehicleId = vehicle.Id;
            return Commit(next);
        }

        internal bool SetActiveVehicle(string ownerId, string vehicleId)
        {
            var next = Copy();
            var owner = FindOwner(next, ownerId);
            if (owner == null || !owner.Vehicles.Any(x => x.Id == vehicleId && x.State != DoctorVehicleStates.Retired))
            { Error = "Active vehicle must belong to the doctor and cannot be retired."; return false; }
            owner.ActiveVehicleId = vehicleId;
            return Commit(next);
        }

        internal bool Save(DoctorVehicleRecord vehicle)
        {
            if (vehicle == null || !vehicle.Valid()) { Error = "Vehicle record is invalid."; return false; }
            var next = Copy();
            var owner = FindOwner(next, vehicle.OwnerId);
            int index = owner?.Vehicles.FindIndex(x => x.Id == vehicle.Id) ?? -1;
            if (index < 0 || owner.Vehicles[index].OwnershipToken != vehicle.OwnershipToken)
            { Error = "Vehicle identity cannot be changed or added through Save."; return false; }
            owner.Vehicles[index] = vehicle.Copy();
            return Commit(next);
        }

        // Deleted profiles retire records. The runtime may retain an occupied owned entity until it is safe to remove.
        internal bool RetireOwner(string ownerId)
        {
            var next = Copy();
            var owner = FindOwner(next, ownerId);
            if (owner == null) return true;
            foreach (var item in owner.Vehicles.Where(x => x.State != DoctorVehicleStates.Retired))
            { item.PreviousState = item.State; item.State = DoctorVehicleStates.Retired; }
            owner.ActiveVehicleId = null;
            return Commit(next);
        }

        internal bool RestoreRetiredOwner(string ownerId)
        {
            var next = Copy();
            var owner = FindOwner(next, ownerId);
            if (owner == null) return true;
            foreach (var item in owner.Vehicles.Where(x => x.State == DoctorVehicleStates.Retired))
            { item.State = item.PreviousState; item.PreviousState = null; }
            if (string.IsNullOrEmpty(owner.ActiveVehicleId))
                owner.ActiveVehicleId = owner.Vehicles.FirstOrDefault(x => x.State != DoctorVehicleStates.Retired)?.Id;
            return Commit(next);
        }

        internal bool RemoveRetired(string id)
        {
            var current = FindById(id);
            if (current == null) return true;
            if (current.State != DoctorVehicleStates.Retired) return false;
            var next = Copy();
            var owner = FindOwner(next, current.OwnerId);
            owner.Vehicles.RemoveAll(x => x.Id == id);
            if (owner.ActiveVehicleId == id || string.IsNullOrEmpty(owner.ActiveVehicleId))
                owner.ActiveVehicleId = owner.Vehicles.FirstOrDefault(x => x.State != DoctorVehicleStates.Retired)?.Id;
            if (owner.Vehicles.Count == 0) next.Doctors.Remove(owner);
            return Commit(next);
        }

        private Document Copy() => new Document
        {
            Version = 2,
            Doctors = data.Doctors.Select(x => new OwnerVehicles
            {
                OwnerId = x.OwnerId, ActiveVehicleId = x.ActiveVehicleId,
                Vehicles = x.Vehicles.Select(vehicle => vehicle.Copy()).ToList()
            }).ToList()
        };

        private Document Read(string source, out bool future, out bool migrated)
        {
            future = false; migrated = false;
            try
            {
                if (!File.Exists(source)) return null;
                string text = File.ReadAllText(source, Encoding.UTF8);
                var fields = json.DeserializeObject(text) as Dictionary<string, object>;
                if (fields == null || !fields.TryGetValue("Version", out var version) || !(version is int)) return null;
                future = (int)version > 2;
                if (future) return null;
                if ((int)version == 1)
                {
                    if (!fields.TryGetValue("Vehicles", out var vehicles) || !(vehicles is System.Collections.IEnumerable)) return null;
                    var legacy = json.Deserialize<LegacyDocument>(text);
                    if (legacy?.Vehicles == null || legacy.Vehicles.Any(x => x == null || !x.Valid()) ||
                        legacy.Vehicles.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != legacy.Vehicles.Count ||
                        legacy.Vehicles.Select(x => x.OwnershipToken).Distinct().Count() != legacy.Vehicles.Count ||
                        legacy.Vehicles.Where(x => x.State != DoctorVehicleStates.Retired).GroupBy(x => x.OwnerId)
                            .Any(group => group.Count() > 1)) return null;
                    migrated = true;
                    return new Document
                    {
                        Version = 2,
                        Doctors = legacy.Vehicles.GroupBy(x => x.OwnerId).Select(group => new OwnerVehicles
                        {
                            OwnerId = group.Key,
                            ActiveVehicleId = group.FirstOrDefault(x => x.State != DoctorVehicleStates.Retired)?.Id,
                            Vehicles = group.Select(x => x.Copy()).ToList()
                        }).ToList()
                    };
                }

                if ((int)version != 2 || !fields.TryGetValue("Doctors", out var doctors) ||
                    !(doctors is System.Collections.IEnumerable)) return null;
                var value = json.Deserialize<Document>(text);
                if (!ValidDocument(value)) return null;
                return value;
            }
            catch (Exception error) { log("Vehicle read failed: " + error.Message); return null; }
        }

        private static bool ValidDocument(Document value)
        {
            if (value == null || value.Version != 2 || value.Doctors == null) return false;
            if (value.Doctors.Any(x => x == null || !ValidId(x.OwnerId) || x.Vehicles == null)) return false;
            if (value.Doctors.Select(x => x.OwnerId).Distinct(StringComparer.Ordinal).Count() != value.Doctors.Count) return false;
            var all = value.Doctors.SelectMany(x => x.Vehicles).ToArray();
            if (all.Any(x => x == null || !x.Valid()) ||
                all.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != all.Length ||
                all.Select(x => x.OwnershipToken).Distinct().Count() != all.Length) return false;
            foreach (var owner in value.Doctors)
            {
                if (owner.Vehicles.Any(x => x.OwnerId != owner.OwnerId)) return false;
                var active = owner.Vehicles.Where(x => x.State != DoctorVehicleStates.Retired).ToArray();
                if (active.Length == 0)
                {
                    if (!string.IsNullOrEmpty(owner.ActiveVehicleId)) return false;
                }
                else if (string.IsNullOrEmpty(owner.ActiveVehicleId) ||
                    active.Count(x => x.Id == owner.ActiveVehicleId) != 1) return false;
            }
            return true;
        }

        private static OwnerVehicles FindOwner(Document document, string ownerId) => document?.Doctors?
            .FirstOrDefault(x => x.OwnerId == (ownerId ?? string.Empty));

        private bool Commit(Document next)
        {
            if (!Writable) { Error = "Vehicle store is read-only."; return false; }
            next.Version = 2;
            if (!ValidDocument(next)) { Error = "Vehicle collection invariant failed."; return false; }
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] bytes = new UTF8Encoding(false).GetBytes(json.Serialize(next));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak", true);
                else File.Move(temporary, path);
                data = next; Error = null;
                return true;
            }
            catch (Exception error)
            {
                Error = error.Message; log("Vehicle save failed: " + error);
                try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
                return false;
            }
        }

        private void Block(string reason) { Writable = false; Error = reason; log(reason); }
        private static bool ValidId(string id) => Guid.TryParse(id, out var parsed) && id == parsed.ToString("N");
    }
}
