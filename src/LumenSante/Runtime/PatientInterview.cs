using System;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal static class PatientInterview
    {
        // Positions are persisted as bits. Append new questions at the end.
        internal const int Background=8;
        internal static readonly string[] Questions={
            "Have you had a fever?",
            "Have your muscles been aching?",
            "Any changes in your urine or bowel movements?",
            "Have you noticed any trouble with your nose or throat?",
            "Where does your head or face hurt, if anywhere?",
            "Have your eyes been bothering you?",
            "How have you felt after eating?",
            "Have you noticed any changes in your skin?",
            "What do you do day to day? Anything unusual lately?"
        };

        internal static string Answer(Visit visit,int question)
        {
            var c=visit.PatientCase;
            var random=new Random(Guid.Parse(visit.Id).GetHashCode() ^ (question*7919));
            string Pick(string a,string b)=>random.Next(2)==0 ? a : b;
            string id=c.ComplaintId;
            switch(question)
            {
                case 0:
                    if(id=="influenza-complaint") return Pick("Yes, I was shivering under two blankets last night.","Yes. I woke up burning up, then got the chills.");
                    if(PlayerDiagnosticCatalog.ResultFor(c.DiseaseId,PlayerDiagnosticCatalog.Temperature)=="pattern-b")
                        return Pick("I've felt hot on and off. I haven't checked it.","I think so. I felt flushed on the way here.");
                    if(id=="otitis-complaint") return Pick("I felt warm, but I didn't check.","Maybe. I felt hot when my ear started hurting.");
                    return Pick("No, I haven't felt feverish.","I don't think so. No chills or anything.");
                case 1:
                    if(id=="influenza-complaint") return Pick("Even getting out of bed hurt this morning.","Yes, my back and legs ache like I ran a race.");
                    return Pick("No, my muscles feel fine.","No aches that I've noticed.");
                case 2:
                    if(id=="gastroenteritis-complaint") return Pick("I've had loose stools all day. My urine looks normal.","I keep running to the bathroom with diarrhea. Peeing is fine.");
                    return Pick("No, both have been normal for me.","Nothing different when I go to the bathroom.");
                case 3:
                    if(id=="cold-complaint") return Pick("My throat scratches when I swallow. My nose keeps running.","I can barely breathe through my nose, and my throat hurts.");
                    if(id=="rhinitis-complaint") return Pick("My nose itches right before I start sneezing.","I keep sneezing in bursts. My throat feels fine.");
                    if(id=="sinusitis-complaint") return Pick("My nose feels blocked even after I blow it.","I'm so stuffed up I have to breathe through my mouth.");
                    return Pick("I can breathe and swallow just fine.","No, neither one is bothering me.");
                case 4:
                    if(id=="migraine-complaint") return Pick("It throbs on one side, just like last time.","Mostly around one temple. It comes in waves.");
                    if(id=="sinusitis-complaint") return Pick("Right under my eyes, especially if I bend down.","My cheeks feel like someone's pressing on them.");
                    if(id=="otitis-complaint") return Pick("It's deep inside my ear. I couldn't sleep on that side.","My ear throbs, especially when I lie down.");
                    return Pick("My head feels fine, actually.","Nowhere, really. No pressure or pain there.");
                case 5:
                    if(id=="migraine-complaint") return Pick("These lights make the headache worse.","I had to close the curtains. Light really hurts.");
                    if(id=="rhinitis-complaint") return Pick("They water every time I sneeze.","Both eyes keep tearing up. Nothing sticky, though.");
                    if(id=="conjunctivitis-complaint") return Pick("One eye was stuck shut when I woke up.","It's red and gritty, and there's a little sticky stuff.");
                    return Pick("No, my eyes feel fine.","I haven't noticed anything with my eyes.");
                case 6:
                    if(id=="reflux-complaint") return Pick("I get a burning feeling and a sour taste after dinner.","If I lie down after eating, that sour taste comes back.");
                    if(id=="gastroenteritis-complaint") return Pick("A few bites and I feel sick. My stomach cramps up.","I'm queasy even when I try to eat something plain.");
                    return Pick("Meals haven't made much difference.","About the same before and after I eat.");
                case 7:
                    if(id=="dermatitis-complaint") return Pick("Just this itchy patch. It stings when fabric rubs it.","There's one red spot I can't stop scratching.");
                    return Pick("No new spots or itching.","My skin looks the same as usual.");
                case Background:
                    string routine=c.RoutineId=="retired" ? "I'm retired." :
                        "I'm "+(c.RoutineId=="office-worker" ? "an " : "a ")+c.RoutineId.Replace('-',' ')+".";
                    return routine+" "+Recent(c.HistoryId);
                default: throw new ArgumentOutOfRangeException(nameof(question));
            }
        }

        static string Recent(string history)
        {
            switch(history)
            {
                case "recent-cold-contact": return "Someone at home has a cold.";
                case "symptoms-started-yesterday": return "This all started yesterday.";
                case "recent-flu-contact": return "I spent time with a friend who had the flu.";
                case "recent-pollen-exposure": return "I was outdoors when the pollen was really bad.";
                case "seasonal-symptoms-before": return "This happens around this time every year.";
                case "recent-cold-symptoms": return "I thought I was getting over a cold.";
                case "facial-pressure-recently": return "That pressure in my cheeks is new.";
                case "recent-ear-discomfort": return "My ear's been bothering me lately.";
                case "recent-close-contact": return "I've been looking after a sick relative.";
                case "eye-irritation-recently": return "My eye only started feeling gritty recently.";
                case "late-meals-recently": return "I've been eating dinner right before bed.";
                case "symptoms-after-meals": return "It usually starts after I eat.";
                case "recent-meal-outside": return "I ate out just before this started.";
                case "digestive-symptoms-recently": return "My stomach's been off lately.";
                case "similar-headaches-before": return "I've had headaches like this before.";
                case "light-sensitivity-before": return "Bright light has bothered me before.";
                case "new-detergent-exposure": return "I just switched laundry detergents.";
                case "new-skin-product-exposure": return "I tried a new skin cream recently.";
                default: return "I only started feeling this way recently.";
            }
        }
    }
}
