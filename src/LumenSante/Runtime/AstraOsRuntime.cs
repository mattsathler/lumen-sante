using System;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using LumenSante.Apps;
using LumenSante.Interface;
using LumenSante.Persistence;
using V = GTA.Math.Vector3;

namespace LumenSante.Runtime
{
    internal sealed class Workstation
    {
        internal bool HasComputer => Monitor!=V.Zero;
        internal readonly string Id, App;
        internal readonly V Seat, Monitor;
        internal readonly float Heading;
        internal Workstation(string id, V seat, float heading, V monitor, string app = null)
        {
            Id=id; Seat=seat; Heading=heading; Monitor=monitor; App=app;
        }

        internal static readonly Workstation Xray = new Workstation("Exam-957-0",
            new V(-666.095f,334.885f,87.612f),115,new V(-667.205f,334.731f,88.065f),AstraOsAppRegistry.Radiography);
        internal static readonly Workstation Mri = new Workstation("Exam-959-0",
            new V(-665.311f,336.740f,87.612f),225,new V(-664.208f,335.987f,88.065f),AstraOsAppRegistry.Resonance);

        internal bool Reachable(V position)
        {
            var delta=position-Monitor;
            if(this!=Xray && this!=Mri) return position.DistanceTo(Seat)<1.45f && Math.Abs(position.Z-Seat.Z)<1 &&
                (!HasComputer || V.Dot(delta,Seat-Monitor)>0);
            var across=new V(.996195f,-.087156f,0);
            return V.Dot(delta,across)*(this==Xray ? 1 : -1)>.20f &&
                delta.Length()<(this==Mri ? 2f : 1.65f) &&
                delta.Length()<position.DistanceTo(this==Xray ? Mri.Monitor : Xray.Monitor);
        }
    }

    internal sealed partial class HospitalPopulation
    {
        // Eclipse 1.6 interior monitor entities 1400, 1379, 1389 and 1369.
        internal Workstation NearbySeat(V position)
        {
            if(Workstation.Xray.Reachable(position)) return Workstation.Xray;
            if(Workstation.Mri.Reachable(position)) return Workstation.Mri;
            Workstation closest=null;
            float distance=1.45f;
            foreach(var p in places)
            {
                float range=position.DistanceTo(p.Pose);
                if(range>=distance || !ClinicSeating.Includes(p.Zone) || (p.Zone!="Doctor" && Assigned(p.Id))) continue;
                V monitor;
                switch(p.Id)
                {
                    case "Doctor-82-0": monitor=new V(-681.058f,349.498f,83.187f); break;
                    case "Doctor-88-0": monitor=new V(-696.068f,344.273f,83.187f); break;
                    case "Doctor-94-0": monitor=new V(-688.813f,351.485f,83.187f); break;
                    case "Doctor-605-0": monitor=new V(-696.607f,338.058f,83.187f); break;
                    default: monitor=V.Zero; break;
                }
                var station=new Workstation(p.Id,p.Pose,p.Heading,monitor,monitor==V.Zero ? null : AstraOsAppRegistry.Clinic);
                if(!station.Reachable(position)) continue;
                closest=station;
                distance=range;
            }
            return closest;
        }

        internal string PlayerSeat;
        internal bool Assigned(string id) => visits.Taken(id) || actors.Any(a=>a.Place.Id==id || a.Departing?.Id==id);
    }

    internal enum DesktopAction { None, Start, Disconnect, Exit, ChairMenu }

    internal sealed class AstraOsRuntime
    {
        const string Chair="PROP_HUMAN_SEAT_CHAIR";
        readonly HospitalPopulation hospital;
        readonly AstraOsRenderer renderer;
        readonly Action<string> log;
        Ped player;
        V origin;
        float heading;
        int since;
        bool seated, desktop, escapeHeld, backspaceHeld;
        Workstation station;
        internal bool Open => station!=null;
        internal string StationId => station?.Id;

        internal AstraOsRuntime(HospitalPopulation hospital,string root,HealthSettings settings,
            Func<LshpShift> shift,Action<StaffUniform> edit,Action<string> log,
            Func<ClinicView> clinicView,Func<string,DesktopAction> clinicAction)
        {
            this.hospital=hospital;
            this.log=log;
            renderer=new AstraOsRenderer(root,settings,shift,u=>{ Close(); edit(u); },clinicView,clinicAction);
        }

        internal bool Offer(Ped ped,Workstation target)
        {
            if(target==null || !target.Reachable(ped.Position)) return false;
            if(target.App==AstraOsAppRegistry.Clinic && hospital.Assigned(target.Id))
            {
                Screen.ShowHelpTextThisFrame("A doctor is using this chair.");
                return true;
            }
            Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ Sit down");
            if(!Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context)) return true;
            if(hospital.Assigned(target.Id) || World.GetNearbyPeds(target.Seat,1.3f)
                .Any(p=>p.Handle!=ped.Handle && p.Position.DistanceTo2D(target.Seat)<.5f))
            {
                Notification.PostTicker("Chair occupied.",false,false);
                return true;
            }
            origin=ped.Position;
            if(target.App==AstraOsAppRegistry.Clinic) hospital.ReleasePatient();
            heading=ped.Heading;
            player=ped;
            station=target;
            hospital.PlayerSeat=target.Id;
            log("AstraOS seating "+target.Id);
            since=Game.GameTime;
            var seat=target.Seat;
            Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION,ped.Handle,Chair,
                seat.X,seat.Y,seat.Z,target.Heading,-1,true,true);
            return true;
        }

        internal DesktopAction Tick(Ped ped,string patient=null,bool scanning=false,int progress=0,
            bool menuVisible=false,bool openComputer=false)
        {
            if(!Open || player.Handle!=ped.Handle || !hospital.Inside(ped) || !ped.IsOnFoot)
                return DesktopAction.Exit;
            bool clinic=station.App==AstraOsAppRegistry.Clinic;
            if(!menuVisible)
            {
                Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS,0);
                Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS,2);
            }
            bool escape=Game.IsKeyPressed(System.Windows.Forms.Keys.Escape);
            bool escapePressed=escape && !escapeHeld;
            escapeHeld=escape;
            bool backspace=Game.IsKeyPressed(System.Windows.Forms.Keys.Back);
            bool backspacePressed=backspace && !backspaceHeld;
            backspaceHeld=backspace;
            var pelvis=Function.Call<V>(Hash.GET_PED_BONE_COORDS,ped.Handle,(int)Bone.SkelPelvis,0f,0f,0f);
            bool aligned=Function.Call<bool>(Hash.IS_PED_USING_SCENARIO,ped.Handle,Chair) &&
                pelvis.DistanceTo(station.Seat)<.55f;
            if(!seated)
            {
                if(backspacePressed) return DesktopAction.Exit;
                int elapsed=Game.GameTime-since;
                if(aligned && elapsed>=450)
                {
                    seated=true;
                    return clinic ? DesktopAction.ChairMenu : DesktopAction.None;
                }
                else if(elapsed>3500)
                {
                    log("AstraOS seating timeout "+station.Id);
                    Notification.PostTicker("Could not sit in the chair.",false,false);
                    return DesktopAction.Exit;
                }
                else return DesktopAction.None;
            }
            if(!aligned) return DesktopAction.Exit;
            Function.Call(Hash.INVALIDATE_IDLE_CAM);
            if(menuVisible && !openComputer) return DesktopAction.None;
            try
            {
                if(!desktop)
                {
                    Function.Call(Hash.ENABLE_CONTROL_ACTION,0,(int)Control.LookLeftRight,true);
                    Function.Call(Hash.ENABLE_CONTROL_ACTION,0,(int)Control.LookUpDown,true);
                    const string standUp="[Backspace] Stand up";
                    Screen.ShowHelpTextThisFrame(clinic ? "~INPUT_CONTEXT~ Office menu~n~"+standUp : station.HasComputer
                        ? "~INPUT_CONTEXT~ Use computer~n~"+standUp : standUp);
                    if(backspacePressed ||
                        Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED,0,(int)Control.CursorCancel) ||
                        Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED,2,(int)Control.CursorCancel))
                        return DesktopAction.Exit;
                    if(!openComputer)
                    {
                        if(!station.HasComputer || !Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED,0,(int)Control.Context))
                            return DesktopAction.None;
                        if(clinic) return DesktopAction.ChairMenu;
                    }
                    if(!Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE,0xE228B050u))
                    {
                        Notification.PostTicker("Monitor unavailable.",false,false);
                        return DesktopAction.None;
                    }
                    renderer.Open(station.Id,station.App);
                    desktop=true;
                    log("AstraOS opened "+station.Id);
                }
                var action=escapePressed ? DesktopAction.Disconnect : renderer.Draw(patient,scanning,progress);
                if(action!=DesktopAction.Disconnect) return action;
                if(scanning) return DesktopAction.Exit;
                renderer.Suspend();
                desktop=false;
                return clinic ? DesktopAction.ChairMenu : DesktopAction.None;
            }
            catch(Exception error)
            {
                log("AstraOS display failed: "+error);
                Notification.PostTicker("Computer unavailable.",false,false);
                return DesktopAction.Exit;
            }
        }

        internal void Close()
        {
            if(!Open) return;
            var seat=station.Seat;
            station=null;
            seated=desktop=escapeHeld=backspaceHeld=false;
            hospital.PlayerSeat=null;
            renderer.Suspend();
            var ped=player;
            player=null;
            if(!ped.Exists() || ped.IsDead || ped.IsInVehicle() || ped.Position.DistanceTo(seat)>2.5f) return;
            Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,ped.Handle);
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,origin.X,origin.Y,origin.Z,true,true,true);
            ped.Heading=heading;
        }
    }
}
