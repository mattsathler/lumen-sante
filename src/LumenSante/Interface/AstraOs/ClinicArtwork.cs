using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using LumenSante.Persistence;
using LumenSante.Runtime;

namespace LumenSante.Interface
{
    internal sealed partial class AstraArtwork
    {
        const int Paper=0xe9ede3, Mint=0x99dab5;
        readonly Dictionary<ClinicPanel,List<(RectangleF Area,string Action)>> clinicControls=
            new Dictionary<ClinicPanel,List<(RectangleF,string)>>();

        internal (RectangleF Area,string Action) ClinicHit(ClinicPanel panel,Point mouse)
        {
            if(!clinicControls.TryGetValue(panel,out var list)) return default;
            return list.FindLast(c=>c.Area.Contains(mouse.X,mouse.Y));
        }

        void DrawClinic(ClinicDesktop desk,ClinicView view)
        {
            clinicControls.Clear();
            string[] titles={"Clinic","Weekly agenda","Patient record","Medical history","Exams","Diagnosis & treatment","Interview notes","Exam results","Diagnostic report"};
            foreach(var instance in desk.Stack)
            {
                var panel=instance.Kind;
                var patient=view.PatientFor(instance.VisitId);
                var bounds=instance.Bounds;
                var r=ClinicDesktop.Layout[panel];
                Glyphs.RemoveAll(icon=>bounds.IntersectsWith(new Rectangle(icon.X-icon.Size/2,icon.Y-icon.Size/2,icon.Size,icon.Size)));
                var saved=g.Save();
                g.TranslateTransform(bounds.X,bounds.Y);
                g.ScaleTransform(ClinicDesktop.Scale,ClinicDesktop.Scale);
                int first=Controls.Count;
                Fill(Ink,4,4,r.Width,r.Height);
                Box(0,0,r.Width,r.Height);
                Fill(desk.Front==instance ? Teal : 0x546a66,5,5,r.Width-10,36);
                string title=titles[(int)panel];
                if(panel>=ClinicWindow.Chart && panel<=ClinicWindow.Interview) title+="  /  "+patient.Name;
                Text(title,16,23,r.Width-66,18,White);
                Button("dismiss","X",r.Width-40,9,30,28);
                switch(panel)
                {
                    case ClinicWindow.Queue: PatientList(view,desk,false); break;
                    case ClinicWindow.Agenda: PatientList(view,desk,true); break;
                    case ClinicWindow.Chart: PatientRecord(patient,desk.HasPhoto && patient.Id==view.ActiveId); break;
                    case ClinicWindow.History: PreviousExams(patient); break;
                    case ClinicWindow.Exams: Examinations(patient,instance); break;
                    case ClinicWindow.Plan: CarePlan(patient,instance); break;
                    case ClinicWindow.Interview: Interview(patient); break;
                    case ClinicWindow.Reports: ReportList(view,desk); break;
                    case ClinicWindow.Report: ReportDocument(desk.Report); break;
                }
                g.Restore(saved);
                var local=Controls.GetRange(first,Controls.Count-first);
                Controls.RemoveRange(first,local.Count);
                for(int i=0;i<local.Count;i++)
                {
                    var item=local[i];
                    var area=item.Area;
                    const float scale=ClinicDesktop.Scale;
                    item.Area=new RectangleF(bounds.X+area.X*scale,bounds.Y+area.Y*scale,area.Width*scale,area.Height*scale);
                    local[i]=item;
                }
                clinicControls.Add(instance,local);
            }
        }

        void PatientList(ClinicView view,ClinicDesktop desk,bool agenda)
        {
            int width=agenda ? 555 : 504;
            int start=agenda ? desk.AgendaOffset : desk.QueueOffset;
            var names=agenda ? view.Schedule : view.WaitingNames;
            int count=names.Length;
            int end=Math.Min(count,start+ClinicDesktop.Rows);
            Text(agenda ? "This week" : "Today's queue",19,73,221,21,Teal);
            if(agenda) Text(count+" appointments",284,73,248,16,Dark,true);
            else
            {
                Button("show/Reports","Results",196,55,118,36,false,Mint);
                Button("show/Agenda","Weekly agenda",width-180,55,161,36);
            }
            Box(17,102,width-34,280,White,true);
            Fill(0xd5e1d9,19,104,width-38,29);
            Text(agenda ? "DAY / PATIENT" : "PATIENT",30,119,280,14,Teal);
            Text("STATUS",width-169,119,130,14,Teal);
            for(int i=start;i<end;i++)
            {
                int y=133+(i-start)*30;
                bool selected=!agenda && view.WaitingIds[i]==desk.Selected;
                string status=agenda ? "Scheduled" : view.WaitingStatus[i];
                int tint=status=="Review" ? 0x146636 : status=="With nurse" ? 0x305891 :
                    status=="Exam ordered" ? 0x915319 : Dark;
                Fill(selected ? Teal : i%2==0 ? White : Paper,19,y,width-38,30);
                Text(names[i],30,y+15,width-214,16,selected ? White : Ink);
                Fill(selected ? White : tint,width-168,y+11,8,8);
                Text(status,width-151,y+15,125,15,selected ? White : tint);
                if(!agenda && view.OnDuty)
                    Controls.Add((new RectangleF(19,y,width-38,30),"row/"+view.WaitingIds[i]));
            }
            if(count==0) Text(agenda ? "No appointments scheduled." : "No patients waiting.",24,247,width-48,17,Dark,true);
            Text(count==0 ? "0 patients" : (start+1)+" - "+end+" of "+count,20,407,190,15,Dark);
            if(count>ClinicDesktop.Rows)
            {
                Button(start>0 ? "prev" : null,"Previous",width-217,391,104,32);
                Button(end<count ? "next" : null,"Next",width-108,391,90,32);
            }
            if(agenda)
            {
                Text("Scheduled visits appear in the queue on arrival.",20,449,514,15,Dark);
                return;
            }
            bool callable=view.CanCall && view.CallableIds.Contains(desk.Selected);
            string message=view.ActiveId!=null && view.CanCall ?
                (callable ? "Call this patient back to your office." : "Select "+view.ActiveName+" to return to the office.") :
                view.CanCall && desk.Selected!=null ? callable ? "Ready to call the selected patient." :
                "Wait for this patient to return from exams." : view.CallMessage;
            Text(message,20,447,464,14,Ink);
            Button(view.OnDuty && desk.Selected!=null ? "open" : null,"Open patient",18,470,207,42);
            Button(callable ? "clinic/call" : null,"Call patient",235,470,251,42,false,callable ? Mint : Face);
        }

        void PatientRecord(ClinicPatientView p,bool hasPhoto)
        {
            var profile=p.Profile;
            bool ready=p.CanInteract && p.PendingExamId==null;
            string status=p.NursingExam!=null ? "With nurse" : p.Waiting ? "Waiting room" :
                p.OnCouch ? "On exam couch" : p.InWard ? "In ward" : p.PendingExamId!=null ? "Exam in progress" :
                ready ? "In consultation" : "En route";
            Box(17,53,556,128,White,true);
            Box(24,63,108,108,Paper,true);
            if(hasPhoto)
            {
                // The native headshot is under the HUD surface. Later windows cover this cutout.
                var mode=g.CompositingMode;
                g.CompositingMode=CompositingMode.SourceCopy;
                g.FillRectangle(Brushes.Transparent,26,65,104,104);
                g.CompositingMode=mode;
            }
            else Text(string.Concat(p.Name.Split(' ').Where(s=>s.Length>0).Select(s=>s[0])),26,117,104,29,Teal,true);
            Text(p.Name,148,81,410,22,Teal);
            Text(profile.Age+" years   /   "+profile.BloodType+"   /   "+profile.Phone,148,116,412,17);
            Text(status+"   #"+p.Id.Substring(0,8).ToUpperInvariant(),148,151,410,16,Dark);
            Text("INTERVIEW",20,205,170,15,Teal);
            Button("show/History","History",444,189,128,32);
            Box(17,230,556,139,Paper,true);
            Text("Complaint: "+p.Complaint,29,252,528,16);
            if(p.SymptomsAsked) Text(p.Symptoms,29,278,528,14,Dark);
            Text(p.BackgroundAsked ? p.Background : "Background not recorded",29,303,528,14,Dark);
            if(p.InterviewAnswers!=0) Button("show/Interview","Interview notes",27,325,220,33);
            else Text("Speak to the patient to record their answers.",29,341,528,15,Dark);
            Text("CURRENT VISIT",20,393,200,15,Teal);
            Text("Exams",21,422,133,16,Dark);
            Text(p.Completed.Length+" complete   /   "+p.Requested.Length+" ordered",165,422,398,16);
            Text("Diagnosis",21,449,133,16,Dark);
            Text(p.Diagnosis,165,449,398,16);
            Text("Prescription",21,476,138,16,Dark);
            Text(p.Treatment,165,476,398,16);
            Button("show/Exams","Exams",18,516,245,46,false,Mint);
            Button("show/Plan","Diagnosis & treatment",273,516,299,46);
        }

        void Interview(ClinicPatientView p)
        {
            Text("Recorded answers",20,67,650,16,Teal);
            int y=88;
            for(int i=0;i<p.Replies.Length;i++)
            {
                if(p.Replies[i]==null) continue;
                Fill(White,18,y,654,50);
                Text(PatientInterview.Questions[i],30,y+14,540,16,Ink);
                Text(p.Replies[i],30,y+36,634,15,Teal);
                y+=51;
            }
        }

        void PreviousExams(ClinicPatientView p)
        {
            Text("PREVIOUS EXAMS",22,73,340,16,Teal);
            Box(18,95,459,171,White,true);
            int y=118;
            foreach(var item in p.Profile.History)
            {
                Text(item.Name,31,y,276,16);
                Text(item.MonthsAgo+" months ago",310,y,156,15,Dark,true);
                y+=40;
            }
        }

        void Examinations(ClinicPatientView p,ClinicPanel desk)
        {
            bool ready=p.CanInteract && p.PendingExamId==null;
            bool canOrder=p.CanOrder;
            Text(canOrder ? "Check exams in the order nursing should perform them." :
                "To order exams, the patient must be with you in this office.",20,70,598,16,Ink);
            Box(18,96,599,206,White,true);
            int y=99;
            foreach(var id in PlayerDiagnosticCatalog.ExamIds)
            {
                bool selected=id==desk.Exam;
                int number=desk.Orders.IndexOf(id);
                int requested=Array.IndexOf(p.Requested,id);
                bool done=p.Completed.Contains(id);
                bool busy=p.NursingExam==id || p.PendingExamId==id;
                bool manual=id==PlayerDiagnosticCatalog.Assessment;
                string status=done ? "Result ready" : busy ? "In progress" : requested>=0 ?
                    "Ordered #"+(requested+1) : manual ? "Manual" : number>=0 ? "Selected" : canOrder ? "Available" : "Read only";
                if(selected) Fill(Teal,21,y,593,40);
                if(!manual && !done && !busy && requested<0 && canOrder)
                    Button("check/"+id,number<0 ? "" : (number+1).ToString(),31,y+6,30,28,false,number>=0 ? Mint : White);
                Text(PlayerDiagnosticCatalog.ExamName(id),79,y+20,307,17,selected ? White : Ink);
                Text(status,417,y+20,180,16,selected ? White : done ? Teal : Dark);
                Controls.Add((new RectangleF(68,y,544,40),"exam/"+id));
                y+=40;
            }
            string exam=desk.Exam;
            int result=Array.IndexOf(p.Completed,exam);
            bool ordered=p.Requested.Contains(exam);
            bool running=p.NursingExam==exam || p.PendingExamId==exam;
            Text(PlayerDiagnosticCatalog.ExamName(exam),22,333,592,17,Teal);
            bool bed=exam==PlayerDiagnosticCatalog.Blood && (!p.InWard || p.OnCouch);
            string label=bed ? "Escort to bed" : exam==PlayerDiagnosticCatalog.Blood ? "Collect sample" :
                "Escort to room";
            if(result>=0)
                Button("report/"+p.Id+"/"+exam,"Open report",20,360,206,38,false,Mint);
            else if(running) Text("Exam in progress",22,380,540,16);
            else if(ordered) Button("clinic/cancel/"+exam,"Cancel order",20,360,206,38);
            else if(ready && exam==PlayerDiagnosticCatalog.Temperature)
                Text("Use patient interaction beside a clinic bed or ward bed.",22,380,584,15,Dark);
            else if(exam==PlayerDiagnosticCatalog.Assessment)
                Text("Ask about symptoms and history in person.",22,380,584,15,Dark);
            else if(canOrder) Button("clinic/"+(bed ? "escort" : exam),label,20,360,206,38);
            else Text("Manual exams require the patient to be present.",22,380,584,15,Dark);
            Button(canOrder && desk.Orders.Count>0 ? "send" : null,"Request nurse ("+desk.Orders.Count+")",
                310,433,305,45,false,canOrder && desk.Orders.Count>0 ? Mint : Face);
        }

        void ReportList(ClinicView view,ClinicDesktop desk)
        {
            int start=desk.ReportOffset, count=view.Reports.Length, end=Math.Min(count,start+ClinicDesktop.Rows);
            Text("PATIENT",29,79,238,15,Teal);
            Text("EXAM",278,79,230,15,Teal);
            Text("REPORTED",543,79,190,15,Teal);
            Box(18,99,724,325,White,true);
            if(count==0) Text("No results available yet.",30,258,700,17,Dark,true);
            for(int i=start;i<end;i++)
            {
                var r=view.Reports[i];
                int y=102+(i-start)*40;
                Fill(i%2==0 ? White : Paper,21,y,718,40);
                Text(r.Patient,29,y+20,244,17);
                Text(PlayerDiagnosticCatalog.ExamName(r.Exam.ExamId),278,y+20,250,16,Teal);
                Text(r.Date,543,y+20,193,16,Dark);
                Controls.Add((new RectangleF(21,y,718,40),"report/"+r.Key));
            }
            Text(count==0 ? "0 results" : (start+1)+" - "+end+" of "+count,22,453,325,16,Dark);
            Button(start>0 ? "prev" : null,"Previous",493,434,130,38);
            Button(end<count ? "next" : null,"Next",632,434,109,38);
        }

        void ReportDocument(LabReport r)
        {
            var exam=r.Exam;
            Box(17,54,604,574,White,true);
            Fill(Teal,39,79,39,13);
            Fill(Teal,52,66,13,39);
            Text("ECLIPSE HOSPITAL",92,85,315,23,Teal);
            Text("FINAL REPORT",411,85,181,16,Teal,true);
            Fill(Teal,39,117,559,2);
            Text("PATIENT",40,146,300,14,Dark);
            Text("REPORTED",364,146,225,14,Dark);
            Text(r.Patient,40,175,316,19);
            Text(r.Date,364,175,233,17);
            Text("Visit #"+r.VisitId.Substring(0,8).ToUpperInvariant(),40,204,530,15,Dark);
            Fill(Paper,39,231,559,47);
            Text(PlayerDiagnosticCatalog.ExamName(exam.ExamId),50,254,535,21,Teal);
            Text("METHOD",40,307,546,14,Dark);
            Text(r.Method,40,335,555,17);
            Text("FINDINGS",40,384,546,14,Dark);
            Text(PlayerDiagnosticCatalog.ResultName(exam.ExamId,exam.ResultId,r.VisitId),40,416,556,17);
            Fill(Teal,39,473,559,1);
            Text("PERFORMED BY",40,507,545,14,Dark);
            string role=exam.ByNurse ? "Nursing staff" : "Attending physician";
            Text(string.IsNullOrWhiteSpace(exam.PerformedBy) ? role : exam.PerformedBy+"  /  "+role,40,538,553,17);
            Text("Eclipse Hospital   /   Diagnostic Services",40,594,550,15,Teal);
        }

        void CarePlan(ClinicPatientView p,ClinicPanel desk)
        {
            bool ready=p.CanInteract && p.PendingExamId==null;
            int selected=Array.IndexOf(p.CandidateIds,desk.Diagnosis);
            string treatment=PlayerDiagnosticCatalog.Prescription(desk.Diagnosis);
            bool changed=desk.Diagnosis!=p.DiagnosisId || treatment!=p.TreatmentId;
            bool save=ready && changed && selected>=0 && treatment!=null;
            Text("DIAGNOSIS",22,71,450,16,Teal);
            Button(ready ? "diagnosis" : null,(selected<0 ? "Select diagnosis" : p.Candidates[selected])+"  v",20,91,510,42);
            Text("PRESCRIPTION",22,167,490,16,Teal);
            Box(20,188,510,47,Paper,true);
            Text(treatment==null ? "Select a diagnosis first" : PlayerDiagnosticCatalog.TreatmentName(treatment),
                32,212,484,17,treatment==null ? Dark : Ink);
            Text(!ready ? "Read only during exams or transit." : changed ? "Unsaved changes" :
                selected>=0 ? "Record saved" : "Prescription fills automatically.",21,263,510,15,Dark);
            Button(save ? "save" : null,"Save record",304,289,226,43,false,save ? Mint : Face);
            if(!ready || !desk.DiagnosisOpen) return;
            int top=Math.Min(134,342-p.Candidates.Length*24);
            Box(20,top-2,510,p.Candidates.Length*24+4,White,true);
            Controls.Add((new RectangleF(20,top-2,510,p.Candidates.Length*24+4),"hide"));
            for(int i=0;i<p.Candidates.Length;i++)
            {
                int y=top+24*i;
                Fill(selected==i ? Teal : i%2==0 ? Paper : White,22,y,506,24);
                Text(p.Candidates[i],31,y+12,480,16,selected==i ? White : Ink);
                Controls.Add((new RectangleF(22,y,506,24),"pickDx/"+p.CandidateIds[i]));
            }
        }
    }
}
