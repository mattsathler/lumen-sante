using System;
using GTA;
using GTA.Native;
using GTA.UI;
using LemonUI;
using LemonUI.Menus;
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
        BloodDraw draw;
        ImagingSession imaging;
        string interactingVisit;
        readonly SyringeSupply syringeSupply;

        readonly Interface.ClinicalHud hud;
        readonly Interface.ImagingPanel imagingPanel;
        readonly ObjectPool examMenuPool;
        readonly NativeMenu patientMenu, examMenu, dispensaryMenu;
        readonly NativeItem collectSampleItem, pickupSyringeItem, referItem;
        bool referActivated;
        bool bloodMenuItemActivated, pickupSyringeActivated, dropKeyDown;
        string examMenuVisit, examMenuPlace;
        ClinicalBoardTask completedTask;
        int completedAt, completedIndex=-1;

        static readonly GTA.Math.Vector3 DispensaryPosition = new GTA.Math.Vector3(-680.128f,329.148f,88.017f);
        const float DispensaryHeading = 93.24f;
        const float DispensaryUseRadius = 1.65f;

        internal ClinicalRuntime(string root, HospitalPopulation hospital, Action<string> log)
        {
            this.root = root;
            this.hospital = hospital;
            this.log = log;
            syringeSupply = new SyringeSupply(log);
            hud = new Interface.ClinicalHud(root,log);
            imagingPanel = new Interface.ImagingPanel(root,log);
            examMenuPool = new ObjectPool();
            patientMenu = new NativeMenu("Lumen Sante", "Atendimento", "Opcoes do paciente.");
            examMenu = new NativeMenu("Lumen Sante", "Exames", "Exames disponiveis.");
            dispensaryMenu = new NativeMenu("Lumen Sante", "Dispensa", "Suprimentos da enfermaria.");
            collectSampleItem = new NativeItem("Colher Amostra de Sangue", "Retire uma seringa na dispensa da enfermaria.");
            collectSampleItem.Enabled = false;
            collectSampleItem.Activated += (sender,args) => bloodMenuItemActivated=true;
            examMenu.Add(collectSampleItem);
            pickupSyringeItem = new NativeItem("Pegar Seringa", "Retirar uma seringa para a coleta.");
            pickupSyringeItem.Activated += (sender,args) => pickupSyringeActivated=true;
            dispensaryMenu.Add(pickupSyringeItem);
            patientMenu.AddSubMenu(examMenu);
            referItem = new NativeItem("Encaminhar paciente","O paciente seguirá você.");
            referItem.Activated += (sender,args) => referActivated=true;
            patientMenu.Add(referItem);
            examMenuPool.Add(patientMenu);
            examMenuPool.Add(examMenu);
            examMenuPool.Add(dispensaryMenu);
            patientMenu.DisableControls = true;
            examMenu.DisableControls = true;
            dispensaryMenu.DisableControls = true;
            log("Clinical loaded MVID=" + typeof(ClinicalRuntime).Module.ModuleVersionId +
                $" syringeDispenser=({DispensaryPosition.X:F3},{DispensaryPosition.Y:F3},{DispensaryPosition.Z:F3},{DispensaryHeading:F2})");
        }

        void CloseMenus()
        {
            examMenuPool.HideAll();
            referActivated=false;
            bloodMenuItemActivated=false;
            pickupSyringeActivated=false;
            examMenuVisit=examMenuPlace=null;
        }

        internal void UpdateDrops(Ped ped)
        {
            syringeSupply.RemoveDropped(Game.GameTime);
            bool down = Game.IsKeyPressed(System.Windows.Forms.Keys.G);
            bool justPressed = down && !dropKeyDown;
            dropKeyDown = down;
            if (!justPressed || !syringeSupply.HasSyringe) return;

            try
            {
                if (draw != null) CancelDraw();
                else CloseMenus();
                if (syringeSupply.Drop(ped))
                    Notification.PostTicker("Seringa largada. Pegue outra na dispensa para coletar.",false,false);
            }
            catch (Exception error)
            {
                log("Syringe drop " + error);
                Notification.PostTicker("Nao foi possivel largar a seringa.",false,false);
            }
        }

        internal void CancelDraw()
        {
            CloseMenus();
            var active = draw;
            var exam = imaging;
            imaging = null;
            draw = null;
            try { exam?.Dispose(); active?.Dispose(); }
            finally
            {
                syringeSupply.EndUse(Game.Player.Character);
                hospital.ReleasePatient();
            }
        }

        internal void Clear()
        {
            CancelDraw();
            syringeSupply.Clear();
            interactingVisit = null;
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
            CancelDraw();
            interactingVisit = null;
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
            if(imaging!=null)
            {
                UpdateImaging(ped,now);
                return;
            }
            bool inside = hospital.Inside(ped);
            var pos = ped.Position;
            float dispenserDistance = pos.DistanceTo(DispensaryPosition);
            bool nearDispensary = inside && ped.IsOnFoot && dispenserDistance <= DispensaryUseRadius;
            if (inside && ped.IsOnFoot && dispenserDistance <= 10f) syringeSupply.RequestModel();
            syringeSupply.UpdateHeld(ped);
            bool bloodAvailable=examMenuVisit!=null && hospital.BloodPatient(examMenuVisit,out _)!=null;
            collectSampleItem.Enabled = syringeSupply.HasSyringe && bloodAvailable;
            collectSampleItem.Description = !bloodAvailable ? "Coleta indisponível nesta visita." : syringeSupply.HasSyringe
                ? "Iniciar a coleta de uma amostra."
                : "Retire uma seringa na dispensa da enfermaria.";
            pickupSyringeItem.Enabled = !syringeSupply.HasSyringe && syringeSupply.ModelAvailable && syringeSupply.ModelLoaded;
            pickupSyringeItem.Description = syringeSupply.HasSyringe
                ? "Voce ja esta com uma seringa."
                : !syringeSupply.ModelAvailable ? "A seringa nao esta disponivel nesta instalacao."
                : syringeSupply.ModelLoaded ? "Pegar a seringa e prende-la a sua mao."
                : "Carregando a seringa...";
            examMenuPool.Process();
            bool collectSample = bloodMenuItemActivated;
            bool refer = referActivated;
            referActivated=false;
            bool pickupSyringe = pickupSyringeActivated;
            bloodMenuItemActivated=false;
            pickupSyringeActivated=false;
            var c = ledger.Data;
            int tick = Game.GameTime;
            var tasks=c.Board();
            int index=Array.FindIndex(tasks,t=>t.Kind=="collect" && t.CaseId==null && t.Done<t.Total);
            if (draw != null)
            {
                try
                {
                    if (inside && ped.IsOnFoot &&
                        hospital.BloodPatient(interactingVisit,out var scene)?.Handle == draw.Patient.Handle &&
                        draw.Update(ped))
                    {
                        if (!draw.Complete) return;
                        var next = c.Copy();
                        if (next.RecordBlood(interactingVisit,draw.Place,now.Ticks,index>=0 ? tasks[index].Id : null))
                        {
                            ledger.Save(next);
                            syringeSupply.Consume();
                            hospital.CompletePatientAction(interactingVisit,"Sangue");
                            if(index>=0)
                            {
                                completedTask = tasks[index].Copy();
                                completedTask.Done = completedTask.Total;
                                completedIndex = index;
                                completedAt = tick;
                            }
                            else Notification.PostTicker("Amostra de sangue coletada.",false,false);
                            log($"Blood complete {draw.Place} visit={interactingVisit} credited={index>=0}");
                        }
                    }
                }
                catch (Exception error)
                {
                    log("Blood draw " + error);
                    Notification.PostTicker("Coleta interrompida. Confira o log.",false,false);
                }
                CancelDraw();
                return;
            }
            if(pickupSyringe)
            {
                if(nearDispensary)
                {
                    var result = syringeSupply.Acquire(ped);
                    CloseMenus();
                    if(result==SyringePickupResult.Acquired)
                        Notification.PostTicker("Você pegou uma agulha",false,false);
                    else if(result==SyringePickupResult.AlreadyOwned)
                        Notification.PostTicker("Voce ja esta com uma seringa.",false,false);
                    else if(result==SyringePickupResult.Loading)
                        Notification.PostTicker("A seringa ainda esta carregando. Tente novamente.",false,false);
                    else Notification.PostTicker("A seringa nao esta disponivel.",false,false);
                }
                else CloseMenus();
                return;
            }
            if(dispensaryMenu.Visible)
            {
                if(!nearDispensary) CloseMenus();
                else return;
            }
            if(nearDispensary)
            {
                if(examMenuPool.AreAnyVisible) CloseMenus();
                GTA.UI.Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ Dispensa da enfermaria");
                if(Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context))
                    dispensaryMenu.Visible=true;
                return;
            }
            string visit=null, place=null;
            if(inside && ped.IsOnFoot)
                visit=hospital.NearbyPatient(pos,c.Shift==null ? "Sangue" : "Imaging",null,
                    out _,out place,out _,out _,bedOnly:c.Shift==null);
            referItem.Enabled=c.CanRefer(visit);
            if(refer)
            {
                bool eligible=visit!=null && visit==examMenuVisit && referItem.Enabled;
                CloseMenus();
                if(eligible)
                {
                    try { imaging=new ImagingSession(hospital,visit,log,imagingPanel); }
                    catch(Exception error)
                    {
                        hospital.ReleasePatient();
                        log("Imaging referral "+error);
                        Notification.PostTicker("Não foi possível encaminhar o paciente.",false,false);
                    }
                }
                return;
            }
            if(visit!=null)
            {
                if(collectSample)
                {
                    if(visit==examMenuVisit) StartBlood(ped,examMenuVisit,examMenuPlace);
                    else CloseMenus();
                    return;
                }
                if(examMenuPool.AreAnyVisible)
                {
                    if(visit!=examMenuVisit) CloseMenus();
                    else return;
                }
                GTA.UI.Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ Exames");
                if(Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context))
                {
                    examMenuVisit=visit;
                    examMenuPlace=place;
                    patientMenu.Visible=true;
                }
                return;
            }
            CloseMenus();
            hospital.ReleasePatient();
            if(c.Shift==null) return;
            var remaining = (schedule.Current(now)?.End ?? now) - now;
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
            if(completion>0)
            {
                hud.Draw(c,remaining,tasks,-1,0,completedTask,completedIndex,completion);
                return;
            }
            hud.Draw(c,remaining,tasks,visit==null ? -1 : index,0,null,-1,0);
            if (reportedShift != c.Shift)
            {
                reportedShift = c.Shift;
                log($"Clinical HUD draw shift={c.Shift} inside={inside} tasks={tasks.Length}");
            }
        }

        void UpdateImaging(Ped ped,DateTime now)
        {
            try
            {
                var current=ledger.Data;
                if(imaging.Update(ped,current))
                {
                    if(!imaging.Complete) return;
                    var next=current.Copy();
                    var kind=imaging.Kind;
                    int index=Array.FindIndex(current.Board(),task=>task.Kind==kind);
                    if(index<0 || !next.RecordImaging(kind,imaging.Visit,now.Ticks))
                        throw new InvalidOperationException("Invalid imaging visit or order");
                    ledger.Save(next);
                    imaging.ResumeEscort();
                    if(current.Tasks[index].Done==0)
                    {
                        completedTask=next.Tasks[index].Copy();
                        completedIndex=index;
                        completedAt=Game.GameTime;
                    }
                    log($"Imaging saved {kind} visit={imaging.Visit} points={next.Points-current.Points}");
                    Notification.PostTicker(next.Tasks[index].Title+" concluído.",false,false);
                    return;
                }
            }
            catch(Exception error)
            {
                log("Imaging session "+error);
                Notification.PostTicker("Exame interrompido. Consulte o registro do plantão.",false,false);
            }
            CancelDraw();
        }

        void StartBlood(Ped ped,string visit,string place)
        {
            CloseMenus();
            if(!syringeSupply.HasSyringe)
            {
                Notification.PostTicker("Retire uma seringa na dispensa da enfermaria antes da coleta.",false,false);
                return;
            }
            interactingVisit=visit;
            var patient=hospital.BloodPatient(visit,out var scene);
            draw=BloodDraw.Start(ped,patient,scene,place,log,hospital);
            if(draw==null)
            {
                CancelDraw();
                Notification.PostTicker("Aproxime-se do braço do paciente no leito.",false,false);
            }
            else syringeSupply.BeginUse();
        }
    }
}
