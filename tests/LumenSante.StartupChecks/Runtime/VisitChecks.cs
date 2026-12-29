using System;
using System.IO;
using System.Linq;
using LumenSante.Persistence;
using LumenSante.Runtime;
using LumenSante.Interface;
using Stage = LumenSante.Persistence.VisitStage;

internal static partial class Program
{
    static void VisitChecks()
    {
        var file=Path.Combine(root,"visits.json");
        using var reader=new StreamReader(typeof(Visit).Assembly.GetManifestResourceStream("Eclipse.tsv"));
        var rows=reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
            .Select(s=>s.Split('\t')).ToDictionary(r=>r[0]);
        string Kind(string id) => rows.TryGetValue(id,out var r) ? VisitBook.AnchorKind(r[3],r[2],r[1]) : null;
        string[] Places(string kind) => rows.Keys.Where(k=>Kind(k)==kind).ToArray();
        var seats=Places("Reception");
        var chairs=Places("Clinic");
        var counters=Places("Counter");
        var beds=Places("Bed");
        var offices=Places("Office");
        var clinic=rows.Values.Where(r=>ClinicSeating.Includes(r[1])).ToArray();
        Assert(clinic.Length==18 && clinic.All(r=>r[2]=="Seat" &&
            !ClinicSeating.CanAssign(r[0],r[1],r[0],0)), "Clinic seats exclude player during approach");
        var desks=clinic.Where(r=>r[1]=="Doctor").ToArray();
        Assert(desks.Length==4 && desks.All(r=>ClinicSeating.CanAssign(r[0],r[1],null,1) &&
            !ClinicSeating.CanAssign(r[0],r[1],null,2)), "Any two of four clinical desks may be staffed");
        var boot=new AstraBoot();
        Assert(boot.Begin("desk",100) && boot.LitDots(100)==1 && boot.LitDots(249)==1 &&
            boot.LitDots(250)==2 && boot.LitDots(1600)==11,"AstraOS advances in discrete steps");
        boot.Cancel();
        Assert(boot.LitDots(3200)==0 && boot.Begin("desk",4000) && boot.LitDots(4000)==1,
            "Interrupted boot restarts");
        Assert(boot.LitDots(6999)==20 && boot.LitDots(7000)==0 && !boot.Begin("desk",8000) &&
            boot.Begin("scanner",8100) && new AstraBoot().Begin("desk",8200),
            "Three-second boot remembered per workstation until reload");
        var art=new AstraArtwork();
        using(var desktop=art.Render("MRI","MRI",null,null,null,false,null,null))
            Assert(desktop.GetPixel(12,12).R<40 && art.Controls.Count(c=>c.Action=="exit")==1 &&
                !art.Controls.Any(c=>c.Area.Contains(60,710)) && art.Glyphs.Count==2,
                "Dark monitor with physical power button and no desktop exit button");
        using(var panel=art.Render("X-ray","X-ray","X-ray",null,null,false,null,null))
            Assert(art.Glyphs.Count==4 && art.Glyphs.Last().Name=="times" &&
                art.Controls.Single(c=>c.Action=="close").Area.Contains(art.Glyphs.Last().X,art.Glyphs.Last().Y),
                "Window glyphs aligned with title bar controls");
        using(var splash=art.BootScreen())
        {
            int row=(AstraArtwork.DotY+6)*splash.Height/AstraArtwork.Height;
            int runs=0;
            bool inside=false;
            for(int x=100;x<splash.Width-100;x++)
            {
                bool dot=splash.GetPixel(x,row).G>50;
                if(dot && !inside) runs++;
                inside=dot;
            }
            Assert(runs==20 && art.Controls.Count==0 && art.Glyphs.Count==0,
                "Boot has twenty separate squares and no desktop targets");
        }
        foreach(var iconName in new[]{"medical-house","camera","disc","times"})
        foreach(int scale in new[]{1,2,3,5})
        using(var image=AstraArtwork.Pixels(iconName,scale,0x006458))
        {
            int pad=(image.Width-24*scale)/2, filled=0;
            bool sharp=true;
            for(int y=0;y<24*scale;y++)
            for(int x=0;x<24*scale;x++)
            {
                int alpha=image.GetPixel(pad+x,pad+y).A;
                if(alpha==255) filled++;
                sharp &= (alpha==0 || alpha==255) &&
                    alpha==image.GetPixel(pad+x-x%scale,pad+y-y%scale).A;
            }
            Assert(sharp && filled>0 && filled<576*scale*scale,"AstraOS pixel grid "+iconName+" x"+scale);
        }
        Assert(offices.Length==4 && offices.Select(VisitBook.DoctorPost).Distinct().Count()==4 &&
            offices.All(k=>rows[VisitBook.DoctorPost(k)][3]=="Doctor" && rows[k][12]=="82.083"),
            "Visit four separate first-floor doctor and patient pairs");
        Assert(chairs.Length==8 && chairs.All(k=>rows[k][12]=="82.083" && rows[k][2]=="Seat") &&
            counters.Length==3 && counters.All(k=>rows.ContainsKey(k.Replace("Counter","FrontDesk"))) &&
            seats.Length==24 && seats.Count(k=>rows[k][3]=="Patient")==16 &&
            seats.Count(k=>rows[k][3]=="Visitor")==8 && beds.Length==27,
            "Visit catalog has patient seats, visitor overflow, desks and beds");
        ClinicWindowChecks(Kind,seats[0],seats[1],offices[0]);
        VisitBook Load() => new VisitBook(file,Kind,new[]{"model"},Console.WriteLine);
        var book=Load();
        var a=book.Admit(2,seats[0]);
        var b=book.Admit(2,seats[1]);
        var name=a.Name;
        var id=a.Id;
        Assert(a.Id!=b.Id && name!=b.Name && book.Admit(2,seats[2])==null &&
            book.Admit(4,seats[0])==null && book.Admit(4,null)==null,"Visit global admission and identity");
        Assert(PatientCaseRules.Valid(a.PatientCase) && PatientCaseRules.Valid(b.PatientCase) &&
            !a.LegacyLeaving && !b.LegacyLeaving,"New visits persist one disease case before actor materialization");
        Assert(book.Missing(new[]{a,a,null,new Visit { Id=b.Id }}).Single()==b &&
            book.Missing(Array.Empty<Visit>()).Count()==2,"Visit missing actor recovers without adopting orphan or duplicate");
        void Step(Visit v,Stage stage,string seat,string origin=null)
        {
            Assert(book.Move(v,stage,seat,origin),"Visit transition "+stage);
            var saved=Load();
            var restored=saved.Active.Single(x=>x.Id==v.Id);
            Assert(restored.Name==v.Name && restored.Anchor==seat && restored.Origin==origin &&
                restored.Stage==stage && restored.WaitMs==v.WaitMs && restored.ConsultMs==v.ConsultMs && saved.Active.Count==2 && saved.Admit(2,seats[2])==null,
                "Visit reload preserves identity, capacity and position "+stage);
            Assert(restored.PatientCase?.DiseaseId==v.PatientCase?.DiseaseId &&
                restored.PatientCase?.AgeBandId==v.PatientCase?.AgeBandId &&
                restored.PatientCase?.Step==v.PatientCase?.Step,"Visit reload preserves case during "+stage);
        }
        Assert(Load().Active.First().Stage==Stage.Entry && !book.Cross(a,true,0,-1,1),"Visit entry survives actor loss");
        Step(a,Stage.Reception,seats[0]);
        Step(b,Stage.Reception,seats[1]);
        Assert(!book.Move(a,Stage.Counter,null,a.Anchor) && !book.Move(b,Stage.Counter,counters[0],b.Anchor),
            "Visit missing receptionist and priority");
        Step(a,Stage.Counter,counters[0],seats[0]);
        Assert(!book.Move(b,Stage.Counter,counters[0],seats[1]) && book.Taken(seats[0]),"Visit exclusive desk and origin");
        Step(a,Stage.Reception,seats[0]);
        Assert(book.FirstInLine(b) && !book.FirstInLine(a),"Visit counter failure yields to the next arrival");
        Step(b,Stage.Counter,counters[1],seats[1]);
        Step(b,Stage.Reception,seats[1]);
        Assert(book.FirstInLine(a),"Visit deferred arrivals retry in order after two blocked counters");
        Step(a,Stage.Counter,counters[0],seats[0]);
        Step(a,Stage.Talking,counters[0],seats[0]);
        Step(a,Stage.Queue,seats[0]);
        Step(b,Stage.Counter,counters[0],seats[1]);
        Step(b,Stage.Talking,counters[0],seats[1]);
        Step(b,Stage.Queue,seats[1]);
        Assert(!book.Move(b,Stage.ToClinic,chairs[0]) && !book.Move(a,Stage.ToClinic,null),"Visit clinic FIFO and full queue");
        Step(a,Stage.ToClinic,chairs[0]);
        Assert(!book.Move(b,Stage.ToClinic,chairs[0]),"Visit exclusive chair");
        Step(b,Stage.ToClinic,chairs[1]);
        Step(a,Stage.Seated,chairs[0]);
        Step(b,Stage.Seated,chairs[1]);
        var doctor=rows.Values.First(r=>r[3]=="Doctor")[0];
        Assert(a.WaitMs>=12000 && a.WaitMs<=25000 && a.ConsultMs>=30000 && a.ConsultMs<=60000 &&
            !a.Elapse(30000,false,true) && !book.Move(a,Stage.ToOffice,offices[0],a.Anchor),
            "Visit seated waiting is required before consultation");
        Assert(!a.Elapse(30000,true,false) && a.Elapse(1,true,true) && b.Elapse(30000,true,true) &&
            !book.Move(b,Stage.ToOffice,offices[1],b.Anchor),"Visit automatic call needs staff and keeps queue order");
        Assert(!book.Move(a,Stage.ToOffice,beds[0],a.Anchor) && !book.Move(a,Stage.ToOffice,doctor,a.Anchor) &&
            !book.Move(a,Stage.Leaving,beds[0]),"Visit cannot be escorted to a bed or skip consultation");
        Step(a,Stage.ToOffice,offices[0],chairs[0]);
        Step(a,Stage.ToClinic,chairs[0]);
        Assert(!book.Taken(offices[0]) && book.Taken(chairs[0]),"Visit route cancellation recovers original seat");
        Step(a,Stage.Seated,chairs[0]);
        Step(a,Stage.ToOffice,offices[0],chairs[0]);
        Assert(!book.Move(b,Stage.ToOffice,offices[0],b.Anchor),"Visit occupied office cannot be shared");
        Step(b,Stage.ToOffice,offices[1],chairs[1]);
        Step(a,Stage.Consulting,offices[0]);
        Step(b,Stage.Consulting,offices[1]);
        int duration=a.ConsultMs;
        Assert(!a.Elapse(5000,true,false) && !a.Elapse(5000,false,true) && a.ConsultMs==duration &&
            !book.Move(a,Stage.Leaving,a.Anchor) && !book.AdvanceConsultation(a,4000,false,out _) && a.ConsultMs==duration,
            "Visit consultation pauses without an available doctor");
        Assert(book.AdvanceConsultation(a,4000,true,out var started) && started.Length==1 &&
            started[0].StartsWith("CaseStarted ",StringComparison.Ordinal) &&
            !book.Move(a,Stage.Leaving,a.Anchor),"Visit consultation persists its first clinical step");
        book=Load();
        a=book.Active.Single(v=>v.Id==id);
        b=book.Active.Single(v=>v.Id!=id);
        Assert(a.Name==name && a.ConsultMs==duration-4000 && a.PatientCase.ElapsedConsultMs==4000 &&
            b.ConsultMs>=30000 && !book.Taken(chairs[0]),"Visit reload resumes independent consultation timers");
        while (a.ConsultMs>0)
        {
            int priorMs=a.ConsultMs;
            var priorStep=a.PatientCase.Step;
            Assert(!book.AdvanceConsultation(a,1000,false,out var pausedEvents) && pausedEvents.Length==0 &&
                a.ConsultMs==priorMs && a.PatientCase.Step==priorStep,
                "Visit clinical step pauses without its doctor and resumes unchanged");
            Assert(book.AdvanceConsultation(a,Math.Min(1000,a.ConsultMs),true,out var clinicalEvents),
                "Visit clinical consultation advances within its saved timer");
            if (a.PatientCase.Step!=priorStep)
            {
                Assert(clinicalEvents.Length>0,"Visit clinical transition has a durable event");
                book=Load();
                a=book.Active.Single(v=>v.Id==id);
                Assert(a.ConsultMs==priorMs-Math.Min(1000,priorMs) && a.PatientCase.Step!=priorStep &&
                    book.AdvanceConsultation(a,0,true,out var repeatedEvents) && repeatedEvents.Length==0,
                    "Visit reload does not repeat a persisted clinical transition");
            }
        }
        Assert(a.PatientCase.TreatmentCompleted && a.PatientCase.DiagnosisId==a.PatientCase.DiseaseId &&
            book.Move(a,Stage.Leaving,offices[0]),"Visit cannot leave until its NPC treatment is complete");
        Assert(!book.Cross(a,true,0,0,1) && !book.Cross(a,true,0,1,1) &&
            !book.Cross(a,true,3,-1,1) && !book.Cross(a,true,0,-1,6),
            "Visit threshold excludes interior, lateral points and upstairs");
        Assert(!book.Cross(a,false,0,-1,1) && !book.Move(a,Stage.Leaving,offices[0]) && book.Taken(offices[0]) &&
            book.Cross(a,true,0,-1,1) && !book.Taken(offices[0]) && Load().Active.Single().Id==b.Id,"Visit exit releases only after crossing");
        book.Save();
        var raw=File.ReadAllText(file);
        File.WriteAllText(file,"{");
        Assert(Load().Active.Single().Id==b.Id,"Visit corrupt primary restores backup");
        const string future="{\"Version\":6}";
        File.WriteAllText(file,future);
        Assert(Load().Blocked && !Load().Save() && File.ReadAllText(file)==future,"Visit future data untouched");
        File.WriteAllText(file,raw.Replace(b.Anchor,doctor));
        File.WriteAllText(file+".bak","invalid");
        Assert(Load().Blocked,"Visit invalid role and corrupt backup block admission");
        File.WriteAllText(file,raw.Replace("ConsultMs","Unknown"));
        Assert(Load().Blocked,"Visit incomplete snapshot cannot bypass consultation");
        string legacy="{\"Version\":1,\"Visits\":[{\"Id\":\""+id+"\",\"Name\":\""+name+
            "\",\"Model\":\"model\",\"Anchor\":\""+beds[0]+"\",\"Stage\":";
        File.WriteAllText(file,legacy+"8,\"Origin\":\""+chairs[0]+"\"}]}");
        var prior=Load().Active.Single();
        Assert(prior.Id==id && prior.Stage==Stage.ToClinic && prior.Anchor==chairs[0] &&
            Load().Active.Single().WaitMs==prior.WaitMs,"Visit legacy escort returns to clinic without reroll");
        File.WriteAllText(file,legacy+"9}]}");
        var oldLeaving=Load().Active.Single();
        Assert(oldLeaving.Stage==Stage.Leaving && oldLeaving.LegacyLeaving && oldLeaving.PatientCase==null,
            "Visit legacy bed care exits automatically without retroactive treatment");
        File.WriteAllText(file,"{\"Version\":1,\"Visits\":[{\"Id\":\""+id+"\",\"Name\":\""+name+
            "\",\"Model\":\"model\",\"Anchor\":\""+chairs[0]+"\",\"Stage\":"+(int)Stage.Seated+"}]}");
        var migratedV1Waiting=Load().Active.Single();
        Assert(migratedV1Waiting.Stage==Stage.Seated && migratedV1Waiting.PatientCase!=null &&
            migratedV1Waiting.PatientCase.Step==PatientCaseStep.Pending && migratedV1Waiting.ConsultMs>=30000 &&
            migratedV1Waiting.ConsultMs<=60000,
            "Visit v1 waiting migration creates one pending case and preserves a full consultation window");

        string v2Prefix="{\"Version\":2,\"Visits\":[{\"Id\":\""+id+"\",\"Name\":\""+name+
            "\",\"Model\":\"model\",\"Anchor\":\"";
        string V2(int stage,string anchor,int consultMs) => v2Prefix+anchor+"\",\"Stage\":"+stage+
            ",\"WaitMs\":0,\"ConsultMs\":"+consultMs+"}]}";
        File.WriteAllText(file,V2((int)Stage.Consulting,offices[0],5000));
        var migratedConsult=Load().Active.Single();
        Assert(migratedConsult.Stage==Stage.Consulting && migratedConsult.PatientCase!=null &&
            migratedConsult.ConsultMs>=30000 && migratedConsult.ConsultMs<=60000 &&
            migratedConsult.PatientCase.ConsultDurationMs==migratedConsult.ConsultMs &&
            migratedConsult.PatientCase.ElapsedConsultMs==0,
            "Visit v2 consultation migration creates one case and renews its clinical window");
        File.WriteAllText(file,V2((int)Stage.Seated,chairs[0],45000));
        var migratedWaiting=Load().Active.Single();
        Assert(migratedWaiting.Stage==Stage.Seated && migratedWaiting.PatientCase!=null &&
            migratedWaiting.PatientCase.Step==PatientCaseStep.Pending && migratedWaiting.ConsultMs==45000,
            "Visit v2 waiting migration preserves its consultation window and creates one pending case");
        File.WriteAllText(file,V2((int)Stage.Leaving,offices[0],0));
        var migratedLeaving=Load().Active.Single();
        Assert(migratedLeaving.LegacyLeaving && migratedLeaving.PatientCase==null &&
            migratedLeaving.Stage==Stage.Leaving,"Visit v2 leaving migration keeps legacy exit");
        var invalidLegacyExit=File.ReadAllText(file).Replace("\"ConsultMs\":0","\"ConsultMs\":1");
        File.WriteAllText(file,invalidLegacyExit);
        File.WriteAllText(file+".bak","invalid");
        Assert(Load().Blocked,"Visit v3 rejects a legacy exit with a running consultation timer");
        File.WriteAllText(file,V2((int)Stage.Leaving,offices[0],0));
        migratedLeaving=Load().Active.Single();
        var migratedRaw=File.ReadAllText(file).Replace("\"LegacyLeaving\":true","\"LegacyLeaving\":false");
        File.WriteAllText(file,migratedRaw);
        File.WriteAllText(file+".bak","invalid");
        Assert(Load().Blocked,"Visit v3 rejects a missing case outside LegacyLeaving");
        File.WriteAllText(file,V2((int)Stage.Consulting,offices[0],5000).Replace("\"Version\":2","\"Version\":3"));
        File.WriteAllText(file+".bak","invalid");
        Assert(Load().Blocked,"Visit v3 rejects a consultation without a case");
    }
}
