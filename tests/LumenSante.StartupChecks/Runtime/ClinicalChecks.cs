using System;
using System.IO;
using System.Linq;
using LumenSante;
using LumenSante.Apps;
using LumenSante.Persistence;

internal static partial class Program
{
    static void ClinicalChecks()
    {
        var needle=new LumenSante.Runtime.NeedleProcedure();
        needle.Locate(.02f);
        needle.Drag(.04f);
        Assert(needle.Depth==0,"Off-target needle cannot insert");
        needle.Locate(.0101f);
        Assert(needle.Current==LumenSante.Runtime.NeedleProcedure.Step.Find,"No snap beyond 10 mm");
        needle.Locate(.010f);
        Assert(needle.Current==LumenSante.Runtime.NeedleProcedure.Step.Insert && needle.Depth==0,
            "Snap at 10 mm centers the tip without inserting");
        needle.Drag(.006f);
        needle.Pull(.1f);
        Assert(needle.Fill==0 && needle.Depth==.006f,"Partial insertion cannot start aspiration");
        needle.Drag(.01f);
        needle.Drag(-.1f);
        Assert(needle.Current==LumenSante.Runtime.NeedleProcedure.Step.Aspirate && needle.Depth==.013f,
            "Syringe stays inserted during aspiration");
        needle.Pull(LumenSante.Runtime.NeedleProcedure.Stroke*.5f);
        Assert(needle.Fill==.5f && needle.Depth==.013f,"Half stroke draws half volume without moving needle");
        needle.Pull(-.1f);
        Assert(needle.Fill==0,"Reversing the plunger cannot produce negative volume");
        needle.Pull(.1f);
        Assert(needle.Current==LumenSante.Runtime.NeedleProcedure.Step.Remove && needle.Fill==1,
            "Full aspiration still requires withdrawal");
        needle.Drag(-.02f);
        Assert(needle.Current==LumenSante.Runtime.NeedleProcedure.Step.Remove,"Partial withdrawal does not collect");
        needle.Drag(-.04f);
        Assert(needle.Current==LumenSante.Runtime.NeedleProcedure.Step.Done,"Full withdrawal completes collection");
        var dir = Path.Combine(root,"clinical-tests");
        var monday = new DateTime(2013,12,30);
        var clock = monday.AddHours(14);
        var t = clock.Ticks;
        var id = Guid.NewGuid().ToString("N");
        var wallet = new DoctorWalletStore(dir,Console.WriteLine);
        wallet.Ensure(id);
        bool Pay(string owner,int amount,string key) => wallet.TryCredit(owner,amount,"Plantão Eclipse","clinical",key);
        var duty = new DutySchedule(dir);
        duty.Select(id);
        void Tick(DateTime time) => duty.Update(time,Array.Empty<AgendaEvent>(),null);
        Tick(monday);
        duty.Enter(clock,true);
        var ledger = new ClinicalLedger(dir,id);
        ledger.Sync(duty.Book,Pay);
        var c = ledger.Data.Copy();
        c.Patient = "A";
        c.Assigned = t;
        Assert(!c.Act("B",null,false,t) && c.Act("A",null,false,t) && c.Points == 20,"Correct patient assessment");
        Assert(!c.Act("A","Fluidos",false,t) && c.Act("A","Sangue",false,t) &&
            !c.Act("A","Sangue",false,t),"Single collection");
        ledger.Save(c);
        ledger = new ClinicalLedger(dir,id);
        c = ledger.Data.Copy();
        Assert(c.Carry && c.Act("A","Sangue",true,t) && c.Points == 70 && !c.Act("A","Sangue",true,t),"Delivery after reload");
        ledger.Save(c);
        Tick(clock.AddHours(8));
        try { ledger.Sync(duty.Book,(o,a,k)=>false); throw new Exception("Missing payment failure"); }
        catch(IOException) { }
        var summary = ledger.Sync(duty.Book,Pay);
        Assert(summary != null && ledger.Sync(duty.Book,Pay)==null && ledger.Data.Xp==70 &&
            wallet.ReadSnapshot(id).Balance==1400,"Single salary after recovery");
        duty.Enter(clock.AddHours(8),true);
        ledger.Sync(duty.Book,Pay);
        c = ledger.Data.Copy();
        c.Patient = "B";
        c.FirstDelivered=true;
        var fluid=c.Sample;
        Assert(fluid=="Fluidos" && c.Act("B",null,false,t+TimeSpan.TicksPerDay) &&
            c.Act("B",fluid,false,t+TimeSpan.TicksPerDay) && c.Act("B",fluid,true,t+TimeSpan.TicksPerDay),"Fluid order");
        ledger.Save(c);
        Tick(clock.AddDays(1));
        ledger.Sync(duty.Book,Pay);
        Assert(ledger.Data.Xp==175 && ledger.Data.Points==0 && !ledger.Data.Extra &&
            ledger.Data.LastPay==1200,"Overtime rollover");
        for(int rank=0;rank<8;rank++)
        {
            var other = Guid.NewGuid().ToString("N");
            duty.Select(other);
            duty.Rank = rank;
            Tick(monday);
            var events = duty.Events(other,monday).ToArray();
            Assert(events.Length==(rank<3 || rank==6 ? 20 : 16) &&
                events.All(e=>e.End==e.Start.AddHours(rank>=6 ? 6 : 8)),"Career schedule "+rank);
            c = new ClinicalLedger(dir,other).Data.Copy();
            c.Rank=rank;
            c.Xp=ClinicalCareer.Threshold[rank];
            c.Begin("test",t,false);
            c.Patient="P";
            c.Act("P",null,false,t);
            for(int i=0;i<2 && c.Patient!=null && !c.Review;i++)
            {
                var sample=c.Sample;
                Assert(c.Act("P",sample,false,t) && c.Act("P",sample,true,t),"Sample "+rank);
            }
            Assert(c.Completed==1 && c.Review==(rank>=3),"Review routing "+rank);
            if(c.Review) Assert(c.Act("P",null,true,t) && !c.Act("P",null,true,t),"Unique review");
            c.Points=20000;
            c.Finish(clock.AddHours(c.Hours).Ticks);
            Assert(c.LastPay==ClinicalCareer.Salary[rank] && c.Rank==Math.Min(rank+1,7),"Promotion and salary "+rank);
        }
        var path = Path.Combine(dir,"clinical",id+".json");
        File.WriteAllText(path,"{}");
        Assert(new ClinicalLedger(dir,id).Data.Xp==175,"Career backup");
        File.WriteAllText(path,"{\"Version\":2}");
        try { new ClinicalLedger(dir,id); throw new Exception("Future career accepted"); }
        catch(NotSupportedException) { }

        var queue = new ClinicalCareer { Owner=Guid.NewGuid().ToString("N"), Rank=4, Sequence=7 };
        queue.Begin("queue",t,false);
        var opening=queue.Board();
        Assert(queue.Sequence==0 && opening.Length==1 && opening[0].Kind=="collect" &&
            opening[0].Title=="Colher Sangue" && opening[0].CaseId==null && opening[0].Done==0,
            "Shift opens with only one general Colher Sangue task");
        Assert(queue.CompleteBoardTask(opening[0].Id,"visit-a","Bed-A",t) &&
            queue.NextPenalty==t+20*TimeSpan.TicksPerMinute && queue.Points==queue.Reward && queue.Points==70,
            "Blood collection completes the single task and resets its penalty timer");
        Assert(queue.Board().Length==1 && queue.Board()[0].Done==1 && queue.Board()[0].Title=="Colher Sangue" &&
            queue.Tasks.All(x=>x.Kind=="collect"),"Completed blood task remains visible without creating another task");
        Assert(!queue.CompleteBoardTask(opening[0].Id,"visit-b","Bed-B",t+10) && queue.Completed==1,
            "Completed blood task cannot award points twice");
        Assert(!queue.Decay(t+TimeSpan.TicksPerHour),"Completed single task no longer decays shift points");

        var singleId=Guid.NewGuid().ToString("N");
        var singleLedger=new ClinicalLedger(dir,singleId);
        var single=singleLedger.Data.Copy();
        single.Begin("single",t,false);
        var task=single.Board().Single();
        single.CompleteBoardTask(task.Id,"visit-a","Bed-A",t);
        singleLedger.Save(single);
        singleLedger=new ClinicalLedger(dir,singleId);
        Assert(singleLedger.Data.Board().Single().Done==1,"Completed blood task survives reload");

        var migrationId=Guid.NewGuid().ToString("N");
        var migration=new ClinicalLedger(dir,migrationId);
        var legacy=migration.Data.Copy();
        legacy.Begin("legacy",t,false);
        legacy.Tasks.Clear();
        var oldCase=legacy.NewCase(t);
        legacy.AddTask("analyze",null,"Analisar Paciente no Leito");
        legacy.AddTask("temperature",null,"Medir Temperatura");
        legacy.AddTask("collect",oldCase.Id,"Colher Amostra de Sangue");
        migration.Save(legacy);
        migration=new ClinicalLedger(dir,migrationId);
        Assert(migration.Data.Board().Length==1 && migration.Data.Board()[0].Kind=="collect" &&
            migration.Data.Board()[0].Title=="Colher Sangue" && migration.Data.Board()[0].CaseId==null,
            "Legacy multi-task queue is normalized to the single blood task");
    }
}
