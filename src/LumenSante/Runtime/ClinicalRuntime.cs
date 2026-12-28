using System;
using GTA;
using GTA.Native;
using GTA.UI;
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
        private ClinicalCareer published;
        private Apps.LshpShift shift;

        BloodDraw draw;
        ImagingSession imaging;
        string interactingVisit;
        readonly SyringeSupply syringeSupply;

        internal AstraOsRuntime Computer;
        readonly Interface.MenuHost menus;
        bool MenuVisible => patientMenu.Visible || examMenu.Visible || dispensaryMenu.Visible;
        readonly NativeMenu patientMenu, examMenu, dispensaryMenu;
        readonly NativeItem collectSampleItem, pickupSyringeItem, referItem;
        bool referActivated;
        bool bloodMenuItemActivated, pickupSyringeActivated, dropKeyDown;
        string examMenuVisit, examMenuPlace;

        static readonly GTA.Math.Vector3 DispensaryPosition = new GTA.Math.Vector3(-680.128f,329.148f,88.017f);
        const float DispensaryHeading = 93.24f;
        const float DispensaryUseRadius = 1.65f;

        internal Apps.LshpShift CurrentShift(string doctor, DutySchedule schedule)
        {
            var data = ledger?.Data;
            if (data?.Shift == null || data.Owner != doctor || schedule.Owner != doctor) return null;
            if (published != data)
            {
                shift = new Apps.LshpShift(data, schedule.Book);
                published = data;
            }
            return shift;
        }

        internal ClinicalRuntime(Interface.MenuHost menus, string root, HospitalPopulation hospital, Action<string> log)
        {
            this.root = root;
            this.hospital = hospital;
            this.log = log;
            syringeSupply = new SyringeSupply(log);
            this.menus = menus;
            patientMenu = menus.Register("Lumen Sante", "Care");
            examMenu = menus.Register("Lumen Sante", "Exams", "Available exams.");
            dispensaryMenu = menus.Register("Lumen Sante", "Supply room", "Ward supplies.");
            collectSampleItem = new NativeItem("Collect blood sample", "Pick up a syringe in the supply room.");
            collectSampleItem.Enabled = false;
            menus.Icons.Apply(collectSampleItem, "healing", Interface.MenuTone.Positive);
            collectSampleItem.Activated += (sender,args) => bloodMenuItemActivated=true;
            examMenu.Add(collectSampleItem);
            pickupSyringeItem = new NativeItem("Pick up syringe", "Take a syringe for blood collection.");
            menus.Icons.Apply(pickupSyringeItem, "add", Interface.MenuTone.Positive);
            pickupSyringeItem.Activated += (sender,args) => pickupSyringeActivated=true;
            dispensaryMenu.Add(pickupSyringeItem);
            menus.Icons.Apply(patientMenu.AddSubMenu(examMenu), "work");
            referItem = new NativeItem("Refer");
            menus.Icons.Apply(referItem, "directions_walk", Interface.MenuTone.Positive);
            referItem.Activated += (sender,args) => referActivated=true;
            patientMenu.Add(referItem);
            log("Clinical loaded MVID=" + typeof(ClinicalRuntime).Module.ModuleVersionId +
                $" syringeDispenser=({DispensaryPosition.X:F3},{DispensaryPosition.Y:F3},{DispensaryPosition.Z:F3},{DispensaryHeading:F2})");
        }

        void CloseMenus()
        {
            patientMenu.Visible = examMenu.Visible = dispensaryMenu.Visible = false;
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
                    Notification.PostTicker("Syringe dropped. Pick up another in the supply room.",false,false);
            }
            catch (Exception error)
            {
                log("Syringe drop " + error);
                Notification.PostTicker("Could not drop the syringe.",false,false);
            }
        }

        internal void CancelDraw()
        {
            CloseMenus();
            var active = draw;
            var exam = imaging;
            imaging = null;
            draw = null;
            try
            {
                try { Computer?.Close(); }
                finally { exam?.Dispose(); active?.Dispose(); }
            }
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

            published = null;
            shift = null;
        }

        internal void Sync(DutySchedule schedule, Func<string,int,string,bool> pay)
        {
            if (ledger == null || ledger.Data.Owner != schedule.Owner)
                ledger = new ClinicalLedger(root,schedule.Owner);
            var summary = ledger.Sync(schedule.Book,pay);

            schedule.Rank = ledger.Data.Rank;
            if (summary == null) return;
            CancelDraw();
            interactingVisit = null;

            log("Clinical " + ledger.Data.LastShift + " " + summary);
            Notification.PostTicker(summary,false,false);
        }

        void Save(ClinicalCareer c,string action)
        {
            ledger.Save(c);
            log($"Clinical {c.Shift}/{c.Sequence} {action} {c.Patient ?? c.ResultPatient} {c.Points} pts");
        }

        internal void Update(Ped ped, DateTime now, bool phoneOpen)
        {
            if(phoneOpen && imaging?.Escorting != true)
            {
                CancelDraw();
                return;
            }
            if(imaging!=null)
            {
                UpdateImaging(ped,now,phoneOpen);
                return;
            }
            if(Computer.Open)
            {
                if(Computer.Tick(ped)==DesktopAction.Exit) Computer.Close();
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
            collectSampleItem.Description = !bloodAvailable ? "Blood collection unavailable for this visit." : syringeSupply.HasSyringe
                ? "Start collecting a sample."
                : "Pick up a syringe in the supply room.";
            pickupSyringeItem.Enabled = !syringeSupply.HasSyringe && syringeSupply.ModelAvailable && syringeSupply.ModelLoaded;
            pickupSyringeItem.Description = syringeSupply.HasSyringe
                ? "You already have a syringe."
                : !syringeSupply.ModelAvailable ? "Syringe unavailable in this installation."
                : syringeSupply.ModelLoaded ? "Equip the syringe."
                : "Loading syringe...";
            bool collectSample = bloodMenuItemActivated;
            bool refer = referActivated;
            referActivated=false;
            bool pickupSyringe = pickupSyringeActivated;
            bloodMenuItemActivated=false;
            pickupSyringeActivated=false;
            var c = ledger.Data;

            var tasks=c.Board();
            int index=Array.FindIndex(tasks,t=>t.Kind=="collect" && t.CaseId==null && t.Done<t.Total);
            if (draw != null)
            {
                try
                {
                    if (inside && ped.IsOnFoot &&
                        hospital.BloodPatient(interactingVisit,out var scene)?.Handle == draw.Patient.Handle &&
                        draw.Update(ped,hospital.FullName(interactingVisit)))
                    {
                        if (!draw.Complete) return;
                        var next = c.Copy();
                        if (next.RecordBlood(interactingVisit,draw.Place,now.Ticks,index>=0 ? tasks[index].Id : null))
                        {
                            ledger.Save(next);
                            syringeSupply.Consume();
                            hospital.CompletePatientAction(interactingVisit,"Sangue");
                            Notification.PostTicker("Blood sample collected from "+hospital.FullName(interactingVisit)+".",false,false);
                            log($"Blood complete {draw.Place} visit={interactingVisit} credited={index>=0}");
                        }
                    }
                }
                catch (Exception error)
                {
                    log("Blood draw " + error);
                    Notification.PostTicker("Collection interrupted for "+hospital.FullName(interactingVisit)+".",false,false);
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
                        Notification.PostTicker("Syringe equipped.",false,false);
                    else if(result==SyringePickupResult.AlreadyOwned)
                        Notification.PostTicker("You already have a syringe.",false,false);
                    else if(result==SyringePickupResult.Loading)
                        Notification.PostTicker("Syringe still loading. Try again.",false,false);
                    else Notification.PostTicker("Syringe unavailable.",false,false);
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
                if(MenuVisible) CloseMenus();
                GTA.UI.Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ Supply room");
                if(Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context))
                    menus.Open(dispensaryMenu);
                return;
            }
            if(inside && ped.IsOnFoot && !MenuVisible && Computer.Offer(ped,hospital.NearbySeat(pos))) return;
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
                    try
                    {
                        imaging=new ImagingSession(hospital,visit,log,Computer);
                        Notification.PostTicker(hospital.FullName(visit)+" is following you.",false,false);
                    }
                    catch(Exception error)
                    {
                        hospital.ReleasePatient();
                        log("Imaging referral "+error);
                        Notification.PostTicker("Could not refer "+hospital.FullName(visit)+".",false,false);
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
                if(MenuVisible)
                {
                    if(visit!=examMenuVisit) CloseMenus();
                    else return;
                }
                GTA.UI.Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ "+hospital.FullName(visit));
                if(Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context))
                {
                    string name=hospital.FullName(visit);
                    patientMenu.Name=examMenu.Name=name;
                    referItem.Title="Refer "+name;
                    referItem.Description=name+" will follow you.";
                    examMenuVisit=visit;
                    examMenuPlace=place;
                    menus.Open(patientMenu);
                }
                return;
            }
            CloseMenus();
            hospital.ReleasePatient();
            if(c.Shift==null) return;

            if(c.NextPenalty==0)
            {
                c=c.Copy();
                if(c.Assigned==0) c.Assigned=now.Ticks;
                c.MarkProgress(now.Ticks);
                Save(c,"active tasks");
            }
            else if(c.Points>0 && now.Ticks>=c.NextPenalty)
            {
                c=c.Copy();
                if(c.Decay(now.Ticks)) Save(c,"score");
            }
        }

        void UpdateImaging(Ped ped,DateTime now,bool phoneOpen)
        {
            try
            {
                var current=ledger.Data;
                if(imaging.Update(ped,current,phoneOpen))
                {
                    if(!imaging.Complete) return;
                    var next=current.Copy();
                    var kind=imaging.Kind;
                    int index=Array.FindIndex(current.Board(),task=>task.Kind==kind);
                    if(index<0 || !next.RecordImaging(kind,imaging.Visit,now.Ticks))
                        throw new InvalidOperationException("Invalid imaging visit or order");
                    ledger.Save(next);
                    imaging.ResumeEscort();
                    log($"Imaging saved {kind} visit={imaging.Visit} points={next.Points-current.Points}");
                    Notification.PostTicker(Apps.LshpShift.TaskName(next.Tasks[index])+" completed for "+hospital.FullName(imaging.Visit)+".",false,false);
                    return;
                }
            }
            catch(Exception error)
            {
                log("Imaging session "+error);
                Notification.PostTicker("Scan interrupted for "+hospital.FullName(imaging.Visit)+".",false,false);
            }
            CancelDraw();
        }

        void StartBlood(Ped ped,string visit,string place)
        {
            CloseMenus();
            if(!syringeSupply.HasSyringe)
            {
                Notification.PostTicker("Pick up a syringe before collecting blood.",false,false);
                return;
            }
            interactingVisit=visit;
            var patient=hospital.BloodPatient(visit,out var scene);
            draw=BloodDraw.Start(ped,patient,scene,place,log,hospital);
            if(draw==null)
            {
                CancelDraw();
                Notification.PostTicker("Move closer to "+hospital.FullName(visit)+"'s arm.",false,false);
            }
            else syringeSupply.BeginUse();
        }
    }
}
