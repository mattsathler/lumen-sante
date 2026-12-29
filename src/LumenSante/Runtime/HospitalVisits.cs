using System;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using LumenSante.Persistence;
using Stage = LumenSante.Persistence.VisitStage;

namespace LumenSante.Runtime
{
    internal sealed partial class HospitalPopulation
    {
        private readonly VisitBook visits;
        internal int ActiveVisits => visits.NpcVisitCount;
        internal bool ClinicStorageBlocked => visits.Blocked;
        private int nextAdmission, nextSweep, nextCheckpoint;

        private void ProtectSeats(int now)
        {
            if (now<nextSweep) return;
            nextSweep=now+2500;
            foreach (var ped in World.GetNearbyPeds(Center,65f))
            {
                if (!ped.Exists() || ped.IsDead || ped.IsPersistent || ped.Handle==Game.Player.Character.Handle ||
                    actors.Any(a=>a.Ped?.Handle==ped.Handle)) continue;
                var pos=ped.Position;
                var place=places.FirstOrDefault(p=>(p.IsBed || p.Role=="Doctor" || p.Zone=="Clinic" || p.Zone=="Office") &&
                    Near(pos,p.Pose,.5f));
                if (place==null || !Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO,ped.Handle)) continue;
                Function.Call(Hash.CLEAR_PED_TASKS,ped.Handle);
                Walk(ped,place.Start);
                log("Cleared ambient scenario at "+place.Id);
            }
        }

        private Place At(string id) => places.FirstOrDefault(p=>p.Id==id);

        private string AnchorKind(string id)
        {
            var p=At(id);
            return p==null ? null : VisitBook.AnchorKind(p.Role,p.Scene,p.Zone);
        }

        internal string FullName(string id) => visits.Active.FirstOrDefault(v=>v.Id==id)?.Name;

        private bool Free(Place p) => p.Id!=PlayerSeat && !NursingStation(p) &&
            !actors.Any(a=>a.Place==p) && !visits.Taken(p.Id) && !PlaceTaken(p) &&
            !Function.Call<bool>(Hash.IS_ANY_PED_NEAR_POINT,p.Gate.X,p.Gate.Y,p.Gate.Z+.9f,.38f);

        private Place OpenSeat(string zone, bool clinicQueue=false)
        {
            var available=places.Where(p=>p.Zone==zone && p.Role=="Patient" && p.Scene=="Seat" && Free(p)).ToArray();
            if(zone=="Reception" && !clinicQueue)
            {
                int reservedSeats=visits.ReservedClinicSeats(health.Owner,UniversityRuntime.Now().Ticks);
                return available.Skip(Math.Min(reservedSeats,available.Length)).FirstOrDefault();
            }
            return available.FirstOrDefault();
        }

        private Place OpenClinicWaitingPlace() => places.FirstOrDefault(p=>p.Zone=="Reception" && Free(p) &&
            (p.Role=="Patient" && (p.Scene=="Seat" || p.Scene=="Talk") ||
             p.Role=="Visitor" && p.Scene=="Seat"));

        internal ClinicWeeklySchedule EnsureClinicWeek(string owner,long weekTicks,long[] workDays,int size) =>
            visits.EnsureClinicWeek(owner,weekTicks,workDays,size);
        internal ClinicAppointment[] ClinicAppointments(string owner,long weekTicks,long dayTicks) =>
            visits.ClinicAppointments(owner,weekTicks,dayTicks);
        internal ClinicAppointment[] ClinicWeekAppointments(string owner,long weekTicks) =>
            visits.ClinicWeekAppointments(owner,weekTicks);

        internal ClinicQueueRecord EnsureClinicQueue(string owner,string id,long dayTicks,long expiresTicks,
            ClinicAppointment[] appointments)
        {
            appointments=appointments ?? Array.Empty<ClinicAppointment>();
            var queue=visits.EnsureQueue(id,owner,dayTicks,expiresTicks,appointments.Length);
            if(queue==null || queue.Prepared || queue.Closed) return queue;
            foreach(var appointment in appointments.Where(item=>!item.Materialized))
            {
                if(queue.VisitIds.Count>=queue.Size) break;
                var seat=OpenClinicWaitingPlace();
                if(seat==null) break;
                if(visits.MaterializeClinicAppointment(queue.Id,appointment.Id,seat.Id)==null) break;
            }
            return visits.Queue(queue.Id);
        }

        internal ClinicQueueRecord ClinicQueue(string id)=>visits.Queue(id);
        internal ClinicQueueRecord QueueForShift(string owner,long dayTicks,long nowTicks)=>
            visits.QueueForShift(owner,dayTicks,nowTicks);
        internal ClinicQueueRecord ActiveClinicQueue(string owner,long nowTicks)=>visits.ActiveQueue(owner,nowTicks);
        internal Visit[] ClinicQueueVisits(string id)=>visits.QueueVisits(id);
        internal Visit ActiveClinicVisit(string id)=>visits.QueueActiveVisit(id);
        internal Visit FindVisit(string id)=>visits.Find(id);
        internal Visit[] PlayerVisits(string owner)=>visits.PlayerVisits(owner);



        internal string ClinicCallBlockReason(string queueId,string office)
        {
            var queue=visits.Queue(queueId);
            if(queue==null) return "Today's queue is not ready.";
            if(queue.Closed) return "Today's queue is closed.";
            if(queue.ActiveVisitId!=null)
            {
                var current=visits.QueueActiveVisit(queueId);
                if(current?.PlayerClinicalCase?.Status!=PlayerClinicalStatus.Ward) return "A patient is already assigned.";
                if(!VisitBook.CanRecall(current) || NurseBusyWith(current.Id)) return "Wait for the patient's exams to finish.";
                if(actors.Any(a=>a.VisitId==current.Id && (a.Returning!=null || a.Phase!=Phase.Occupied || !a.BedAligned)))
                    return "Wait for the patient to settle in bed.";
            }
            if(VisitBook.DoctorPost(office)==null) return "Use a doctor's office computer.";
            if(visits.Taken(office)) return "This office is reserved.";
            return null;
        }

        internal bool CallClinicPatient(string queueId,string office,string selectedId)
        {
            if(ClinicCallBlockReason(queueId,office)!=null) return false;
            var visit=visits.CallPatient(queueId,office,selectedId,NurseBusyWith(selectedId) ? selectedId : null);
            if(visit==null) return false;
            var actor=actors.FirstOrDefault(item=>item.VisitId==visit.Id);
            if(actor!=null)
            {
                if(actor==reserved) ReleasePatient();
                RoutePlayerVisit(actor,Game.GameTime);
            }
            return true;
        }

        private void RoutePlayerVisit(Actor actor,int now)
        {
            if(actor?.Visit==null) return;
            var destination=At(actor.Visit.Anchor);
            if(destination==null) return;
            var previous=actor.Place;
            actor.Place=destination;
            actor.Dictionary=actor.Clip=null;
            if(destination.IsBed)
            {
                SetBedAnimation(actor);
                Function.Call(Hash.REQUEST_ANIM_DICT,actor.Dictionary);
            }
            if(actor.Phase==Phase.Loading) return;
            if(previous.IsBed)
            {
                if(actor.Phase==Phase.Occupied) actor.Departing=previous;
                actor.Ped.IsPositionFrozen=false;
                Function.Call(Hash.RESET_ENTITY_ALPHA,actor.Ped.Handle);
            }
            else if(actor.Phase==Phase.Occupied && previous.Scene=="Seat" && previous.Id!=destination.Id)
                actor.Departing=previous;
            actor.BedAligned=false;
            actor.Phase=Phase.Arriving;
            actor.Since=actor.LastMove=now;
            actor.LastPosition=actor.Ped.Position;
            actor.NextWalk=actor.WalkRetries=0;
            actor.Ped.IsPositionFrozen=false;
            Function.Call(Hash.CLEAR_PED_TASKS,actor.Ped.Handle);
            if(actor.Departing==null) Walk(actor.Ped,destination.Gate);
        }

        internal Visit SeatedPatient(string office,string owner) => actors.FirstOrDefault(a=>
            a.Place.Id==office && a.Visit?.Stage==Stage.Consulting &&
            a.Visit.PlayerClinicalCase?.Status==PlayerClinicalStatus.Called &&
            a.Visit.PlayerClinicalCase.OwnerId==owner && a.Phase==Phase.Occupied && a.Returning==null &&
            a.Ped!=null && a.Ped.Exists() && !a.Ped.IsDead && Sitting(a))?.Visit;

        internal bool ReservePlayerPatient(string visitId)
        {
            var actor=actors.FirstOrDefault(item=>item.VisitId==visitId && !InNursingCare(item) && item.Phase==Phase.Occupied &&
                item.Visit.PlayerClinicalCase!=null &&
                (item.Visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Called ||
                 item.Visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Exam ||
                 item.Visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Following ||
                 item.Visit.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward) &&
                (item.Visit.Stage==Stage.ToOffice || item.Visit.Stage==Stage.Consulting || item.Visit.Stage==Stage.Care) &&
                item.Ped.Exists() && !item.Ped.IsDead);
            if(actor==null) return false;
            reserved=actor;
            return true;
        }

        internal bool TryReturnPlayerVisitToNpc(string visitId)
        {
            var visit=visits.Find(visitId);
            if(visit?.PlayerClinicalCase?.Status!=PlayerClinicalStatus.ReturningToNpc) return false;
            var seat=OpenSeat("Clinic") ?? OpenSeat("Reception",true);
            if(seat==null || !visits.CompleteNpcHandoff(visitId,seat.Id)) return false;
            var actor=actors.FirstOrDefault(item=>item.VisitId==visitId);
            if(actor!=null) RoutePlayerVisit(actor,Game.GameTime);
            return true;
        }

        private Actor Clerk(string counter) => actors.FirstOrDefault(a=>
            a.Place.Id==counter.Replace("Counter-","FrontDesk-") && a.Employee!=null &&
            a.Shift==shift && a.Phase==Phase.Occupied && a.Ped.Exists() && !a.Ped.IsDead);

        private void UpdateAdmissions(int now)
        {
            if (health.Owner==null || visits.Blocked) return;
            ProtectSeats(now);
            if (now>=nextCheckpoint && visits.Active.Any(v=>v.Stage==Stage.Seated || v.Stage==Stage.Consulting))
            {
                visits.Save();
                nextCheckpoint=now+5000;
            }
            if (now>=nextAdmission && visits.NpcVisitCount<PatientLimit)
            {
                nextAdmission=now+random.Next(5000,12001);
                var seat=OpenSeat("Reception");
                if (seat!=null) visits.Admit(PatientLimit,seat.Id);
            }
            foreach (var v in visits.Missing(actors.Select(a=>a.Visit)))
            {
                var place=At(v.Anchor);
                if (place.Retry>now) continue;
                var actor=new Actor { Visit=v, Place=place, Model=new Model(v.Model),
                    BloodTaken=v.BloodTaken, Since=now };
                if(place.IsBed) SetBedAnimation(actor);
                if(place.Scene=="Talk")
                {
                    actor.Dictionary=v.Model.StartsWith("a_f_",StringComparison.Ordinal)
                        ? "amb@world_human_hang_out_street@female_arms_crossed@idle_a"
                        : "amb@world_human_hang_out_street@male_b@idle_a";
                    actor.Clip=random.Next(2)==0 ? "idle_a" : "idle_b";
                }
                actors.Add(actor);
                TraceVisit(v);
            }
            foreach(var returning in visits.ReturningVisits())
                TryReturnPlayerVisitToNpc(returning.Id);
            ExpireClinicQueues(UniversityRuntime.Now().Ticks);
        }

        private void TraceVisit(Visit v) => log($"Visit {v.Id} {v.Name} {v.Stage} {v.Anchor}");

        private void Suspend(Actor a,int now)
        {
            log($"Visit suspended {a.VisitId} {a.Visit.Stage}");
            if (reserved==a) ReleasePatient();
            if (a.Ped!=null && a.Ped.Exists())
            {
                int handle=a.Ped.Handle;
                a.Ped.Delete();
                if (Function.Call<bool>(Hash.DOES_ENTITY_EXIST,handle))
                {
                    log("Waiting for visit actor cleanup "+a.VisitId);
                    a.Ped=Entity.FromHandle(handle) as Ped;
                    return;
                }
            }
            actors.Remove(a);
            At(a.Visit.Anchor).Retry=now+3000;
            if (!actors.Any(x=>x.Model.Hash==a.Model.Hash)) a.Model.MarkAsNoLongerNeeded();
            if (a.Dictionary!=null && !UsesAnimation(a.Dictionary)) Function.Call(Hash.REMOVE_ANIM_DICT,a.Dictionary);
        }

        private void Route(Actor a,int now)
        {
            var v=a.Visit;
            a.Place=At(v.Anchor);
            if (!a.Place.IsBed) a.Dictionary=a.Clip=null;
            a.Phase=Phase.Arriving;
            a.BedAligned=false;
            a.Since=a.LastMove=now;
            a.LastPosition=a.Ped.Position;
            a.NextWalk=a.WalkRetries=0;
            a.Ped.IsPositionFrozen=false;
            Function.Call(Hash.CLEAR_PED_TASKS,a.Ped.Handle);
            // CLEAR_PED_TASKS starts the get-up animation. A walk issued in this frame
            // can be discarded while the ped still owns the seated scenario.
            if (v.Stage==Stage.Leaving)
            {
                a.Exit=MainDoor;
                a.Phase=Phase.Leaving;
            }
            if (a.Departing==null) Walk(a.Ped,v.Stage==Stage.Leaving ? MainDoor : a.Place.Gate);
        }

        internal int PatientHandle(string id)
        {
            var ped=actors.FirstOrDefault(a=>a.VisitId==id)?.Ped;
            return ped!=null && ped.Exists() && !ped.IsDead ? ped.Handle : 0;
        }

        internal bool SaveCarePlan(string id,string diagnosis) =>
            !NurseBusyWith(id) && visits.SaveCarePlan(id,diagnosis);

        internal bool PresentForOrders(Visit visit,string office)
        {
            var record=visit?.PlayerClinicalCase;
            if(record==null || office==null || record.PendingExamId!=null || NurseBusyWith(visit.Id) ||
                visits.QueueActiveVisit(record.QueueId)?.Id!=visit.Id) return false;
            if(record.Status==PlayerClinicalStatus.Called)
                return visit.Anchor==office && SeatedPatient(office,record.OwnerId)?.Id==visit.Id;
            if(record.Status!=PlayerClinicalStatus.Ward || visit.Stage!=Stage.Care) return false;
            var couch=At(visit.Anchor);
            // Each consultation couch is closest to the patient chair in its own office.
            return couch?.Zone=="Couch" && places.Where(p=>p.Zone=="Office")
                .OrderBy(p=>p.Pose.DistanceTo(couch.Pose)).FirstOrDefault()?.Id==office &&
                actors.Any(a=>a.Visit==visit && a.Place==couch && a.Phase==Phase.Occupied && a.Returning==null &&
                    a.Ped!=null && a.Ped.Exists() && !a.Ped.IsDead && a.Ped.Position.DistanceTo(couch.Pose)<2f);
        }

        internal bool ChangeOrders(string id,string[] exams,bool requested,string office)
        {
            var visit=visits.Find(id);
            if(visit?.PlayerClinicalCase==null || exams.Any(exam=>NurseBusyWith(id,exam))) return false;
            if(requested && !PresentForOrders(visit,office)) return false;
            if(!requested || visit.PlayerClinicalCase.Status!=PlayerClinicalStatus.Called)
            {
                if(!visits.ChangeOrders(id,exams,requested)) return false;
                if(requested && reserved?.VisitId==id) ReleasePatient();
                return true;
            }
            var place=OpenClinicWaitingPlace();
            if(place==null || !visits.CancelPlayerCall(id,exams,place.Id)) return false;
            var actor=actors.FirstOrDefault(a=>a.Visit==visit);
            if(actor!=null)
            {
                if(reserved==actor) ReleasePatient();
                RoutePlayerVisit(actor,Game.GameTime);
            }
            return true;
        }
        internal bool BeginPlayerExam(string visit,string examId)=>!NurseBusyWith(visit) &&
            (examId!=PlayerDiagnosticCatalog.Blood || At(visits.Find(visit)?.Anchor)?.Zone!="Couch") &&
            visits.BeginPlayerExam(visit,examId);
        internal Func<string> DoctorName;
        internal bool RecordPlayerExam(string visit,string examId)=>
            visits.RecordPlayerExam(visit,examId,DoctorName?.Invoke(),UniversityRuntime.Now().Ticks);
        internal bool CancelPlayerExam(string visit)=>visits.CancelPlayerExam(visit);
        internal bool SetPlayerFollowing(string visit,bool following)=>!NurseBusyWith(visit) && visits.SetFollowing(visit,following);
        internal bool AskPlayerPatient(string visit,int question)
        {
            var record=visits.Find(visit);
            return record?.PlayerClinicalCase!=null && !NurseBusyWith(visit) &&
                record.PlayerClinicalCase.PendingExamId==null &&
                (record.PlayerClinicalCase.Status==PlayerClinicalStatus.Called ||
                 record.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward) &&
                (record.Stage==Stage.Consulting || record.Stage==Stage.Care) &&
                visits.AskPatient(visit,question==PatientInterview.Background,1<<question);
        }
        internal bool CanPlayerExam(string visit,string examId)
        {
            var record=visits.Find(visit);
            return record?.PlayerClinicalCase!=null &&
                (record.PlayerClinicalCase.Status==PlayerClinicalStatus.Called ||
                 record.PlayerClinicalCase.Status==PlayerClinicalStatus.Ward) &&
                record.PlayerClinicalCase.PendingExamId==null &&
                record.PlayerClinicalCase.Exams.All(exam=>exam.ExamId!=examId);
        }
        internal Visit PlayerVisit(string visit)=>visits.Find(visit);
        internal bool DischargePlayerPatient(string visit)
        {
            if(NurseBusyWith(visit) || !visits.DischargePlayerVisit(visit)) return false;
            var actor=actors.FirstOrDefault(item=>item.VisitId==visit);
            if(actor!=null)
            {
                if(reserved==actor) ReleasePatient();
                if(actor.Phase==Phase.Loading || actor.Ped==null || !actor.Ped.Exists()) return true;
                actor.Returning=null;
                if(actor.Phase==Phase.Occupied && (actor.Place.Scene=="Seat" || actor.Place.IsBed))
                    actor.Departing=actor.Place;
                Route(actor,Game.GameTime);
            }
            return true;
        }
        internal bool MarkPlayerRewardSettled(string visit)=>visits.MarkRewardSettled(visit);
        internal bool MarkPlayerNotificationDelivered(string visit)=>visits.MarkNotificationDelivered(visit);
        internal bool BeginPlayerReturn(string visit)=>visits.BeginReturnToNpc(visit);
        internal bool RecoverPlayerSessions(string owner)=>visits.RecoverPlayerSessions(owner);
        internal bool CloseClinicQueue(string queue)=>visits.CloseQueue(queue);

        private void ExpireClinicQueues(long nowTicks)
        {
            foreach(var queue in visits.ExpiredQueues(nowTicks))
            {
                if(queue.Id==nursingQueue) continue;
                var active=visits.QueueActiveVisit(queue.Id);
                if(active?.PlayerClinicalCase!=null && active.PlayerClinicalCase.Status!=PlayerClinicalStatus.Discharged)
                    visits.BeginReturnToNpc(active.Id);
                if(visits.Queue(queue.Id)?.ActiveVisitId==null) visits.CloseQueue(queue.Id);
            }
        }

        private bool Change(Actor a,Stage stage,string destination,string origin=null)
        {
            if (!visits.Move(a.Visit,stage,destination,origin)) return false;
            TraceVisit(a.Visit);
            if (a.Phase==Phase.Occupied && a.Place.Scene=="Seat" && (a.Place.Id!=destination || stage==Stage.Leaving))
                a.Departing=a.Place;
            a.Place=At(destination);
            return true;
        }

        private void Transfer(Actor a,int now,Stage stage,string destination,string origin=null)
        {
            if (Change(a,stage,destination,origin)) Route(a,now);
        }

        private static bool Near(Vector3 point,Vector3 gate,float radius) =>
            Math.Abs(point.Z-gate.Z)<1.55f && point.DistanceTo2D(gate)<radius;

        private static bool Sitting(Actor a) => Near(a.Ped.Position,a.Place.Pose,1f) &&
            Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO,a.Ped.Handle);

        private Actor Doctor(string office)
        {
            var post=VisitBook.DoctorPost(office);
            return actors.FirstOrDefault(d=>d.Place.Id==post && d.Employee!=null &&
                d.Shift==shift && d.Phase==Phase.Occupied && d.Ped.Exists() && !d.Ped.IsDead && Sitting(d));
        }

        private void WaitForDoctor(Actor a,int now,int elapsed)
        {
            var v=a.Visit;
            bool seated=Sitting(a);
            var office=seated && v.WaitMs<=elapsed && visits.FirstInLine(v)
                ? places.FirstOrDefault(p=>p.Zone=="Office" && now>=p.Retry && Doctor(p.Id)!=null && Free(p))
                : null;
            if (!v.Elapse(elapsed,seated,office!=null)) return;
            var doctor=Doctor(office.Id);
            if (doctor==null || !Change(a,Stage.ToOffice,office.Id,v.Anchor)) return;
            log($"Visit called {v.Id} by {doctor.Employee.Name} at {office.Id}");
            Function.Call(Hash.TASK_LOOK_AT_ENTITY,doctor.Ped.Handle,a.Ped.Handle,2500,0,2);
            Route(a,now);
        }

        private void Consult(Actor a,int now,int elapsed)
        {
            var doctor=Doctor(a.Place.Id);
            if (doctor==null || !Sitting(a))
            {
                if (!a.CasePausedLogged)
                    log("PatientCase paused visit="+a.VisitId+" reason=doctor-unavailable-or-patient-not-seated");
                a.CasePausedLogged=true;
                return;
            }
            if (a.CasePausedLogged)
            {
                log("PatientCase resumed visit="+a.VisitId);
                a.CasePausedLogged=false;
            }
            if (!visits.AdvanceConsultation(a.Visit,elapsed,true,out var clinicalEvents))
            {
                if (!a.CasePausedLogged)
                    log("PatientCase paused visit="+a.VisitId+" reason=case-state-or-save");
                a.CasePausedLogged=true;
                return;
            }
            foreach (var clinicalEvent in clinicalEvents)
                log("PatientCase visit="+a.VisitId+" "+clinicalEvent);
            if (a.Visit.ConsultMs==0)
            {
                Transfer(a,now,Stage.Leaving,a.Visit.Anchor);
                return;
            }
            if (now<a.NextExchange) return;
            int duration=random.Next(3500,6501);
            Function.Call(Hash.TASK_LOOK_AT_ENTITY,doctor.Ped.Handle,a.Ped.Handle,duration,0,2);
            Function.Call(Hash.TASK_LOOK_AT_ENTITY,a.Ped.Handle,doctor.Ped.Handle,duration,0,2);
            // Secondary tasks keep both seat scenarios active.
            if (a.NextExchange==0)
                Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE,doctor.Ped.Handle,"GENERIC_HI","SPEECH_PARAMS_STANDARD",0);
            else if (a.Visit.ConsultMs<8000)
                Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE,a.Ped.Handle,"GENERIC_THANKS","SPEECH_PARAMS_STANDARD",0);
            a.NextExchange=now+duration+2000;
        }

        private bool ExitHospital(Actor a,int now)
        {
            var pos=a.Ped.Position;
            if (a.Exit==MainDoor && Near(pos,MainDoor,1.25f))
            {
                a.Exit=MainDoor+new Vector3(-.23f,-2.8f,0);
                Walk(a.Ped,a.Exit);
            }
            var delta=pos-MainDoor;
            if (visits.Cross(a.Visit,a.Exit!=MainDoor,delta.X,delta.Y,delta.Z))
            {
                log("Visit exited "+a.VisitId);
                a.Visit=null;
                a.Phase=Phase.Leaving;
                return false;
            }
            if (now-a.LastMove>15000)
            {
                log("Retrying hospital exit "+a.VisitId);
                if(a.Place.Scene=="Seat" && Sitting(a))
                {
                    // An obstructed chair can reject the first get-up request.
                    a.Departing=a.Place;
                    a.Since=a.LastMove=now;
                    Function.Call(Hash.CLEAR_PED_TASKS,a.Ped.Handle);
                    return true;
                }
                if (a.Exit!=MainDoor && !Near(pos,MainDoor,1.6f)) a.Exit=MainDoor;
                Walk(a.Ped,a.Exit);
                a.LastMove=now;
            }
            return true;
        }

        private bool LeavingSeat(Actor a,int now)
        {
            return LeavingSeat(a,a.Departing,now-a.Since);
        }

        internal bool LeavingReferralSeat(string visit,int elapsed) =>
            reserved?.VisitId==visit && LeavingSeat(reserved,reserved.Place,elapsed);

        private bool LeavingSeat(Actor a,Place seat,int age)
        {
            if (age<1200) return true;
            var pos=a.Ped.Position;
            if (Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO,a.Ped.Handle) || Near(pos,seat.Pose,.48f))
            {
                if (age<3500) return true;
                var gate=seat.Gate+Vector3.WorldUp;
                if (World.GetNearbyPeds(gate,.45f).Any(p=>p.Handle!=a.Ped.Handle))
                    return age<8000;
                Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,a.Ped.Handle);
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,a.Ped.Handle,gate.X,gate.Y,gate.Z,false,false,false);
                log($"Visit seat recovery {a.VisitId} {seat.Id}");
            }
            return false;
        }

        private bool TickVisit(Actor a,int now)
        {
            if (a==reserved || a.Returning!=null) return true;
            if(a.Place.IsBed && a.Phase==Phase.Occupied && !a.BedAligned)
            {
                AlignBed(a,now);
                if(!a.BedAligned) return now-a.Since<8000;
            }
            var v=a.Visit;
            var playerStatus=v.PlayerClinicalCase?.Status;
            if(playerStatus==PlayerClinicalStatus.ReturningToNpc) return true;
            if(a.Phase!=Phase.Arriving && v.PlayerClinicalCase!=null && playerStatus!=PlayerClinicalStatus.Npc &&
                playerStatus!=PlayerClinicalStatus.Discharged &&
                !(playerStatus==PlayerClinicalStatus.Called && v.Stage==Stage.ToOffice)) return true;
            int elapsed=Math.Min(1000,Math.Max(0,now-a.LastVisitTick));
            a.LastVisitTick=now;
            if (a.Departing!=null)
            {
                if (LeavingSeat(a,now)) return true;
                a.Departing=null;
                a.LastMove=now;
                Walk(a.Ped,v.Stage==Stage.Leaving ? MainDoor : a.Place.Gate);
            }
            var pos=a.Ped.Position;
            if (pos.DistanceTo(a.LastPosition)>.35f)
            {
                a.LastPosition=pos;
                a.LastMove=now;
            }
            if (v.Stage==Stage.Leaving) return ExitHospital(a,now);
            if (v.Stage==Stage.ToOffice && playerStatus!=PlayerClinicalStatus.Called && Doctor(v.Anchor)==null)
            {
                Transfer(a,now,Stage.ToClinic,v.Origin);
                return true;
            }
            if ((v.Stage==Stage.Counter || v.Stage==Stage.Talking) && Clerk(v.Anchor)==null)
            {
                Transfer(a,now,Stage.Reception,v.Origin);
                return true;
            }
            if (a.Phase==Phase.Arriving)
            {
                bool counter=v.Stage==Stage.Counter || v.Stage==Stage.Talking;
                bool arrived=Near(pos,a.Place.Gate,counter ? 1.05f : .55f);
                if (!arrived || PlaceTaken(a.Place,a.Ped))
                {
                    if (now-a.LastMove<18000 && now-a.Since<120000)
                    {
                        if (!arrived && now-a.LastMove>=4000 && now>=a.NextWalk)
                        {
                            // Approach from the open side before retrying the exact gate.
                            var goal=a.WalkRetries++==0 && !Near(pos,a.Place.Start,.55f) ? a.Place.Start : a.Place.Gate;
                            log($"Visit retry {v.Id} {v.Anchor} from={pos} goal={goal}");
                            Walk(a.Ped,goal);
                            a.NextWalk=now+4000;
                        }
                        return true;
                    }
                    log($"Visit route blocked {v.Id} {v.Anchor} pos={pos} gate={a.Place.Gate} arrived={arrived}");
                    if (v.Stage==Stage.Counter || v.Stage==Stage.Talking)
                        Transfer(a,now,Stage.Reception,v.Origin);
                    else if (v.Stage==Stage.ToOffice && playerStatus==PlayerClinicalStatus.Called)
                    {
                        if(visits.CancelPlayerCall(v.Id)) RoutePlayerVisit(a,now);
                        else return false;
                    }
                    else if (v.Stage==Stage.ToOffice)
                    {
                        a.Place.Retry=now+30000;
                        Transfer(a,now,Stage.ToClinic,v.Origin);
                    }
                    else if (v.Stage==Stage.ToClinic && OpenSeat("Reception") is Place seat)
                        Transfer(a,now,Stage.Queue,seat.Id);
                    else return false;
                    return true;
                }
                if (counter)
                {
                    if (!Change(a,Stage.Talking,v.Anchor,v.Origin)) return true;
                    var clerk=Clerk(v.Anchor).Ped;
                    Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY,a.Ped.Handle,clerk.Handle,1000);
                    Function.Call(Hash.TASK_LOOK_AT_ENTITY,clerk.Handle,a.Ped.Handle,6500,0,2);
                    Function.Call(Hash.TASK_CHAT_TO_PED,a.Ped.Handle,clerk.Handle,16,0f,0f,0f,0f,0f);
                    a.Phase=Phase.Occupied;
                    a.Since=now;
                    return true;
                }
                if (v.Stage==Stage.Entry && !Change(a,Stage.Reception,v.Anchor)) return true;
                if (v.Stage==Stage.ToClinic && !Change(a,Stage.Seated,v.Anchor)) return true;
                if (v.Stage==Stage.ToOffice && !Change(a,Stage.Consulting,v.Anchor)) return true;
                if(a.Place.IsBed && !Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,a.Dictionary))
                {
                    Function.Call(Hash.REQUEST_ANIM_DICT,a.Dictionary);
                    return now-a.Since<120000;
                }
                Occupy(a,now,false);
                return true;
            }
            if (v.Stage==Stage.Talking)
            {
                if (now-a.Since>=6500) Transfer(a,now,Stage.Queue,v.Origin);
                return true;
            }
            if (now-a.Since<3500) return true;
            if (a.Place.Scene!="Talk" && now-a.Since>9000 && !Sitting(a)) return false;
            if (v.Stage==Stage.Seated) WaitForDoctor(a,now,elapsed);
            else if (v.Stage==Stage.Consulting) Consult(a,now,elapsed);
            if (v.Stage==Stage.Reception && visits.FirstInLine(v))
            {
                var desk=places.FirstOrDefault(p=>p.Zone=="Counter" && Clerk(p.Id)!=null && Free(p));
                if (desk!=null) Transfer(a,now,Stage.Counter,desk.Id,v.Anchor);
            }
            if (v.Stage==Stage.Queue && visits.FirstInLine(v))
            {
                var chair=OpenSeat("Clinic");
                if (chair!=null) Transfer(a,now,Stage.ToClinic,chair.Id);
            }
            return true;
        }
    }
}
