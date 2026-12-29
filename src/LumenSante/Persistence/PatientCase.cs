using System;
using System.Collections.Generic;
using System.Linq;

namespace LumenSante.Persistence
{
    internal enum PatientCaseStep
    {
        Pending, Intake, ExamStarted, ExamCompleted, Diagnosed, TreatmentCompleted
    }

    internal sealed class PatientExamRecord
    {
        public string ExamId;
        public string ResultId;

        public bool ByNurse;
        public string PerformedBy;
        public long CompletedTicks;

        internal PatientExamRecord Clone() => (PatientExamRecord)MemberwiseClone();
    }

    internal sealed class PatientCase
    {
        public string DiseaseId;
        public string ComplaintId;
        public string AgeBandId;
        public string RoutineId;
        public string HistoryId;
        public List<string> CandidateDiseaseIds = new List<string>();
        public List<PatientExamRecord> Exams = new List<PatientExamRecord>();
        public string ExamId;
        public PatientCaseStep Step;
        public string DiagnosisId;
        public string TreatmentId;
        public bool TreatmentCompleted;
        public int ConsultDurationMs;
        public int ElapsedConsultMs;

        internal PatientCase Clone() => new PatientCase
        {
            DiseaseId = DiseaseId,
            ComplaintId = ComplaintId,
            AgeBandId = AgeBandId,
            RoutineId = RoutineId,
            HistoryId = HistoryId,
            CandidateDiseaseIds = CandidateDiseaseIds == null ? null : new List<string>(CandidateDiseaseIds),
            Exams = Exams == null ? null : Exams.Select(x => x?.Clone()).ToList(),
            ExamId = ExamId,
            Step = Step,
            DiagnosisId = DiagnosisId,
            TreatmentId = TreatmentId,
            TreatmentCompleted = TreatmentCompleted,
            ConsultDurationMs = ConsultDurationMs,
            ElapsedConsultMs = ElapsedConsultMs
        };
    }

    internal static class PatientCaseFactory
    {
        internal static PatientCase CreateRandom(int consultDurationMs, Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var definitions = PatientDiseaseCatalog.All;
            return Create(definitions[random.Next(definitions.Count)].Id, consultDurationMs, random);
        }

        internal static PatientCase Create(string diseaseId, int consultDurationMs, Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (!PatientDiseaseCatalog.TryGet(diseaseId, out var definition))
                throw new ArgumentException("Unknown patient disease", nameof(diseaseId));
            if (consultDurationMs < 30000 || consultDurationMs > 60000)
                throw new ArgumentOutOfRangeException(nameof(consultDurationMs));

            return new PatientCase
            {
                DiseaseId = definition.Id,
                ComplaintId = definition.ComplaintId,
                AgeBandId = PatientDiseaseCatalog.AgeBands[random.Next(PatientDiseaseCatalog.AgeBands.Count)],
                RoutineId = PatientDiseaseCatalog.Routines[random.Next(PatientDiseaseCatalog.Routines.Count)],
                HistoryId = definition.HistoryIds[random.Next(definition.HistoryIds.Length)],
                CandidateDiseaseIds = PatientDiseaseCatalog.Ids.ToList(),
                Exams = new List<PatientExamRecord>(),
                Step = PatientCaseStep.Pending,
                ConsultDurationMs = consultDurationMs,
                ElapsedConsultMs = 0
            };
        }
    }

    internal static class PatientCaseRules
    {
        private static int ExamStartAt(int total) => total / 5;
        private static int ExamResultAt(int total) => total / 2;
        private static int DiagnosisAt(int total) => total * 7 / 10;
        private static int TreatmentAt(int total) => total * 9 / 10;

        internal static bool Valid(PatientCase patientCase)
        {
            if (patientCase == null || !PatientDiseaseCatalog.TryGet(patientCase.DiseaseId, out var definition) ||
                patientCase.ComplaintId != definition.ComplaintId ||
                !PatientDiseaseCatalog.TryResolveComplaint(patientCase.ComplaintId,patientCase.HistoryId,out var complaintDefinition) ||
                complaintDefinition.Id!=definition.Id ||
                !PatientDiseaseCatalog.IsAgeBand(patientCase.AgeBandId) ||
                !PatientDiseaseCatalog.IsRoutine(patientCase.RoutineId) ||
                !PatientDiseaseCatalog.HasHistory(patientCase.DiseaseId, patientCase.HistoryId) ||
                patientCase.ConsultDurationMs < 30000 || patientCase.ConsultDurationMs > 60000 ||
                patientCase.ElapsedConsultMs < 0 || patientCase.ElapsedConsultMs > patientCase.ConsultDurationMs ||
                !Enum.IsDefined(typeof(PatientCaseStep), patientCase.Step) ||
                patientCase.CandidateDiseaseIds == null || patientCase.Exams == null)
                return false;

            var candidates = patientCase.CandidateDiseaseIds;
            if (candidates.Any(x => !PatientDiseaseCatalog.TryGet(x, out _)) ||
                candidates.Distinct(StringComparer.Ordinal).Count() != candidates.Count ||
                !candidates.Contains(patientCase.DiseaseId, StringComparer.Ordinal)) return false;

            bool examStarted = patientCase.Step >= PatientCaseStep.ExamStarted;
            bool examCompleted = patientCase.Step >= PatientCaseStep.ExamCompleted;
            bool diagnosed = patientCase.Step >= PatientCaseStep.Diagnosed;
            bool treated = patientCase.Step == PatientCaseStep.TreatmentCompleted;
            if (examStarted ? !string.Equals(patientCase.ExamId, definition.ExamId, StringComparison.Ordinal) :
                !string.IsNullOrEmpty(patientCase.ExamId)) return false;
            if (patientCase.Exams.Any(x => x == null || string.IsNullOrWhiteSpace(x.ExamId) ||
                string.IsNullOrWhiteSpace(x.ResultId))) return false;
            if (patientCase.Exams.Count != (examCompleted ? 1 : 0)) return false;
            if (examCompleted && (patientCase.Exams[0].ExamId != definition.ExamId ||
                patientCase.Exams[0].ResultId != definition.ExamResultId || candidates.Count != 1 ||
                candidates[0] != patientCase.DiseaseId)) return false;
            if (!examCompleted && (candidates.Count != PatientDiseaseCatalog.All.Count ||
                !PatientDiseaseCatalog.Ids.All(x => candidates.Contains(x, StringComparer.Ordinal)))) return false;
            if (diagnosed ? !string.Equals(patientCase.DiagnosisId, definition.Id, StringComparison.Ordinal) :
                !string.IsNullOrEmpty(patientCase.DiagnosisId)) return false;
            if (treated != patientCase.TreatmentCompleted ||
                (treated ? !string.Equals(patientCase.TreatmentId, definition.TreatmentId, StringComparison.Ordinal) :
                    !string.IsNullOrEmpty(patientCase.TreatmentId))) return false;

            int examStart=ExamStartAt(patientCase.ConsultDurationMs);
            int examResult=ExamResultAt(patientCase.ConsultDurationMs);
            int diagnosisAt=DiagnosisAt(patientCase.ConsultDurationMs);
            int treatmentAt=TreatmentAt(patientCase.ConsultDurationMs);
            if ((patientCase.Step==PatientCaseStep.Pending && patientCase.ElapsedConsultMs!=0) ||
                (patientCase.Step==PatientCaseStep.Intake && patientCase.ElapsedConsultMs>=examStart) ||
                (patientCase.Step==PatientCaseStep.ExamStarted &&
                    (patientCase.ElapsedConsultMs<examStart || patientCase.ElapsedConsultMs>=examResult)) ||
                (patientCase.Step==PatientCaseStep.ExamCompleted &&
                    (patientCase.ElapsedConsultMs<examResult || patientCase.ElapsedConsultMs>=diagnosisAt)) ||
                (patientCase.Step==PatientCaseStep.Diagnosed &&
                    (patientCase.ElapsedConsultMs<diagnosisAt || patientCase.ElapsedConsultMs>=treatmentAt)) ||
                (patientCase.Step==PatientCaseStep.TreatmentCompleted && patientCase.ElapsedConsultMs<treatmentAt)) return false;

            return true;
        }

        internal static bool Advance(PatientCase patientCase, int elapsedMs, out string[] events)
        {
            events = Array.Empty<string>();
            if (!Valid(patientCase) || elapsedMs < 0) return false;
            int nextElapsed = Math.Min(patientCase.ConsultDurationMs, patientCase.ElapsedConsultMs + elapsedMs);
            patientCase.ElapsedConsultMs = nextElapsed;
            var emitted = new List<string>();
            bool advanced;
            do
            {
                advanced = false;
                if (patientCase.Step == PatientCaseStep.Pending)
                {
                    patientCase.Step = PatientCaseStep.Intake;
                    emitted.Add("CaseStarted disease=" + patientCase.DiseaseId + " complaint=" +
                        patientCase.ComplaintId + " age=" + patientCase.AgeBandId + " routine=" +
                        patientCase.RoutineId + " history=" + patientCase.HistoryId);
                    advanced = true;
                }
                else if (patientCase.Step == PatientCaseStep.Intake && nextElapsed >= ExamStartAt(patientCase.ConsultDurationMs))
                {
                    if (!PatientDiseaseCatalog.TryResolveComplaint(patientCase.ComplaintId,patientCase.HistoryId,out var definition))
                        return false;
                    patientCase.ExamId = definition.ExamId;
                    patientCase.Step = PatientCaseStep.ExamStarted;
                    emitted.Add("ExamStarted exam=" + definition.ExamId);
                    advanced = true;
                }
                else if (patientCase.Step == PatientCaseStep.ExamStarted && nextElapsed >= ExamResultAt(patientCase.ConsultDurationMs))
                {
                    if (!PatientDiseaseCatalog.TryResolveComplaint(patientCase.ComplaintId,patientCase.HistoryId,out var definition) ||
                        definition.Id!=patientCase.DiseaseId) return false;
                    patientCase.Exams.Add(new PatientExamRecord { ExamId = definition.ExamId, ResultId = definition.ExamResultId });
                    patientCase.CandidateDiseaseIds = PatientDiseaseCatalog.FilterCandidates(
                        patientCase.CandidateDiseaseIds, definition.ExamId, definition.ExamResultId).ToList();
                    if (patientCase.CandidateDiseaseIds.Count == 0) return false;
                    patientCase.Step = PatientCaseStep.ExamCompleted;
                    emitted.Add("ExamResult exam=" + definition.ExamId + " result=" + definition.ExamResultId +
                        " candidates=" + patientCase.CandidateDiseaseIds.Count);
                    advanced = true;
                }
                else if (patientCase.Step == PatientCaseStep.ExamCompleted && nextElapsed >= DiagnosisAt(patientCase.ConsultDurationMs))
                {
                    if (patientCase.CandidateDiseaseIds.Count != 1 || patientCase.CandidateDiseaseIds[0] != patientCase.DiseaseId)
                        return false;
                    patientCase.DiagnosisId = patientCase.DiseaseId;
                    patientCase.Step = PatientCaseStep.Diagnosed;
                    emitted.Add("Diagnosis disease=" + patientCase.DiagnosisId);
                    advanced = true;
                }
                else if (patientCase.Step == PatientCaseStep.Diagnosed && nextElapsed >= TreatmentAt(patientCase.ConsultDurationMs))
                {
                    if (!PatientDiseaseCatalog.TryGet(patientCase.DiagnosisId,out var definition)) return false;
                    patientCase.TreatmentId = definition.TreatmentId;
                    patientCase.TreatmentCompleted = true;
                    patientCase.Step = PatientCaseStep.TreatmentCompleted;
                    emitted.Add("TreatmentCompleted treatment=" + definition.TreatmentId);
                    advanced = true;
                }
            } while (advanced);

            events = emitted.ToArray();
            return Valid(patientCase);
        }
    }
}
