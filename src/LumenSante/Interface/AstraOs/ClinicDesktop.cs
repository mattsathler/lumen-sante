using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

using LumenSante.Persistence;
using LumenSante.Runtime;

namespace LumenSante.Interface
{
    internal enum ClinicWindow { Queue, Agenda, Chart, History, Exams, Plan, Interview, Reports, Report }

    internal sealed class ClinicPanel
    {
        internal readonly ClinicWindow Kind;
        internal readonly string VisitId;
        internal Rectangle Bounds;
        internal readonly List<string> Orders=new List<string>();
        internal string Exam=PlayerDiagnosticCatalog.Assessment, Diagnosis;
        internal bool DiagnosisOpen;

        internal ClinicPanel(ClinicWindow kind,string visitId,int offset)
        {
            Kind=kind;
            VisitId=visitId;
            var r=ClinicDesktop.Layout[kind];
            int width=(int)Math.Ceiling(r.Width*ClinicDesktop.Scale),height=(int)Math.Ceiling(r.Height*ClinicDesktop.Scale);
            Bounds=new Rectangle(r.X+(r.Width-width)/2-offset,r.Y+(r.Height-height)/2+offset,width,height);
        }

        internal string Command(string action)=> "clinic/visit/"+VisitId+"/"+action;
    }

    internal sealed class ClinicDesktop
    {
        internal readonly List<ClinicPanel> Stack=new List<ClinicPanel> { new ClinicPanel(ClinicWindow.Queue,null,0) };
        internal const float Scale=.85f;
        internal static readonly Dictionary<ClinicWindow,Rectangle> Layout=new Dictionary<ClinicWindow,Rectangle>
        {
            [ClinicWindow.Queue]=new Rectangle(173,107,504,532),
            [ClinicWindow.Agenda]=new Rectangle(585,145,555,478),
            [ClinicWindow.Chart]=new Rectangle(690,84,590,584),
            [ClinicWindow.History]=new Rectangle(481,225,495,290),
            [ClinicWindow.Exams]=new Rectangle(490,165,635,500),
            [ClinicWindow.Interview]=new Rectangle(408,112,690,565),
            [ClinicWindow.Reports]=new Rectangle(264,152,760,490),
            [ClinicWindow.Report]=new Rectangle(594,73,638,648),
            [ClinicWindow.Plan]=new Rectangle(490,205,550,352)
        };
        internal const int Rows=8;
        internal string Selected;
        internal int QueueOffset, AgendaOffset, ReportOffset, Revision;
        internal LabReport Report;
        internal Rectangle DragOutline;
        internal bool Dragging => dragging!=null;
        internal ClinicPanel Front => Stack.LastOrDefault();
        internal bool HasPhoto;
        ClinicPanel dragging;
        Point grab;
        string lastRow,lastActiveId,opening;
        int lastClick;

        void Focus(ClinicPanel panel)
        {
            Stack.Remove(panel);
            Stack.Add(panel);
            Revision++;
        }

        void Show(ClinicWindow kind,ClinicPatientView patient=null)
        {
            var panel=Stack.FirstOrDefault(w=>w.Kind==kind && w.VisitId==patient?.Id);
            if(panel==null)
            {
                int offset=Stack.Count(w=>w.Kind==kind)%5*28;
                panel=new ClinicPanel(kind,patient?.Id,offset) { Diagnosis=patient?.DiagnosisId };
            }
            Focus(panel);
        }

        internal void Sync(ClinicView view)
        {
            if(!view.WaitingIds.Contains(Selected)) Selected=null;
            if(view.ActiveId!=null && view.ActiveId!=lastActiveId)
            {
                Selected=view.ActiveId;
                QueueOffset=0;
            }
            lastActiveId=view.ActiveId;
            QueueOffset=Math.Min(QueueOffset,Math.Max(0,view.WaitingIds.Length-Rows));
            AgendaOffset=Math.Min(AgendaOffset,Math.Max(0,view.Schedule.Length-Rows));
            ReportOffset=Math.Min(ReportOffset,Math.Max(0,view.Reports.Length-Rows));
            if(Stack.RemoveAll(w=>w.VisitId!=null && (!view.OnDuty || !view.WaitingIds.Contains(w.VisitId)))>0)
            {
                if(!Stack.Contains(dragging)) CancelDrag();
                if(Stack.Count==0) EnsureQueue();
                Revision++;
            }
            foreach(var panel in Stack)
            {
                if(panel.Kind!=ClinicWindow.Exams && panel.Kind!=ClinicWindow.Plan) continue;
                var patient=view.PatientFor(panel.VisitId);
                if(panel.Orders.RemoveAll(id=>!patient.CanOrder || patient.Requested.Contains(id) ||
                    patient.Completed.Contains(id))>0) Revision++;
                if(panel.Diagnosis!=null && !patient.CandidateIds.Contains(panel.Diagnosis)) panel.Diagnosis=null;
            }
            if(opening!=null && opening==view.ActiveId && view.OnDuty) Show(ClinicWindow.Chart,view.PatientFor(opening));
            opening=null;
        }

        internal void EnsureQueue()=>Show(ClinicWindow.Queue);

        internal ClinicPanel At(Point mouse)=>Stack.LastOrDefault(p=>p.Bounds.Contains(mouse));

        internal static Rectangle MoveWithinMonitor(Rectangle rect,Point mouse,Point grab)
        {
            rect.X=Math.Max(34,Math.Min(1307-rect.Width,mouse.X-grab.X));
            rect.Y=Math.Max(34,Math.Min(747-rect.Height,mouse.Y-grab.Y));
            return rect;
        }

        internal void CancelDrag()=>dragging=null;

        internal void Drag(Point mouse,bool down)
        {
            if(dragging==null) return;
            DragOutline=MoveWithinMonitor(dragging.Bounds,mouse,grab);
            if(down) return;
            dragging.Bounds=DragOutline;
            dragging=null;
            Revision++;
        }

        internal void Scroll(ClinicWindow panel,int amount,ClinicView view)
        {
            int Offset(int offset,int count)=>Math.Max(0,Math.Min(count-Rows,offset+amount));
            int previous=QueueOffset+AgendaOffset+ReportOffset;
            if(panel==ClinicWindow.Queue) QueueOffset=Offset(QueueOffset,view.WaitingIds.Length);
            if(panel==ClinicWindow.Agenda) AgendaOffset=Offset(AgendaOffset,view.Schedule.Length);
            if(panel==ClinicWindow.Reports) ReportOffset=Offset(ReportOffset,view.Reports.Length);
            if(previous!=QueueOffset+AgendaOffset+ReportOffset) Revision++;
        }

        internal string Press(ClinicPanel panel,Point mouse,string action,ClinicView view)
        {
            if(Front!=panel) Focus(panel);
            Revision++;
            bool diagnosisWasOpen=panel.DiagnosisOpen;
            panel.DiagnosisOpen=false;
            var patient=view.PatientFor(panel.VisitId);
            if(action=="dismiss")
            {
                if(panel.Kind==ClinicWindow.Chart)
                    Stack.RemoveAll(w=>w.VisitId==panel.VisitId);
                else Stack.Remove(panel);
                if(panel.Kind==ClinicWindow.Report) Report=null;
                return Stack.Count==0 ? "close" : null;
            }
            if(mouse.Y<panel.Bounds.Y+42*Scale)
            {
                dragging=panel;
                grab=new Point(mouse.X-panel.Bounds.X,mouse.Y-panel.Bounds.Y);
                DragOutline=panel.Bounds;
                return null;
            }
            if(action==null) return null;
            if(action.StartsWith("report/"))
            {
                var key=action.Substring(7);
                var report=view.Reports.FirstOrDefault(r=>r.Key==key);
                if(report!=null) { Report=report; Show(ClinicWindow.Report); }
                return null;
            }
            if(action.StartsWith("row/"))
            {
                Selected=action.Substring(4);
                int now=Environment.TickCount;
                bool twice=lastRow==Selected && now-lastClick<420;
                lastRow=Selected;
                lastClick=now;
                if(!twice) return null;
                lastRow=null;
                action="open";
            }
            if(action=="open" || action=="clinic/call")
            {
                if(action=="clinic/call" && (!view.CanCall || !view.CallableIds.Contains(Selected))) return null;
                if(!view.OnDuty || view.PatientFor(Selected)==null) return null;
                if(action=="open")
                {
                    Show(ClinicWindow.Chart,view.PatientFor(Selected));
                    return null;
                }
                opening=Selected;
                return "clinic/call/"+Selected;
            }
            if(action.StartsWith("show/"))
            {
                Show((ClinicWindow)Enum.Parse(typeof(ClinicWindow),action.Substring(5)),patient);
                return null;
            }
            if(action=="prev" || action=="next")
            {
                Scroll(panel.Kind,action=="prev" ? -Rows : Rows,view);
                return null;
            }
            if(action.StartsWith("exam/") || action.StartsWith("check/"))
            {
                panel.Exam=action.Substring(action.IndexOf('/')+1);
                if(action.StartsWith("check/") && patient.CanOrder && !panel.Orders.Remove(panel.Exam))
                    panel.Orders.Add(panel.Exam);
                return null;
            }
            if(action=="send") return patient.CanOrder && panel.Orders.Count>0 ?
                panel.Command("request/"+string.Join(",",panel.Orders)) : null;
            if(action=="diagnosis") panel.DiagnosisOpen=!diagnosisWasOpen;
            else if(action.StartsWith("pickDx/")) panel.Diagnosis=action.Substring(7);
            else if(action=="save") return panel.Command("plan/"+panel.Diagnosis);
            else if(action.StartsWith("clinic/")) return panel.Command(action.Substring(7));
            return null;
        }
    }
}
