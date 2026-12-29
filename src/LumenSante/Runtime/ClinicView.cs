using System;
using System.Linq;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal sealed class ClinicPatientProfile
    {
        static readonly string[] BloodTypes={"A+","A-","B+","B-","AB+","AB-","O+","O-"};
        static readonly string[] PastExams={"Routine blood count","Electrolyte panel","Kidney function panel",
            "Liver function panel","Routine glucose test"};

        internal readonly int Age;
        internal readonly string Phone, BloodType;
        internal readonly (string Name,int MonthsAgo)[] History;

        internal ClinicPatientProfile(Visit visit)
        {
            // A visit keeps its profile across reloads, including saves made before Details existed.
            var random=new Random(Guid.Parse(visit.Id).GetHashCode());
            string band=visit.PatientCase.AgeBandId;
            Age=band=="young-adult" ? random.Next(18,30) : band=="older-adult" ? random.Next(65,90) : random.Next(30,65);
            Phone="+1 (213) 555-"+random.Next(100,200).ToString("D4");
            BloodType=BloodTypes[random.Next(BloodTypes.Length)];
            var pool=PastExams.ToList();
            History=new (string,int)[random.Next(2,5)];
            int months=0;
            for(int i=0;i<History.Length;i++)
            {
                months+=random.Next(3,13);
                int index=random.Next(pool.Count);
                History[i]=(pool[index],months);
                pool.RemoveAt(index);
            }
        }
    }

    internal sealed class ClinicPatientView
    {
        internal readonly string Id, Name, Status, Complaint, Symptoms, Background;
        internal readonly ClinicPatientProfile Profile;
        internal readonly string[] Candidates, Findings;
        internal readonly int InterviewAnswers;
        internal readonly string[] Replies=new string[PatientInterview.Questions.Length];
        internal readonly string DiagnosisId, Diagnosis, TreatmentId, Treatment;
        internal readonly string PendingExamId;
        internal readonly bool SymptomsAsked, BackgroundAsked, CanInteract, InWard;
        internal readonly bool OnCouch, Waiting, CanOrder;
        internal readonly string NursingExam;
        internal readonly string[] Requested, Completed, CandidateIds;

        internal ClinicPatientView(Visit visit,string nursingExam=null,bool present=false)
        {
            Id=visit.Id;
            Name=visit.Name;
            Profile=new ClinicPatientProfile(visit);
            var playerCase=visit.PlayerClinicalCase;
            Status=playerCase.Status.ToString();
            NursingExam=nursingExam;
            Waiting=playerCase.Status==PlayerClinicalStatus.Queued;
            CanInteract=nursingExam==null && (playerCase.Status==PlayerClinicalStatus.Called && visit.Stage==VisitStage.Consulting ||
                playerCase.Status==PlayerClinicalStatus.Ward && visit.Stage==VisitStage.Care);
            InWard=playerCase.Status==PlayerClinicalStatus.Ward;
            PendingExamId=playerCase.PendingExamId;
            Requested=playerCase.RequestedExams.ToArray();
            Completed=playerCase.Exams.Select(item=>item.ExamId).ToArray();
            CandidateIds=playerCase.CandidateDiseaseIds.ToArray();
            OnCouch=InWard && visit.Anchor?.StartsWith("Couch-",StringComparison.Ordinal)==true;
            CanOrder=present && CanInteract && PendingExamId==null && (!InWard || OnCouch);
            SymptomsAsked=playerCase.SymptomsAsked;
            InterviewAnswers=playerCase.InterviewAnswers;
            for(int i=0;i<Replies.Length;i++)
                if((InterviewAnswers & (1<<i))!=0) Replies[i]=PatientInterview.Answer(visit,i);
            BackgroundAsked=playerCase.BackgroundAsked;
            if(PatientDiseaseCatalog.TryResolveComplaint(visit.PatientCase.ComplaintId,visit.PatientCase.HistoryId,out var presentation))
            {
                Complaint=presentation.Complaint;
                Symptoms=string.Join(", ",presentation.Symptoms.Select(PlayerDiagnosticCatalog.Humanize));
            }
            Background="";
            if(PatientDiseaseCatalog.IsAgeBand(visit.PatientCase.AgeBandId) &&
                PatientDiseaseCatalog.IsRoutine(visit.PatientCase.RoutineId))
                Background=PlayerDiagnosticCatalog.Humanize(visit.PatientCase.AgeBandId)+" · "+
                    PlayerDiagnosticCatalog.Humanize(visit.PatientCase.RoutineId)+" · "+
                    PlayerDiagnosticCatalog.Humanize(visit.PatientCase.HistoryId);
            Candidates=playerCase.CandidateDiseaseIds.Select(PlayerDiagnosticCatalog.DiseaseName).ToArray();
            Findings=playerCase.Exams.Select(exam=>PlayerDiagnosticCatalog.ExamName(exam.ExamId)+": "+
                PlayerDiagnosticCatalog.ResultName(exam.ExamId,exam.ResultId,visit.Id)+(exam.ByNurse ? " (Nursing)" : "")).ToArray();
            DiagnosisId=playerCase.DiagnosisId;
            Diagnosis=DiagnosisId==null ? "Not selected" : PlayerDiagnosticCatalog.DiseaseName(DiagnosisId);
            TreatmentId=playerCase.TreatmentId;
            Treatment=TreatmentId==null ? "Not prescribed" : PlayerDiagnosticCatalog.TreatmentName(TreatmentId);
        }
    }

    internal sealed class LabReport
    {
        internal readonly string VisitId, Patient;
        internal readonly PatientExamRecord Exam;
        internal string Key=>VisitId+"/"+Exam.ExamId;
        internal string Date=>Exam.CompletedTicks>0 && Exam.CompletedTicks<=DateTime.MaxValue.Ticks ?
            new DateTime(Exam.CompletedTicks).ToString("dd MMM yyyy  HH:mm",System.Globalization.CultureInfo.InvariantCulture) :
            "Date unavailable";
        internal string Method
        {
            get
            {
                switch(Exam.ExamId)
                {
                    case PlayerDiagnosticCatalog.Blood: return "Venous blood / automated cell count";
                    case PlayerDiagnosticCatalog.Xray: return "Digital radiography / projection review";
                    case PlayerDiagnosticCatalog.Mri: return "Magnetic resonance / cross-sectional imaging";
                    case PlayerDiagnosticCatalog.Temperature: return "Bedside digital thermometry";
                    default: return "Structured symptom and history interview";
                }
            }
        }
        internal LabReport(string id,string patient,PatientExamRecord exam)
        {
            VisitId=id;
            Patient=patient;
            Exam=exam;
        }

        internal static LabReport[] Index(Visit[] visits,DischargeNotice[] history)
        {
            var current=visits.SelectMany(v=>v.PlayerClinicalCase.Exams.Select(e=>new LabReport(v.Id,v.Name,e)));
            var archived=history.Where(n=>n.Exams!=null).SelectMany(n=>n.Exams
                .Where(e=>e!=null && PlayerDiagnosticCatalog.IsExam(e.ExamId))
                .Select(e=>new LabReport(n.VisitId,n.Patient,e)));
            return current.Concat(archived).GroupBy(r=>r.Key).Select(g=>g.First())
                .OrderByDescending(r=>r.Exam.CompletedTicks).ToArray();
        }
    }

    internal sealed class ClinicView
    {
        internal readonly LabReport[] Reports;
        internal readonly string[] WaitingNames, WaitingIds, WaitingStatus, Schedule, CallableIds;
        internal readonly bool OnDuty, CanCall;
        internal readonly string CallMessage, ActiveId, ActiveName;
        internal readonly int PatientHandle;
        internal readonly ClinicPatientView Patient;
        internal readonly string Stamp;
        readonly Func<string,ClinicPatientView> resolve;
        internal ClinicPatientView PatientFor(string id)=>id==null ? null : resolve(id);

        internal ClinicView(bool onDuty,bool canCall,Visit[] queued,Visit active,Visit displayed=null,
            string[] scheduled=null,string callMessage=null,Func<string,string> nursingExamFor=null,int handle=0,
            LabReport[] reports=null,string presentId=null)
        {
            OnDuty=onDuty;
            CanCall=canCall;
            ActiveId=active?.Id;
            ActiveName=active?.Name;
            PatientHandle=handle;
            CallMessage=callMessage ?? (canCall ? "Select a patient to call." : "Start your shift to call.");
            queued=queued ?? Array.Empty<Visit>();
            Schedule=scheduled ?? Array.Empty<string>();
            var listed=(active?.PlayerClinicalCase==null ? Array.Empty<Visit>() : new[]{active})
                .Concat(queued.Where(v=>v.Id!=active?.Id)).ToArray();
            WaitingNames=listed.Select(v=>v.Name).ToArray();
            WaitingIds=listed.Select(v=>v.Id).ToArray();
            Reports=reports ?? LabReport.Index(listed,Array.Empty<DischargeNotice>());
            bool Busy(Visit v)=>nursingExamFor?.Invoke(v.Id)!=null;
            CallableIds=listed.Where(v=>(active==null || v.Id==active.Id) && !Busy(v) &&
                VisitBook.CanRecall(v)).Select(v=>v.Id).ToArray();
            WaitingStatus=listed.Select(v=>v.Id==active?.Id ?
                (Busy(v) ? "With nurse" : v.Stage==VisitStage.ToOffice ? "En route" :
                    v.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward ?
                        (v.Anchor?.StartsWith("Couch-",StringComparison.Ordinal)==true ? "On exam couch" : "In ward") :
                    v.PlayerClinicalCase.PendingExamId!=null ? "Exam in progress" : "In consultation") :
                Busy(v) ? "With nurse" :
                v.PlayerClinicalCase.RequestedExams.Count>0 ? "Exam ordered" :
                v.PlayerClinicalCase.AwaitingReview ? "Review" : "Waiting").ToArray();
            var cache=new System.Collections.Generic.Dictionary<string,ClinicPatientView>();
            resolve=id=>
            {
                if(cache.TryGetValue(id,out var snapshot)) return snapshot;
                var visit=listed.FirstOrDefault(v=>v.Id==id);
                if(visit==null) return null;
                return cache[id]=new ClinicPatientView(visit,nursingExamFor?.Invoke(id),
                    onDuty && id==ActiveId && id==presentId);
            };
            Patient=PatientFor(displayed?.Id);
            Stamp=string.Join("|",new[]{onDuty.ToString(),canCall.ToString(),ActiveId,Patient?.Id,
                displayed?.Stage.ToString(),Patient?.Status,Patient?.SymptomsAsked.ToString(),
                Patient?.BackgroundAsked.ToString(),Patient?.InterviewAnswers.ToString(),Patient?.DiagnosisId,Patient?.TreatmentId,
                Patient==null ? "" : string.Join(",",Patient.Findings),
                presentId,string.Join(",",listed.Select(v=>v.Id+":"+nursingExamFor?.Invoke(v.Id)+":"+
                    string.Join("+",v.PlayerClinicalCase.RequestedExams)+":"+v.PlayerClinicalCase.Exams.Count)),string.Join(",",WaitingStatus),Patient?.NursingExam,
                Reports.Length.ToString(),Reports.FirstOrDefault()?.Key,
                string.Join(",",Schedule),CallMessage,Patient?.PendingExamId,
                Patient==null ? "" : string.Join(",",Patient.Requested)});
        }
    }
}
