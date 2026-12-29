using System;
using GTA;
using GTA.Native;
using GTA.UI;
using LemonUI.Menus;
using System.Linq;
using LumenSante.Apps;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal sealed class ClinicalRuntime
    {
        readonly string root;
        readonly HospitalPopulation hospital;
        readonly PhoneNotificationService phone;
        readonly HealthSettings health;
        int retryNotice;
        readonly Action<string> log;
        ClinicalLedger ledger;
        DutySchedule dutySchedule;
        private ClinicalCareer published;
        private Apps.LshpShift shift;

        BloodDraw draw;
        ImagingSession imaging;
        string interactingVisit;
        readonly SyringeSupply syringeSupply;

        internal AstraOsRuntime Computer;
        readonly Interface.MenuHost menus;
        bool MenuVisible => chairMenu.Visible || patientMenu.Visible || interviewMenu.Visible || examMenu.Visible || dispensaryMenu.Visible;
        readonly NativeMenu chairMenu;
        readonly NativeItem interactItem;
        bool computerActivated, interactActivated;
        readonly NativeMenu patientMenu, examMenu, dispensaryMenu;
        readonly NativeItem collectSampleItem, pickupSyringeItem, referItem, temperatureItem;
        bool referActivated;
        bool bloodMenuItemActivated, temperatureActivated, pickupSyringeActivated, dropKeyDown;
        bool dischargeActivated;
        int pendingQuestion=-1;
        readonly NativeMenu interviewMenu;
        readonly NativeItem[] questions=new NativeItem[PatientInterview.Questions.Length];
        string examMenuVisit, examMenuPlace;
        DischargeNotice[] reportHistory;
        string reportVisits;
        LabReport[] reports;
        readonly NativeItem interviewItem, dischargeItem;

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

        internal ClinicView BuildClinicView()
        {
            var data=ledger?.Data;
            var owner=data?.Owner;
            if(owner==null) return new ClinicView(false,false,null,null);
            var now=UniversityRuntime.Now();
            var monday=now.Date.AddDays(-(((int)now.DayOfWeek+6)%7));
            var queue=QueueForCareer(data,now);
            var visits=queue==null ? Array.Empty<Visit>() : hospital.ClinicQueueVisits(queue.Id);
            var waiting=visits.Where(visit=>visit.PlayerClinicalCase?.Status==PlayerClinicalStatus.Queued)
                .OrderByDescending(v=>VisitBook.CanRecall(v) && !hospital.NurseBusyWith(v.Id))
                .ThenByDescending(visit=>visit.PlayerClinicalCase.AwaitingReview).ToArray();
            var active=queue?.ActiveVisitId==null ? null : hospital.ActiveClinicVisit(queue.Id);

            var today=now.Date.Ticks;
            var scheduled=waiting.Select(visit=>new DateTime(queue.DayTicks).ToString("ddd dd MMM",
                    System.Globalization.CultureInfo.InvariantCulture)+"  ·  "+visit.Name)
                .Concat(hospital.ClinicWeekAppointments(owner,monday.Ticks)
                    .Where(item=>item.DayTicks>today || item.DayTicks==today && (queue==null || !queue.Prepared))
                    .Where(item=>!item.Materialized)
                    .Select(item=>new DateTime(item.DayTicks).ToString("ddd dd MMM",
                        System.Globalization.CultureInfo.InvariantCulture)+"  ·  "+item.Name))
                .ToArray();
            string office=VisitBook.OfficeForDoctor(Computer?.StationId);
            string callMessage=data?.Shift==null ? "Start your shift to call." :
                queue==null ? hospital.ClinicStorageBlocked ? "Clinic queue data could not load." :
                    data.Extra ? "No waiting list from a previous shift." : "Shift queue unavailable." :
                active!=null ? hospital.ClinicCallBlockReason(queue.Id,office) :
                waiting.Length==0 ? "No patients are waiting today." :
                !waiting.Any(v=>VisitBook.CanRecall(v) && !hospital.NurseBusyWith(v.Id)) ?
                    "Patients are awaiting exams or returning." :
                hospital.ClinicCallBlockReason(queue.Id,office);
            bool canCall=callMessage==null;
            // Results are append-only. Avoid rebuilding the entire archive on each rendered frame.
            var history=health.Owner==owner ? health.Notices : Array.Empty<DischargeNotice>();
            var records=hospital.PlayerVisits(owner);
            string visitKey=string.Join("|",records.Select(v=>v.Id+"/"+v.PlayerClinicalCase.Exams.Count));
            if(history!=reportHistory || reportVisits!=visitKey)
            {
                reports=LabReport.Index(records,history);
                reportHistory=history;
                reportVisits=visitKey;
            }
            return new ClinicView(data.Shift!=null,canCall,waiting,active,active,scheduled,callMessage,
                hospital.NursingExamFor,active==null ? 0 : hospital.PatientHandle(active.Id),
                reports,hospital.PresentForOrders(active,office) ? active.Id : null);
        }

        ClinicQueueRecord QueueForCareer(ClinicalCareer data,DateTime now)
        {
            if(data==null || data.Owner==null) return null;
            if(data.Shift==null) return hospital.ActiveClinicQueue(data.Owner,now.Ticks);
            if(dutySchedule?.Owner!=data.Owner) return null;
            var day=data.Extra ? dutySchedule.LastRegularStart(data.Started) :
                dutySchedule.Book.Days.FirstOrDefault(item=>item.In==data.Started);
            if(day==null) return null;
            var queue=hospital.QueueForShift(data.Owner,day.Day,now.Ticks);
            if(queue==null && day.Overtime && data.ClinicQueueId!=null)
            {
                var bound=hospital.ClinicQueue(data.ClinicQueueId);
                if(bound!=null && !bound.Closed && bound.OwnerId==data.Owner && bound.DayTicks==day.Day) queue=bound;
            }
            if(queue!=null && data.ClinicQueueId!=queue.Id)
            {
                var next=data.Copy();
                if(next.BindClinicQueue(queue.Id))
                {
                    ledger.Save(next);
                    published=null;
                }
            }
            return queue;
        }

        internal DesktopAction ClinicAction(string action)
        {
            var career=ledger?.Data;
            if(career?.Shift==null) return DesktopAction.None;
            var queue=QueueForCareer(career,UniversityRuntime.Now());
            if(queue==null) return DesktopAction.None;
            if(action.StartsWith("clinic/call/",StringComparison.Ordinal))
            {
                string office=VisitBook.OfficeForDoctor(Computer?.StationId);
                if(!hospital.CallClinicPatient(queue.Id,office,action.Substring("clinic/call/".Length)))
                    Notification.PostTicker("This patient is no longer available to call.",false,false);
                return DesktopAction.None;
            }
            var parts=action.Split(new[]{'/'},4);
            if(parts.Length!=4 || parts[0]!="clinic" || parts[1]!="visit") return DesktopAction.None;
            var visit=hospital.FindVisit(parts[2]);
            if(visit?.PlayerClinicalCase?.QueueId!=queue.Id) return DesktopAction.None;
            action="clinic/"+parts[3];

            if(action.StartsWith("clinic/request/") || action.StartsWith("clinic/cancel/"))
            {
                var exams=action.Substring(action.LastIndexOf('/')+1).Split(',');
                bool request=action.StartsWith("clinic/request/");
                if(!hospital.ChangeOrders(visit.Id,exams,request,VisitBook.OfficeForDoctor(Computer?.StationId)))
                    Notification.PostTicker("Could not update the order. Check reception space and exam status.",false,false);
                else if(request)
                {
                    Notification.PostTicker("Nursing orders saved for "+visit.Name+".",false,false);
                }
                return DesktopAction.None;
            }
            if(hospital.ActiveClinicVisit(queue.Id)?.Id!=visit.Id || hospital.NurseBusyWith(visit.Id)) return DesktopAction.None;
            if(action.StartsWith("clinic/plan/",StringComparison.Ordinal))
            {
                bool saved=hospital.SaveCarePlan(visit.Id,action.Substring("clinic/plan/".Length));
                Notification.PostTicker(saved ? "Care plan saved." : "The care plan could not be saved.",false,false);
                return DesktopAction.None;
            }
            if(action=="clinic/blood")
            {
                if(hospital.BeginPlayerExam(visit.Id,PlayerDiagnosticCatalog.Blood))
                {
                    Notification.PostTicker("Approach the patient and collect the blood sample.",false,false);
                    return DesktopAction.Exit;
                }
                Notification.PostTicker("Blood collection is unavailable for this patient.",false,false);
                return DesktopAction.None;
            }
            if(action=="clinic/xray") return StartPlayerImaging(visit.Id,PlayerDiagnosticCatalog.Xray);
            if(action=="clinic/mri") return StartPlayerImaging(visit.Id,PlayerDiagnosticCatalog.Mri);
            if(action=="clinic/escort") return StartPlayerEscort(visit.Id);
            return DesktopAction.None;
        }

        void AskPlayer(Visit visit,int question)
        {
            if(question<0 || question>=questions.Length) return;
            var record=visit.PlayerClinicalCase;
            if((record.InterviewAnswers & (1<<question))==0 && !hospital.AskPlayerPatient(visit.Id,question))
            {
                Notification.PostTicker("Could not save the interview.",false,false);
                return;
            }
            string answer=PatientInterview.Answer(visit,question);
            questions[question].Description=PatientInterview.Questions[question]+"~n~"+answer;
            GTA.UI.Screen.ShowSubtitle("~b~Doctor~s~  "+PatientInterview.Questions[question]+
                "~n~~g~"+visit.Name+"~s~  "+answer,6500);
            if(record.SymptomsAsked && record.BackgroundAsked &&
                hospital.CanPlayerExam(visit.Id,PlayerDiagnosticCatalog.Assessment))
                CompleteImmediateExam(visit.Id,PlayerDiagnosticCatalog.Assessment);
        }

        bool CompleteImmediateExam(string visit,string exam)
        {
            if(!hospital.CanPlayerExam(visit,exam) || !hospital.BeginPlayerExam(visit,exam))
            {
                Notification.PostTicker("This exam is unavailable or already recorded.",false,false);
                return false;
            }
            if(!hospital.RecordPlayerExam(visit,exam))
            {
                hospital.CancelPlayerExam(visit);
                Notification.PostTicker("Exam result could not be saved.",false,false);
                return false;
            }
            var record=hospital.PlayerVisit(visit);
            var result=record.PlayerClinicalCase.Exams.Last(item=>item.ExamId==exam);
            Notification.PostTicker(PlayerDiagnosticCatalog.ExamName(exam)+": "+
                PlayerDiagnosticCatalog.ResultName(exam,result.ResultId,visit),false,false);
            return true;
        }

        DesktopAction StartPlayerImaging(string visit,string exam)
        {
            bool began=hospital.BeginPlayerExam(visit,exam);
            if(!began || !hospital.ReservePlayerPatient(visit))
            {
                if(began) hospital.CancelPlayerExam(visit);
                Notification.PostTicker("Patient is not ready for this exam.",false,false);
                return DesktopAction.None;
            }
            try
            {
                imaging=new ImagingSession(hospital,visit,log,Computer,exam,true);
                return DesktopAction.Exit;
            }
            catch(Exception error)
            {
                hospital.CancelPlayerExam(visit);
                hospital.ReleasePatient();
                log("Clinic imaging referral "+error);
                Notification.PostTicker("Could not start the exam.",false,false);
                return DesktopAction.None;
            }
        }

        DesktopAction StartPlayerEscort(string visit)
        {
            if(!hospital.SetPlayerFollowing(visit,true) || !hospital.ReservePlayerPatient(visit))
            {
                hospital.SetPlayerFollowing(visit,false);
                Notification.PostTicker("Patient is not available to escort.",false,false);
                return DesktopAction.None;
            }
            try
            {
                imaging=new ImagingSession(hospital,visit,log,Computer,null,false);
                Notification.PostTicker(hospital.FullName(visit)+" is following you.",false,false);
                return DesktopAction.Exit;
            }
            catch(Exception error)
            {
                hospital.SetPlayerFollowing(visit,false);
                hospital.ReleasePatient();
                log("Clinic escort "+error);
                Notification.PostTicker("Could not escort the patient.",false,false);
                return DesktopAction.None;
            }
        }

        internal void UpdateNursing(bool working)
        {
            var data=ledger?.Data;
            hospital.SetNursingShift(working && data?.Shift!=null ? data.ClinicQueueId : null,imaging?.OccupiedRoom);
        }

        internal void OnShiftEnding(bool finalWindow)
        {
            try
            {
                hospital.SetNursingShift(null,null);
                CancelDraw();
                ReconcilePlayerOutcomes(UniversityRuntime.Now());
                var owner=ledger?.Data.Owner;
                var queue=owner==null ? null : QueueForCareer(ledger.Data,UniversityRuntime.Now());
                if(queue!=null)
                {
                    foreach(var visit in hospital.ClinicQueueVisits(queue.Id))
                    {
                        var status=visit.PlayerClinicalCase?.Status;
                        if(status==PlayerClinicalStatus.Queued && visit.PlayerClinicalCase.AwaitingReview ||
                            status==PlayerClinicalStatus.Called || status==PlayerClinicalStatus.Exam ||
                            status==PlayerClinicalStatus.Following || status==PlayerClinicalStatus.Ward)
                            hospital.BeginPlayerReturn(visit.Id);
                    }
                    if(finalWindow) hospital.CloseClinicQueue(queue.Id);
                }
                log("Clinic shift handoff owner="+owner+" final="+finalWindow);
            }
            catch(Exception error)
            {
                log("Clinic shift handoff "+error);
                Notification.PostTicker("Patient handoff is pending. Check the clinic after reload.",false,false);
            }
        }

        void ReconcilePlayerWork(DateTime now)
        {
            var current=ledger?.Data;
            if(current?.Shift==null || current.Owner==null) return;
            var queue=QueueForCareer(current,now);
            if(queue==null) return;
            var next=current.Copy();
            bool changed=false;
            foreach(var visit in hospital.ClinicQueueVisits(queue.Id))
            {
                var playerCase=visit.PlayerClinicalCase;
                if(playerCase==null) continue;
                foreach(var exam in playerCase.Exams.Where(item=>!item.ByNurse))
                {
                    if(exam.ExamId==PlayerDiagnosticCatalog.Xray || exam.ExamId==PlayerDiagnosticCatalog.Mri)
                    {
                        string kind=exam.ExamId;
                        if(!next.ImagingVisits.Contains(kind+"/"+visit.Id))
                            changed|=next.RecordImaging(kind,visit.Id,now.Ticks);
                    }
                    else if(exam.ExamId==PlayerDiagnosticCatalog.Blood && !next.HasBloodSample(visit.Id))
                    {
                        var task=next.Board().FirstOrDefault(item=>item.Kind=="collect" && item.CaseId==null && item.Done<item.Total);
                        changed|=next.RecordBlood(visit.Id,"Clinic patient",now.Ticks,task?.Id);
                    }
                }
            }
            if(changed)
            {
                ledger.Save(next);
                published=null;
                log("Clinic exam rewards reconciled owner="+current.Owner);
            }
        }

        void ReconcilePlayerOutcomes(DateTime now)
        {
            var current=ledger?.Data;
            if(current?.Owner==null) return;
            foreach(var visit in hospital.PlayerVisits(current.Owner))
            {
                var playerCase=visit.PlayerClinicalCase;
                if(playerCase?.Status!=PlayerClinicalStatus.Discharged) continue;
                if(playerCase.Outcome=="correct")
                {
                    if(!playerCase.RewardSettled)
                    {
                        try
                        {
                            var latest=ledger.Data.Copy();
                            bool alreadySettled=latest.HasTreatmentVisit(visit.Id);
                            if(alreadySettled || latest.Shift!=null && latest.SettleTreatmentVisit(visit.Id,now.Ticks))
                            {
                                if(!alreadySettled)
                                {
                                    ledger.Save(latest);
                                    published=null;
                                    log("Clinic treatment reward settled visit="+visit.Id);
                                }
                                hospital.MarkPlayerRewardSettled(visit.Id);
                            }
                        }
                        catch(Exception error) { log("Clinic reward settlement "+error); }
                    }
                }
                if(!playerCase.NotificationPending || Game.GameTime<retryNotice) continue;
                bool success=playerCase.Outcome=="correct";
                try
                {
                    if(!health.RecordDischarge(current.Owner,visit.Id,visit.Name,success,now,playerCase.Exams))
                    {
                        retryNotice=Game.GameTime+5000;
                        log("LSHP discharge history save pending "+visit.Id);
                        continue;
                    }
                    string id="clinic/"+visit.Id+(success ? "/success" : "/error");
                    // The durable LSHP entry remains accessible even if the phone inbox is full.
                    if(phone?.DoctorId==current.Owner && !phone.TryGet(id,out _))
                        phone.Publish(new PhoneNotification(id,"clinic","Clinic",
                            success ? "Treatment successful" : "Treatment failed",
                            visit.Name+(success ? " was discharged with the correct treatment." :
                                " was discharged with an incorrect or incomplete care plan."),
                            now,PhoneNotificationCategory.Hospital,PhoneNotificationPriority.Normal,"clinic/"+visit.Id));
                    if(!hospital.MarkPlayerNotificationDelivered(visit.Id)) retryNotice=Game.GameTime+5000;
                }
                catch(Exception error)
                {
                    retryNotice=Game.GameTime+5000;
                    log("Clinic notification "+error);
                }
            }
        }

        void DischargePlayer(string visit)
        {
            if(!hospital.DischargePlayerPatient(visit))
            {
                Notification.PostTicker("Patient cannot be discharged yet.",false,false);
                return;
            }
            var record=hospital.PlayerVisit(visit);
            ReconcilePlayerOutcomes(UniversityRuntime.Now());
            string message=record.PlayerClinicalCase.NotificationPending ? "Patient discharged. LSHP review pending." :
                record.PlayerClinicalCase.Outcome=="correct" ? "Patient discharged. Treatment successful." :
                "Patient discharged. Treatment failed.";
            Notification.PostTicker(message,false,false);
        }

        internal ClinicalRuntime(Interface.MenuHost menus, string root, HospitalPopulation hospital,
            PhoneNotificationService phone,HealthSettings health,Action<string> log)
        {
            this.root = root;
            this.hospital = hospital;
            this.phone=phone;
            this.health=health;
            this.log = log;
            syringeSupply = new SyringeSupply(log);
            this.menus = menus;
            patientMenu = menus.Register("Lumen Sante", "Care");
            chairMenu = menus.Register("Lumen Sante", "Consultation");
            var computerItem = new NativeItem("Open computer");
            computerItem.Activated += (sender,args) => computerActivated=true;
            chairMenu.Add(computerItem);
            interactItem=new NativeItem("Interact with patient");
            interactItem.Activated += (sender,args) => interactActivated=true;
            chairMenu.Add(interactItem);
            examMenu = menus.Register("Lumen Sante", "Exams", "Available exams.");
            dispensaryMenu = menus.Register("Lumen Sante", "Supply room", "Ward supplies.");
            temperatureItem=new NativeItem("Measure temperature", "Available beside a patient lying in a bed.");
            temperatureItem.Enabled=false;
            menus.Icons.Apply(temperatureItem,"healing",Interface.MenuTone.Positive);
            temperatureItem.Activated+=(sender,args)=>temperatureActivated=true;
            examMenu.Add(temperatureItem);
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
            interviewMenu=menus.Register("Lumen Sante","Patient interview");
            interviewItem=patientMenu.AddSubMenu(interviewMenu);
            menus.Icons.Apply(interviewItem,"work",Interface.MenuTone.Normal);
            string[] topics={"Fever","Muscle aches","Urine and bowel movements","Nose and throat",
                "Head and facial pain","Eye symptoms","Meals and digestion","Skin changes","Work and recent history"};
            for(int i=0;i<questions.Length;i++)
            {
                int index=i;
                var item=new NativeItem(topics[i],PatientInterview.Questions[i]);
                item.Activated+=(sender,args)=>pendingQuestion=index;
                interviewMenu.Add(item);
                questions[i]=item;
            }
            referItem = new NativeItem("Refer");
            menus.Icons.Apply(referItem, "directions_walk", Interface.MenuTone.Positive);
            referItem.Activated += (sender,args) => referActivated=true;
            patientMenu.Add(referItem);
            dischargeItem=new NativeItem("Discharge patient");
            menus.Icons.Apply(dischargeItem,"check",Interface.MenuTone.Positive);
            dischargeItem.Activated+=(sender,args)=>dischargeActivated=true;
            patientMenu.Add(dischargeItem);
            log("Clinical loaded MVID=" + typeof(ClinicalRuntime).Module.ModuleVersionId +
                $" syringeDispenser=({DispensaryPosition.X:F3},{DispensaryPosition.Y:F3},{DispensaryPosition.Z:F3},{DispensaryHeading:F2})");
        }

        void CloseMenus()
        {
            chairMenu.Visible = patientMenu.Visible = interviewMenu.Visible = examMenu.Visible = dispensaryMenu.Visible = false;
            computerActivated=interactActivated=false;
            referActivated=false;
            pendingQuestion=-1;
            dischargeActivated=false;
            temperatureActivated=false;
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
            string visit=exam?.Visit ?? (active==null ? null : interactingVisit);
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
                if(visit!=null && !hospital.CancelPlayerExam(visit)) hospital.SetPlayerFollowing(visit,false);
                interactingVisit=null;
            }
        }

        internal void Clear(bool unloading=false)
        {
            // Unloading the script does not clock the doctor out.
            hospital.SetNursingShift(null,null);
            if(unloading) CancelDraw();
            else OnShiftEnding(false);
            syringeSupply.Clear();
            interactingVisit = null;
            ledger = null;

            published = null;
            shift = null;
        }

        internal void Sync(DutySchedule schedule, Func<string,int,string,bool> pay)
        {
            dutySchedule=schedule;
            if (ledger == null || ledger.Data.Owner != schedule.Owner)
            {
                ledger = new ClinicalLedger(root,schedule.Owner);
                if(!hospital.RecoverPlayerSessions(schedule.Owner))
                    log("Clinic transient recovery could not be saved owner="+schedule.Owner);
            }
            var summary = ledger.Sync(schedule.Book,pay);
            if(ledger.Data.Shift!=null) QueueForCareer(ledger.Data,UniversityRuntime.Now());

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
            try
            {
                ReconcilePlayerWork(now);
                ReconcilePlayerOutcomes(now);
            }
            catch(Exception error) { log("Clinic reconciliation "+error); }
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
            bool seated=Computer.Open;
            Visit officePatient=null;
            if(seated)
            {
                bool open=computerActivated;
                if(open) CloseMenus();
                var action=Computer.Tick(ped,menuVisible:MenuVisible,openComputer:open);
                if(action==DesktopAction.Exit)
                {
                    CloseMenus();
                    Computer.Close();
                    return;
                }
                if(action!=DesktopAction.ChairMenu && !MenuVisible) return;
                var office=VisitBook.OfficeForDoctor(Computer.StationId);
                if(ledger.Data.Shift!=null && office!=null)
                    officePatient=hospital.SeatedPatient(office,ledger.Data.Owner);
                if(action==DesktopAction.ChairMenu || chairMenu.Visible)
                {
                    interactItem.Enabled=officePatient!=null;
                    interactItem.Description=officePatient?.Name ?? "Wait for a patient to sit in this office.";
                    if(interactActivated && officePatient!=null)
                    {
                        PreparePatientMenu(officePatient.Id,office);
                        menus.Open(patientMenu);
                    }
                    interactActivated=false;
                    if(action==DesktopAction.ChairMenu) menus.Open(chairMenu);
                    if(!patientMenu.Visible) return;
                }
                if(officePatient==null || officePatient.Id!=examMenuVisit)
                {
                    CloseMenus();
                    return;
                }
            }
            bool inside = hospital.Inside(ped);
            var pos = ped.Position;
            float dispenserDistance = pos.DistanceTo(DispensaryPosition);
            bool nearDispensary = inside && ped.IsOnFoot && dispenserDistance <= DispensaryUseRadius;
            if (inside && ped.IsOnFoot && dispenserDistance <= 10f) syringeSupply.RequestModel();
            syringeSupply.UpdateHeld(ped);
            var bloodCase=examMenuVisit==null ? null : hospital.PlayerVisit(examMenuVisit)?.PlayerClinicalCase;
            bool bloodOrderReady=bloodCase==null || bloodCase.PendingExamId==null ||
                bloodCase.PendingExamId==PlayerDiagnosticCatalog.Blood;
            bool bloodAvailable=examMenuVisit!=null && bloodOrderReady &&
                hospital.BloodPatient(examMenuVisit,out _)!=null;
            bool temperatureAvailable=examMenuVisit!=null && hospital.CanMeasureTemperature(examMenuVisit,pos);
            temperatureItem.Enabled=temperatureAvailable;
            temperatureItem.Description=temperatureAvailable ? "Measure the patient’s temperature." :
                "The patient must be lying in a nearby bed.";
            collectSampleItem.Enabled = syringeSupply.HasSyringe && bloodAvailable;
            collectSampleItem.Description = examMenuPlace?.StartsWith("Couch-",StringComparison.Ordinal)==true ?
                "Refer the patient to a ward bed for blood collection." :
                !bloodAvailable ? "Blood collection unavailable for this visit." : syringeSupply.HasSyringe
                ? "Start collecting a sample."
                : "Pick up a syringe in the supply room.";
            pickupSyringeItem.Enabled = !syringeSupply.HasSyringe && syringeSupply.ModelAvailable && syringeSupply.ModelLoaded;
            pickupSyringeItem.Description = syringeSupply.HasSyringe
                ? "You already have a syringe."
                : !syringeSupply.ModelAvailable ? "Syringe unavailable in this installation."
                : syringeSupply.ModelLoaded ? "Equip the syringe."
                : "Loading syringe...";
            bool collectSample = bloodMenuItemActivated;
            bool measureTemperature=temperatureActivated;
            temperatureActivated=false;
            bool refer = referActivated;
            referActivated=false;
            int question=pendingQuestion;
            pendingQuestion=-1;
            bool discharge=dischargeActivated;
            dischargeActivated=false;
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
                        var patient=hospital.PlayerVisit(interactingVisit);
                        if(patient?.PlayerClinicalCase!=null &&
                            !hospital.RecordPlayerExam(interactingVisit,PlayerDiagnosticCatalog.Blood))
                            throw new InvalidOperationException("Blood result could not be saved");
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
            if(!seated && inside && ped.IsOnFoot && !MenuVisible && Computer.Offer(ped,hospital.NearbySeat(pos))) return;
            string visit=officePatient?.Id, place=officePatient?.Anchor;
            if(!seated && inside && ped.IsOnFoot)
                visit=hospital.NearbyPatient(pos,c.Shift==null ? "Sangue" : "Imaging",null,
                    out _,out place,out _,out _,bedOnly:c.Shift==null);
            var nearbyVisit=visit==null ? null : hospital.PlayerVisit(visit);
            referItem.Enabled=c.CanRefer(visit) &&
                (nearbyVisit?.PlayerClinicalCase==null || nearbyVisit.PlayerClinicalCase.PendingExamId==null);
            if(refer)
            {
                bool eligible=visit!=null && visit==examMenuVisit && referItem.Enabled;
                CloseMenus();
                if(eligible)
                {
                    try
                    {
                        var record=hospital.PlayerVisit(visit);
                        if(record?.PlayerClinicalCase!=null)
                        {
                            if(!hospital.SetPlayerFollowing(visit,true) || !hospital.ReservePlayerPatient(visit))
                                throw new InvalidOperationException("Patient unavailable for referral.");
                        }
                        imaging=new ImagingSession(hospital,visit,log,Computer);
                        if(seated) Computer.Close();
                        Notification.PostTicker(hospital.FullName(visit)+" is following you.",false,false);
                    }
                    catch(Exception error)
                    {
                        hospital.SetPlayerFollowing(visit,false);
                        hospital.ReleasePatient();
                        log("Imaging referral "+error);
                        Notification.PostTicker("Could not refer "+hospital.FullName(visit)+".",false,false);
                    }
                }
                return;
            }
            if(visit!=null)
            {
                var playerVisit=hospital.PlayerVisit(visit);
                bool playerCase=playerVisit?.PlayerClinicalCase!=null;
                interviewItem.Enabled=playerCase && playerVisit.PlayerClinicalCase.PendingExamId==null &&
                    (playerVisit.PlayerClinicalCase.Status==PlayerClinicalStatus.Called ||
                     playerVisit.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward);
                dischargeItem.Enabled=interviewItem.Enabled;
                if(question>=0 && visit==examMenuVisit && interviewItem.Enabled) AskPlayer(playerVisit,question);
                if(measureTemperature && visit==examMenuVisit && temperatureAvailable)
                {
                    if(CompleteImmediateExam(visit,PlayerDiagnosticCatalog.Temperature))
                        hospital.CompletePatientAction(visit,"Temperature");
                    return;
                }
                if(discharge && visit==examMenuVisit)
                {
                    DischargePlayer(visit);
                    CloseMenus();
                    return;
                }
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
                    PreparePatientMenu(visit,place);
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

        void PreparePatientMenu(string visit,string place)
        {
            string name=hospital.FullName(visit);
            patientMenu.Name=examMenu.Name=interviewMenu.Name=name;
            var patient=hospital.PlayerVisit(visit);
            int answered=patient?.PlayerClinicalCase?.InterviewAnswers ?? 0;
            for(int i=0;i<questions.Length;i++)
                questions[i].Description=PatientInterview.Questions[i]+
                    ((answered & (1<<i))==0 ? "" : "~n~"+PatientInterview.Answer(patient,i));
            referItem.Title="Refer "+name;
            referItem.Description=name+" will follow you.";
            examMenuVisit=visit;
            examMenuPlace=place;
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
                    var visit=hospital.PlayerVisit(imaging.Visit);
                    if(visit?.PlayerClinicalCase!=null)
                    {
                        if(visit.PlayerClinicalCase.PendingExamId==null &&
                            !hospital.BeginPlayerExam(imaging.Visit,kind))
                            throw new InvalidOperationException("Diagnostic order could not be saved");
                        if(!hospital.RecordPlayerExam(imaging.Visit,kind))
                            throw new InvalidOperationException("Diagnostic result could not be saved");
                    }
                    if(!next.RecordImaging(kind,imaging.Visit,now.Ticks))
                        throw new InvalidOperationException("Invalid imaging visit or order");
                    ledger.Save(next);
                    imaging.ResumeEscort();
                    log($"Imaging saved {kind} visit={imaging.Visit} points={next.Points-current.Points}");
                    if(index>=0) Notification.PostTicker(Apps.LshpShift.TaskName(next.Tasks[index])+" completed for "+
                        hospital.FullName(imaging.Visit)+".",false,false);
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
            var record=hospital.PlayerVisit(visit);
            bool playerCase=record?.PlayerClinicalCase!=null;
            if(playerCase && record.PlayerClinicalCase.PendingExamId!=PlayerDiagnosticCatalog.Blood &&
                !hospital.BeginPlayerExam(visit,PlayerDiagnosticCatalog.Blood))
            {
                Notification.PostTicker("Blood collection is unavailable for this patient.",false,false);
                return;
            }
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
