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
        private sealed class Document
        {
            public int Version { get; set; } = 1;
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
            bool future;
            var loaded = Read(path, out future);
            if (future) { Block("Unsupported vehicle schema."); return; }
            if (loaded != null) { data = loaded; return; }
            loaded = Read(path + ".bak", out future);
            if (loaded == null || future) { Block("No valid vehicle file or backup. Originals preserved."); return; }
            data = loaded;
            try
            {
                if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                File.Copy(path + ".bak", path);
                log("Vehicle store recovered from backup.");
            }
            catch (Exception error) { Block("Vehicle backup recovery failed: " + error.Message); }
        }

        internal DoctorVehicleRecord FindByOwner(string ownerId) => data.Vehicles
            .Where(x => x.OwnerId == (ownerId ?? string.Empty) && x.State != DoctorVehicleStates.Retired)
            .OrderBy(x => x.Id, StringComparer.Ordinal).Select(x => x.Copy()).FirstOrDefault();

        internal DoctorVehicleRecord FindById(string id) => data.Vehicles.FirstOrDefault(x => x.Id == id)?.Copy();
        internal DoctorVehicleRecord FindByToken(int token) => data.Vehicles.FirstOrDefault(x => x.OwnershipToken == token)?.Copy();
        internal DoctorVehicleRecord[] All() => data.Vehicles.Select(x => x.Copy()).ToArray();

        internal bool TryReserveInitial(string ownerId, int ownershipToken, out DoctorVehicleRecord vehicle)
        {
            vehicle = FindByOwner(ownerId);
            if (vehicle != null) return true;
            if (!ValidId(ownerId) || ownershipToken <= 0 || data.Vehicles.Any(x => x.OwnershipToken == ownershipToken))
            { Error = "Invalid doctor ID or vehicle ownership token."; return false; }
            var next = Copy();
            vehicle = DoctorVehicleRecord.ReservedBlista(ownerId, ownershipToken);
            next.Vehicles.Add(vehicle.Copy());
            if (!Commit(next)) { vehicle = null; return false; }
            return true;
        }

        internal bool Save(DoctorVehicleRecord vehicle)
        {
            if (vehicle == null || !vehicle.Valid()) { Error = "Vehicle record is invalid."; return false; }
            var next = Copy();
            int index = next.Vehicles.FindIndex(x => x.Id == vehicle.Id);
            if (index < 0 || next.Vehicles[index].OwnerId != vehicle.OwnerId ||
                next.Vehicles[index].OwnershipToken != vehicle.OwnershipToken)
            { Error = "Vehicle identity cannot be changed or added through Save."; return false; }
            next.Vehicles[index] = vehicle.Copy();
            return Commit(next);
        }

        // Deleted profiles retire records. The runtime may retain an occupied owned entity until it is safe to remove.
        internal bool RetireOwner(string ownerId)
        {
            var next = Copy();
            foreach (var item in next.Vehicles.Where(x => x.OwnerId == ownerId && x.State != DoctorVehicleStates.Retired))
            { item.PreviousState = item.State; item.State = DoctorVehicleStates.Retired; }
            return Commit(next);
        }

        internal bool RestoreRetiredOwner(string ownerId)
        {
            var next = Copy();
            foreach (var item in next.Vehicles.Where(x => x.OwnerId == ownerId && x.State == DoctorVehicleStates.Retired))
            { item.State = item.PreviousState; item.PreviousState = null; }
            return Commit(next);
        }

        internal bool RemoveRetired(string id)
        {
            var current = FindById(id);
            if (current == null) return true;
            if (current.State != DoctorVehicleStates.Retired) return false;
            var next = Copy(); next.Vehicles.RemoveAll(x => x.Id == id);
            return Commit(next);
        }

        private Document Copy() => new Document { Version = 1, Vehicles = data.Vehicles.Select(x => x.Copy()).ToList() };

        private Document Read(string source, out bool future)
        {
            future = false;
            try
            {
                if (!File.Exists(source)) return null;
                string text = File.ReadAllText(source, Encoding.UTF8);
                var fields = json.DeserializeObject(text) as Dictionary<string, object>;
                if (fields == null || !fields.TryGetValue("Version", out var version) || !(version is int)) return null;
                future = (int)version > 1;
                if (future || (int)version != 1 || !fields.TryGetValue("Vehicles", out var vehicles) ||
                    !(vehicles is System.Collections.IEnumerable)) return null;
                var value = json.Deserialize<Document>(text);
                if (value == null || value.Vehicles == null || value.Vehicles.Any(x => x == null || !x.Valid()) ||
                    value.Vehicles.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != value.Vehicles.Count ||
                value.Vehicles.Select(x => x.OwnershipToken).Distinct().Count() != value.Vehicles.Count ||
                value.Vehicles.Where(x => x.State != DoctorVehicleStates.Retired).Select(x => x.OwnerId)
                    .Distinct(StringComparer.Ordinal).Count() != value.Vehicles.Count(x => x.State != DoctorVehicleStates.Retired)) return null;
                return value;
            }
            catch (Exception error) { log("Vehicle read failed: " + error.Message); return null; }
        }

        private bool Commit(Document next)
        {
            if (!Writable) { Error = "Vehicle store is read-only."; return false; }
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
