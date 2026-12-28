using System;
using System.Linq;
using System.Web.Script.Serialization;
using LumenSante.Persistence;

internal static partial class Program
{
    private static void PatientDiseaseChecks()
    {
        Assert(PatientDiseaseCatalog.IsUniqueAndComplete() && PatientDiseaseCatalog.All.Count==10,
            "Patient disease catalog contains ten complete unique definitions");
        Assert(!PatientDiseaseCatalog.TryGet(null,out _) && !PatientDiseaseCatalog.TryGet("unknown",out _),
            "Patient disease catalog rejects unknown identifiers");

        int index=0;
        foreach (var definition in PatientDiseaseCatalog.All)
        {
            var patientCase=PatientCaseFactory.Create(definition.Id,30000,new Random(100+index++));
            Assert(PatientCaseRules.Valid(patientCase) &&
                PatientDiseaseCatalog.TryResolveComplaint(patientCase.ComplaintId,patientCase.HistoryId,out var resolved) &&
                resolved.Id==definition.Id && patientCase.CandidateDiseaseIds.Count==10 &&
                patientCase.CandidateDiseaseIds.Contains(definition.Id) && patientCase.Exams.Count==0,
                "Patient complaint and history resolve its assessment and full differential: "+definition.Id);

            Assert(PatientCaseRules.Advance(patientCase,0,out var started) && started.Length==1 &&
                started[0].StartsWith("CaseStarted ",StringComparison.Ordinal) &&
                patientCase.Step==PatientCaseStep.Intake,
                "Patient case records complaint and procedural background: "+definition.Id);
            Assert(PatientCaseRules.Advance(patientCase,6000,out var examStarted) && examStarted.Length==1 &&
                examStarted[0].Contains("ExamStarted exam="+definition.ExamId) &&
                patientCase.Step==PatientCaseStep.ExamStarted,
                "Patient case starts its mapped exam: "+definition.Id);

            var serialized=new JavaScriptSerializer().Serialize(patientCase);
            var restored=new JavaScriptSerializer().Deserialize<PatientCase>(serialized);
            Assert(PatientCaseRules.Valid(restored) && restored.DiseaseId==patientCase.DiseaseId &&
                restored.AgeBandId==patientCase.AgeBandId && restored.RoutineId==patientCase.RoutineId &&
                restored.HistoryId==patientCase.HistoryId && restored.Step==PatientCaseStep.ExamStarted,
                "Patient case serializes procedural identity and progress: "+definition.Id);
            patientCase=restored;

            Assert(PatientCaseRules.Advance(patientCase,9000,out var result) && result.Length==1 &&
                result[0].Contains("ExamResult exam="+definition.ExamId) &&
                result[0].Contains("result="+definition.ExamResultId) &&
                patientCase.CandidateDiseaseIds.SequenceEqual(new[]{definition.Id}) &&
                patientCase.Exams.Count==1 && patientCase.Step==PatientCaseStep.ExamCompleted,
                "Patient exam removes incompatible diseases and preserves the true disease: "+definition.Id);
            Assert(PatientCaseRules.Advance(patientCase,6000,out var diagnosis) && diagnosis.Length==1 &&
                diagnosis[0]=="Diagnosis disease="+definition.Id && patientCase.DiagnosisId==definition.Id &&
                patientCase.Step==PatientCaseStep.Diagnosed,
                "Patient NPC diagnosis matches the disease after sufficient evidence: "+definition.Id);
            Assert(PatientCaseRules.Advance(patientCase,6000,out var treatment) && treatment.Length==1 &&
                treatment[0]=="TreatmentCompleted treatment="+definition.TreatmentId &&
                patientCase.TreatmentCompleted && patientCase.Step==PatientCaseStep.TreatmentCompleted,
                "Patient NPC completes its mapped treatment: "+definition.Id);
            Assert(PatientCaseRules.Advance(patientCase,3000,out var finished) && finished.Length==0 &&
                patientCase.ElapsedConsultMs==patientCase.ConsultDurationMs && PatientCaseRules.Valid(patientCase),
                "Patient case finishes inside the consultation window: "+definition.Id);

            var invalid=patientCase.Clone();
            invalid.DiagnosisId="unknown";
            Assert(!PatientCaseRules.Valid(invalid),"Patient case rejects a mismatched diagnosis: "+definition.Id);
            invalid=patientCase.Clone();
            invalid.TreatmentId="unknown";
            Assert(!PatientCaseRules.Valid(invalid),"Patient case rejects a mismatched treatment: "+definition.Id);
        }

        var missingTruth=PatientCaseFactory.Create(PatientDiseaseCatalog.All[0].Id,30000,new Random(9));
        missingTruth.CandidateDiseaseIds.Remove(missingTruth.DiseaseId);
        Assert(!PatientCaseRules.Valid(missingTruth),"Patient case cannot discard its true disease");
        var unknownBackground=PatientCaseFactory.Create(PatientDiseaseCatalog.All[0].Id,30000,new Random(10));
        unknownBackground.HistoryId="unknown-history";
        Assert(!PatientCaseRules.Valid(unknownBackground),"Patient case rejects incompatible background history");
        var longCase=PatientCaseFactory.Create(PatientDiseaseCatalog.All[0].Id,60000,new Random(11));
        Assert(PatientCaseRules.Valid(longCase) && PatientCaseRules.Advance(longCase,0,out _) &&
            PatientCaseRules.Advance(longCase,12000,out _) && PatientCaseRules.Advance(longCase,18000,out _) &&
            PatientCaseRules.Advance(longCase,12000,out _) && PatientCaseRules.Advance(longCase,12000,out _) &&
            PatientCaseRules.Advance(longCase,6000,out _) && longCase.TreatmentCompleted &&
            longCase.ElapsedConsultMs==60000,
            "Patient case fits all clinical steps in a sixty-second consultation");
    }
}
