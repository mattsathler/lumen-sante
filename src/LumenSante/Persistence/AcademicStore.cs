using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using LumenSante.Academics;

namespace LumenSante.Persistence
{
    internal sealed class AcademicStore
    {
        private readonly string directory;
        private readonly Action<string> log;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        internal University Current { get; private set; }
        private string owner;
        private string original;

        internal AcademicStore(string root, Action<string> log)
        {
            // Keep the original data path so existing enrollments and earned credits survive the rebrand.
            directory = Path.Combine(root, "lsu");
            this.log = log;
        }

        private static bool ValidId(string id) => Guid.TryParseExact(id, "N", out var guid) && id == guid.ToString("N");
        private string FileName(string id) => Path.Combine(directory, id + ".json");

        internal University Select(string id, Func<DateTime> clock)
        {
            if (owner == id) return Current;
            Current?.Invalidate();
            Current = null;
            original = null;
            owner = id;
            if (!ValidId(id)) return null;
            try
            {
                string path = FileName(id);
                var record = Read(path, id);
                if (record == null)
                {
                    record = Read(path + ".bak", id);
                    if (record != null)
                    {
                        if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid().ToString("N"));
                        File.Copy(path + ".bak", path);
                        log("ULSA recovered previous record from backup.");
                    }
                    else if (File.Exists(path) || File.Exists(path + ".bak"))
                        throw new InvalidDataException("No valid ULSA record. Originals preserved.");
                    else record = new AcademicRecord
                    {
                        Version = 5, DoctorId = id, Attendance = new Dictionary<string, string>(),
                        Notices = new List<string>(), Evaluations = Course.Catalog.ToDictionary(c => c.Id, c => new AcademicCourseState()),
                        EventTransactions = new List<UlsaEventTransaction>()
                    };
                }
                Current = new University(record, Save, clock);
                if (record.Active != null) Current.InitializePlan(clock());
            }
            catch (Exception error) { Current = null; log("ULSA unavailable: " + error.Message); }
            return Current;
        }

        private AcademicRecord Read(string path, string id)
        {
            if (!File.Exists(path)) return null;
            string text = File.ReadAllText(path);
            try
            {
                var raw = json.DeserializeObject(text) as Dictionary<string, object>;
                if (raw == null || !raw.ContainsKey("Version")) return null;
                // A newer writer may own additional data. Never roll it back to an older backup.
                if (!(raw["Version"] is int version) || (version < 1 || version > 5) ||
                    raw.Keys.Any(key => typeof(AcademicRecord).GetProperty(key) == null))
                    throw new InvalidDataException("Unknown ULSA schema. File preserved.");
                if (version == 1 && (raw.ContainsKey("Paused") || raw.ContainsKey("Passives") || raw.ContainsKey("PastSessions") || raw.ContainsKey("Evaluations")))
                    throw new InvalidDataException("Unexpected ULSA v1 fields.");
                if (raw.Count != (version == 1 ? 6 : version == 2 ? 9 : version == 3 ? 10 : version == 4 ? 11 : 12)) return null;
                if (version >= 2)
                {
                    if (!(raw["Passives"] is object[] passives) || !(raw["Paused"] is object[]) ||
                        !(raw["PastSessions"] is object[])) return null;
                    foreach (var passive in passives)
                        if (!(passive is Dictionary<string, object> fields) || fields.Count != 3 ||
                            fields.Keys.Any(key => typeof(EarnedPassive).GetProperty(key) == null))
                            throw new InvalidDataException("Unknown ULSA passive fields.");
                }
                if (version >= 3 && !(raw["Evaluations"] is Dictionary<string, object> evaluations)) return null;
                if (version >= 3)
                {
                    var evals = (Dictionary<string, object>)raw["Evaluations"];
                    if (evals.Any(p => Course.Find(p.Key) == null || !(p.Value is Dictionary<string, object> fields) ||
                        fields.Any(field => typeof(AcademicCourseState).GetProperty(field.Key) == null)))
                        throw new InvalidDataException("Unknown ULSA evaluation fields.");
                }
                if (version < 5 && raw.ContainsKey("Calendar"))
                    throw new InvalidDataException("Unexpected ULSA calendar.");
                if (version == 5)
                {
                    if (!(raw["Calendar"] is object[] entries)) return null;
                    foreach (var entry in entries)
                    {
                        if (!(entry is Dictionary<string, object> fields)) return null;
                        if (fields.Keys.Any(key => typeof(AcademicEntry).GetProperty(key) == null))
                            throw new InvalidDataException("Unknown ULSA calendar fields.");
                        if (fields.Count != 5 || !(fields["Ticks"] is long || fields["Ticks"] is int) ||
                            !(fields["Number"] is int)) return null;
                    }
                }
                if (version >= 4)
                {
                    if (!(raw["EventTransactions"] is object[] transactions)) return null;
                    foreach (var transaction in transactions)
                        if (!(transaction is Dictionary<string, object> fields) ||
                            fields.Any(key => typeof(UlsaEventTransaction).GetProperty(key.Key) == null))
                            throw new InvalidDataException("Unknown ULSA event transaction fields.");
                }
                if (!(raw["EnrolledTicks"] is long || raw["EnrolledTicks"] is int) ||
                    !(raw["Attendance"] is Dictionary<string, object>) || !(raw["Notices"] is object[])) return null;
                var record = json.Deserialize<AcademicRecord>(text);
                if (version < 3)
                {
                    record.Evaluations = Course.Catalog.ToDictionary(c => c.Id, c => new AcademicCourseState());
                    foreach (var course in Course.Catalog)
                        if (record.Count(course.Id) >= course.Duration)
                            record.Evaluations[course.Id] = new AcademicCourseState { AssessedLessons = 10, Completed = true };
                }
                if (version < 4) record.EventTransactions = new List<UlsaEventTransaction>();
                record.Version = 5; // Upgrade in memory; write only after a successful operation.
                if (!record.Valid(id)) return null;
                if (version < 5)
                {
                    AcademicEntry.Import(record);
                    if (!record.Valid(id)) return null;
                }
                original = text;
                return record;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException ||
                e is FormatException || e is OverflowException) { return null; }
        }

        private bool Save(AcademicRecord next)
        {
            if (next == null) return false;
            next.Version = 5;
            if (!next.Valid(owner)) return false;
            string path = FileName(owner);
            string temp = path + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                Directory.CreateDirectory(directory);
                string text = json.Serialize(next);
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (original == null) File.Move(temp, path);
                else
                {
                    if (File.ReadAllText(path) != original) throw new IOException("ULSA file changed externally.");
                    File.Replace(temp, path, path + ".bak");
                }
                original = text;
                return true;
            }
            catch (Exception error) { log("ULSA save failed: " + error.Message); return false; }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception error) { log("ULSA temporary file cleanup failed: " + error.Message); }
            }
        }

        internal void Delete(string id)
        {
            if (!ValidId(id)) return;
            if (owner == id) Select(null, null);
            try
            {
                if (Directory.Exists(directory))
                    foreach (string file in Directory.GetFiles(directory, id + ".json*"))
                        File.Delete(file);
            }
            catch (Exception error) { log("ULSA profile cleanup failed: " + error.Message); }
        }
    }
}
