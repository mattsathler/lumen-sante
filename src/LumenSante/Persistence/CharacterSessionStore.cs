using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    internal sealed class CharacterSessionStore
    {
        public sealed class Data
        {
            public int Version { get; set; } = 2;
            public Dictionary<string, long> GameTimeTicks { get; set; } = new Dictionary<string, long>();
            public string LastCharacterId { get; set; }
            public Dictionary<string, CharacterLocation> Positions { get; set; } = new Dictionary<string, CharacterLocation>();
        }

        private readonly string path;
        private readonly Action<string> log;
        private readonly JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 };
        private Data data;
        private bool writable = true;
        internal string LastCharacterId => data.LastCharacterId;

        internal CharacterSessionStore(string root, Action<string> log)
        {
            this.log = log;
            path = Path.Combine(root, "character-session.json");
            data = Load();
        }

        internal CharacterLocation GetLastPosition(string id)
        {
            CharacterLocation record;
            return !string.IsNullOrWhiteSpace(id) && data.Positions.TryGetValue(id, out record) && record != null && record.IsValid
                ? record.Copy() : null;
        }

        internal DateTime? GetGameTime(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !data.GameTimeTicks.TryGetValue(id, out long ticks)) return null;
            return new DateTime(ticks, DateTimeKind.Unspecified);
        }

        private static bool ValidTime(long ticks) => ticks >= TimeSpan.TicksPerDay &&
            ticks < DateTime.MaxValue.Date.Ticks && ticks % TimeSpan.TicksPerSecond == 0;

        internal bool SelectCharacter(string id, CharacterLocation location, DateTime? gameTime = null)
        {
            if (string.IsNullOrWhiteSpace(id) || location == null || !location.IsValid) return false;
            return Commit(id, location, true, gameTime);
        }

        internal bool SavePosition(string id, CharacterLocation location, DateTime? gameTime = null)
        {
            if (string.IsNullOrWhiteSpace(id) || location == null || !location.IsValid) return false;
            return Commit(id, location, false, gameTime);
        }

        internal bool SaveGameTime(string id, DateTime gameTime) =>
            !string.IsNullOrWhiteSpace(id) && data.Positions.ContainsKey(id) && Commit(id, null, false, gameTime);

        private Data Snapshot() => new Data
        {
            LastCharacterId = data.LastCharacterId,
            Positions = new Dictionary<string, CharacterLocation>(data.Positions),
            GameTimeTicks = new Dictionary<string, long>(data.GameTimeTicks)
        };

        private bool Commit(string id, CharacterLocation location, bool select, DateTime? gameTime)
        {
            if (!writable) return false;
            var next = Snapshot();
            if (select) next.LastCharacterId = id;
            if (location != null) next.Positions[id] = location.Copy();
            if (gameTime.HasValue)
            {
                var time = gameTime.Value;
                if (time.Kind != DateTimeKind.Unspecified || !ValidTime(time.Ticks)) return false;
                next.GameTimeTicks[id] = time.Ticks;
            }
            return Commit(next);
        }

        internal bool ForgetCharacter(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            var next = Snapshot();
            if (next.LastCharacterId == id) next.LastCharacterId = null;
            next.Positions.Remove(id);
            next.GameTimeTicks.Remove(id);
            return Commit(next);
        }

        private bool Commit(Data next)
        {
            if (!writable) return false;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] bytes = new UTF8Encoding(false).GetBytes(serializer.Serialize(next));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak", true);
                else File.Move(temporary, path);
                data = next; // In-memory selection changes only after durable commit.
                return true;
            }
            catch (Exception error)
            {
                log("Session save failed: " + error.Message);
                try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
                return false;
            }
        }

        private Data Load()
        {
            bool unsupported;
            Data loaded = Read(path, out unsupported);
            if (loaded != null) return loaded;
            // A newer valid schema is not corruption. Never downgrade it to an old backup.
            if (unsupported)
            {
                writable = false;
                log("Unsupported primary session version; preserving files, writes disabled.");
                return new Data();
            }
            loaded = Read(path + ".bak", out unsupported);
            if (loaded != null)
            {
                // Preserve corrupt primary for diagnosis and recover without rotating it over the valid backup.
                try
                {
                    if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                    File.Copy(path + ".bak", path);
                    log("Recovered session from backup.");
                }
                catch (Exception error) { writable = false; log("Backup recovery is read-only: " + error.Message); }
                return loaded;
            }
            if (File.Exists(path) || File.Exists(path + ".bak"))
            {
                writable = false;
                log("Session has no readable copy; preserving files, writes disabled.");
            }
            return new Data();
        }

        private Data Read(string source, out bool unsupported)
        {
            unsupported = false;
            try
            {
                if (!File.Exists(source)) return null;
                string json = File.ReadAllText(source, Encoding.UTF8);
                var fields = serializer.DeserializeObject(json) as Dictionary<string, object>;
                object version, positions, selection;
                if (fields == null || !fields.TryGetValue("Version", out version) || !(version is int)) return null;
                if ((int)version != 1 && (int)version != 2) { unsupported = true; return null; }
                if ((int)version == 2)
                {
                    if (!fields.TryGetValue("GameTimeTicks", out var raw) || !(raw is Dictionary<string, object> clocks)) return null;
                    foreach (var item in clocks)
                        if (string.IsNullOrWhiteSpace(item.Key) || !(item.Value is long ticks) || !ValidTime(ticks)) return null;
                }
                else if (fields.ContainsKey("GameTimeTicks")) return null;
                if (!fields.TryGetValue("Positions", out positions) || !(positions is Dictionary<string, object>) ||
                    !fields.TryGetValue("LastCharacterId", out selection) || (selection != null && !(selection is string))) return null;
                Data value = serializer.Deserialize<Data>(json);
                if (value == null || value.Positions == null || value.GameTimeTicks == null) return null;
                foreach (string id in value.GameTimeTicks.Keys)
                    if (!value.Positions.ContainsKey(id)) return null;
                foreach (var entry in (Dictionary<string, object>)positions)
                {
                    // Missing fields cannot silently become zero-valued coordinates on deserialization.
                    var coordinates = entry.Value as Dictionary<string, object>;
                    if (!CompleteLocation(coordinates)) value.Positions[entry.Key] = null;
                }
                return value;
            }
            catch (Exception error) { log("Session read failed: " + error.Message); return null; }
        }

        private static bool CompleteLocation(Dictionary<string, object> fields)
        {
            if (fields == null) return false;
            foreach (string name in new[] { "X", "Y", "Z", "Heading" })
            {
                object number;
                if (!fields.TryGetValue(name, out number) ||
                    !(number is int || number is long || number is double || number is decimal)) return false;
            }
            return true;
        }
    }
}
