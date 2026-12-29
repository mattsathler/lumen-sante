using System;
using System.Drawing;
using System.IO;
using System.Linq;
using LumenSante.Interface;
using LumenSante.Persistence;
using LumenSante.Runtime;

internal static partial class Program
{
    static void ClinicWindowChecks(Func<string,string> kind,string seat,string otherSeat,string office)
    {
        var directory=Path.Combine(root,"hospital");
        VisitBook Load() => VisitBook.OpenHospital(directory,kind,new[]{"model"},Console.WriteLine);
        var book=Load();
        var owner=Guid.NewGuid().ToString("N");
        long day=new DateTime(2026,12,28).Ticks, tomorrow=day+TimeSpan.TicksPerDay;
        var days=new[]{day,tomorrow};
        book.EnsureClinicWeek(owner,day,days,2);
        var appointments=book.ClinicAppointments(owner,day,day);
        var future=book.ClinicAppointments(owner,day,tomorrow);
        var queue=book.EnsureQueue("orders",owner,day,tomorrow,2);
        var first=book.MaterializeClinicAppointment(queue.Id,appointments[0].Id,otherSeat);
        book=Load();
        queue=book.Queue(queue.Id);
        first=book.Find(first.Id);
        Assert(!book.Queue(queue.Id).Prepared && first.Anchor==otherSeat &&
            book.MaterializeClinicAppointment(queue.Id,first.Id,seat)==null,"Partial queue resumes without duplicates");
        var patient=book.MaterializeClinicAppointment(queue.Id,appointments[1].Id,seat);
        var waiting=new ClinicView(true,true,new[]{first,patient},null);
        var selector=new ClinicDesktop();
        var row=new Point(300,310);
        selector.Press(selector.Front,row,"row/"+patient.Id,waiting);
        Assert(selector.Press(selector.Front,row,"clinic/call",waiting)=="clinic/call/"+patient.Id &&
            book.CallPatient(queue.Id,office,"unknown")==null &&
            book.CallPatient(queue.Id,office,patient.Id)==patient && book.Move(patient,VisitStage.Consulting,office) &&
            VisitBook.CanRecall(first),"Call patient targets only the selected visit");
        var view=new ClinicView(true,false,new[]{first},patient,patient,presentId:patient.Id);
        var desk=new ClinicDesktop();
        var art=new AstraArtwork();
        var health=new LumenSante.Apps.LshpView(new HealthSettings(root),true,null);
        foreach(var app in new[]{"MRI","X-ray","LSHP"})
        {
            var movedShell=ClinicDesktop.MoveWithinMonitor(art.AppBounds(app,true),new Point(400,200),new Point(20,15));
            art.MoveApp(app,movedShell.Location);
            using(var bitmap=art.Render(app=="LSHP" ? "X-ray" : app,app,app,null,null,false,health,null))
            {
                var close=art.Controls.Single(c=>c.Action=="close");
                var glyph=art.Glyphs.Last(g=>g.Name=="times");
                Assert(art.AppBounds(app,false)==movedShell && close.Area.X==movedShell.X+650 &&
                    close.Area.Y==movedShell.Y+10 && close.Area.Contains(glyph.X,glyph.Y),
                    app+" title controls follow the dragged window");
            }
        }
        desk.Sync(view);
        var list=desk.Front;
        desk.Press(list,row,"open",view);
        var chart=desk.Front;
        desk.Selected=first.Id;
        desk.Press(list,row,"open",view);
        var waitingChart=desk.Front;
        Assert(waitingChart.VisitId==first.Id && chart.VisitId==patient.Id && waitingChart.Bounds!=chart.Bounds,
            "Separate visits have independent record windows");
        desk.Press(waitingChart,new Point(720,600),"show/Exams",view);
        var remote=desk.Front;
        desk.Press(remote,row,"check/xray",view);
        Assert(remote.Orders.Count==0 && desk.Press(remote,row,"send",view)==null &&
            !book.ChangeOrders(first.Id,new[]{"xray"},true),"Waiting patients cannot receive remote orders");
        desk.Press(waitingChart,row,"dismiss",view);
        Assert(desk.Stack.Contains(chart) && !desk.Stack.Contains(remote),"Closing one record preserves the other");
        desk.Sync(view);
        desk.HasPhoto=true;
        Point At(ClinicPanel panel,int x,int y)=>new Point(panel.Bounds.X+(int)(x*ClinicDesktop.Scale),
            panel.Bounds.Y+(int)(y*ClinicDesktop.Scale));
        var portrait=At(chart,78,117);
        int portraitX=portrait.X*2048/AstraArtwork.Width;
        int portraitY=portrait.Y*1024/AstraArtwork.Height;
        using(var bitmap=art.Render(null,"Clinic","Clinic",null,null,false,null,view,desk))
            Assert(bitmap.GetPixel(portraitX,portraitY).A==0,"Patient photo has a transparent HUD opening");
        desk.Press(chart,new Point(769,623),"show/Exams",view);
        var exams=desk.Front;
        using(var bitmap=art.Render(null,"Clinic","Clinic",null,null,false,null,view,desk))
        {
            Assert(bitmap.GetPixel(portraitX,portraitY).A==255,"Foreground exam window covers the portrait");
            var check=At(exams,44,239);
            Assert(desk.At(check)==exams && art.ClinicHit(exams,check).Action=="check/xray",
                "Top window receives the exam checkbox click");
            desk.Press(exams,check,"check/xray",view);
            desk.Press(exams,check,"check/blood",view);
            Assert(desk.Press(exams,check,"send",view)=="clinic/visit/"+patient.Id+"/request/xray,blood",
                "Batch follows selection order, not display order");
        }
        desk.Press(exams,At(exams,10,15),null,view);
        desk.Drag(new Point(-200,2000),false);
        var moved=exams.Bounds;
        Assert(moved.Left>=32 && moved.Bottom<=752 && desk.At(moved.Location)==exams,
            "Drag keeps the complete exam window on the monitor");
        string id=patient.Id;
        Assert(!book.CancelPlayerCall(id,new[]{"blood","blood"},seat) &&
            !book.CancelPlayerCall(id,new[]{"xray","assessment"},seat) &&
            queue.ActiveVisitId==id && patient.PlayerClinicalCase.RequestedExams.Count==0,
            "Invalid batches leave consultation and orders unchanged");
        Assert(book.CancelPlayerCall(id,exams.Orders.ToArray(),seat) && queue.ActiveVisitId==null &&
            book.CallPatient(queue.Id,office,id)==null && !book.CompleteNurseExam(patient,"blood") &&
            book.CompleteNurseExam(patient,"xray"),"Only first queued order may complete");
        book=Load();
        patient=book.Find(id);
        Assert(patient.PlayerClinicalCase.RequestedExams.SequenceEqual(new[]{"blood"}) &&
            patient.PlayerClinicalCase.Exams.Single().ByNurse && !book.CompleteNurseExam(patient,"xray") &&
            book.CompleteNurseExam(patient,"blood") && patient.PlayerClinicalCase.Exams.All(item=>item.ByNurse),
            "Reload preserves attribution and resumes only outstanding orders");
        Assert(book.CallPatient(queue.Id,office,id,id)==null && book.CallPatient(queue.Id,office,id)==patient &&
            book.Move(patient,VisitStage.Consulting,office),"Returning patient can be recalled after escort");
        string dx=patient.PatientCase.DiseaseId,rx=PlayerDiagnosticCatalog.Prescription(dx);
        Assert(!book.SaveCarePlan(id,"invalid") && patient.PlayerClinicalCase.DiagnosisId==null &&
            book.SaveCarePlan(id,dx) && Load().Find(id).PlayerClinicalCase.TreatmentId==rx,
            "Care plan commits diagnosis and prescription together");
        Assert(PlayerDiagnosticCatalog.ExamIds.All(exam=>
            PlayerDiagnosticCatalog.ResultName(exam,"pattern-b",id).Any(char.IsDigit)) &&
            PlayerDiagnosticCatalog.ResultName("blood","pattern-a",id)=="Inconclusive exam",
            "Exam reports show numbers or an inconclusive result");
        Assert(book.DischargePlayerVisit(id) && patient.Stage==VisitStage.Leaving &&
            patient.PlayerClinicalCase.NotificationPending && book.MarkNotificationDelivered(id) &&
            book.MarkRewardSettled(id) && book.Cross(patient,true,0,-1,1) && Load().Find(id)==null,
            "Successful discharge leaves the clinic after recording the outcome");
        first=book.CallPatient(queue.Id,office,first.Id);
        string wrong=first.PlayerClinicalCase.CandidateDiseaseIds.First(x=>x!=first.PatientCase.DiseaseId);
        Assert(book.Move(first,VisitStage.Consulting,office) && book.SaveCarePlan(first.Id,wrong) &&
            book.DischargePlayerVisit(first.Id) && first.PlayerClinicalCase.Outcome=="incorrect" &&
            first.PlayerClinicalCase.NotificationPending && !book.MarkRewardSettled(first.Id) &&
            book.MarkNotificationDelivered(first.Id) && book.Cross(first,true,0,-1,1),
            "Failed treatment records a notice and exits without a reward");
        book=Load();
        Assert(book.EnsureClinicWeek(owner,day,days,5).Size==2 &&
            book.EnsureQueue(queue.Id,owner,day,tomorrow,5).Prepared && book.QueueVisits(queue.Id).Length==0 &&
            book.ClinicAppointments(owner,day,day).All(a=>a.Materialized) &&
            book.ClinicAppointments(owner,day,tomorrow).Select(a=>a.Id).SequenceEqual(future.Select(a=>a.Id)) &&
            book.MaterializeClinicAppointment(queue.Id,id,seat)==null,"Restart keeps completed shift empty and future bookings intact");
        var legacy=Path.Combine(root,"hospital-import");
        Directory.CreateDirectory(legacy);
        File.Copy(Path.Combine(directory,"visits.json"),Path.Combine(legacy,"visits-99.json"));
        var reset=new VisitBook(Path.Combine(legacy,"visits-100.json"),kind,new[]{"model"},Console.WriteLine);
        reset.EnsureClinicWeek(owner,day,days,2);
        reset.EnsureQueue(queue.Id,owner,day,tomorrow,2);
        reset.MaterializeClinicAppointment(queue.Id,reset.ClinicAppointments(owner,day,day)[0].Id,seat);
        VisitBook Import()=>VisitBook.OpenHospital(legacy,kind,new[]{"model"},Console.WriteLine);
        var imported=Import();
        Assert(imported.Queue(queue.Id).VisitIds.SequenceEqual(appointments.Select(a=>a.Id)) &&
            imported.Active.Count==0 && imported.ClinicAppointments(owner,day,tomorrow)[0].Id==
                reset.ClinicAppointments(owner,day,tomorrow)[0].Id &&
            imported.EnsureQueue("next",owner,tomorrow,tomorrow+TimeSpan.TicksPerDay,2)!=null &&
            Import().Queue("next")!=null,"One-time import repairs reset list and retains latest next shift");
        desk.Sync(new ClinicView(true,false,null,null));
        Assert(desk.Stack.Single()==list,
            "Closing the visit clears patient windows and draft orders");
    }
}
