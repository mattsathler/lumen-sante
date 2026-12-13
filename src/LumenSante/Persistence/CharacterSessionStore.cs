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
            public int Version { get; set; } = 1;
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

        internal bool SelectCharacter(string id, CharacterLocation location)
        {
            if (string.IsNullOrWhiteSpace(id) || location == null || !location.IsValid) return false;
            return Commit(id, location, true);
        }

        internal bool SavePosition(string id, CharacterLocation location)
        {
            if (string.IsNullOrWhiteSpace(id) || location == null || !location.IsValid) return false;
            return Commit(id, location, false);
        }

        private bool Commit(string id, CharacterLocation location, bool select)
        {
            if (!writable) return false;
            var next = new Data { LastCharacterId = select ? id : data.LastCharacterId,
                Positions = new Dictionary<string, CharacterLocation>(data.Positions) };
            next.Positions[id] = location.Copy();
            return Commit(next);
        }

        internal bool ForgetCharacter(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            var next = new Data { LastCharacterId = data.LastCharacterId == id ? null : data.LastCharacterId,
                Positions = new Dictionary<string, CharacterLocation>(data.Positions) };
            next.Positions.Remove(id);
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
                log("Session has no readable version-1 copy; preserving files, writes disabled.");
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
                if ((int)version != 1) { unsupported = true; return null; }
                if (!fields.TryGetValue("Positions", out positions) || !(positions is Dictionary<string, object>) ||
                    !fields.TryGetValue("LastCharacterId", out selection) || (selection != null && !(selection is string))) return null;
                Data value = serializer.Deserialize<Data>(json);
                if (value == null || value.Positions == null) return null;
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
