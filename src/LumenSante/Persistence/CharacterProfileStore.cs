using System;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using LumenSante.Characters;

namespace LumenSante.Persistence
{
    internal sealed class CharacterProfileStore
    {
        public sealed class Document
        {
            public int Version { get; set; }
            public List<CharacterProfile> Profiles { get; set; }
        }
        private readonly string path;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };
        private Document data = new Document { Version = 1, Profiles = new List<CharacterProfile>() };
        private readonly Action<string> log;
        internal bool Writable { get; private set; } = true;
        internal string Error { get; private set; }
        internal CharacterProfileStore(string directory, Action<string> log)
        {
            this.log = log;
            path = Path.Combine(directory, "characters.json");
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return;
            bool future;
            Document loaded = Read(path, out future);
            if (future) { Block("Unsupported character schema."); return; }
            if (loaded != null) { data = loaded; return; }
            loaded = Read(path + ".bak", out future);
            if (loaded == null) { Block("No valid character file or backup. Originals preserved."); return; }
            data = loaded;
            try
            {
                if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                File.Copy(path + ".bak", path);
            }
            catch (Exception error) { Block(error.Message); }
        }

        internal CharacterProfile Copy(CharacterProfile value) => value == null ? null : json.Deserialize<CharacterProfile>(json.Serialize(value));
        internal CharacterProfile Find(string id) => Copy(data.Profiles.FirstOrDefault(x => x.Id == id));
        internal DateTime? CreatedUtc(string id)
        {
            long ticks = data.Profiles.FirstOrDefault(x => x.Id == id)?.CreatedUtcTicks ?? 0;
            return ticks > 0 && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : (DateTime?)null;
        }
        internal CharacterProfile[] All() => data.Profiles.Select(Copy).ToArray();
        internal bool Save(CharacterProfile profile)
        {
            if (profile == null || !profile.Valid()) { Error = "Nome ou aparência inválidos."; return false; }
            var next = new Document { Version = 1, Profiles = data.Profiles.Where(x => x.Id != profile.Id).Select(Copy).ToList() };
            var saved = Copy(profile);
            saved.CreatedUtcTicks = data.Profiles.FirstOrDefault(x => x.Id == profile.Id)?.CreatedUtcTicks ?? DateTime.UtcNow.Ticks;
            next.Profiles.Add(saved);
            return Commit(next);
        }
        internal bool Delete(string id)
        {
            if (!data.Profiles.Any(x => x.Id == id)) return false;
            return Commit(new Document { Version = 1, Profiles = data.Profiles.Where(x => x.Id != id).Select(Copy).ToList() });
        }

        private Document Read(string source, out bool future)
        {
            future = false;
            try
            {
                if (!File.Exists(source)) return null;
                string text = File.ReadAllText(source, Encoding.UTF8);
                var raw = json.DeserializeObject(text) as Dictionary<string, object>;
                if (raw == null || !raw.TryGetValue("Version", out var version) || !(version is int number)) return null;
                future = number > 1;
                if (future || number != 1) return null;
                var value = json.Deserialize<Document>(text);
                if (value == null) return null;
                if (raw == null || !raw.TryGetValue("Profiles", out var entries) || !(entries is IEnumerable records)) return null;
                foreach (var entry in records)
                {
                    var profile = entry as Dictionary<string, object>;
                    if (profile == null || !profile.TryGetValue("Spawn", out var spawn) ||
                        !(spawn is Dictionary<string, object> location) ||
                        !new[] { "X", "Y", "Z", "Heading" }.All(key => location.TryGetValue(key, out var coordinate) &&
                            (coordinate is int || coordinate is long || coordinate is double || coordinate is decimal))) return null;
                    if (!profile.TryGetValue("Appearance", out var appearance) ||
                        !(appearance is Dictionary<string, object> fields) ||
                        !typeof(CharacterAppearance).GetProperties().All(p => fields.TryGetValue(p.Name, out var field) && field != null)) return null;
                }
                return value.Version == 1 && value.Profiles != null && value.Profiles.All(x => x != null && x.Valid()) &&
                    value.Profiles.Select(x => x.Id).Distinct().Count() == value.Profiles.Count ? value : null;
            }
            catch (Exception error) { log("Character read: " + error.Message); return null; }
        }
        private bool Commit(Document next)
        {
            if (!Writable) return false;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(next));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak", true);
                else File.Move(temporary, path);
                data = next; Error = null;
                return true;
            }
            catch (Exception error) { Error = error.Message; log("Character save: " + error); return false; }
        }
        private void Block(string reason) { Writable = false; Error = reason; log(reason); }
    }
}
