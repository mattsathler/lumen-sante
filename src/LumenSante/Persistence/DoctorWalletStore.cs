using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    internal sealed class WalletHistoryEntry
    {
        internal string Id { get; set; }
        internal long Sequence { get; set; }
        internal DateTime TimestampUtc { get; set; }
        internal int Amount { get; set; }
        internal string Description { get; set; }
        internal string Origin { get; set; }
    }

    internal sealed class WalletReadSnapshot
    {
        internal bool Available { get; private set; }
        internal int Balance { get; private set; }
        internal string Error { get; private set; }
        internal IList<WalletHistoryEntry> Entries { get; private set; }

        internal static WalletReadSnapshot Unavailable(string error) => new WalletReadSnapshot
        {
            Available = false,
            Error = string.IsNullOrWhiteSpace(error) ? "Carteira indisponível." : error,
            Entries = new List<WalletHistoryEntry>()
        };

        internal static WalletReadSnapshot Create(int balance, IList<WalletHistoryEntry> entries) => new WalletReadSnapshot
        {
            Available = true,
            Balance = balance,
            Entries = entries ?? new List<WalletHistoryEntry>()
        };
    }

    internal sealed class DoctorWalletStore
    {
        private sealed class Document
        {
            public int Version { get; set; } = 2;
            public Dictionary<string, string> Primary { get; set; } = new Dictionary<string, string>();
            public Dictionary<string, int> Balances { get; set; } = new Dictionary<string, int>();
            public Dictionary<string, List<LedgerRecord>> Ledger { get; set; } = new Dictionary<string, List<LedgerRecord>>();
        }

        private sealed class LegacyDocument
        {
            public int Version { get; set; }
            public Dictionary<string, int> Balances { get; set; }
        }

        private sealed class LedgerRecord
        {
            public string Id { get; set; }
            public string CommandId { get; set; }
            public long Sequence { get; set; }
            public long UtcTicks { get; set; }
            public int Amount { get; set; }
            public string Description { get; set; }
            public string Origin { get; set; }

            public LedgerRecord Copy() => new LedgerRecord
            {
                Id = Id,
                CommandId = CommandId,
                Sequence = Sequence,
                UtcTicks = UtcTicks,
                Amount = Amount,
                Description = Description,
                Origin = Origin
            };
        }

        internal const int InitialBalance = 1000;
        private const int CurrentVersion = 2;
        private readonly string path;
        private readonly Action<string> log;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly Dictionary<string, WalletReadSnapshot> snapshotCache = new Dictionary<string, WalletReadSnapshot>();
        private Document data = new Document();
        private bool ledgerAvailable = true;
        internal string Error { get; private set; }
        internal bool Writable { get; private set; } = true;

        internal DoctorWalletStore(string directory, Action<string> log)
        {
            path = Path.Combine(directory, "doctor-wallets.json");
            this.log = log ?? (_ => { });
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return;

            bool future;
            bool migrated;
            var loaded = Read(path, out future, out migrated);
            if (future) { Block("Unsupported wallet schema."); return; }
            if (loaded != null)
            {
                data = loaded;
                if (migrated && !Commit(data))
                {
                    Writable = false;
                    ledgerAvailable = false;
                }
                return;
            }

            loaded = Read(path + ".bak", out future, out migrated);
            if (loaded == null || future) { Block("No valid wallet file or backup. Originals preserved."); return; }
            data = loaded;
            try
            {
                if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                File.Copy(path + ".bak", path);
            }
            catch (Exception error) { Block(error.Message); return; }

            if (migrated && !Commit(data))
            {
                Writable = false;
                ledgerAvailable = false;
            }
        }

        internal bool Ensure(string id)
        {
            if (!ValidId(id)) { Error = "Invalid doctor ID."; return false; }
            if (data.Balances.ContainsKey(id)) return true;

            var next = Copy();
            next.Balances.Add(id, InitialBalance);
            next.Ledger.Add(id, new List<LedgerRecord>
            {
                NewRecord(1, InitialBalance, "Saldo inicial", "account-opening", null)
            });
            return Commit(next);
        }

        internal bool TryGet(string id, out int balance) => data.Balances.TryGetValue(id ?? string.Empty, out balance);

        internal WalletReadSnapshot ReadSnapshot(string id)
        {
            if (!ledgerAvailable) return WalletReadSnapshot.Unavailable(Error ?? "Extrato indisponível.");
            if (string.IsNullOrEmpty(id) || !data.Balances.TryGetValue(id, out int balance) ||
                !data.Ledger.TryGetValue(id, out List<LedgerRecord> ledger))
                return WalletReadSnapshot.Unavailable(Error ?? "Carteira do médico indisponível.");
            if (snapshotCache.TryGetValue(id, out WalletReadSnapshot cached)) return cached;

            var entries = ledger.OrderByDescending(item => item.Sequence).Select(item => new WalletHistoryEntry
            {
                Id = item.Id,
                Sequence = item.Sequence,
                TimestampUtc = new DateTime(item.UtcTicks, DateTimeKind.Utc),
                Amount = item.Amount,
                Description = item.Description,
                Origin = item.Origin
            }).ToList();
            var snapshot = WalletReadSnapshot.Create(balance, entries);
            snapshotCache.Add(id, snapshot);
            return snapshot;
        }

        internal bool TryDebit(string id, int amount) => TryDebit(id, amount, "Débito", "gameplay", null);

        internal bool TryDebit(string id, int amount, string description, string origin, string commandId)
        {
            if (amount <= 0) return false;
            return TryPost(id, -amount, description, origin, commandId);
        }

        internal bool TryCredit(string id, int amount) => TryCredit(id, amount, "Crédito", "gameplay", null);

        internal bool TryCredit(string id, int amount, string description, string origin, string commandId)
        {
            if (amount <= 0) return false;
            return TryPost(id, amount, description, origin, commandId);
        }

        internal bool Delete(string id)
        {
            if (!data.Balances.ContainsKey(id ?? string.Empty)) return true;
            var next = Copy();
            next.Balances.Remove(id);
            next.Primary.Remove(id);
            next.Ledger.Remove(id);
            return Commit(next);
        }

        private bool TryPost(string id, int signedAmount, string description, string origin, string commandId)
        {
            if (!Writable || !ledgerAvailable || string.IsNullOrEmpty(id) ||
                !data.Balances.TryGetValue(id, out int balance) ||
                !ValidText(description, 120) || !ValidText(origin, 64) || !ValidCommandId(commandId) ||
                !data.Ledger.TryGetValue(id, out List<LedgerRecord> ledger)) return false;

            if (commandId != null)
            {
                var priorWallet = data.Ledger.FirstOrDefault(wallet =>
                    wallet.Value.Any(item => item.CommandId == commandId));
                if (priorWallet.Value != null)
                {
                    if (!string.Equals(priorWallet.Key, id, StringComparison.Ordinal)) return false;
                    var prior = priorWallet.Value.First(item => item.CommandId == commandId);
                    return prior.Amount == signedAmount && prior.Description == description && prior.Origin == origin;
                }
            }

            long updatedBalance = (long)balance + signedAmount;
            if (updatedBalance < 0 || updatedBalance > int.MaxValue) return false;

            long lastSequence = ledger.Count == 0 ? 0 : ledger.Max(item => item.Sequence);
            if (lastSequence == long.MaxValue) return false;
            long sequence = lastSequence + 1;
            var next = Copy();
            next.Balances[id] = (int)updatedBalance;
            next.Ledger[id].Add(NewRecord(sequence, signedAmount, description, origin, commandId));
            return Commit(next);
        }

        internal string Primary(string id) => data.Primary.TryGetValue(id, out var key) ? key : null;

        internal bool MarkHome(string id, string acquisition)
        {
            if (!data.Ledger.TryGetValue(id, out var entries) ||
                (acquisition != null && !entries.Any(e => e.Id == acquisition && e.Origin.StartsWith("estate/") && e.Amount < 0))) return false;
            var next = Copy();
            if (acquisition == null) next.Primary.Remove(id);
            else next.Primary[id] = acquisition;
            return Commit(next);
        }

        private Document Copy()
        {
            var copy = new Document { Version = CurrentVersion, Balances = new Dictionary<string, int>(data.Balances) };
            copy.Primary = new Dictionary<string, string>(data.Primary);
            foreach (var item in data.Ledger)
                copy.Ledger.Add(item.Key, item.Value.Select(record => record.Copy()).ToList());
            return copy;
        }

        private static LedgerRecord NewRecord(long sequence, int amount, string description, string origin, string commandId) =>
            new LedgerRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                CommandId = commandId,
                Sequence = sequence,
                UtcTicks = DateTime.UtcNow.Ticks,
                Amount = amount,
                Description = description,
                Origin = origin
            };

        private Document Read(string source, out bool future, out bool migrated)
        {
            future = false;
            migrated = false;
            try
            {
                if (!File.Exists(source)) return null;
                string text = File.ReadAllText(source, Encoding.UTF8);
                var raw = json.DeserializeObject(text) as Dictionary<string, object>;
                if (raw == null || !raw.TryGetValue("Version", out object versionValue) || !(versionValue is int)) return null;

                int version = (int)versionValue;
                future = version > CurrentVersion;
                if (future) return null;
                // A version-2 document without its required ledger is not a version-1 balance file.
                // Treat it as an unsupported shape so an older backup cannot silently replace it.
                if (version == CurrentVersion && !raw.ContainsKey("Ledger"))
                {
                    future = true;
                    return null;
                }
                if (version == 1)
                {
                    var legacy = json.Deserialize<LegacyDocument>(text);
                    if (legacy?.Balances == null || legacy.Balances.Any(item => !ValidId(item.Key) || item.Value < 0)) return null;
                    var upgraded = new Document();
                    foreach (var item in legacy.Balances)
                    {
                        upgraded.Balances.Add(item.Key, item.Value);
                        upgraded.Ledger.Add(item.Key, new List<LedgerRecord>
                        {
                            NewRecord(1, item.Value, "Saldo migrado", "migration", null)
                        });
                    }
                    migrated = true;
                    return upgraded;
                }

                if (version != CurrentVersion) return null;
                var value = json.Deserialize<Document>(text);
                if (!ValidDocument(value)) return null;
                return value;
            }
            catch (Exception error) { log("Wallet read: " + error.Message); return null; }
        }

        private static bool ValidDocument(Document value)
        {
            if (value == null || value.Version != CurrentVersion || value.Balances == null || value.Ledger == null) return false;
            if (value.Primary == null || value.Primary.Any(p => !value.Balances.ContainsKey(p.Key) || !ValidId(p.Value))) return false;
            if (value.Balances.Any(item => !ValidId(item.Key) || item.Value < 0)) return false;
            if (value.Ledger.Any(item => !ValidId(item.Key) || !value.Balances.ContainsKey(item.Key) || item.Value == null)) return false;
            if (value.Balances.Keys.Any(id => !value.Ledger.ContainsKey(id))) return false;

            var transactionIds = new HashSet<string>(StringComparer.Ordinal);
            var commandIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var wallet in value.Ledger)
            {
                if (wallet.Value.Count == 0)
                {
                    if (value.Balances[wallet.Key] != 0) return false;
                    continue;
                }
                var sequences = new HashSet<long>();
                decimal calculatedBalance = 0;
                foreach (var item in wallet.Value)
                {
                    if (item == null || !ValidId(item.Id) || !transactionIds.Add(item.Id) ||
                        item.Sequence <= 0 || !sequences.Add(item.Sequence) ||
                        item.UtcTicks <= DateTime.MinValue.Ticks || item.UtcTicks > DateTime.MaxValue.Ticks ||
                        !ValidText(item.Description, 120) || !ValidText(item.Origin, 64) ||
                        (item.Amount == 0 && item.Origin != "migration") || !ValidCommandId(item.CommandId)) return false;
                    if (item.CommandId != null && !commandIds.Add(item.CommandId)) return false;
                    calculatedBalance += item.Amount;
                }
                if (sequences.Min() != 1 || sequences.Max() != wallet.Value.Count ||
                    calculatedBalance != value.Balances[wallet.Key]) return false;
            }
            return true;
        }

        private bool Commit(Document next)
        {
            if (!Writable || !ledgerAvailable) return false;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(next));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak", true);
                else File.Move(temporary, path);
                data = next;
                snapshotCache.Clear();
                Error = null;
                return true;
            }
            catch (Exception error) { Error = error.Message; log("Wallet save: " + error); return false; }
        }

        private void Block(string reason)
        {
            Writable = false;
            ledgerAvailable = false;
            Error = reason;
            log(reason);
        }

        private static bool ValidText(string value, int maximumLength) =>
            !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength &&
            value.All(character => !char.IsControl(character));

        private static bool ValidCommandId(string id) =>
            id == null || (!string.IsNullOrWhiteSpace(id) && id.Length <= 128 && id.All(character => !char.IsControl(character)));

        private static bool ValidId(string id) => Guid.TryParse(id, out var parsed) && id == parsed.ToString("N");
    }
}
