using System;
using System.Collections.Generic;
using System.Linq;

namespace LumenSante.Persistence
{
    internal sealed class PatientDiseaseDefinition
    {
        internal readonly string Id;
        internal readonly string ComplaintId;
        internal readonly string Complaint;
        internal readonly string[] Symptoms;
        internal readonly string ExamId;
        internal readonly string Exam;
        internal readonly string ExamResultId;
        internal readonly string TreatmentId;
        internal readonly string Treatment;
        internal readonly string[] HistoryIds;

        internal PatientDiseaseDefinition(string id, string complaintId, string complaint, string[] symptoms,
            string examId, string exam, string examResultId, string treatmentId, string treatment,
            string[] historyIds)
        {
            Id = id;
            ComplaintId = complaintId;
            Complaint = complaint;
            Symptoms = symptoms ?? Array.Empty<string>();
            ExamId = examId;
            Exam = exam;
            ExamResultId = examResultId;
            TreatmentId = treatmentId;
            Treatment = treatment;
            HistoryIds = historyIds ?? Array.Empty<string>();
        }
    }

    internal static class PatientDiseaseCatalog
    {
        private static readonly PatientDiseaseDefinition[] definitions =
        {
            new PatientDiseaseDefinition("common-cold", "cold-complaint",
                "I have a runny nose, congestion, and a sore throat.",
                new[] { "runny-nose", "congestion", "sore-throat" },
                "respiratory-assessment", "Basic respiratory assessment", "upper-airway-pattern",
                "supportive-rest", "Supportive care and rest",
                new[] { "recent-cold-contact", "symptoms-started-yesterday" }),
            new PatientDiseaseDefinition("mild-influenza", "influenza-complaint",
                "I have a fever, feel tired, and ache all over.",
                new[] { "fever", "fatigue", "body-aches" },
                "rapid-influenza-test", "General assessment and rapid influenza screen", "influenza-pattern",
                "supportive-rest", "Supportive care and rest",
                new[] { "recent-flu-contact", "symptoms-started-recently" }),
            new PatientDiseaseDefinition("seasonal-rhinitis", "rhinitis-complaint",
                "I keep sneezing, my nose itches, and my eyes are watery.",
                new[] { "sneezing", "itchy-nose", "watery-eyes" },
                "allergy-exposure-review", "Symptom and exposure history review", "seasonal-allergy-pattern",
                "allergy-symptom-care", "Allergy symptom care and follow-up guidance",
                new[] { "recent-pollen-exposure", "seasonal-symptoms-before" }),
            new PatientDiseaseDefinition("mild-sinusitis", "sinusitis-complaint",
                "My nose is congested and I feel pressure in my face.",
                new[] { "congestion", "facial-pressure" },
                "sinus-assessment", "Sinus-focused assessment", "sinus-pressure-pattern",
                "sinus-support-follow-up", "Supportive care and follow-up",
                new[] { "recent-cold-symptoms", "facial-pressure-recently" }),
            new PatientDiseaseDefinition("acute-otitis", "otitis-complaint",
                "My ear hurts and I may have a fever.",
                new[] { "ear-pain", "possible-fever" },
                "ear-exam", "Ear examination", "ear-inflammation-pattern",
                "ear-symptom-follow-up", "Symptom relief and follow-up",
                new[] { "recent-ear-discomfort", "recent-cold-contact" }),
            new PatientDiseaseDefinition("conjunctivitis", "conjunctivitis-complaint",
                "My eye is red, irritated, and has mild discharge.",
                new[] { "red-eye", "eye-irritation", "mild-discharge" },
                "eye-inspection", "Eye inspection", "conjunctival-irritation-pattern",
                "eye-hygiene-support", "Hygiene guidance and supportive care",
                new[] { "recent-close-contact", "eye-irritation-recently" }),
            new PatientDiseaseDefinition("mild-reflux", "reflux-complaint",
                "I feel a burning sensation after meals and a sour taste.",
                new[] { "post-meal-burning", "sour-taste" },
                "reflux-history-review", "Symptom and routine review", "post-meal-reflux-pattern",
                "reflux-symptom-routine", "Symptom care and routine guidance",
                new[] { "late-meals-recently", "symptoms-after-meals" }),
            new PatientDiseaseDefinition("mild-gastroenteritis", "gastroenteritis-complaint",
                "I feel nauseous, have cramps, and have had diarrhea.",
                new[] { "nausea", "abdominal-cramps", "diarrhea" },
                "abdominal-hydration-assessment", "Abdominal and hydration assessment", "acute-digestive-pattern",
                "hydration-rest", "Hydration and rest",
                new[] { "recent-meal-outside", "digestive-symptoms-recently" }),
            new PatientDiseaseDefinition("migraine", "migraine-complaint",
                "I have a recurring headache and light bothers me.",
                new[] { "recurring-headache", "light-sensitivity" },
                "brief-neurologic-assessment", "Brief neurological assessment", "migraine-pattern",
                "headache-relief-rest", "Symptom relief and rest",
                new[] { "similar-headaches-before", "light-sensitivity-before" }),
            new PatientDiseaseDefinition("contact-dermatitis", "dermatitis-complaint",
                "I have an itchy, irritated patch of skin.",
                new[] { "localized-rash", "itching" },
                "skin-exposure-check", "Skin inspection and exposure history", "contact-irritation-pattern",
                "avoid-irritant-skin-care", "Avoidance guidance and skin care",
                new[] { "new-detergent-exposure", "new-skin-product-exposure" })
        };

        private static readonly Dictionary<string, PatientDiseaseDefinition> byId =
            definitions.ToDictionary(x => x.Id, StringComparer.Ordinal);

        private static readonly string[] ageBands = { "young-adult", "adult", "older-adult" };
        private static readonly string[] routines =
        {
            "student", "office-worker", "retail-worker", "mechanic", "teacher", "delivery-driver",
            "restaurant-worker", "retired"
        };

        internal static IReadOnlyList<PatientDiseaseDefinition> All => definitions;
        internal static IReadOnlyList<string> AgeBands => ageBands;
        internal static IReadOnlyList<string> Routines => routines;
        internal static IReadOnlyList<string> Ids => definitions.Select(x => x.Id).ToArray();
        internal static IReadOnlyList<string> TreatmentIds => definitions.Select(x => x.TreatmentId)
            .Distinct(StringComparer.Ordinal).ToArray();

        internal static bool HasTreatment(string id) => id != null &&
            definitions.Any(x => x.TreatmentId == id);

        internal static bool TryGet(string id, out PatientDiseaseDefinition definition)
        {
            if (id == null)
            {
                definition = null;
                return false;
            }
            return byId.TryGetValue(id, out definition);
        }

        internal static bool IsAgeBand(string id) => id != null && ageBands.Contains(id, StringComparer.Ordinal);
        internal static bool IsRoutine(string id) => id != null && routines.Contains(id, StringComparer.Ordinal);

        internal static bool IsUniqueAndComplete()
        {
            return definitions.Length == 10 && byId.Count == definitions.Length &&
                definitions.All(x => !string.IsNullOrWhiteSpace(x.Id) &&
                    !string.IsNullOrWhiteSpace(x.ComplaintId) && !string.IsNullOrWhiteSpace(x.Complaint) &&
                    x.Symptoms.Length > 0 && !string.IsNullOrWhiteSpace(x.ExamId) &&
                    !string.IsNullOrWhiteSpace(x.Exam) && !string.IsNullOrWhiteSpace(x.ExamResultId) &&
                    !string.IsNullOrWhiteSpace(x.TreatmentId) && !string.IsNullOrWhiteSpace(x.Treatment) &&
                    x.HistoryIds.Length > 0 && x.HistoryIds.All(h => !string.IsNullOrWhiteSpace(h))) &&
                definitions.Select(x => x.ComplaintId).Distinct(StringComparer.Ordinal).Count() == definitions.Length &&
                definitions.Select(x => x.ExamId + "|" + x.ExamResultId).Distinct(StringComparer.Ordinal).Count() == definitions.Length;
        }

        internal static bool HasHistory(string diseaseId, string historyId) =>
            TryGet(diseaseId, out var definition) && historyId != null &&
            definition.HistoryIds.Contains(historyId, StringComparer.Ordinal);

        internal static bool TryResolveComplaint(string complaintId,string historyId,out PatientDiseaseDefinition definition)
        {
            var matches=definitions.Where(x=>x.ComplaintId==complaintId &&
                x.HistoryIds.Contains(historyId,StringComparer.Ordinal)).ToArray();
            definition=matches.Length==1 ? matches[0] : null;
            return definition!=null;
        }

        internal static string[] FilterCandidates(IEnumerable<string> candidates, string examId, string resultId)
        {
            if (candidates == null || string.IsNullOrWhiteSpace(examId) || string.IsNullOrWhiteSpace(resultId))
                return Array.Empty<string>();
            return candidates.Where(id => TryGet(id, out var definition) &&
                    string.Equals(definition.ExamId, examId, StringComparison.Ordinal) &&
                    string.Equals(definition.ExamResultId, resultId, StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal).ToArray();
        }
    }
}
