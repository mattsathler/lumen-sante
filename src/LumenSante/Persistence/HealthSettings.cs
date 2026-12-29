using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using LumenSante.Characters;

namespace LumenSante.Persistence
{
    internal enum StaffRole { Nurse, Doctor, Surgeon, Receptionist }
    internal readonly struct StaffUniform
    {
        internal StaffRole Role { get; }
        internal bool Female { get; }
        internal StaffUniform Opposite => new StaffUniform(Role, !Female);
        internal string FileKey => Role + (Female ? ".Female" : ".Male");

        internal StaffUniform(StaffRole role, bool female)
        {
            Role = role;
            Female = female;
        }
    }

    internal enum CalloutFrequency { None, Low, Medium, High }

    internal interface IHealthSettings
    {
        string Owner { get; }
        int PatientLimit { get; }
        int ClinicQueueSize { get; }
        CalloutFrequency Frequency { get; }
        int? CalloutIntervalMinutes { get; }
        CharacterAppearance Uniform(StaffUniform uniform);
        bool Available(StaffUniform uniform);
    }

    internal sealed class DischargeNotice
    {
        public string VisitId, Patient;
        public PatientExamRecord[] Exams;
        public long Ticks;
        public bool Success;
        internal string Result => Success ? "Treatment successful" : "Treatment failed";
        internal string Time => new DateTime(Ticks).ToString("dd MMM yyyy  HH:mm",System.Globalization.CultureInfo.InvariantCulture);
    }

    internal sealed class HealthSettings : IHealthSettings
    {
        internal const int Maximum = 40;
        internal const int ClinicQueueMaximum = 16;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 262144 };
        private readonly string defaults;
        private readonly string profiles;
        private readonly string presetWarning;
        private string warningPath;
        private readonly Dictionary<StaffUniform, CharacterAppearance> presets = new Dictionary<StaffUniform, CharacterAppearance>();
        private readonly Dictionary<StaffUniform, CharacterAppearance> uniforms = new Dictionary<StaffUniform, CharacterAppearance>();
        private readonly HashSet<StaffUniform> missing = new HashSet<StaffUniform>();
        private readonly HashSet<StaffUniform> customized = new HashSet<StaffUniform>();
        public bool Available(StaffUniform key) => presets.ContainsKey(key) && (!missing.Contains(key) || customized.Contains(key));
        private readonly HashSet<string> blocked = new HashSet<string>();
        private string directory;
        public string Owner { get; private set; }
        internal string Warning { get; private set; }
        internal DischargeNotice[] Notices { get; private set; }=Array.Empty<DischargeNotice>();
        const int NoticeLimit=100;

        internal bool RecordDischarge(string owner,string visit,string name,bool success,DateTime now,
            IEnumerable<PatientExamRecord> exams=null)
        {
            if(Owner==null || Owner!=owner || !Guid.TryParseExact(visit,"N",out _) || string.IsNullOrWhiteSpace(name)) return false;
            if(Notices.Any(n=>n.VisitId==visit)) return true;
            var item=new DischargeNotice { VisitId=visit, Patient=name, Success=success, Ticks=now.Ticks };
            item.Exams=exams?.Select(e=>e.Clone()).ToArray();
            var updated=new[]{item}.Concat(Notices).Take(NoticeLimit).ToArray();
            if(!Write("notifications",new { Version=1, Items=updated })) return false;
            Notices=updated;
            return true;
        }
        public int PatientLimit { get; private set; } = 20;
        public int ClinicQueueSize { get; private set; } = 3;
        public CalloutFrequency Frequency { get; private set; } = CalloutFrequency.Medium;

        public int? CalloutIntervalMinutes
        {
            get
            {
                switch (Frequency)
                {
                    case CalloutFrequency.Low: return 60;
                    case CalloutFrequency.Medium: return 30;
                    case CalloutFrequency.High: return 15;
                    default: return null;
                }
            }
        }

        internal HealthSettings(string root)
        {
            profiles = Path.Combine(root, "lshp");
            defaults = Path.Combine(root, "assets", "lshp");
            foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
            {
                foreach (bool female in new[] { false, true })
                {
                    var uniform = new StaffUniform(role, female);
                    string path = Path.Combine(defaults, uniform.FileKey + ".json");
                    var preset = Read(path, data => DecodeUniform(data, female), null);
                    if (preset == null) missing.Add(uniform);
                    presets[uniform] = preset ?? CharacterAppearance.Create(female);
                }
            }
            presetWarning = Warning;
        }

        internal void Select(string id)
        {
            if (id == Owner) return;
            if (id != null && (!Guid.TryParseExact(id, "N", out var guid) || guid.ToString("N") != id))
                throw new ArgumentException("Invalid profile.");
            Owner = id;
            directory = null;
            Notices=Array.Empty<DischargeNotice>();
            warningPath = null;
            Warning = presetWarning;
            blocked.Clear();
            uniforms.Clear();
            customized.Clear();
            PatientLimit = 20;
            ClinicQueueSize = 3;
            Frequency = CalloutFrequency.Medium;
            if (id == null) return;
            directory = Path.Combine(profiles, id);
            Notices=Read(FileFor("notifications"),data=>
            {
                var items=json.ConvertToType<DischargeNotice[]>(data["Items"]);
                if(items==null || items.Length>NoticeLimit || items.Any(n=>n==null ||
                    !Guid.TryParseExact(n.VisitId,"N",out _) || string.IsNullOrWhiteSpace(n.Patient) ||
                    n.Ticks<0 || n.Ticks>DateTime.MaxValue.Ticks)) throw new InvalidDataException();
                return items;
            },Notices);
            PatientLimit = Read(FileFor("patients"), data =>
            {
                if (!(data["Value"] is int value) || value < 0 || value > Maximum) throw new InvalidDataException();
                return value;
            }, 20);
            ClinicQueueSize = Read(FileFor("clinic-queue"), data =>
            {
                if (!(data["Value"] is int value) || value < 0 || value > ClinicQueueMaximum)
                    throw new InvalidDataException();
                return value;
            }, 3);
            Frequency = Read(FileFor("callouts"), data =>
            {
                string name = data["Value"] as string;
                if (name == null || !Enum.IsDefined(typeof(CalloutFrequency), name)) throw new InvalidDataException();
                return (CalloutFrequency)Enum.Parse(typeof(CalloutFrequency), name);
            }, CalloutFrequency.Medium);
            foreach (var pair in presets)
            {
                var saved = Read(FileFor(pair.Key.FileKey), data => DecodeUniform(data, pair.Key.Female), null);
                if (saved != null) customized.Add(pair.Key);
                uniforms[pair.Key] = saved ?? pair.Value;
            }
        }

        private string FileFor(string key) => Path.Combine(directory, key + ".json");

        private T Read<T>(string path, Func<Dictionary<string, object>, T> decode, T fallback)
        {
            try
            {
                var data = json.Deserialize<Dictionary<string, object>>(File.ReadAllText(path));
                if (!(data["Version"] is int version) || version < 1) throw new InvalidDataException();
                if (version > 1)
                {
                    blocked.Add(path);
                    Warning = "Unsupported version. The original file was kept.";
                    return fallback;
                }
                return decode(data);
            }
            catch (Exception error) when (error is FileNotFoundException || error is DirectoryNotFoundException)
            {
                if (Path.GetDirectoryName(path) == defaults)
                    Warning = "Missing uniform. Reinstall the LSHP presets.";
            }
            catch (Exception error)
            {
                if (error is IOException || error is UnauthorizedAccessException) blocked.Add(path);
                warningPath = path;
                Warning = "Could not read " + Path.GetFileName(path) + ". Using the default.";
            }
            return fallback;
        }

        private static CharacterAppearance DecodeUniform(Dictionary<string, object> data, bool female)
        {
            int[] Slots(string key) => ((System.Collections.IEnumerable)data[key]).Cast<int>().ToArray();
            var value = CharacterAppearance.Create((bool)data["Female"]);
            value.Clothing = Slots("Clothing");
            value.Textures = Slots("Textures");
            if (data.ContainsKey("Palettes")) value.Palettes = Slots("Palettes");
            value.Props = Slots("Props");
            value.PropTextures = Slots("PropTextures");
            if (value.Female != female || !value.Valid()) throw new InvalidDataException();
            return value;
        }

        private static CharacterAppearance Copy(CharacterAppearance source)
        {
            var value = CharacterAppearance.Create(source.Female);
            value.Clothing = (int[])source.Clothing.Clone();
            value.Textures = (int[])source.Textures.Clone();
            value.Palettes = (int[])source.Palettes.Clone();
            value.Props = (int[])source.Props.Clone();
            value.PropTextures = (int[])source.PropTextures.Clone();
            return value;
        }

        public CharacterAppearance Uniform(StaffUniform uniform) =>
            Copy(uniforms.TryGetValue(uniform, out var value) ? value : presets[uniform]);
        internal CharacterAppearance Preset(StaffUniform uniform) => Copy(presets[uniform]);

        internal bool SetLimit(int value)
        {
            if (value < 0 || value > Maximum || !Write("patients", new { Version = 1, Value = value })) return false;
            PatientLimit = value;
            return true;
        }

        internal bool SetClinicQueueSize(int value)
        {
            if (value < 0 || value > ClinicQueueMaximum ||
                !Write("clinic-queue", new { Version = 1, Value = value })) return false;
            ClinicQueueSize = value;
            return true;
        }

        internal bool SetFrequency(CalloutFrequency value)
        {
            if (!Enum.IsDefined(typeof(CalloutFrequency), value) ||
                !Write("callouts", new { Version = 1, Value = value.ToString() })) return false;
            Frequency = value;
            return true;
        }

        internal bool SaveUniform(StaffUniform uniform, CharacterAppearance value)
        {
            if (!presets.ContainsKey(uniform) || value?.Valid() != true || value.Female != uniform.Female) return false;
            var record = new { Version = 1, value.Female, value.Clothing, value.Textures, value.Palettes, value.Props, value.PropTextures };
            if (!Write(uniform.FileKey, record)) return false;
            uniforms[uniform] = Copy(value);
            customized.Add(uniform);
            return true;
        }

        private bool Write(string key, object record)
        {
            if (directory == null) return false;
            string path = FileFor(key);
            if (blocked.Contains(path)) return false;
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(temporary, json.Serialize(record));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak", true);
                else File.Move(temporary, path);
                if (path == warningPath) Warning = presetWarning;
                return true;
            }
            catch (Exception)
            {
                try { File.Delete(temporary); } catch (Exception) { }
                return false;
            }
        }
    }
}
