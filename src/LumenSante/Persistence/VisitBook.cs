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
        public PlayerClinicalCase PlayerClinicalCase;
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
            public List<ClinicQueueRecord> ClinicQueues { get; set; }
            public List<ClinicWeeklySchedule> ClinicWeeks { get; set; }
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
        private List<ClinicQueueRecord> clinicQueues = new List<ClinicQueueRecord>();
        private List<ClinicWeeklySchedule> clinicWeeks = new List<ClinicWeeklySchedule>();
        internal IReadOnlyList<Visit> Active => entries;
        internal IReadOnlyList<ClinicQueueRecord> ClinicQueues => clinicQueues;
        internal int NpcVisitCount => entries.Count(v => v.PlayerClinicalCase == null ||
            v.PlayerClinicalCase.Status == PlayerClinicalStatus.Npc);
        internal int PlayerVisitCount => entries.Count(v => v.PlayerClinicalCase != null &&
            v.PlayerClinicalCase.Status != PlayerClinicalStatus.Npc && v.PlayerClinicalCase.Status != PlayerClinicalStatus.Discharged);
        internal bool Blocked { get; private set; }

        internal static VisitBook OpenHospital(string directory, Func<string,string> kind, string[] models, Action<string> log)
        {
            string path=Path.Combine(directory,"visits.json");
            var book=new VisitBook(path,kind,models,log);
            if(book.Blocked || File.Exists(path) || !Directory.Exists(directory)) return book;
            try
            {
                var legacy=Directory.EnumerateFiles(directory,"visits-*.json*")
                    .Select(file=>file.EndsWith(".bak",StringComparison.OrdinalIgnoreCase)
                        ? file.Substring(0,file.Length-4) : file)
                    .Where(file=>Path.GetExtension(file)==".json")
                    .Select(file=>new { File=file, Start=long.TryParse(Path.GetFileNameWithoutExtension(file)
                        .Substring("visits-".Length),out var ticks) ? ticks : 0 })
                    .Where(item=>item.Start>0).OrderByDescending(item=>item.Start)
                    .Select(item=>item.File).Distinct().ToArray();
                if(legacy.Length==0) return book;
                book.Load(legacy[0]);
                if(book.Blocked) return book;
                book.RecoverCompletedQueues(legacy.Skip(1));
                if(!book.Save()) book.Blocked=true;
            }
            catch(Exception error)
            {
                log("Visit import failed: "+error.Message);
                book.Blocked=true;
            }
            return book;
        }

        // A previous restart may already have replaced a finished list with untouched bookings.
        private void RecoverCompletedQueues(IEnumerable<string> files)
        {
            bool Untouched(string id)
            {
                var record=Find(id)?.PlayerClinicalCase;
                return record?.Status==PlayerClinicalStatus.Queued && record.QueueAnchor==null &&
                    record.Exams.Count==0 && record.RequestedExams.Count==0 && record.PendingExamId==null &&
                    !record.AwaitingReview && !record.SymptomsAsked && !record.BackgroundAsked &&
                    record.InterviewAnswers==0 && record.DiagnosisId==null && record.TreatmentId==null;
            }
            var candidates=clinicQueues.Where(q=>!q.Closed && q.ActiveVisitId==null &&
                q.VisitIds.All(Untouched)).ToList();
            foreach(var file in files)
            {
                if(candidates.Count==0) break;
                Snapshot old;
                try
                {
                    old=json.Deserialize<Snapshot>(File.ReadAllText(file));
                    if(old.Version!=5 || old.ClinicQueues==null || old.ClinicWeeks==null ||
                        !Valid(old.Visits,false,false,old.ClinicQueues,old.ClinicWeeks)) continue;
                }
                catch(Exception error) { log("Skipped previous visit file: "+error.Message); continue; }
                foreach(var queue in candidates.ToArray())
                {
                    var prior=old.ClinicQueues.FirstOrDefault(q=>q.Id==queue.Id && q.OwnerId==queue.OwnerId &&
                        q.DayTicks==queue.DayTicks && !q.Closed && q.Prepared && q.Size>0 && q.ActiveVisitId==null);
                    if(prior==null || old.Visits.Any(v=>prior.VisitIds.Contains(v.Id) &&
                        (v.PlayerClinicalCase?.Status!=PlayerClinicalStatus.Discharged ||
                         v.PlayerClinicalCase.NotificationPending ||
                         v.PlayerClinicalCase.Outcome=="correct" && !v.PlayerClinicalCase.RewardSettled))) continue;
                    entries.RemoveAll(v=>queue.VisitIds.Contains(v.Id));
                    foreach(var week in clinicWeeks.Where(w=>w.OwnerId==queue.OwnerId &&
                        w.Appointments.Any(a=>a.DayTicks==queue.DayTicks)))
                    {
                        week.Appointments.RemoveAll(a=>a.DayTicks==queue.DayTicks);
                        var completed=old.ClinicWeeks.Where(w=>w.OwnerId==week.OwnerId && w.WeekTicks==week.WeekTicks)
                            .SelectMany(w=>w.Appointments).Where(a=>a.DayTicks==queue.DayTicks).ToArray();
                        if(completed.Length==week.Size && completed.All(a=>a.Materialized && prior.VisitIds.Contains(a.Id)))
                            week.Appointments.AddRange(completed);
                    }
                    clinicQueues[clinicQueues.IndexOf(queue)]=prior;
                    candidates.Remove(queue);
                    log("Recovered completed clinic queue "+prior.Id+" from "+file);
                }
            }
        }

        internal VisitBook(string path, Func<string,string> kind, string[] models, Action<string> log)
        {
            this.path = path;
            this.log = log;
            this.kind = kind;
            this.models = models;
            if (File.Exists(path) || File.Exists(path+".bak")) Load(path);
        }

        private void Load(string source)
        {
            foreach (var file in new[] {source,source+".bak"})
            {
                try
                {
                    var raw = File.ReadAllText(file);
                    var header = json.Deserialize<Dictionary<string,object>>(raw);
                    if (!(header["Version"] is int version)) throw new InvalidDataException("Invalid visit version");
                    if (version > 5)
                    {
                        log("Newer visit file preserved. Admissions paused.");
                        break;
                    }
                    var saved = json.Deserialize<Snapshot>(raw);
                    if (saved.Version==1) Upgrade(saved);
                    if (saved.Version==2) UpgradeDiseases(saved);
                    if (saved.Version==3) UpgradePlayerDiagnostic(saved);
                    if (saved.Version==4) UpgradeClinicWeek(saved);
                    if (saved.Version != 5 || saved.ClinicQueues == null || saved.ClinicWeeks == null ||
                        !Valid(saved.Visits,false,false,saved.ClinicQueues,saved.ClinicWeeks))
                        throw new InvalidDataException("Invalid visits");
                    if (source==path && file != path)
                    {
                        if (File.Exists(path)) File.Move(path,path+".invalid-"+Guid.NewGuid().ToString("N"));
                        File.Copy(file,path);
                    }
                    entries = saved.Visits;
                    clinicQueues = saved.ClinicQueues;
                    clinicWeeks = saved.ClinicWeeks;
                    if (source==path && version<5 && !Save()) throw new InvalidDataException("Visit migration save failed");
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

        private void UpgradePlayerDiagnostic(Snapshot saved)
        {
            if (!Valid(saved.Visits,false,false)) throw new InvalidDataException("Invalid v3 visits");
            saved.ClinicQueues = new List<ClinicQueueRecord>();
            foreach (var visit in saved.Visits) visit.PlayerClinicalCase = null;
            saved.Version=4;
        }

        private void UpgradeClinicWeek(Snapshot saved)
        {
            saved.ClinicWeeks=new List<ClinicWeeklySchedule>();
            saved.Version=5;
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

        internal static string OfficeForDoctor(string doctorPost)
        {
            switch(doctorPost)
            {
                case "Doctor-82-0": return "Office-1409-0";
                case "Doctor-94-0": return "Office-1410-0";
                case "Doctor-88-0": return "Office-1411-0";
                case "Doctor-605-0": return "Office-1412-0";
                default: return null;
            }
        }

        private bool Valid(List<Visit> list,bool legacy=false,bool ignoreCases=false,
            List<ClinicQueueRecord> queues=null,List<ClinicWeeklySchedule> weeks=null)
        {
            queues = queues ?? clinicQueues;
            if (queues == null) queues = new List<ClinicQueueRecord>();
            weeks = weeks ?? clinicWeeks;
            if (weeks == null) weeks = new List<ClinicWeeklySchedule>();
            if (list == null || list.Count > HealthSettings.Maximum + HealthSettings.ClinicQueueMaximum ||
                queues.Count > 4096 || queues.Any(queue => !ValidQueue(queue)) ||
                queues.Select(queue => queue.Id).Distinct(StringComparer.Ordinal).Count() != queues.Count ||
                weeks.Count > 8 || weeks.Any(week=>!ValidClinicWeek(week)) ||
                weeks.Select(week=>week.OwnerId+"/"+week.WeekTicks).Distinct(StringComparer.Ordinal).Count()!=weeks.Count) return false;
            var queueById = queues.ToDictionary(queue => queue.Id, StringComparer.Ordinal);
            var ids = new HashSet<string>();
            var names = new HashSet<string>();
            var seats = new HashSet<string>();
            foreach (var v in list)
            {
                if (v == null || !Guid.TryParseExact(v.Id,"N",out var id) || id == Guid.Empty ||
                    !ids.Add(id.ToString("N")) || !names.Add(v.Name) || !models.Contains(v.Model) ||
                    !First.Any(f => Last.Any(l => v.Name == f+" "+l)) ||
                    v.Anchor == null || (ReservesPlace(v) && !seats.Add(v.Anchor))) return false;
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
                    case VisitStage.Care:
                        // The bed remains reserved while its patient is escorted or examined.
                        expected="Bed"; break;
                    case VisitStage.ToOffice when !legacy:
                        expected="Office";
                        origin = v.PlayerClinicalCase?.Status == PlayerClinicalStatus.Called ? null : "Clinic";
                        break;
                    case VisitStage.Consulting when !legacy: expected="Office"; break;
                    case VisitStage.Leaving: expected=legacy || kind(v.Anchor)=="Bed" ? "Bed" : "Office"; break;
                    default: return false;
                }
                if (expected=="Office" && DoctorPost(v.Anchor)==null) return false;
                bool validOrigin = origin == null ? v.Origin == null :
                    v.Origin != null && kind(v.Origin) == origin;
                if (v.Stage == VisitStage.ToOffice && (v.PlayerClinicalCase?.Status == PlayerClinicalStatus.Called ||
                    v.PlayerClinicalCase?.Status == PlayerClinicalStatus.ReturningToNpc))
                    validOrigin = v.Origin != null && (kind(v.Origin) == "Reception" || kind(v.Origin) == "Clinic" ||
                        kind(v.Origin) == "Bed");
                if (kind(v.Anchor)!=expected || !validOrigin || (v.Origin != null && !seats.Add(v.Origin))) return false;
                if (!ValidPlayerStage(v) || (v.PlayerClinicalCase?.QueueAnchor != null &&
                    kind(v.PlayerClinicalCase.QueueAnchor) != "Reception")) return false;
                if (!ignoreCases)
                {
                    if (v.LegacyLeaving)
                    {
                        if (v.Stage!=VisitStage.Leaving || v.PatientCase!=null || v.ConsultMs!=0) return false;
                    }
                    else if (!PatientCaseRules.Valid(v.PatientCase) ||
                        (v.PlayerClinicalCase != null && !PlayerClinicalCaseRules.Valid(v.PlayerClinicalCase,v.PatientCase)) ||
                        v.PatientCase.ConsultDurationMs != v.PatientCase.ElapsedConsultMs+v.ConsultMs ||
                        (v.Stage==VisitStage.Leaving && v.PlayerClinicalCase?.Status != PlayerClinicalStatus.Discharged &&
                            (!v.PatientCase.TreatmentCompleted || v.ConsultMs!=0)) ||
                        (v.Stage!=VisitStage.Consulting && v.Stage!=VisitStage.Leaving && v.Stage!=VisitStage.Care &&
                            (v.PatientCase.Step!=PatientCaseStep.Pending || v.PatientCase.ElapsedConsultMs!=0))) return false;
                }
            }
            foreach (var visit in list.Where(v => v.PlayerClinicalCase != null))
            {
                if (!queueById.TryGetValue(visit.PlayerClinicalCase.QueueId, out var queue) ||
                    queue.OwnerId != visit.PlayerClinicalCase.OwnerId || !queue.VisitIds.Contains(visit.Id, StringComparer.Ordinal) ||
                    (queue.Closed && visit.PlayerClinicalCase.Status == PlayerClinicalStatus.Queued))
                    return false;
            }
            foreach (var queue in queues)
            {
                if (queue.ActiveVisitId == null) continue;
                var active = list.FirstOrDefault(visit => visit.Id == queue.ActiveVisitId);
                if (active?.PlayerClinicalCase == null || active.PlayerClinicalCase.QueueId != queue.Id ||
                    active.PlayerClinicalCase.Status == PlayerClinicalStatus.Queued ||
                    active.PlayerClinicalCase.Status == PlayerClinicalStatus.Npc ||
                    active.PlayerClinicalCase.Status == PlayerClinicalStatus.Discharged) return false;
            }
            foreach(var appointment in weeks.SelectMany(week=>week.Appointments).Where(item=>item.Materialized))
                if(!ids.Contains(appointment.Id) && !queues.Any(queue=>queue.VisitIds.Contains(appointment.Id,StringComparer.Ordinal)))
                    return false;
            return list.Count(v=>v.Stage==VisitStage.LegacyEscort)<=1;
        }

        private bool ValidClinicWeek(ClinicWeeklySchedule week)
        {
            if(week==null || !Guid.TryParseExact(week.OwnerId,"N",out _) || week.WeekTicks<=0 ||
                week.WeekTicks>DateTime.MaxValue.Ticks-7*TimeSpan.TicksPerDay ||
                week.WeekTicks%TimeSpan.TicksPerDay!=0 || (new DateTime(week.WeekTicks).DayOfWeek!=DayOfWeek.Monday) ||
                week.Size<0 || week.Size>HealthSettings.ClinicQueueMaximum || week.Appointments==null ||
                week.Appointments.Count>7*HealthSettings.ClinicQueueMaximum ||
                week.Appointments.Any(item=>item==null || !Guid.TryParseExact(item.Id,"N",out _) ||
                    item.DayTicks<week.WeekTicks || item.DayTicks>=week.WeekTicks+7*TimeSpan.TicksPerDay ||
                    item.DayTicks%TimeSpan.TicksPerDay!=0 || !First.Any(first=>Last.Any(last=>item.Name==first+" "+last)) ||
                    !models.Contains(item.Model) || !PatientCaseRules.Valid(item.PatientCase) ||
                    item.PatientCase.Step!=PatientCaseStep.Pending || item.PatientCase.ElapsedConsultMs!=0) ||
                week.Appointments.Select(item=>item.Id).Distinct(StringComparer.Ordinal).Count()!=week.Appointments.Count ||
                week.Appointments.GroupBy(item=>item.DayTicks).Any(group=>group.Count()!=week.Size ||
                    group.Select(item=>item.Name).Distinct(StringComparer.Ordinal).Count()!=group.Count())) return false;
            return true;
        }

        private bool ValidPlayerStage(Visit visit)
        {
            var playerCase = visit.PlayerClinicalCase;
            if (playerCase == null) return true;
            switch (playerCase.Status)
            {
                case PlayerClinicalStatus.Queued:
                    return visit.Stage == VisitStage.Entry || visit.Stage == VisitStage.Reception || visit.Stage == VisitStage.Queue;
                case PlayerClinicalStatus.Called:
                    return visit.Stage == VisitStage.ToOffice || visit.Stage == VisitStage.Consulting;
                case PlayerClinicalStatus.Exam:
                case PlayerClinicalStatus.Following:
                    return visit.Stage == VisitStage.ToOffice || visit.Stage == VisitStage.Consulting || visit.Stage == VisitStage.Care;
                case PlayerClinicalStatus.Ward:
                    return visit.Stage == VisitStage.Care;
                case PlayerClinicalStatus.ReturningToNpc:
                    return visit.Stage == VisitStage.ToOffice || visit.Stage == VisitStage.Consulting || visit.Stage == VisitStage.Care;
                case PlayerClinicalStatus.Npc:
                    return visit.Stage != VisitStage.Care;
                case PlayerClinicalStatus.Discharged:
                    return visit.Stage == VisitStage.Leaving;
                default:
                    return false;
            }
        }

        private bool ValidQueue(ClinicQueueRecord queue) => queue != null &&
            !string.IsNullOrWhiteSpace(queue.Id) && queue.Id.Length <= 96 &&
            Guid.TryParseExact(queue.OwnerId, "N", out _) && queue.DayTicks > 0 &&
            queue.ExpiresTicks > queue.DayTicks && queue.Size >= 0 &&
            queue.Size <= HealthSettings.ClinicQueueMaximum && queue.VisitIds != null &&
            queue.VisitIds.Count <= queue.Size && queue.Prepared == (queue.VisitIds.Count == queue.Size) &&
            queue.VisitIds.All(id => Guid.TryParseExact(id, "N", out _)) &&
            queue.VisitIds.Distinct(StringComparer.Ordinal).Count() == queue.VisitIds.Count &&
            (queue.ActiveVisitId == null || queue.VisitIds.Contains(queue.ActiveVisitId, StringComparer.Ordinal));

        internal ClinicQueueRecord Queue(string id) => clinicQueues.FirstOrDefault(queue => queue.Id == id);

        internal ClinicQueueRecord ActiveQueue(string ownerId, long nowTicks) => clinicQueues
            .Where(queue => queue.OwnerId == ownerId && !queue.Closed && queue.ExpiresTicks > nowTicks)
            .OrderByDescending(queue => queue.DayTicks).FirstOrDefault();

        internal ClinicQueueRecord QueueForShift(string ownerId,long dayTicks,long nowTicks) => clinicQueues
            .FirstOrDefault(queue=>queue.OwnerId==ownerId && !queue.Closed && queue.ExpiresTicks>nowTicks &&
                queue.DayTicks==dayTicks);

        internal int ReservedClinicSeats(string ownerId, long nowTicks)
        {
            return clinicQueues.Where(queue=>queue.OwnerId==ownerId && !queue.Closed &&
                queue.ExpiresTicks>nowTicks && !queue.Prepared)
                .Sum(queue=>Math.Max(0,queue.Size-queue.VisitIds.Count));
        }

        internal Visit Find(string visitId) => entries.FirstOrDefault(visit => visit.Id == visitId);
        internal Visit[] PlayerVisits(string ownerId) => entries.Where(visit=>
            visit.PlayerClinicalCase?.OwnerId==ownerId).ToArray();

        internal ClinicQueueRecord EnsureQueue(string id, string ownerId, long dayTicks, long expiresTicks, int size)
        {
            if (Blocked || string.IsNullOrWhiteSpace(id) || id.Length > 96 ||
                !Guid.TryParseExact(ownerId, "N", out _) || dayTicks <= 0 || expiresTicks <= dayTicks ||
                size < 0 || size > HealthSettings.ClinicQueueMaximum) return null;
            var existing = Queue(id);
            if (existing != null)
                return existing.OwnerId == ownerId && existing.DayTicks == dayTicks ? existing : null;
            var created = new ClinicQueueRecord
            {
                Id = id,
                OwnerId = ownerId,
                DayTicks = dayTicks,
                ExpiresTicks = expiresTicks,
                Size = size,
                Prepared = size == 0,
                VisitIds = new List<string>()
            };
            clinicQueues.Add(created);
            if (Save()) return created;
            clinicQueues.Remove(created);
            return null;
        }

        internal ClinicWeeklySchedule EnsureClinicWeek(string ownerId,long weekTicks,long[] workDays,int size)
        {
            if(Blocked || !Guid.TryParseExact(ownerId,"N",out _) || weekTicks<=0 ||
                weekTicks>DateTime.MaxValue.Ticks-7*TimeSpan.TicksPerDay ||
                weekTicks%TimeSpan.TicksPerDay!=0 || new DateTime(weekTicks).DayOfWeek!=DayOfWeek.Monday ||
                size<0 || size>HealthSettings.ClinicQueueMaximum || workDays==null || workDays.Length>7 ||
                workDays.Any(day=>day<weekTicks || day>=weekTicks+7*TimeSpan.TicksPerDay ||
                    day%TimeSpan.TicksPerDay!=0) || workDays.Distinct().Count()!=workDays.Length) return null;
            var existing=clinicWeeks.FirstOrDefault(week=>week.OwnerId==ownerId && week.WeekTicks==weekTicks);
            if(existing!=null) return existing;
            var week=new ClinicWeeklySchedule { OwnerId=ownerId,WeekTicks=weekTicks,Size=size,
                Appointments=new List<ClinicAppointment>() };
            foreach(long day in workDays.OrderBy(value=>value))
            {
                var dayNames=new HashSet<string>(StringComparer.Ordinal);
                for(int index=0;index<size;index++)
                {
                    var names=(from first in First from last in Last select first+" "+last)
                        .Where(name=>!dayNames.Contains(name) && entries.All(visit=>visit.Name!=name)).ToArray();
                    if(names.Length==0) return null;
                    int consult=random.Next(30000,60001);
                    week.Appointments.Add(new ClinicAppointment {
                        Id=Guid.NewGuid().ToString("N"),DayTicks=day,
                        Name=names[random.Next(names.Length)],Model=models[random.Next(models.Length)],
                        PatientCase=PatientCaseFactory.CreateRandom(consult,random)
                    });
                    dayNames.Add(week.Appointments[week.Appointments.Count-1].Name);
                }
            }
            var previousWeeks=clinicWeeks.Where(item=>item.OwnerId==ownerId &&
                item.WeekTicks<weekTicks-7*TimeSpan.TicksPerDay).ToArray();
            clinicWeeks.RemoveAll(item=>item.OwnerId==ownerId && item.WeekTicks<weekTicks-7*TimeSpan.TicksPerDay);
            clinicWeeks.Add(week);
            if(Save()) return week;
            clinicWeeks.Remove(week);
            clinicWeeks.AddRange(previousWeeks);
            return null;
        }

        internal ClinicAppointment[] ClinicAppointments(string ownerId,long weekTicks,long dayTicks) =>
            clinicWeeks.FirstOrDefault(week=>week.OwnerId==ownerId && week.WeekTicks==weekTicks)?.Appointments
                .Where(item=>item.DayTicks==dayTicks).OrderBy(item=>item.Id,StringComparer.Ordinal).ToArray() ??
            Array.Empty<ClinicAppointment>();

        internal ClinicAppointment[] ClinicWeekAppointments(string ownerId,long weekTicks) =>
            clinicWeeks.FirstOrDefault(week=>week.OwnerId==ownerId && week.WeekTicks==weekTicks)?.Appointments
                .OrderBy(item=>item.DayTicks).ThenBy(item=>item.Name,StringComparer.Ordinal).ToArray() ??
            Array.Empty<ClinicAppointment>();

        internal Visit MaterializeClinicAppointment(string queueId,string appointmentId,string seat)
        {
            var queue=Queue(queueId);
            var appointment=clinicWeeks.SelectMany(week=>week.Appointments).FirstOrDefault(item=>item.Id==appointmentId);
            if(Blocked || queue==null || queue.Closed || queue.Prepared || appointment==null || appointment.Materialized ||
                appointment.DayTicks!=queue.DayTicks || appointment.PatientCase==null || queue.VisitIds.Count>=queue.Size ||
                seat==null || kind(seat)!="Reception" || Taken(seat)) return null;
            var scheduledName=appointment.Name;
            if(entries.Any(visit=>visit.Name==appointment.Name))
            {
                var available=(from first in First from last in Last select first+" "+last)
                    .Where(name=>entries.All(visit=>visit.Name!=name) && clinicWeeks.SelectMany(week=>week.Appointments)
                        .All(other=>other.Id==appointment.Id || other.Name!=name || other.DayTicks!=appointment.DayTicks || other.Materialized)).ToArray();
                if(available.Length==0) return null;
                appointment.Name=available[random.Next(available.Length)];
            }
            var visit=new Visit { Id=appointment.Id,Name=appointment.Name,Model=appointment.Model,Anchor=seat,
                Stage=VisitStage.Entry,PatientCase=appointment.PatientCase.Clone(),WaitMs=random.Next(12000,25001),
                ConsultMs=appointment.PatientCase.ConsultDurationMs,
                PlayerClinicalCase=PlayerClinicalCaseRules.Create(queue.OwnerId,queue.Id,appointment.PatientCase.DiseaseId) };
            queue.VisitIds.Add(visit.Id);
            bool wasPrepared=queue.Prepared;
            queue.Prepared=queue.VisitIds.Count==queue.Size;
            appointment.Materialized=true;
            entries.Add(visit);
            if(Save()) return visit;
            entries.Remove(visit);
            queue.VisitIds.Remove(visit.Id);
            queue.Prepared=wasPrepared;
            appointment.Materialized=false;
            appointment.Name=scheduledName;
            return null;
        }

        internal bool QueueExistingVisit(string queueId, string visitId)
        {
            var queue = Queue(queueId);
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            if (Blocked || queue == null || queue.Closed || queue.Prepared ||
                queue.VisitIds.Count >= queue.Size || visit == null ||
                (visit.PlayerClinicalCase != null && visit.PlayerClinicalCase.Status != PlayerClinicalStatus.Npc) ||
                (visit.Stage != VisitStage.Entry && visit.Stage != VisitStage.Reception && visit.Stage != VisitStage.Queue) ||
                kind(visit.Anchor) != "Reception") return false;
            var prior = visit.PlayerClinicalCase?.Clone();
            bool wasPrepared = queue.Prepared;
            if(visit.PlayerClinicalCase==null)
                visit.PlayerClinicalCase = PlayerClinicalCaseRules.Create(queue.OwnerId, queue.Id, visit.PatientCase.DiseaseId);
            else
            {
                visit.PlayerClinicalCase.OwnerId=queue.OwnerId;
                visit.PlayerClinicalCase.QueueId=queue.Id;
                visit.PlayerClinicalCase.Status=PlayerClinicalStatus.Queued;
                visit.PlayerClinicalCase.QueueAnchor=null;
            }
            queue.VisitIds.Add(visit.Id);
            queue.Prepared = queue.VisitIds.Count == queue.Size;
            if (Save()) return true;
            visit.PlayerClinicalCase = prior;
            queue.VisitIds.Remove(visit.Id);
            queue.Prepared = wasPrepared;
            return false;
        }

        internal Visit AdmitClinicVisit(string queueId, string seat)
        {
            var queue = Queue(queueId);
            if (Blocked || queue == null || queue.Closed || queue.Prepared ||
                queue.VisitIds.Count >= queue.Size || seat == null || kind(seat) != "Reception" || Taken(seat)) return null;
            var choices = (from first in First from last in Last select first + " " + last)
                .Where(name => entries.All(visit => visit.Name != name)).ToArray();
            if (choices.Length == 0) return null;
            var visit = new Visit
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = choices[random.Next(choices.Length)],
                Model = models[random.Next(models.Length)],
                Anchor = seat,
                Stage = VisitStage.Entry
            };
            SetDurations(visit);
            visit.PatientCase = PatientCaseFactory.CreateRandom(visit.ConsultMs, random);
            visit.PlayerClinicalCase = PlayerClinicalCaseRules.Create(queue.OwnerId, queue.Id, visit.PatientCase.DiseaseId);
            entries.Add(visit);
            queue.VisitIds.Add(visit.Id);
            bool wasPrepared = queue.Prepared;
            queue.Prepared = queue.VisitIds.Count == queue.Size;
            if (Save())
            {
                log("Clinic queue patient created visit=" + visit.Id + " queue=" + queue.Id);
                return visit;
            }
            queue.Prepared = wasPrepared;
            queue.VisitIds.Remove(visit.Id);
            entries.Remove(visit);
            return null;
        }

        internal Visit CallPatient(string queueId,string office,string selectedId,string escortedVisit=null)
        {
            var queue = Queue(queueId);
            if (Blocked || queue == null || queue.Closed ||
                DoctorPost(office) == null || Taken(office)) return null;
            if(selectedId==null || selectedId==escortedVisit || !queue.VisitIds.Contains(selectedId)) return null;
            var visit=Find(selectedId);
            if(!CanRecall(visit) || visit.PlayerClinicalCase.QueueId!=queueId) return null;
            bool fromBed=visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward;
            if(queue.ActiveVisitId!=(fromBed ? selectedId : null) ||
                kind(visit.Anchor)!=(fromBed ? "Bed" : "Reception")) return null;
            var previousQueueAnchor=visit.PlayerClinicalCase.QueueAnchor;
            var beforeStage = visit.Stage;
            var beforeAnchor = visit.Anchor;
            var beforeOrigin = visit.Origin;
            var beforeStatus = visit.PlayerClinicalCase.Status;
            visit.Stage = VisitStage.ToOffice;
            visit.Origin = visit.Anchor;
            visit.Anchor = office;
            visit.PlayerClinicalCase.Status = PlayerClinicalStatus.Called;
            if(!fromBed) visit.PlayerClinicalCase.QueueAnchor = visit.Origin;
            queue.ActiveVisitId = visit.Id;
            if (Save()) return visit;
            visit.Stage = beforeStage;
            visit.Anchor = beforeAnchor;
            visit.Origin = beforeOrigin;
            visit.PlayerClinicalCase.Status = beforeStatus;
            visit.PlayerClinicalCase.QueueAnchor=previousQueueAnchor;
            queue.ActiveVisitId = fromBed ? selectedId : null;
            return null;
        }

        internal Visit QueueActiveVisit(string queueId)
        {
            var queue = Queue(queueId);
            return queue?.ActiveVisitId == null ? null : entries.FirstOrDefault(visit => visit.Id == queue.ActiveVisitId);
        }

        internal Visit[] QueueVisits(string queueId)
        {
            var queue = Queue(queueId);
            return queue == null ? Array.Empty<Visit>() : queue.VisitIds.Select(id =>
                entries.FirstOrDefault(visit => visit.Id == id)).Where(visit => visit != null).ToArray();
        }

        internal static bool CanRecall(Visit visit) =>
            visit?.PlayerClinicalCase!=null && visit.PlayerClinicalCase.PendingExamId==null &&
            (visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Queued ||
             visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward && visit.Stage==VisitStage.Care) &&
            visit.PlayerClinicalCase.RequestedExams.Count==0;

        internal bool CancelPlayerCall(string visitId, string[] exams = null, string waitingPlace = null)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            var queue = playerCase == null ? null : Queue(playerCase.QueueId);
            if (Blocked || visit == null || playerCase?.Status != PlayerClinicalStatus.Called ||
                visit.Stage != VisitStage.ToOffice && visit.Stage != VisitStage.Consulting) return false;
            if(visit.Stage==VisitStage.ToOffice && visit.Origin!=null && kind(visit.Origin)=="Bed")
                return exams==null && SettlePlayerAtBed(visitId,visit.Origin);
            var previous = playerCase.Clone();
            var stage = visit.Stage;
            var anchor = visit.Anchor;
            var origin = visit.Origin;
            string active = queue?.ActiveVisitId;
            string queueAnchor = waitingPlace ?? playerCase.QueueAnchor;
            if (exams != null)
            {
                if (queue?.ActiveVisitId!=visitId || visit.Stage!=VisitStage.Consulting ||
                    !ValidOrders(playerCase,exams) || queueAnchor==null ||
                    kind(queueAnchor)!="Reception" || Taken(queueAnchor,visit)) return false;
                playerCase.AwaitingReview=true;
                playerCase.RequestedExams.Remove(PlayerDiagnosticCatalog.Assessment);
                playerCase.RequestedExams.AddRange(exams);
            }
            if (queueAnchor == null || kind(queueAnchor) != "Reception") return false;
            playerCase.Status = PlayerClinicalStatus.Queued;
            playerCase.PendingExamId = null;
            visit.Stage = VisitStage.Reception;
            visit.Anchor = queueAnchor;
            visit.Origin = null;
            playerCase.QueueAnchor = null;
            if (queue?.ActiveVisitId == visitId) queue.ActiveVisitId = null;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            visit.Stage = stage;
            visit.Anchor = anchor;
            visit.Origin = origin;
            if (queue != null) queue.ActiveVisitId = active;
            return false;
        }

        internal bool AskPatient(string visitId, bool background,int questionMask=0)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null ||
                (playerCase.Status != PlayerClinicalStatus.Called && playerCase.Status != PlayerClinicalStatus.Ward) ||
                (visit.Stage != VisitStage.Consulting && visit.Stage != VisitStage.Care)) return false;
            var previous=playerCase.Clone();
            playerCase.InterviewAnswers |= questionMask;
            if (background) playerCase.BackgroundAsked = true;
            else playerCase.SymptomsAsked = true;
            if (Save()) return true;
            visit.PlayerClinicalCase=previous;
            return false;
        }

        internal bool RecordPlayerExam(string visitId, string examId,string performedBy=null,long ticks=0)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || (playerCase.Status != PlayerClinicalStatus.Called &&
                playerCase.Status != PlayerClinicalStatus.Ward && playerCase.Status != PlayerClinicalStatus.Exam) ||
                visit.Stage != VisitStage.Consulting && visit.Stage != VisitStage.Care)
                return false;
            var previous = playerCase.Clone();
            if (playerCase.PendingExamId != examId) return false;
            if (!PlayerClinicalCaseRules.RecordExam(playerCase, visit.PatientCase, examId, out _)) return false;
            playerCase.Exams.Last().PerformedBy=performedBy;
            playerCase.Exams.Last().CompletedTicks=ticks;
            if (playerCase.Status == PlayerClinicalStatus.Exam)
                playerCase.Status = visit.Stage == VisitStage.Care ? PlayerClinicalStatus.Ward : PlayerClinicalStatus.Called;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            return false;
        }

        static bool ValidOrders(PlayerClinicalCase record,string[] exams) =>
            record.PendingExamId==null && exams.Length>0 && exams.Distinct().Count()==exams.Length &&
            exams.All(id=>PlayerDiagnosticCatalog.IsExam(id) && id!=PlayerDiagnosticCatalog.Assessment &&
                !record.RequestedExams.Contains(id) && !record.Exams.Any(result=>result.ExamId==id));

        internal bool ChangeOrders(string visitId,string[] exams,bool request)
        {
            var visit=Find(visitId);
            var record=visit?.PlayerClinicalCase;
            if(Blocked || record==null || record.PendingExamId!=null ||
                Queue(record.QueueId)?.Closed!=false) return false;
            bool ward=record.Status==PlayerClinicalStatus.Ward && visit.Stage==VisitStage.Care;
            bool waiting=record.Status==PlayerClinicalStatus.Queued && visit.Stage==VisitStage.Reception;
            bool office=record.Status==PlayerClinicalStatus.Called && visit.Stage==VisitStage.Consulting;
            if(request)
            {
                if(!ward || visit.Anchor?.StartsWith("Couch-",StringComparison.Ordinal)!=true ||
                    Queue(record.QueueId).ActiveVisitId!=visit.Id) return false;
            }
            else if(!(ward || waiting || office)) return false;
            var before=record.Clone();
            if(request)
            {
                if(!ValidOrders(record,exams)) return false;
                record.RequestedExams.AddRange(exams);
            }
            else if(exams.Length!=1 || !record.RequestedExams.Remove(exams[0])) return false;
            if(Save()) return true;
            visit.PlayerClinicalCase=before;
            return false;
        }

        internal bool SaveCarePlan(string visitId,string diagnosis)
        {
            string treatment=PlayerDiagnosticCatalog.Prescription(diagnosis);
            var visit=Find(visitId);
            var record=visit?.PlayerClinicalCase;
            if(Blocked || record==null || record.PendingExamId!=null ||
                !(record.Status==PlayerClinicalStatus.Called && visit.Stage==VisitStage.Consulting ||
                  record.Status==PlayerClinicalStatus.Ward && visit.Stage==VisitStage.Care) ||
                !record.CandidateDiseaseIds.Contains(diagnosis) || !PatientDiseaseCatalog.HasTreatment(treatment))
                return false;
            var before=record.Clone();
            record.DiagnosisId=diagnosis;
            record.TreatmentId=treatment;
            if(Save()) return true;
            visit.PlayerClinicalCase=before;
            return false;
        }

        internal bool CompleteNurseExam(Visit visit,string exam,string performedBy=null,long ticks=0)
        {
            var record=visit.PlayerClinicalCase;
            if(Blocked || Find(visit.Id)!=visit || record==null || record.PendingExamId!=null ||
                Queue(record.QueueId)?.Closed!=false || record.RequestedExams.FirstOrDefault()!=exam ||
                exam==PlayerDiagnosticCatalog.Assessment ||
                !(record.Status==PlayerClinicalStatus.Queued && visit.Stage==VisitStage.Reception ||
                  record.Status==PlayerClinicalStatus.Ward && visit.Stage==VisitStage.Care)) return false;
            var next=record.Clone();
            if(!PlayerClinicalCaseRules.RecordExam(next,visit.PatientCase,exam,out _)) return false;
            next.Exams.Last().ByNurse=true;
            next.Exams.Last().PerformedBy=performedBy;
            next.Exams.Last().CompletedTicks=ticks;
            visit.PlayerClinicalCase=next;
            if(Save()) return true;
            visit.PlayerClinicalCase=record;
            return false;
        }

        internal bool BeginPlayerExam(string visitId, string examId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || (playerCase.Status != PlayerClinicalStatus.Called &&
                playerCase.Status != PlayerClinicalStatus.Ward && playerCase.Status != PlayerClinicalStatus.Following) ||
                !PlayerDiagnosticCatalog.IsExam(examId) ||
                playerCase.Exams.Any(exam => exam.ExamId == examId) || playerCase.PendingExamId != null) return false;
            var previous = playerCase.Clone();
            playerCase.PendingExamId = examId;
            if (examId == PlayerDiagnosticCatalog.Xray || examId == PlayerDiagnosticCatalog.Mri || examId == PlayerDiagnosticCatalog.Blood)
                playerCase.Status = PlayerClinicalStatus.Exam;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            return false;
        }

        internal bool CancelPlayerExam(string visitId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || playerCase.PendingExamId == null) return false;
            var previous = playerCase.Clone();
            playerCase.PendingExamId = null;
            if (playerCase.Status == PlayerClinicalStatus.Exam)
                playerCase.Status = visit.Stage == VisitStage.Care ? PlayerClinicalStatus.Ward : PlayerClinicalStatus.Called;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            return false;
        }



        internal bool SetFollowing(string visitId, bool following)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null) return false;
            var next = following ? PlayerClinicalStatus.Following :
                visit.Stage == VisitStage.Care ? PlayerClinicalStatus.Ward : PlayerClinicalStatus.Called;
            if (following && playerCase.Status != PlayerClinicalStatus.Called && playerCase.Status != PlayerClinicalStatus.Ward)
                return false;
            if (!following && playerCase.Status != PlayerClinicalStatus.Following) return false;
            var previous = playerCase.Status;
            playerCase.Status = next;
            if (Save()) return true;
            playerCase.Status = previous;
            return false;
        }

        internal bool SettlePlayerAtBed(string visitId, string bedId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null ||
                (playerCase.Status != PlayerClinicalStatus.Called && playerCase.Status != PlayerClinicalStatus.Following &&
                    playerCase.Status != PlayerClinicalStatus.Exam && playerCase.Status != PlayerClinicalStatus.Ward) ||
                bedId == null || kind(bedId) != "Bed" || Taken(bedId, visit)) return false;
            var previous = playerCase.Clone();
            var stage = visit.Stage;
            var anchor = visit.Anchor;
            var origin = visit.Origin;
            playerCase.Status = PlayerClinicalStatus.Ward;
            playerCase.PendingExamId = null;
            visit.Stage = VisitStage.Care;
            visit.Anchor = bedId;
            visit.Origin = null;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            visit.Stage = stage;
            visit.Anchor = anchor;
            visit.Origin = origin;
            return false;
        }

        internal bool DischargePlayerVisit(string visitId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || (playerCase.Status != PlayerClinicalStatus.Called &&
                playerCase.Status != PlayerClinicalStatus.Ward) ||
                (visit.Stage != VisitStage.Consulting && visit.Stage != VisitStage.Care)) return false;
            var previous = playerCase.Clone();
            var queue = Queue(playerCase.QueueId);
            string active = queue?.ActiveVisitId;
            var stage = visit.Stage;
            var origin = visit.Origin;
            if (!PlayerClinicalCaseRules.Discharge(playerCase, visit.PatientCase)) return false;
            visit.Stage = VisitStage.Leaving;
            visit.Origin = null;
            if (queue != null && queue.ActiveVisitId == visit.Id) queue.ActiveVisitId = null;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            visit.Stage = stage;
            visit.Origin = origin;
            if (queue != null) queue.ActiveVisitId = active;
            return false;
        }

        internal bool MarkRewardSettled(string visitId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || playerCase.Outcome != "correct" || playerCase.RewardSettled) return false;
            playerCase.RewardSettled = true;
            if (Save()) return true;
            playerCase.RewardSettled = false;
            return false;
        }

        internal bool MarkNotificationDelivered(string visitId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || !playerCase.NotificationPending) return false;
            playerCase.NotificationPending = false;
            if (Save()) return true;
            playerCase.NotificationPending = true;
            return false;
        }

        internal bool BeginReturnToNpc(string visitId)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || playerCase.Status == PlayerClinicalStatus.Npc ||
                (playerCase.Status == PlayerClinicalStatus.Queued && !playerCase.AwaitingReview) ||
                playerCase.Status == PlayerClinicalStatus.Discharged ||
                playerCase.Status == PlayerClinicalStatus.ReturningToNpc) return false;
            var previous = playerCase.Clone();
            var queue = Queue(playerCase.QueueId);
            string active = queue?.ActiveVisitId;
            playerCase.Status = playerCase.Status==PlayerClinicalStatus.Queued ?
                PlayerClinicalStatus.Npc : PlayerClinicalStatus.ReturningToNpc;
            playerCase.RequestedExams.Clear();
            playerCase.AwaitingReview=false;
            playerCase.PendingExamId = null;
            if (queue?.ActiveVisitId == visit.Id) queue.ActiveVisitId = null;
            if (Save()) return true;
            visit.PlayerClinicalCase = previous;
            if (queue != null) queue.ActiveVisitId = active;
            return false;
        }

        internal Visit[] ReturningVisits() => entries.Where(visit =>
            visit.PlayerClinicalCase?.Status == PlayerClinicalStatus.ReturningToNpc).ToArray();

        internal ClinicQueueRecord[] ExpiredQueues(long nowTicks) => clinicQueues
            .Where(queue=>!queue.Closed && queue.ExpiresTicks<=nowTicks).ToArray();

        internal bool RecoverPlayerSessions(string ownerId)
        {
            if(Blocked || string.IsNullOrWhiteSpace(ownerId)) return false;
            var changed=new List<(Visit Visit,PlayerClinicalCase Previous)>();
            foreach(var visit in PlayerVisits(ownerId))
            {
                var record=visit.PlayerClinicalCase;
                if(record.Status==PlayerClinicalStatus.Discharged || record.Status==PlayerClinicalStatus.Npc ||
                    record.Status==PlayerClinicalStatus.ReturningToNpc) continue;
                bool transient=record.Status==PlayerClinicalStatus.Exam || record.Status==PlayerClinicalStatus.Following;
                var prescription=PlayerDiagnosticCatalog.Prescription(record.DiagnosisId);
                if(!transient && prescription==record.TreatmentId) continue;
                changed.Add((visit,record.Clone()));
                record.TreatmentId=prescription;
                if(!transient) continue;
                record.Status=visit.Stage==VisitStage.Care ? PlayerClinicalStatus.Ward : PlayerClinicalStatus.Called;
                record.PendingExamId=null;
            }
            if(changed.Count==0 || Save()) return true;
            foreach(var item in changed) item.Visit.PlayerClinicalCase=item.Previous;
            return false;
        }

        internal bool CompleteNpcHandoff(string visitId, string clinicSeat)
        {
            var visit = entries.FirstOrDefault(item => item.Id == visitId);
            var playerCase = visit?.PlayerClinicalCase;
            if (Blocked || playerCase == null || playerCase.Status != PlayerClinicalStatus.ReturningToNpc ||
                clinicSeat == null || kind(clinicSeat) != "Clinic" || Taken(clinicSeat, visit)) return false;
            var priorStage = visit.Stage;
            var priorAnchor = visit.Anchor;
            var priorOrigin = visit.Origin;
            playerCase.Status = PlayerClinicalStatus.Npc;
            playerCase.QueueAnchor = null;
            visit.Stage = VisitStage.ToClinic;
            visit.Anchor = clinicSeat;
            visit.Origin = null;
            if (Save()) return true;
            playerCase.Status = PlayerClinicalStatus.ReturningToNpc;
            visit.Stage = priorStage;
            visit.Anchor = priorAnchor;
            visit.Origin = priorOrigin;
            return false;
        }

        internal bool CloseQueue(string queueId)
        {
            var queue = Queue(queueId);
            if (Blocked || queue == null || queue.Closed || queue.ActiveVisitId != null) return false;
            var previous = queue.Clone();
            var changed = new List<Visit>();
            foreach (var visit in QueueVisits(queueId))
            {
                if (visit.PlayerClinicalCase.Status != PlayerClinicalStatus.Queued) continue;
                changed.Add(visit);
                visit.PlayerClinicalCase.Status = PlayerClinicalStatus.Npc;
            }
            queue.Closed = true;
            if (Save()) return true;
            clinicQueues[clinicQueues.IndexOf(queue)] = previous;
            foreach (var visit in changed) visit.PlayerClinicalCase.Status = PlayerClinicalStatus.Queued;
            return false;
        }

        internal static string AnchorKind(string role,string scene,string zone)
        {
            if (zone=="Reception" && (role=="Patient" && scene=="Talk" || role=="Visitor" && scene=="Seat"))
                return "Reception";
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

        // Keep the departure anchor for routing and reload, but release its reservation at discharge.
        static bool ReservesPlace(Visit v) => v.Stage!=VisitStage.Leaving ||
            v.PlayerClinicalCase?.Status!=PlayerClinicalStatus.Discharged;

        internal bool Taken(string anchor, Visit except=null) =>
            entries.Any(v=>v!=except && ReservesPlace(v) && (v.Anchor==anchor || v.Origin==anchor));

        internal Visit Admit(int limit,string seat)
        {
            if (Blocked || NpcVisitCount>=limit || entries.Count>=HealthSettings.Maximum+HealthSettings.ClinicQueueMaximum ||
                seat==null || Taken(seat)) return null;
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
            var line=entries.Where(x=>x.Stage==v.Stage &&
                (x.PlayerClinicalCase==null || x.PlayerClinicalCase.Status==PlayerClinicalStatus.Npc));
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
                (v.PlayerClinicalCase?.Status==PlayerClinicalStatus.Discharged &&
                    (v.PlayerClinicalCase.Outcome=="correct" && !v.PlayerClinicalCase.RewardSettled ||
                     v.PlayerClinicalCase.NotificationPending)) ||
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
            if (Blocked || !Valid(entries,false,false,clinicQueues)) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path+".tmp",json.Serialize(new Snapshot
                {
                    Version=5,
                    Visits=entries,
                    ClinicQueues=clinicQueues,
                    ClinicWeeks=clinicWeeks
                }));
                if (File.Exists(path)) File.Replace(path+".tmp",path,path+".bak");
                else File.Move(path+".tmp",path);
                return true;
            }
            catch (Exception e) { log("Visit save failed: " + e.Message); return false; }
        }
    }
}
