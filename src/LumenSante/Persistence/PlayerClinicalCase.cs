using System;
using System.Collections.Generic;
using System.Linq;

namespace LumenSante.Persistence
{
    internal enum PlayerClinicalStatus
    {
        Queued, Called, Following, Exam, Ward, ReturningToNpc, Npc, Discharged
    }

    internal sealed class PlayerClinicalCase
    {
        public string OwnerId;
        public string QueueId;
        public string QueueAnchor;
        public PlayerClinicalStatus Status;
        public List<string> CandidateDiseaseIds = new List<string>();
        public List<PatientExamRecord> Exams = new List<PatientExamRecord>();
        public string PendingExamId;
        public List<string> RequestedExams = new List<string>();
        public string DiagnosisId;
        public string TreatmentId;
        public string Outcome;
        public bool AwaitingReview;
        public bool SymptomsAsked;
        public int InterviewAnswers;
        public bool BackgroundAsked;
        public bool RewardSettled;
        public bool NotificationPending;

        internal PlayerClinicalCase Clone() => new PlayerClinicalCase
        {
            OwnerId = OwnerId,
            QueueId = QueueId,
            QueueAnchor = QueueAnchor,
            Status = Status,
            CandidateDiseaseIds = CandidateDiseaseIds == null ? null : new List<string>(CandidateDiseaseIds),
            Exams = Exams == null ? null : Exams.Select(x => x?.Clone()).ToList(),
            PendingExamId = PendingExamId,
            RequestedExams = new List<string>(RequestedExams),
            DiagnosisId = DiagnosisId,
            TreatmentId = TreatmentId,
            Outcome = Outcome,
            AwaitingReview = AwaitingReview,
            SymptomsAsked = SymptomsAsked,
            InterviewAnswers = InterviewAnswers,
            BackgroundAsked = BackgroundAsked,
            RewardSettled = RewardSettled,
            NotificationPending = NotificationPending
        };
    }

    internal sealed class ClinicQueueRecord
    {
        public string Id;
        public string OwnerId;
        public long DayTicks;
        public long ExpiresTicks;
        public int Size;
        public bool Prepared;
        public bool Closed;
        public string ActiveVisitId;
        public List<string> VisitIds = new List<string>();

        internal ClinicQueueRecord Clone() => new ClinicQueueRecord
        {
            Id = Id,
            OwnerId = OwnerId,
            DayTicks = DayTicks,
            ExpiresTicks = ExpiresTicks,
            Size = Size,
            Prepared = Prepared,
            Closed = Closed,
            ActiveVisitId = ActiveVisitId,
            VisitIds = VisitIds == null ? null : new List<string>(VisitIds)
        };
    }

    internal sealed class ClinicAppointment
    {
        public string Id, Name, Model;
        public long DayTicks;
        public bool Materialized;
        public PatientCase PatientCase;
    }

    internal sealed class ClinicWeeklySchedule
    {
        public string OwnerId;
        public long WeekTicks;
        public int Size;
        public List<ClinicAppointment> Appointments = new List<ClinicAppointment>();
    }

    internal static class PlayerDiagnosticCatalog
    {
        internal const string Assessment = "assessment";
        internal const string Temperature = "temperature";
        internal const string Blood = "blood";
        internal const string Xray = "xray";
        internal const string Mri = "mri";

        private static readonly string[] examIds = { Assessment, Temperature, Blood, Xray, Mri };
        private static readonly string[] diseaseIds =
        {
            "common-cold", "mild-influenza", "seasonal-rhinitis", "mild-sinusitis", "acute-otitis",
            "conjunctivitis", "mild-reflux", "mild-gastroenteritis", "migraine", "contact-dermatitis"
        };

        // Columns follow examIds: interview, temperature, blood, X-ray and MRI.
        private static readonly string[][] patterns =
        {
            new[] { "A", "A", "A", "A", "A" },
            new[] { "B", "B", "B", "B", "B" },
            new[] { "A", "A", "A", "A", "B" },
            new[] { "B", "B", "B", "B", "A" },
            new[] { "A", "A", "A", "B", "A" },
            new[] { "B", "B", "B", "A", "B" },
            new[] { "A", "A", "B", "A", "A" },
            new[] { "B", "B", "A", "B", "B" },
            new[] { "A", "B", "A", "A", "A" },
            new[] { "B", "A", "B", "B", "B" }
        };

        internal static IReadOnlyList<string> ExamIds => examIds;
        internal static string[] AllDiseaseIds => PatientDiseaseCatalog.Ids.ToArray();
        internal static bool IsExam(string examId) => examIds.Contains(examId, StringComparer.Ordinal);
        internal static string ExamName(string examId)
        {
            switch (examId)
            {
                case Assessment: return "Symptom interview";
                case Temperature: return "Temperature";
                case Blood: return "Blood sample";
                case Xray: return "X-ray";
                case Mri: return "MRI";
                default: return "Unknown exam";
            }
        }

        internal static string ResultFor(string diseaseId, string examId)
        {
            int disease = Array.IndexOf(diseaseIds, diseaseId);
            int exam = Array.IndexOf(examIds, examId);
            if (disease < 0 || exam < 0 || !PatientDiseaseCatalog.TryGet(diseaseId, out _)) return null;
            return patterns[disease][exam] == "A" ? "pattern-a" : "pattern-b";
        }

        // Stable save codes drive both the game's simulated report and the diagnostic filter.
        internal static string ResultName(string exam,string resultId,string visitId)
        {
            // Small variations are cosmetic and stable across reloads. Only the catalog code filters diagnoses.
            int reading=Guid.TryParse(visitId,out var id) ? (id.GetHashCode() & int.MaxValue)%10 : 0;
            bool changed=resultId=="pattern-b";
            if(exam==Assessment) return changed ? "Symptom score "+(7+reading%3)+"/10 - marked discomfort" :
                "Symptom score "+(2+reading%3)+"/10 - mild discomfort";
            if(!changed) return "Inconclusive exam";
            switch(exam)
            {
                case Temperature: return "38."+reading+" °C - elevated temperature";
                case Blood: return "14."+reading+" K/uL - high white cell count";
                case Xray: return (10+reading)+"% opacity - focal shadow";
                case Mri: return (15+reading)+"% signal increase - focal change";
                default: return "Inconclusive exam";
            }
        }

        internal static string Prescription(string diagnosis) =>
            diagnosis!=null && PatientDiseaseCatalog.TryGet(diagnosis,out var disease) ? disease.TreatmentId : null;

        internal static string Humanize(string id) => string.IsNullOrWhiteSpace(id) ? "Unknown" :
            string.Join(" ",id.Split('-').Select(part=>part.Length==0 ? part :
                char.ToUpperInvariant(part[0])+part.Substring(1)));

        internal static string DiseaseName(string id) => PatientDiseaseCatalog.TryGet(id,out var definition)
            ? Humanize(definition.Id) : "Unknown diagnosis";

        internal static string TreatmentName(string id)
        {
            var definition=PatientDiseaseCatalog.All.FirstOrDefault(item=>item.TreatmentId==id);
            return definition==null ? "Unknown treatment" : definition.Treatment;
        }

        internal static string[] FilterCandidates(IEnumerable<string> candidates, string examId, string resultId)
        {
            if (candidates == null || !IsExam(examId) || (resultId != "pattern-a" && resultId != "pattern-b"))
                return Array.Empty<string>();
            return candidates.Where(id => ResultFor(id, examId) == resultId)
                .Distinct(StringComparer.Ordinal).ToArray();
        }

        internal static bool IsCompleteAndUnique()
        {
            if (diseaseIds.Length != PatientDiseaseCatalog.All.Count || patterns.Length != diseaseIds.Length ||
                patterns.Any(row => row.Length != examIds.Length || row.Any(value => value != "A" && value != "B"))) return false;
            var signatures = diseaseIds.Select(id => string.Join("", examIds.Select(exam => ResultFor(id, exam)))).ToArray();
            return diseaseIds.All(id => PatientDiseaseCatalog.TryGet(id, out _)) &&
                signatures.Distinct(StringComparer.Ordinal).Count() == diseaseIds.Length &&
                examIds.All(exam => diseaseIds.Count(id => ResultFor(id, exam) == "pattern-a") == 5);
        }
    }

    internal static class PlayerClinicalCaseRules
    {
        private static readonly HashSet<string> outcomes = new HashSet<string>(StringComparer.Ordinal)
        {
            "correct", "incorrect"
        };

        internal static PlayerClinicalCase Create(string ownerId, string queueId, string diseaseId) =>
            new PlayerClinicalCase
            {
                OwnerId = ownerId,
                QueueId = queueId,
                Status = PlayerClinicalStatus.Queued,
                CandidateDiseaseIds = PlayerDiagnosticCatalog.AllDiseaseIds.ToList(),
                Exams = new List<PatientExamRecord>()
            };

        internal static bool Valid(PlayerClinicalCase playerCase, PatientCase patientCase)
        {
            if (!PlayerDiagnosticCatalog.IsCompleteAndUnique() || playerCase == null || patientCase == null ||
                !Guid.TryParseExact(playerCase.OwnerId, "N", out _) ||
                string.IsNullOrWhiteSpace(playerCase.QueueId) || playerCase.QueueId.Length > 96 ||
                !Enum.IsDefined(typeof(PlayerClinicalStatus), playerCase.Status) ||
                playerCase.CandidateDiseaseIds == null || playerCase.Exams == null ||
                playerCase.RequestedExams == null || playerCase.RequestedExams.Any(id => !PlayerDiagnosticCatalog.IsExam(id)) ||
                playerCase.RequestedExams.Distinct().Count()!=playerCase.RequestedExams.Count ||
                playerCase.CandidateDiseaseIds.Count == 0 ||
                playerCase.CandidateDiseaseIds.Distinct(StringComparer.Ordinal).Count() != playerCase.CandidateDiseaseIds.Count ||
                playerCase.CandidateDiseaseIds.Any(id => !PatientDiseaseCatalog.TryGet(id, out _)) ||
                !playerCase.CandidateDiseaseIds.Contains(patientCase.DiseaseId, StringComparer.Ordinal) ||
                playerCase.Exams.Any(exam => exam == null || !PlayerDiagnosticCatalog.IsExam(exam.ExamId) ||
                    (exam.ResultId != "pattern-a" && exam.ResultId != "pattern-b")) ||
                playerCase.Exams.Select(exam => exam.ExamId).Distinct(StringComparer.Ordinal).Count() != playerCase.Exams.Count ||
                playerCase.Exams.Any(exam => exam.ResultId != PlayerDiagnosticCatalog.ResultFor(patientCase.DiseaseId, exam.ExamId)) ||
                (playerCase.PendingExamId != null && (!PlayerDiagnosticCatalog.IsExam(playerCase.PendingExamId) ||
                    playerCase.Exams.Any(exam => exam.ExamId == playerCase.PendingExamId))) ||
                (playerCase.DiagnosisId != null && !PatientDiseaseCatalog.TryGet(playerCase.DiagnosisId, out _)) ||
                (playerCase.TreatmentId != null && !PatientDiseaseCatalog.HasTreatment(playerCase.TreatmentId))) return false;

            string[] candidates = PlayerDiagnosticCatalog.AllDiseaseIds;
            foreach (var exam in playerCase.Exams)
                candidates = PlayerDiagnosticCatalog.FilterCandidates(candidates, exam.ExamId, exam.ResultId);
            if (candidates.Length == 0 || candidates.Length != playerCase.CandidateDiseaseIds.Count ||
                candidates.Any(id => !playerCase.CandidateDiseaseIds.Contains(id, StringComparer.Ordinal))) return false;

            if (playerCase.Status == PlayerClinicalStatus.Discharged)
            {
                if (!outcomes.Contains(playerCase.Outcome) || playerCase.PendingExamId != null) return false;

                if (playerCase.Outcome == "incorrect" && playerCase.RewardSettled) return false;
            }
            else if (playerCase.Outcome != null || playerCase.RewardSettled || playerCase.NotificationPending)
                return false;

            return true;
        }

        internal static bool RecordExam(PlayerClinicalCase playerCase, PatientCase patientCase, string examId,
            out string resultId)
        {
            resultId = null;
            if (playerCase == null || patientCase == null || !Valid(playerCase, patientCase) ||
                playerCase.Status == PlayerClinicalStatus.Discharged || !PlayerDiagnosticCatalog.IsExam(examId) ||
                playerCase.Exams.Any(exam => exam.ExamId == examId)) return false;
            resultId = PlayerDiagnosticCatalog.ResultFor(patientCase.DiseaseId, examId);
            if (resultId == null) return false;
            playerCase.Exams.Add(new PatientExamRecord { ExamId = examId, ResultId = resultId });
            playerCase.RequestedExams.Remove(examId);
            playerCase.CandidateDiseaseIds = PlayerDiagnosticCatalog.FilterCandidates(
                playerCase.CandidateDiseaseIds, examId, resultId).ToList();
            playerCase.PendingExamId = null;
            return Valid(playerCase, patientCase);
        }

        internal static bool Discharge(PlayerClinicalCase playerCase, PatientCase patientCase)
        {
            if (playerCase == null || patientCase == null || playerCase.Status == PlayerClinicalStatus.Discharged ||
                !Valid(playerCase, patientCase) || playerCase.PendingExamId != null) return false;
            bool correct = playerCase.DiagnosisId == patientCase.DiseaseId &&
                PlayerDiseaseTreatmentMatches(playerCase.TreatmentId, patientCase.DiseaseId);
            playerCase.Outcome = correct ? "correct" : "incorrect";
            playerCase.Status = PlayerClinicalStatus.Discharged;
            playerCase.NotificationPending = true;
            return Valid(playerCase, patientCase);
        }

        private static bool PlayerDiseaseTreatmentMatches(string treatmentId, string diseaseId) =>
            PatientDiseaseCatalog.TryGet(diseaseId, out var disease) && disease.TreatmentId == treatmentId;
    }
}
