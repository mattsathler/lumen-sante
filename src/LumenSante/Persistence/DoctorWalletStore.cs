using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    internal sealed class DoctorWalletStore
    {
        private sealed class Document
        {
            public int Version { get; set; } = 1;
            public Dictionary<string, int> Balances { get; set; } = new Dictionary<string, int>();
        }

        internal const int InitialBalance = 1000;
        private readonly string path;
        private readonly Action<string> log;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private Document data = new Document();
        internal string Error { get; private set; }
        internal bool Writable { get; private set; } = true;

        internal DoctorWalletStore(string directory, Action<string> log)
        {
            path = Path.Combine(directory, "doctor-wallets.json");
            this.log = log;
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return;
            bool future;
            var loaded = Read(path, out future);
            if (future) { Block("Unsupported wallet schema."); return; }
            if (loaded != null) { data = loaded; return; }
            loaded = Read(path + ".bak", out future);
            if (loaded == null || future) { Block("No valid wallet file or backup. Originals preserved."); return; }
            data = loaded;
            try
            {
                if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                File.Copy(path + ".bak", path);
            }
            catch (Exception error) { Block(error.Message); }
        }

        internal bool Ensure(string id)
        {
            if (!ValidId(id)) { Error = "Invalid doctor ID."; return false; }
            if (data.Balances.ContainsKey(id)) return true;
            var next = Copy(); next.Balances.Add(id, InitialBalance);
            return Commit(next);
        }

        internal bool TryGet(string id, out int balance) => data.Balances.TryGetValue(id ?? "", out balance);

        internal bool TryDebit(string id, int amount)
        {
            if (amount <= 0 || !TryGet(id, out int balance) || balance < amount) return false;
            var next = Copy(); next.Balances[id] = balance - amount;
            return Commit(next);
        }

        internal bool TryCredit(string id, int amount)
        {
            if (amount <= 0 || !TryGet(id, out int balance) || balance > int.MaxValue - amount) return false;
            var next = Copy(); next.Balances[id] = balance + amount;
            return Commit(next);
        }

        internal bool Delete(string id)
        {
            if (!data.Balances.ContainsKey(id ?? "")) return true;
            var next = Copy(); next.Balances.Remove(id);
            return Commit(next);
        }

        private Document Copy() => new Document { Balances = new Dictionary<string, int>(data.Balances) };

        private Document Read(string source, out bool future)
        {
            future = false;
            try
            {
                if (!File.Exists(source)) return null;
                string text = File.ReadAllText(source, Encoding.UTF8);
                var raw = json.DeserializeObject(text) as Dictionary<string, object>;
                if (raw == null || !raw.TryGetValue("Version", out var version) || !(version is int) ||
                    !raw.TryGetValue("Balances", out var balances) || !(balances is Dictionary<string, object>)) return null;
                var value = json.Deserialize<Document>(text);
                if (value == null) return null;
                future = value.Version > 1;
                return value.Version == 1 && value.Balances != null &&
                    value.Balances.All(x => ValidId(x.Key) && x.Value >= 0) ? value : null;
            }
            catch (Exception error) { log("Wallet read: " + error.Message); return null; }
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
            catch (Exception error) { Error = error.Message; log("Wallet save: " + error); return false; }
        }

        private void Block(string reason) { Writable = false; Error = reason; log(reason); }

        private static bool ValidId(string id) => Guid.TryParse(id, out var parsed) && id == parsed.ToString("N");
    }
}
