using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using System.Linq;

namespace LumenSante.Runtime
{
    internal sealed class ClinicalRuntime
    {
        readonly string root;
        readonly HospitalPopulation hospital;
        readonly Action<string> log;
        ClinicalLedger ledger;
        string reportedShift;
        int held, lastFrame;
        string interactingVisit;
        string interactingTask;
        bool latch;
        readonly Interface.ClinicalHud hud;
        ClinicalBoardTask completedTask;
        int completedAt, completedIndex=-1;

        internal ClinicalRuntime(string root, HospitalPopulation hospital, Action<string> log)
        {
            this.root = root;
            this.hospital = hospital;
            this.log = log;
            hud = new Interface.ClinicalHud(root,log);
            log("Clinical loaded MVID=" + typeof(ClinicalRuntime).Module.ModuleVersionId);
        }

        internal void Clear()
        {
            hospital.ReleasePatient();
            held = 0;
            lastFrame = 0;
            latch = false;
            interactingVisit = null;
            interactingTask = null;
            ledger = null;
            completedTask = null;
            completedIndex = -1;
            reportedShift = null;
            hud.Clear();
        }

        internal void Sync(DutySchedule schedule, Func<string,int,string,bool> pay)
        {
            if (ledger == null || ledger.Data.Owner != schedule.Owner)
                ledger = new ClinicalLedger(root,schedule.Owner);
            var summary = ledger.Sync(schedule.Book,pay);
            if (ledger.Data.Shift == null) reportedShift = null;
            schedule.Rank = ledger.Data.Rank;
            if (summary == null) return;
            hospital.ReleasePatient();
            held = 0;
            lastFrame = 0;
            latch = false;
            interactingVisit = null;
            interactingTask = null;
            completedTask = null;
            completedIndex = -1;
            log("Clinical " + ledger.Data.LastShift + " " + summary);
            Notification.PostTicker(summary,false,false);
        }

        void Save(ClinicalCareer c,string action)
        {
            ledger.Save(c);
            log($"Clinical {c.Shift}/{c.Sequence} {action} {c.Patient ?? c.ResultPatient} {c.Points} pts");
        }

        internal void Draw(Ped ped, DateTime now, DutySchedule schedule)
        {
            var c = ledger.Data;
            if (c.Shift == null) return;
            int tick = Game.GameTime;
            if (tick-lastFrame > 250) held = 0;
            lastFrame = tick;
            var remaining = (schedule.Current(now)?.End ?? now) - now;
            bool inside = hospital.Inside(ped);
            var pos = ped.Position;
            var tasks=c.Board();
            float nearest=float.MaxValue;
            int selected=-1;
            string visit=null, place=null;
            for(int i=0;i<tasks.Length;i++)
            {
                if(tasks[i].Kind!="collect" || tasks[i].Done>=tasks[i].Total) continue;
                Vector3 candidate;
                string candidateVisit=null,candidatePlace=null;
                bool available=true,used=false;
                if(inside) candidateVisit=hospital.NearbyPatient(pos,"Sangue",null,out candidate,out candidatePlace,out available,out used);
                else candidate=default;
                available=candidateVisit!=null && available;
                float distance=pos.DistanceTo(candidate);
                if(!inside || !available || distance>1.85f || distance>=nearest) continue;
                nearest=distance; selected=i; visit=candidateVisit; place=candidatePlace;
            }
            if(selected<0 || visit==null) hospital.ReleasePatient();
            else if(!hospital.ReservePatient(visit))
            {
                selected=-1;
                visit=null;
                place=null;
                hospital.ReleasePatient();
            }
            string nextVisit=selected<0 ? null : visit;
            string nextTask=selected<0 ? null : tasks[selected].Id;
            if(interactingVisit!=nextVisit || interactingTask!=nextTask)
            {
                held=0;
                interactingVisit=nextVisit;
                interactingTask=nextTask;
            }
            if(c.NextPenalty==0)
            {
                c=c.Copy();
                if(c.Assigned==0) c.Assigned=now.Ticks;
                c.MarkProgress(now.Ticks);
                Save(c,"tarefas ativas");
            }
            else if(c.Points>0 && now.Ticks>=c.NextPenalty)
            {
                c=c.Copy();
                if(c.Decay(now.Ticks)) Save(c,"pontuação");
            }
            float completion=0;
            if(completedTask!=null)
            {
                completion=1-(tick-completedAt)/900f;
                if(completion<=0) { completedTask=null; completedIndex=-1; }
            }
            bool down=Function.Call<bool>(Hash.IS_CONTROL_PRESSED,0,(int)Control.Context);
            if(!down) latch=false;
            float interactionProgress=0;
            if(selected>=0 && inside && ped.IsOnFoot && nearest<=1.85f && !latch && completion<=0)
            {
                if(!down) held=0;
                else if(held==0) held=tick;
                int elapsed=held==0 ? 0 : tick-held;
                interactionProgress=Math.Max(0,Math.Min(1,elapsed/1500f));
                Screen.ShowHelpTextThisFrame("Segure ~INPUT_CONTEXT~ para concluir a tarefa");
                if(elapsed>=1500 && completion<=0)
                {
                    held=0;
                    latch=true;
                    var next=c.Copy();
                    var task=tasks[selected];
                    if(next.CompleteBoardTask(task.Id,visit,place,now.Ticks) &&
                        hospital.CompletePatientAction(visit,"Sangue"))
                    {
                        completedTask=task.Copy();
                        completedTask.Done=completedTask.Total;
                        completedIndex=selected;
                        completedAt=tick;
                        Save(next,task.Title);
                    }
                    return;
                }
            }
            else held=0;
            if(completion>0)
            {
                hud.Draw(c,remaining,tasks,-1,0,completedTask,completedIndex,completion);
                return;
            }
            hud.Draw(c,remaining,tasks,selected,interactionProgress,null,-1,0);
            if (reportedShift != c.Shift)
            {
                reportedShift = c.Shift;
                log($"Clinical HUD draw shift={c.Shift} inside={inside} tasks={tasks.Length}");
            }
        }
    }
}
