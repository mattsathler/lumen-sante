using System;
using System.Linq;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal sealed partial class HospitalPopulation
    {
        enum EscortStep { Pickup, Rising, Outbound, Positioning, Procedure, NextRoom, Returning }

        // Physical actors are transient. The order and the patient's return place survive unloading.
        sealed class NurseExam
        {
            internal Actor Nurse, Patient, Pose;
            internal Place Destination;
            internal string Exam;
            internal int Since, NextWalk, Duration;
            internal EscortStep Step;
            internal bool Bedside => Destination==Patient.Place && Pose==null && Patient.BedAligned;
        }

        readonly List<NurseExam> jobs=new List<NurseExam>();
        string nursingQueue, manualRoom;
        int nextNurseSearch;

        internal string NursingExamFor(string id) => jobs.FirstOrDefault(j=>j.Patient.VisitId==id)?.Exam;
        internal bool NurseUsingRoom(string kind) => jobs.Any(j=>j.Destination.Id==kind &&
            j.Step!=EscortStep.Returning && j.Step!=EscortStep.NextRoom);
        internal bool NurseBusyWith(string id,string exam=null) => jobs.Any(j=>
            j.Patient.VisitId==id && (exam==null || j.Exam==exam));
        bool InNursingCare(Actor actor)=>jobs.Any(j=>j.Patient==actor);
        bool NursingStation(Place place)=>jobs.Any(j=>j.Destination==place &&
            j.Step!=EscortStep.Returning && j.Step!=EscortStep.NextRoom);

        internal void SetNursingShift(string queue,string room)
        {
            manualRoom=room;
            if(nursingQueue==queue) return;
            nursingQueue=queue;
            foreach(var job in jobs.ToArray()) ReleaseNurseExam(job,Game.GameTime);
        }

        bool AvailableForExam(Actor actor) => actor!=null && actors.Contains(actor) &&
            actor.Phase==Phase.Occupied && actor.Returning==null && actor.Ped!=null &&
            actor.Ped.Exists() && !actor.Ped.IsDead;

        Place ExamDestination(Actor patient,string exam,out int duration)
        {
            var room=ImagingSession.Rooms.FirstOrDefault(r=>r.Kind==exam);
            duration=room?.Duration ?? (exam==PlayerDiagnosticCatalog.Blood ? 5500 : 3200);
            if(exam==manualRoom || NurseUsingRoom(exam)) return null;
            if(room==null) return patient.Place.IsBed && (patient.Place.Zone!="Couch" ||
                exam==PlayerDiagnosticCatalog.Temperature && patient.BedAligned) ? patient.Place :
                places.FirstOrDefault(p=>p.Zone=="Ward" && p.Scene=="Bed" && p.Role=="Patient" && Free(p));
            var table=new Place(room);
            return PlaceTaken(table) ? null : table;
        }

        void DispatchNurse(int now)
        {
            if(now<nextNurseSearch || nursingQueue==null || visits.Blocked) return;
            nextNurseSearch=now+1200;
            var queue=visits.Queue(nursingQueue);
            if(queue==null || queue.Closed || queue.OwnerId!=health.Owner) return;
            var available=new Queue<Actor>(actors.Where(a=>a.Place.Role=="Nurse" && a.Employee!=null &&
                a.Shift==shift && AvailableForExam(a) && !jobs.Any(j=>j.Nurse==a)));
            foreach(var visit in visits.QueueVisits(nursingQueue))
            {
                if(available.Count==0) break;
                if(NurseBusyWith(visit.Id)) continue;
                var record=visit.PlayerClinicalCase;
                if(record==null || record.PendingExamId!=null ||
                    !(record.Status==PlayerClinicalStatus.Queued && visit.Stage==VisitStage.Reception ||
                      record.Status==PlayerClinicalStatus.Ward && visit.Stage==VisitStage.Care)) continue;
                string exam=record.RequestedExams.FirstOrDefault(id=>id!=PlayerDiagnosticCatalog.Assessment);
                if(exam==null || exam==manualRoom) continue;
                var patient=actors.FirstOrDefault(a=>a.Visit==visit);
                if(!AvailableForExam(patient) || patient==reserved || patient.Place.IsBed && !patient.BedAligned) continue;
                var destination=ExamDestination(patient,exam,out var duration);
                if(destination==null) continue;
                var nurse=available.Dequeue();
                jobs.Add(new NurseExam { Nurse=nurse, Patient=patient, Destination=destination,
                    Exam=exam, Duration=duration, Since=now });
                Function.Call(Hash.CLEAR_PED_TASKS,nurse.Ped.Handle);
                log($"Nurse pickup {visit.Id} {exam} {patient.Place.Id} -> {destination.Id}");
            }
        }

        static void LeaveExamTable(NurseExam job)
        {
            var ped=job.Patient.Ped;
            ped.IsPositionFrozen=false;
            Function.Call(Hash.RESET_ENTITY_ALPHA,ped.Handle);
            Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,ped.Handle);
            var gate=job.Destination.Gate+Vector3.WorldUp;
            // Only dismount locally, never relocate a patient between rooms.
            if(ped.Position.DistanceTo(gate)<2f)
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,gate.X,gate.Y,gate.Z,false,false,false);
            job.Pose=null;
        }

        void ReleaseNurseExam(NurseExam job,int now)
        {
            if(!jobs.Remove(job)) return;
            if(AvailableForExam(job.Nurse))
            {
                job.Nurse.Phase=Phase.Arriving;
                job.Nurse.Since=now;
                Function.Call(Hash.CLEAR_PED_TASKS,job.Nurse.Ped.Handle);
                Walk(job.Nurse.Ped,job.Nurse.Place.Gate);
            }
            var patient=job.Patient;
            if(!AvailableForExam(patient) || job.Step==EscortStep.Pickup || job.Bedside) return;
            if(job.Pose!=null) LeaveExamTable(job);
            if(patient.Place.IsBed)
            {
                SetBedAnimation(patient);
                patient.BedAligned=false;
                Function.Call(Hash.REQUEST_ANIM_DICT,patient.Dictionary);
            }
            patient.Phase=Phase.Arriving;
            patient.LastPosition=patient.Ped.Position;
            patient.LastMove=patient.Since=now;
            patient.NextWalk=patient.WalkRetries=0;
            Function.Call(Hash.CLEAR_PED_TASKS,patient.Ped.Handle);
            Walk(patient.Ped,patient.Place.Gate);
        }

        static void StartProcedure(NurseExam job)
        {
            var nurse=job.Nurse.Ped;
            var direction=job.Patient.Ped.Position-nurse.Position;
            nurse.Heading=(float)(Math.Atan2(-direction.X,direction.Y)*180/Math.PI);
            Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE,nurse.Handle,"WORLD_HUMAN_CLIPBOARD",0,true);
        }

        static void Guide(NurseExam job,Vector3 gate,int now)
        {
            if(now<job.NextWalk) return;
            job.NextWalk=now+4500;
            var nurse=job.Nurse.Ped;
            var patient=job.Patient.Ped;
            if(nurse.Position.DistanceTo(patient.Position)>3.5f)
                Function.Call(Hash.TASK_STAND_STILL,nurse.Handle,4500);
            else if(!Near(nurse.Position,gate,1.25f)) Walk(nurse,gate);
            else Function.Call(Hash.TASK_STAND_STILL,nurse.Handle,4500);
            if(Near(nurse.Position,gate,2f)) Walk(patient,gate);
            else Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY,patient.Handle,nurse.Handle,
                0f,-.85f,0f,1.2f,-1,.45f,true);
        }

        void UpdateNurseExam(int now)
        {
            for(int i=jobs.Count-1;i>=0;i--)
            {
                var job=jobs[i];
                try { AdvanceNurseExam(job,now); }
                catch(Exception error)
                {
                    log("Nursing interrupted "+job.Patient.VisitId+" "+error);
                    ReleaseNurseExam(job,now);
                }
            }
            DispatchNurse(now);
        }

        void AdvanceNurseExam(NurseExam job,int now)
        {
            var actor=job.Patient;
            var visit=actor.Visit;
            int age=now-job.Since;
            if(!AvailableForExam(job.Nurse) || !AvailableForExam(actor) || job.Nurse.Shift!=shift ||
                visit.PlayerClinicalCase?.QueueId!=nursingQueue || visits.Queue(nursingQueue)?.Closed!=false ||
                (job.Step!=EscortStep.Returning && !visit.PlayerClinicalCase.RequestedExams.Contains(job.Exam)) ||
                (visit.PlayerClinicalCase.Status!=PlayerClinicalStatus.Queued &&
                 visit.PlayerClinicalCase.Status!=PlayerClinicalStatus.Ward) ||
                age>(job.Step==EscortStep.Positioning ? 9000 : 120000))
            {
                log($"Nurse interrupted {visit.Id} {job.Exam} {job.Step}");
                ReleaseNurseExam(job,now);
                return;
            }
            var nurse=job.Nurse.Ped;
            var patient=actor.Ped;
            var home=actor.Place.Gate;
            var gate=job.Destination.Gate;
            void Enter(EscortStep step)
            {
                job.Step=step;
                job.Since=now;
                job.NextWalk=0;
            }
            switch(job.Step)
            {
                case EscortStep.Pickup:
                    if(!Near(nurse.Position,home,1.55f) || nurse.Position.DistanceTo(patient.Position)>2.6f)
                    {
                        if(now>=job.NextWalk) { Walk(nurse,home); job.NextWalk=now+6000; }
                        return;
                    }
                    Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY,nurse.Handle,patient.Handle,1000);
                    if(job.Bedside)
                    {
                        StartProcedure(job);
                        Enter(EscortStep.Procedure);
                        return;
                    }
                    actor.BedAligned=false;
                    patient.IsPositionFrozen=false;
                    Function.Call(Hash.CLEAR_PED_TASKS,patient.Handle);
                    Enter(EscortStep.Rising);
                    return;
                case EscortStep.Rising:
                    if(actor.Place.Scene=="Seat" && LeavingSeat(actor,actor.Place,age)) return;
                    if(age<1200) return;
                    Enter(EscortStep.Outbound);
                    return;
                case EscortStep.Outbound:
                    Guide(job,gate,now);
                    if(!Near(patient.Position,gate,1.25f) || !Near(nurse.Position,gate,1.85f)) return;
                    Function.Call(Hash.REQUEST_ANIM_DICT,LyingDictionary);
                    if(!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,LyingDictionary)) return;
                    Function.Call(Hash.TASK_STAND_STILL,nurse.Handle,15000);
                    job.Pose=new Actor { Place=job.Destination, Ped=patient };
                    SetBedAnimation(job.Pose);
                    Occupy(job.Pose,now,false);
                    Enter(EscortStep.Positioning);
                    return;
                case EscortStep.Positioning:
                    AlignBed(job.Pose,now);
                    if(!job.Pose.BedAligned) return;
                    StartProcedure(job);
                    Enter(EscortStep.Procedure);
                    return;
                case EscortStep.Procedure:
                    if(!Near(nurse.Position,gate,2.2f) || !Near(patient.Position,job.Destination.Pose,1.35f))
                    {
                        ReleaseNurseExam(job,now);
                        return;
                    }
                    if(age<job.Duration) return;
                    Function.Call(Hash.CLEAR_PED_TASKS,nurse.Handle);
                    if(!visits.CompleteNurseExam(visit,job.Exam,job.Nurse.Employee.Name,UniversityRuntime.Now().Ticks))
                    {
                        ReleaseNurseExam(job,now);
                        return;
                    }
                    log($"Nurse completed {visit.Id} {job.Exam}");
                    if(visit.PlayerClinicalCase.RequestedExams.Count>0)
                    {
                        string next=visit.PlayerClinicalCase.RequestedExams[0];
                        bool nextImage=ImagingSession.Rooms.Any(room=>room.Kind==next);
                        bool sameStation=job.Destination.Id!=PlayerDiagnosticCatalog.Xray &&
                            job.Destination.Id!=PlayerDiagnosticCatalog.Mri && !nextImage &&
                            !(job.Destination.Zone=="Couch" && next==PlayerDiagnosticCatalog.Blood);
                        job.Exam=next;
                        if(sameStation)
                        {
                            job.Duration=next==PlayerDiagnosticCatalog.Blood ? 5500 : 3200;
                            StartProcedure(job);
                            Enter(EscortStep.Procedure);
                            return;
                        }
                        if(job.Pose!=null) LeaveExamTable(job);
                        else
                        {
                            actor.BedAligned=false;
                            patient.IsPositionFrozen=false;
                            Function.Call(Hash.CLEAR_PED_TASKS,patient.Handle);
                        }
                        Enter(EscortStep.NextRoom);
                        return;
                    }
                    if(job.Bedside) break;
                    LeaveExamTable(job);
                    Enter(EscortStep.Returning);
                    return;
                case EscortStep.NextRoom:
                    var destination=ExamDestination(actor,job.Exam,out var duration);
                    if(destination==null) return;
                    job.Destination=destination;
                    job.Duration=duration;
                    Enter(EscortStep.Outbound);
                    return;
                case EscortStep.Returning:
                    Guide(job,home,now);
                    if(!Near(patient.Position,home,1.25f) || !Near(nurse.Position,home,1.85f)) return;
                    break;
            }
            Notification.PostTicker(visit.Name+" - exam results ready in Clinic.",false,false);
            ReleaseNurseExam(job,now);
        }
    }
}
