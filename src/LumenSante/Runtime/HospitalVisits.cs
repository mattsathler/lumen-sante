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
        internal int ActiveVisits => visits.Active.Count;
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

        private bool Free(Place p) => p.Id!=PlayerSeat && !visits.Taken(p.Id) && !PlaceTaken(p) &&
            !Function.Call<bool>(Hash.IS_ANY_PED_NEAR_POINT,p.Gate.X,p.Gate.Y,p.Gate.Z+.9f,.38f);

        private Place OpenSeat(string zone) => places.FirstOrDefault(p=>p.Zone==zone &&
            p.Role=="Patient" && p.Scene=="Seat" && Free(p));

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
            if (now>=nextAdmission && visits.Active.Count<PatientLimit)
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
                actors.Add(actor);
                TraceVisit(v);
            }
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
                if (a.Exit!=MainDoor && !Near(pos,MainDoor,1.6f)) a.Exit=MainDoor;
                Walk(a.Ped,a.Exit);
                a.LastMove=now;
            }
            return true;
        }

        private bool LeavingSeat(Actor a,int now)
        {
            var seat=a.Departing;
            int age=now-a.Since;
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
            var v=a.Visit;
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
            if (v.Stage==Stage.ToOffice && Doctor(v.Anchor)==null)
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
                Occupy(a,now,false);
                return true;
            }
            if (v.Stage==Stage.Talking)
            {
                if (now-a.Since>=6500) Transfer(a,now,Stage.Queue,v.Origin);
                return true;
            }
            if (now-a.Since<3500) return true;
            if (now-a.Since>9000 && !Sitting(a)) return false;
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
