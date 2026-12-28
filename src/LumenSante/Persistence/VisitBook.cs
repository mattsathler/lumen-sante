using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    internal enum VisitStage
    {
        Invalid, Entry, Reception, Counter, Talking, Queue, ToClinic, Seated, LegacyEscort, Care, Leaving, ToOffice, Consulting
    }

    internal sealed class Visit
    {
        public string Id, Name, Model, Anchor, Origin;
        public VisitStage Stage;
        public bool BloodTaken;
        public bool LegacyLeaving;
        public PatientCase PatientCase;
        public int WaitMs=-1, ConsultMs=-1;

        internal bool Elapse(int elapsed, bool seated, bool doctorPresent)
        {
            if (!seated || elapsed<0) return false;
            if (Stage==VisitStage.Seated)
            {
                WaitMs=Math.Max(0,WaitMs-elapsed);
                return WaitMs==0 && doctorPresent;
            }
            return false;
        }
    }

    // List order is admission order. Origin is a fallback seat held during a transfer.
    internal sealed class VisitBook
    {
        private sealed class Snapshot
        {
            public int Version { get; set; }
            public List<Visit> Visits { get; set; }
        }

        private static readonly string[] First = "Alex Jamie Robin Sam Morgan Taylor Cameron Riley Jordan Avery Quinn Casey".Split(' ');
        private static readonly string[] Last = "Brooks Harris Walker Evans Turner Scott Parker Wilson Collins Bell Clark Davis".Split(' ');
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly string path;
        private readonly Action<string> log;
        private readonly Func<string,string> kind;
        private readonly string[] models;
        private readonly Random random = new Random();
        private List<Visit> entries = new List<Visit>();
        internal IReadOnlyList<Visit> Active => entries;
        internal bool Blocked { get; private set; }

        internal VisitBook(string path, Func<string,string> kind, string[] models, Action<string> log)
        {
            this.path = path;
            this.log = log;
            this.kind = kind;
            this.models = models;
            if (!File.Exists(path) && !File.Exists(path+".bak")) return;
            foreach (var file in new[] {path,path+".bak"})
            {
                try
                {
                    var raw = File.ReadAllText(file);
                    var header = json.Deserialize<Dictionary<string,object>>(raw);
                    if (!(header["Version"] is int version)) throw new InvalidDataException("Invalid visit version");
                    if (version > 3)
                    {
                        log("Newer visit file preserved. Admissions paused.");
                        break;
                    }
                    var saved = json.Deserialize<Snapshot>(raw);
                    if (saved.Version==1) Upgrade(saved);
                    if (saved.Version==2) UpgradeDiseases(saved);
                    if (saved.Version != 3 || !Valid(saved.Visits)) throw new InvalidDataException("Invalid visits");
                    if (file != path)
                    {
                        if (File.Exists(path)) File.Move(path,path+".invalid-"+Guid.NewGuid().ToString("N"));
                        File.Copy(file,path);
                    }
                    entries = saved.Visits;
                    if (version<3 && !Save()) throw new InvalidDataException("Visit migration save failed");
                    log("Restored visits from " + file);
                    return;
                }
                catch (Exception e) { log("Visit recovery " + file + " " + e.Message); }
            }
            Blocked = true;
        }

        private void SetDurations(Visit v)
        {
            v.WaitMs=random.Next(12000,25001);
            v.ConsultMs=random.Next(30000,60001);
        }

        private void Upgrade(Snapshot saved)
        {
            if (!Valid(saved.Visits,true,true)) throw new InvalidDataException("Invalid legacy visits");
            foreach (var v in saved.Visits)
            {
                SetDurations(v);
                if (v.Stage==VisitStage.LegacyEscort)
                {
                    v.Stage=VisitStage.ToClinic;
                    v.Anchor=v.Origin;
                    v.Origin=null;
                }
                else if (v.Stage==VisitStage.Care) v.Stage=VisitStage.Leaving;
            }
            saved.Version=2;
        }

        private void UpgradeDiseases(Snapshot saved)
        {
            if (!Valid(saved.Visits,false,true)) throw new InvalidDataException("Invalid v2 visits");
            foreach (var v in saved.Visits)
            {
                if (v.Stage==VisitStage.Leaving)
                {
                    v.ConsultMs=0;
                    v.PatientCase=null;
                    v.LegacyLeaving=true;
                    continue;
                }
                v.LegacyLeaving=false;
                if (v.Stage==VisitStage.Consulting) v.ConsultMs=random.Next(30000,60001);
                v.PatientCase=PatientCaseFactory.CreateRandom(v.ConsultMs,random);
            }
            saved.Version=3;
        }

        internal static string DoctorPost(string office)
        {
            switch (office)
            {
                case "Office-1409-0": return "Doctor-82-0";
                case "Office-1410-0": return "Doctor-94-0";
                case "Office-1411-0": return "Doctor-88-0";
                case "Office-1412-0": return "Doctor-605-0";
                default: return null;
            }
        }

        private bool Valid(List<Visit> list,bool legacy=false,bool ignoreCases=false)
        {
            if (list == null || list.Count > HealthSettings.Maximum) return false;
            var ids = new HashSet<string>();
            var names = new HashSet<string>();
            var seats = new HashSet<string>();
            foreach (var v in list)
            {
                if (v == null || !Guid.TryParseExact(v.Id,"N",out var id) || id == Guid.Empty ||
                    !ids.Add(id.ToString("N")) || !names.Add(v.Name) || !models.Contains(v.Model) ||
                    !First.Any(f => Last.Any(l => v.Name == f+" "+l)) ||
                    v.Anchor == null || !seats.Add(v.Anchor)) return false;
                if (!legacy && (v.WaitMs<0 || v.WaitMs>25000 || v.ConsultMs<0 || v.ConsultMs>60000)) return false;
                string expected, origin = null;
                switch (v.Stage)
                {
                    case VisitStage.Entry:
                    case VisitStage.Reception:
                    case VisitStage.Queue: expected="Reception"; break;
                    case VisitStage.Counter:
                    case VisitStage.Talking: expected="Counter"; origin="Reception"; break;
                    case VisitStage.ToClinic:
                    case VisitStage.Seated: expected="Clinic"; break;
                    case VisitStage.LegacyEscort when legacy: expected="Bed"; origin="Clinic"; break;
                    case VisitStage.Care when legacy: expected="Bed"; break;
                    case VisitStage.ToOffice when !legacy: expected="Office"; origin="Clinic"; break;
                    case VisitStage.Consulting when !legacy: expected="Office"; break;
                    case VisitStage.Leaving: expected=legacy || kind(v.Anchor)=="Bed" ? "Bed" : "Office"; break;
                    default: return false;
                }
                if (expected=="Office" && DoctorPost(v.Anchor)==null) return false;
                if (kind(v.Anchor)!=expected || (origin==null ? v.Origin!=null :
                    v.Origin==null || kind(v.Origin)!=origin || !seats.Add(v.Origin))) return false;
                if (!ignoreCases)
                {
                    if (v.LegacyLeaving)
                    {
                        if (v.Stage!=VisitStage.Leaving || v.PatientCase!=null || v.ConsultMs!=0) return false;
                    }
                    else if (!PatientCaseRules.Valid(v.PatientCase) ||
                        v.PatientCase.ConsultDurationMs != v.PatientCase.ElapsedConsultMs+v.ConsultMs ||
                        (v.Stage==VisitStage.Leaving && (!v.PatientCase.TreatmentCompleted || v.ConsultMs!=0)) ||
                        (v.Stage!=VisitStage.Consulting && v.Stage!=VisitStage.Leaving &&
                            (v.PatientCase.Step!=PatientCaseStep.Pending || v.PatientCase.ElapsedConsultMs!=0))) return false;
                }
            }
            return list.Count(v=>v.Stage==VisitStage.LegacyEscort)<=1;
        }

        internal static string AnchorKind(string role,string scene,string zone)
        {
            if (role!="Patient") return null;
            if (scene=="Bed" || scene=="RaisedBed") return "Bed";
            if (scene=="Seat" && (zone=="Reception" || zone=="Clinic" || zone=="Office")) return zone;
            return scene=="Talk" && zone=="Counter" ? zone : null;
        }

        // A missing ped can be recreated only from a validated live record.
        internal IEnumerable<Visit> Missing(IEnumerable<Visit> actors)
        {
            var present=new HashSet<Visit>(actors);
            return entries.Where(v=>!present.Contains(v));
        }

        internal bool Taken(string anchor, Visit except=null) =>
            entries.Any(v=>v!=except && (v.Anchor==anchor || v.Origin==anchor));

        internal Visit Admit(int limit,string seat)
        {
            if (Blocked || entries.Count>=limit || seat==null || Taken(seat)) return null;
            var choices = (from f in First from l in Last select f+" "+l)
                .Where(n=>entries.All(v=>v.Name!=n)).ToArray();
            var visit = new Visit { Id=Guid.NewGuid().ToString("N"), Name=choices[random.Next(choices.Length)],
                Model=models[random.Next(models.Length)], Anchor=seat, Stage=VisitStage.Entry };
            SetDurations(visit);
            visit.PatientCase=PatientCaseFactory.CreateRandom(visit.ConsultMs,random);
            entries.Add(visit);
            if (Save())
            {
                log("PatientCase created visit="+visit.Id+" disease="+visit.PatientCase.DiseaseId);
                return visit;
            }
            entries.Remove(visit);
            return null;
        }

        // A failed trip to the counter yields to others. Clinic order stays tied to admission.
        private readonly Dictionary<Visit,int> deferred = new Dictionary<Visit,int>();
        private int retryOrder;

        internal bool FirstInLine(Visit v)
        {
            var line=entries.Where(x=>x.Stage==v.Stage);
            if (v.Stage==VisitStage.Reception)
                line=line.OrderBy(x=>deferred.TryGetValue(x,out int order) ? order : 0);
            return line.FirstOrDefault()==v;
        }

        private bool Allowed(Visit v,VisitStage stage,string anchor,string origin)
        {
            if (anchor==null || Taken(anchor,v)) return false;
            switch (v.Stage)
            {
                case VisitStage.Entry: return stage==VisitStage.Reception && anchor==v.Anchor;
                case VisitStage.Reception: return stage==VisitStage.Counter && FirstInLine(v) && origin==v.Anchor;
                case VisitStage.Counter:
                    return stage==VisitStage.Talking && anchor==v.Anchor && origin==v.Origin ||
                        stage==VisitStage.Reception && anchor==v.Origin;
                case VisitStage.Talking:
                    return (stage==VisitStage.Queue || stage==VisitStage.Reception) && anchor==v.Origin ||
                        stage==VisitStage.Talking && anchor==v.Anchor && origin==v.Origin;
                case VisitStage.Queue: return stage==VisitStage.ToClinic && FirstInLine(v);
                case VisitStage.ToClinic: return stage==VisitStage.Seated && anchor==v.Anchor || stage==VisitStage.Queue;
                case VisitStage.Seated: return stage==VisitStage.ToOffice && v.WaitMs==0 && FirstInLine(v) && origin==v.Anchor;
                case VisitStage.ToOffice:
                    return stage==VisitStage.ToClinic && anchor==v.Origin || stage==VisitStage.Consulting && anchor==v.Anchor;
                case VisitStage.Consulting: return v.ConsultMs==0 && v.PatientCase?.TreatmentCompleted==true &&
                    stage==VisitStage.Leaving && anchor==v.Anchor;
                default: return false;
            }
        }

        internal bool Move(Visit v, VisitStage stage, string anchor, string origin=null)
        {
            if (!entries.Contains(v) || !Allowed(v,stage,anchor,origin)) return false;
            var before = (v.Stage,v.Anchor,v.Origin);
            (v.Stage,v.Anchor,v.Origin) = (stage,anchor,origin);
            if (Save())
            {
                if (stage==VisitStage.Reception && before.Stage!=VisitStage.Entry)
                    deferred[v]=++retryOrder;
                else if (stage==VisitStage.Counter) deferred.Remove(v);
                return true;
            }
            (v.Stage,v.Anchor,v.Origin) = before;
            return false;
        }

        internal bool AdvanceConsultation(Visit visit,int elapsed,bool doctorPresent,out string[] events)
        {
            events=Array.Empty<string>();
            if (Blocked || visit==null || !entries.Contains(visit) || visit.Stage!=VisitStage.Consulting ||
                visit.PatientCase==null || elapsed<0 || !doctorPresent) return false;

            int previousConsultMs=visit.ConsultMs;
            PatientCase previousCase=visit.PatientCase.Clone();
            int nextConsultMs=Math.Max(0,previousConsultMs-elapsed);
            int applied=previousConsultMs-nextConsultMs;
            visit.ConsultMs=nextConsultMs;
            if (!PatientCaseRules.Advance(visit.PatientCase,applied,out events) ||
                visit.PatientCase.ConsultDurationMs != visit.PatientCase.ElapsedConsultMs+visit.ConsultMs ||
                (visit.ConsultMs==0 && !visit.PatientCase.TreatmentCompleted))
            {
                visit.ConsultMs=previousConsultMs;
                visit.PatientCase=previousCase;
                events=Array.Empty<string>();
                return false;
            }
            if (events.Length>0 && !Save())
            {
                visit.ConsultMs=previousConsultMs;
                visit.PatientCase=previousCase;
                events=Array.Empty<string>();
                return false;
            }
            return true;
        }

        internal bool Cross(Visit v, bool reachedDoor, float dx, float dy, float dz)
        {
            int index=entries.IndexOf(v);
            // Local outward normal of the door in the Eclipse MLO (rotated -5 degrees).
            float outward=-.08716f*dx-.99619f*dy;
            float lateral=.99619f*dx-.08716f*dy;
            if (index<0 || v.Stage!=VisitStage.Leaving || !reachedDoor ||
                !(outward>.55f && outward<4f && Math.Abs(lateral)<1.6f && Math.Abs(dz)<1.55f)) return false;
            entries.RemoveAt(index);
            if (Save())
            {
                // Do not resurrect a completed visit if the next reload needs the backup.
                try { File.Copy(path,path+".bak",true); }
                catch (Exception e) { log("Visit backup refresh failed: "+e.Message); }
                return true;
            }
            entries.Insert(index,v);
            return false;
        }

        internal bool Save()
        {
            if (Blocked || !Valid(entries)) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path+".tmp",json.Serialize(new Snapshot {Version=3, Visits=entries}));
                if (File.Exists(path)) File.Replace(path+".tmp",path,path+".bak");
                else File.Move(path+".tmp",path);
                return true;
            }
            catch (Exception e) { log("Visit save failed: " + e.Message); return false; }
        }
    }
}
