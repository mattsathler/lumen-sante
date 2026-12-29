using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LumenSante.Persistence;

namespace LumenSante
{
    internal sealed class ClinicalResult
    {
        public string Id, PatientId, Bed, Finding, Report;
        public long Collected, Delivered;
    }

    internal sealed class ClinicalCase
    {
        public string Id, Patient, Sample, Report;
        public int Stage;
        public long Created, Collected, Delivered;
        public ClinicalCase Copy() => (ClinicalCase)MemberwiseClone();
    }

    internal sealed class ClinicalBoardTask
    {
        public string Id, CaseId, Title, Kind;
        public int Done, Total = 1;
        public bool Active;
        internal ClinicalBoardTask Copy() => (ClinicalBoardTask)MemberwiseClone();
    }

    internal sealed class ClinicalCareer
    {
        internal static readonly string[] Titles = { "Intern", "Resident", "Attending", "Specialist", "Senior physician", "Chief of service", "Clinical director", "Clinical manager" };
        internal static readonly int[] Threshold = { 0,500,1500,3000,5000,8000,12000,17000 };
        internal static readonly int[] Salary = { 400,650,900,1250,1600,2000,2500,3200 };
        public List<ClinicalCase> BloodSamples = new List<ClinicalCase>();
        public List<string> ImagingVisits = new List<string>();
        public int Version = 1;
        public string Owner;
        public int Rank, Xp, Points, Sequence, Completed, Reviews;
        public long[] Promotions = new long[8];
        public string Shift, LastShift, Patient, Result, ResultPatient, ClinicQueueId;
        public long Started, Assigned, Delivered;
        public bool Extra, Carry, FirstDelivered, Assessed, Reviewed, Priority, Rejected;
        public string Finding, ResultFinding, ResultId, PatientId, ResultPatientId;
        public int Hours;
        public int? RegularPoints;
        public long Collected;
        public long NextPenalty;
        public int PeakPoints;
        internal const int ScoreGoal = 300;
        internal void MarkProgress(long now) => NextPenalty = now + 20 * TimeSpan.TicksPerMinute;
        internal bool Decay(long now)
        {
            if (Tasks != null && Tasks.Count > 0 && Tasks.All(task => task.Done >= task.Total)) return false;
            if (!Carry && !Review && Assigned > 0)
                now = Math.Min(now, Assigned + 2 * TimeSpan.TicksPerHour);
            if (Shift == null || Assigned == 0 || Points == 0 || NextPenalty == 0 || now < NextPenalty)
                return false;
            const long interval = 5 * TimeSpan.TicksPerMinute;
            long periods = 1 + (now - NextPenalty) / interval;
            PeakPoints = Math.Max(PeakPoints,Points);
            Points -= (int)Math.Min(Points, periods * 5);
            NextPenalty += periods * interval;
            return true;
        }
        public List<ClinicalResult> History = new List<ClinicalResult>();
        public List<ClinicalCase> Cases = new List<ClinicalCase>();
        public List<ClinicalBoardTask> Tasks = new List<ClinicalBoardTask>();
        public List<string> TreatmentVisits = new List<string>();
        public bool RecordsDone, DocumentsDone;
        public int LastPay, LastXp;
        static readonly Random BoardRandom = new Random();
        internal ClinicalCareer Copy()
        {
            var next = (ClinicalCareer)MemberwiseClone();
            next.Promotions = (long[])Promotions.Clone();
            next.BloodSamples = BloodSamples.Select(sample => sample.Copy()).ToList();
            next.ImagingVisits = new List<string>(ImagingVisits);
            next.History = new List<ClinicalResult>(History);
            next.Cases = Cases.Select(c => c.Copy()).ToList();
            next.Tasks = Tasks.Select(c => c.Copy()).ToList();
            next.TreatmentVisits = TreatmentVisits == null ? new List<string>() : new List<string>(TreatmentVisits);
            return next;
        }
        bool TasksValid()
        {
            if(Tasks==null || Tasks.Count>20) return false;
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var task in Tasks)
            {
                if(task==null || !Guid.TryParseExact(task.Id,"N",out _) || !ids.Add(task.Id) ||
                    string.IsNullOrWhiteSpace(task.Title) || task.Total!=1 || (task.Done!=0 && task.Done!=task.Total)) return false;
                int stage;
                switch(task.Kind)
                {
                    case "analyze":
                    case "xray":
                    case "mri":
                    case "temperature":
                        if(task.CaseId!=null) return false;
                        continue;
                    case "collect":
                        if(task.CaseId==null && (task.Title=="Collect Blood" || task.Title=="Colher Sangue")) continue;
                        stage=0;
                        break;
                    case "treat":
                        if(task.CaseId==null && task.Title=="Treat a patient") continue;
                        stage=4;
                        break;
                    case "deliver": stage=1; break;
                    case "records": stage=2; break;
                    case "documents": stage=3; break;
                    default: return false;
                }
                var item=Cases.FirstOrDefault(x=>x.Id==task.CaseId);
                if(!Guid.TryParseExact(task.CaseId,"N",out _) || item==null || item.Stage!=stage) return false;
            }
            return true;
        }
        internal bool HasExamBoard => Tasks != null && Tasks.Count == 3 &&
            Tasks.All(task => task.CaseId == null &&
                (task.Kind == "collect" || task.Kind == "xray" || task.Kind == "mri" || task.Kind == "treat")) &&
            Tasks.Select(task => task.Kind).Distinct(StringComparer.Ordinal).Count() == 3;
        internal bool Valid(string id) => Version == 1 && Owner == id && Rank >= 0 && Rank < 8 &&
            Xp >= Threshold[Rank] && Points >= 0 && Sequence >= 0 && Promotions?.Length == 8 &&
            (ClinicQueueId == null || ClinicQueueId.Length <= 96) &&
            (!Carry || (Patient != null && Assessed)) && (Patient == null || Shift != null) &&
            (Shift == null || (Started > 0 && (Hours == 6 || Hours == 8))) &&
            History != null && History.Count <= 100 && History.All(r => r != null && r.Id != null) &&
            Cases != null && Cases.Count <= 3 && Cases.All(x => x != null && Guid.TryParseExact(x.Id,"N",out _) && x.Stage >= 0 && x.Stage <= 4) &&
            BloodSamples != null && BloodSamples.All(s => s != null && s.Sample=="Sangue" &&
                !string.IsNullOrWhiteSpace(s.Patient) && Guid.TryParseExact(s.Id,"N",out _) &&
                s.Collected>=s.Created && s.Created>0) &&
            BloodSamples.Select(s=>s.Id).Distinct().Count()==BloodSamples.Count &&
            ImagingVisits != null && ImagingVisits.All(key=>key!=null &&
                (key.StartsWith("xray/") || key.StartsWith("mri/")) &&
                Guid.TryParseExact(key.Substring(key.IndexOf('/')+1),"N",out _)) &&
            ImagingVisits.Distinct().Count()==ImagingVisits.Count &&
            (TreatmentVisits == null || TreatmentVisits.Count <= 10000 &&
                TreatmentVisits.All(key => Guid.TryParseExact(key,"N",out _)) &&
                TreatmentVisits.Distinct(StringComparer.Ordinal).Count() == TreatmentVisits.Count) &&
            TasksValid() &&
            (PatientId == null || Guid.TryParseExact(PatientId,"N",out _)) &&
            (ResultPatientId == null || Guid.TryParseExact(ResultPatientId,"N",out _)) &&
            (Result == null || ResultPatient != null);
        internal bool Urgent => Priority || Rank >= 2 && (Sequence % 3 == 1 || Rank == 4);
        internal bool Verify => Rank == 1 && Assessed && !Carry;
        internal bool Pair => Rank == 3 && Sequence % 2 == 0;
        internal string Sample => (Sequence % 2 == 0) != FirstDelivered ? "Sangue" : "Fluidos";
        internal bool Review => Rank >= 3 && Result != null && !Reviewed;
        internal string ReviewAction => new[] { "Revisar laudo", "Validar alerta", "Priorizar próxima coleta",
            "Auditar tempo de entrega", "Fechar relatório" }[Rank-3];
        internal int Reward => Urgent ? 70 : 50;
        internal void Begin(string key, long start, bool extra, int hours = 0)
        {
            Shift = key;
            ClinicQueueId = null;
            Started = start;
            Extra = extra;
            RegularPoints=null;
            Hours = hours == 0 ? (Rank >= 6 ? 6 : 8) : hours;
            Priority = false;
            Points = PeakPoints = Completed = Reviews = 0;
            Sequence = 0;
            Reviewed = true;
            ResetOrder();
            Cases.Clear();
            Tasks.Clear();
            RecordsDone = DocumentsDone = false;
            RebuildBoardTasks(start);
        }
        internal void ResetOrder()
        {
            Patient = null;
            PatientId = null;
            Carry = Assessed = FirstDelivered = false;
            Finding = null;
            Rejected = false;
            Assigned = 0;
            Collected = 0;
            NextPenalty = 0;
        }
        internal bool Act(string target, string sample, bool pharmacy, long now)
        {
            if (Shift == null || now < Started) return false;
            if (Review)
            {
                if (!pharmacy || target != ResultPatient || sample != null) return false;
                Reviewed = true;
                Priority = Rank == 5 && Result.EndsWith("Alterado",StringComparison.Ordinal);
                Reviews++;
                Points += 25;
                ResetOrder();
                return true;
            }
            if (Patient == null || Patient != target || now < Assigned) return false;
            if (!Assessed)
            {
                if (pharmacy || sample != null) return false;
                Assessed = true;
                MarkProgress(now);
                Finding = Urgent ? "Febre" : "Fadiga";
                Points += 20;
                return true;
            }
            if (sample != Sample || pharmacy != Carry) return false;
            MarkProgress(now);
            Carry = !Carry;
            if (Carry)
            {
                Collected = now;
                return true;
            }
            if (Rank == 4 && Sequence % 3 == 0 && !Rejected)
            {
                Rejected = true;
                return true;
            }
            if (Pair && !FirstDelivered)
            {
                RecordSample(now,Sample + " · Recebida","/1");
                FirstDelivered = true;
                return true;
            }
            Points += Reward;
            Completed++;
            ResultPatient = Patient;
            ResultPatientId = PatientId;
            ResultId = Shift + "/" + Sequence;
            ResultFinding = Finding;
            Delivered = now;
            Result = Sample + (Urgent || Sequence % 4 == 3 ? " · Alterado" : " · Normal");
            RecordSample(now,Result,"");
            Reviewed = false;
            Sequence++;
            if (Rank < 3) ResetOrder();
            return true;
        }
        void RecordSample(long now,string report,string suffix)
        {
            History.Add(new ClinicalResult { Id = Shift + "/" + Sequence + suffix, PatientId = PatientId,
                Bed = Patient, Finding = Finding, Report = report, Collected = Collected, Delivered = now });
            if (History.Count > 100) History.RemoveAt(0);
        }

        internal void Finish(long end,long scheduledEnd=0)
        {
            if (Shift == null) return;
            Decay(end);
            var hours = Math.Max(0,(end-Started)/(decimal)TimeSpan.TicksPerHour);
            decimal overtime=Extra ? hours : scheduledEnd>0 ? Math.Max(0,end-scheduledEnd)/(decimal)TimeSpan.TicksPerHour : 0;
            LastPay = (int)Math.Min(int.MaxValue,decimal.Round(Salary[Rank] * (hours+overtime*.5m) /
                Hours,0,MidpointRounding.AwayFromZero));
            LastXp = Points + (Extra ? Points : Math.Max(0,Points-(RegularPoints ?? Points))) / 2;
            Xp = checked(Xp + LastXp);
            if (LastXp > 0 && Rank < 7 && Xp >= Threshold[Rank+1]) Promotions[++Rank] = end;
            LastShift = Shift;
            Shift = null;
            ClinicQueueId = null;
            ResetOrder();
            Reviewed = true;
        }

        internal ClinicalCase NewCase(long now)
        {
            var item = new ClinicalCase { Id = Guid.NewGuid().ToString("N"), Stage = 0, Created = now,
                Sample = Sequence % 2 == 0 ? "Sangue" : "Fluidos" };
            Cases.Add(item);
            return item;
        }

        internal ClinicalBoardTask[] Board()
        {
            return Shift == null ? Array.Empty<ClinicalBoardTask>() : Tasks.Take(3).ToArray();
        }

        internal void AddTask(string kind,string caseId,string title)
        {
            Tasks.Add(new ClinicalBoardTask { Id=Guid.NewGuid().ToString("N"),CaseId=caseId,Kind=kind,Title=title });
        }

        internal void RebuildBoardTasks(long now)
        {
            if(Shift==null) return;
            var previous=Tasks;
            string[] kinds={"collect","xray","mri","treat"};
            if(previous!=null && previous.Count==3 && previous.All(task=>task!=null && task.CaseId==null &&
                kinds.Contains(task.Kind,StringComparer.Ordinal)) &&
                previous.Select(task=>task.Kind).Distinct(StringComparer.Ordinal).Count()==3)
            {
                Tasks=previous;
                return;
            }
            Tasks=new List<ClinicalBoardTask>();
            // Only new shifts draw a board. Repair must keep existing credit and task IDs.
            var chosen=previous==null || previous.Count==0
                ? kinds.OrderBy(_=>BoardRandom.Next()).Take(3).ToArray()
                : previous.Where(task=>task!=null && task.CaseId==null && kinds.Contains(task.Kind))
                    .OrderByDescending(task=>task.Done).Select(task=>task.Kind)
                    .Concat(kinds).Distinct().Take(3).ToArray();
            foreach(var kind in chosen)
            {
                var existing=previous?.FirstOrDefault(task=>task.Kind==kind && task.CaseId==null);
                if(existing!=null) Tasks.Add(existing);
                else AddTask(kind,null,kind=="collect" ? "Collect Blood" : kind=="xray" ? "X-ray" :
                    kind=="mri" ? "MRI" : "Treat a patient");
            }
        }

        internal bool CanRefer(string visit) => Shift!=null && Guid.TryParseExact(visit,"N",out _);

        internal bool BindClinicQueue(string queueId)
        {
            if(Shift==null || string.IsNullOrWhiteSpace(queueId) || queueId.Length>96) return false;
            ClinicQueueId=queueId;
            return true;
        }

        internal bool CanImage(string kind,string visit) =>
            CanRefer(visit) && (kind=="xray" || kind=="mri");

        internal bool RecordImaging(string kind,string visit,long now)
        {
            if(now<Started || !CanImage(kind,visit)) return false;
            var key=kind+"/"+visit;
            if(ImagingVisits.Contains(key)) return true;
            ImagingVisits.Add(key);
            var task=Tasks.FirstOrDefault(t=>t.Kind==kind && t.CaseId==null);
            if(task!=null && task.Done<task.Total) Credit(task,now);
            return true;
        }

        internal bool HasTreatmentVisit(string visit) => TreatmentVisits?.Contains(visit,StringComparer.Ordinal) == true;

        internal bool SettleTreatmentVisit(string visit,long now)
        {
            if(Shift==null || now<Started || !Guid.TryParseExact(visit,"N",out _)) return false;
            if(TreatmentVisits==null) TreatmentVisits=new List<string>();
            if(TreatmentVisits.Contains(visit,StringComparer.Ordinal)) return true;
            var task=Tasks.FirstOrDefault(item=>item.Kind=="treat" && item.CaseId==null && item.Done<item.Total);
            if(task!=null) Credit(task,now);
            else
            {
                Points+=Reward;
                Completed++;
                PeakPoints=Math.Max(PeakPoints,Points);
                MarkProgress(now);
            }
            TreatmentVisits.Add(visit);
            return true;
        }

        internal bool RecordBlood(string visit,string place,long now,string taskId=null)
        {
            if(taskId!=null) return CompleteBoardTask(taskId,visit,place,now);
            return AddBloodSample(Guid.NewGuid().ToString("N"),visit,place,now,now);
        }

        internal bool HasBloodSample(string visit) => BloodSamples?.Any(sample=>sample.Patient==visit) == true;

        bool AddBloodSample(string id,string visit,string place,long created,long now)
        {
            if(created<=0 || now<created || string.IsNullOrWhiteSpace(visit) ||
                string.IsNullOrWhiteSpace(place) || BloodSamples.Any(s=>s.Patient==visit || s.Id==id)) return false;
            BloodSamples.Add(new ClinicalCase { Id=id, Patient=visit, Sample="Sangue", Created=created,
                Collected=now, Stage=1 });
            return true;
        }

        internal bool CompleteBoardTask(string id,string visit,string place,long now)
        {
            var task=Tasks.FirstOrDefault(t=>t.Id==id);
            if(task==null || task.Kind!="collect" || task.CaseId!=null || task.Done>=task.Total) return false;
            if(Shift==null || !AddBloodSample(id,visit,place,Started,now)) return false;
            Credit(task,now);
            return true;
        }

        void Credit(ClinicalBoardTask task,long now)
        {
            task.Done=task.Total;
            Points += Reward;
            Completed++;
            PeakPoints=Math.Max(PeakPoints,Points);
            MarkProgress(now);
        }

        internal void EnsureCollectionTask(long now)
        {
            if(Cases.Count>=3 || Tasks.Any(t=>t.Kind=="collect")) return;
            var next=NewCase(now);
            AddTask("collect",next.Id,"Colher Amostra de "+next.Sample);
        }

        internal bool CompleteCase(string id, string visit, string place, long now)
        {
            var item = Cases.FirstOrDefault(x => x.Id == id);
            if (item == null || item.Stage != 0 || string.IsNullOrWhiteSpace(visit)) return false;
            item.Patient = visit + "|" + place;
            item.Collected = now;
            item.Stage = 1;
            Points += Urgent ? 20 : 15;
            Completed++;
            Sequence++;
            PeakPoints = Math.Max(PeakPoints,Points);
            return true;
        }

        internal bool DeliverCase(string id,long now)
        {
            var item = Cases.FirstOrDefault(x => x.Id == id);
            if (item == null || item.Stage != 1) return false;
            item.Delivered = now;
            item.Report = item.Sample + (Sequence % 3 == 0 ? " · Alterado" : " · Normal");
            item.Stage = Rank >= 4 ? 3 : Rank >= 1 ? 2 : 4;
            Points += 20;
            Completed++;
            PeakPoints = Math.Max(PeakPoints,Points);
            History.Add(new ClinicalResult { Id=item.Id, PatientId=item.Patient, Bed=item.Patient,
                Collected=item.Collected, Delivered=now, Report=item.Report });
            if (History.Count>100) History.RemoveAt(0);
            return true;
        }

        internal bool CompleteCaseTask(string id,string kind,long now)
        {
            var item=Cases.FirstOrDefault(x=>x.Id==id);
            if(item==null) return false;
            if(kind=="records" && item.Stage==2) { item.Stage=4; Points+=10; }
            else if(kind=="documents" && item.Stage==3) { item.Stage=4; Points+=10; }
            else return false;
            PeakPoints=Math.Max(PeakPoints,Points);
            return true;
        }

        internal bool CompleteTreatment(string id)
        {
            var item=Cases.FirstOrDefault(x=>x.Id==id && x.Stage==4);
            if(item==null) return false;
            Cases.Remove(item);
            Points+=25; Completed++; Sequence++;
            PeakPoints=Math.Max(PeakPoints,Points);
            return true;
        }

        internal void CompleteSideTask(string kind,long now)
        {
            if (kind == "records-global") RecordsDone=true;
            if (kind == "documents-global") DocumentsDone=true;
            Points += 10;
            PeakPoints=Math.Max(PeakPoints,Points);
        }

        internal bool TreatCase(string id,long now)
        {
            var item=Cases.FirstOrDefault(x=>x.Id==id);
            if(item==null || item.Stage!=4) return false;
            Cases.Remove(item);
            Points += 25;
            Completed++;
            Sequence++;
            PeakPoints=Math.Max(PeakPoints,Points);
            return true;
        }
    }

    internal sealed class ClinicalLedger
    {
        readonly DutyStore<ClinicalCareer> store;
        internal ClinicalCareer Data => store.Data;
        internal ClinicalLedger(string root,string id)
        {
            store = new DutyStore<ClinicalCareer>(Path.Combine(root,"clinical",id+".json"),
                () => new ClinicalCareer { Owner = id }, c => c != null && c.Valid(id));
            if(store.Data.Shift!=null && !store.Data.HasExamBoard)
            {
                var repaired=store.Data.Copy();
                repaired.RebuildBoardTasks(repaired.Started);
                store.Save(repaired);
            }
            if(store.Data.TreatmentVisits==null)
            {
                var repaired=store.Data.Copy();
                repaired.TreatmentVisits=new List<string>();
                store.Save(repaired);
            }
        }
        internal void Save(ClinicalCareer c) => store.Save(c);
        internal string Sync(DutyBook book,Func<string,int,string,bool> credit)
        {
            if (book.Owner != Data.Owner) throw new InvalidOperationException();
            var c = Data.Copy();
            string summary = null;
            if (c.Shift != null)
            {
                var regular=c.Extra ? null : book.Days.Single(d=>d.In==c.Started);
                long end = regular?.Out ?? book.Extras[int.Parse(c.Shift.Substring(1))].Out;
                if(regular?.Overtime==true && !c.RegularPoints.HasValue)
                {
                    c.Decay(regular.End.Ticks);
                    c.RegularPoints=c.Points;
                    Save(c);
                    c=Data.Copy();
                }
                if (end == 0) return null;
                var title = ClinicalCareer.Titles[c.Rank];
                c.Finish(end,regular?.End.Ticks ?? 0);
                if (c.LastPay > 0 && !credit(c.Owner,c.LastPay,"clinical/"+c.Owner+"/"+c.LastShift))
                    throw new IOException("Payment pending");
                summary = $"{title} · {c.Points} pts · +{c.LastXp} XP · ${c.LastPay}" +
                    (c.Rank != Data.Rank ? "~n~Promotion · "+ClinicalCareer.Titles[c.Rank] : "");
                Save(c);
                c = Data.Copy();
            }
            var day = book.Days.FirstOrDefault(d => d.In > 0 && d.Out == 0);
            int index = book.Extras.FindIndex(e => e.Out == 0);
            if (day != null || index >= 0)
            {
                if (day != null) c.Begin("D"+day.Day,day.In,false,(int)(day.End-day.Start).TotalHours);
                else c.Begin("E"+index,book.Extras[index].In,true);
                Save(c);
            }
            return summary;
        }
    }
}
