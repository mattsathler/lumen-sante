using System;
using GTA;
using GTA.Native;
using GTA.UI;
using V = GTA.Math.Vector3;

namespace LumenSante.Runtime
{
    internal sealed class ImagingSession : IDisposable
    {
        enum Stage { Rising, Following, Ready, Approaching, Positioning, Console, Seating, Panel, Scanning, Complete, LeavingTable, Returning, Resting, Cancelled }
        sealed class Room
        {
            internal readonly string Kind, Title;
            internal readonly V Table, Gate, Console, Seat;
            internal readonly float Heading;
            internal readonly int Duration;
            internal Room(string kind,string title,V table,V gate,V console,V seat,float heading,int duration)
            {
                Kind=kind; Title=title; Table=table; Gate=gate; Console=console; Duration=duration;
                Seat=seat; Heading=heading;
            }
        }

        // Eclipse 1.6 MLO. Table is the pelvis target, gate is on the decoded pedestrian mesh.
        static readonly Room Xray=new Room("xray","X-ray",new V(-669.77f,336.182f,88.055f),
            new V(-670.85f,336.189f,87.01f),new V(-667.205f,334.731f,88.065f),
            new V(-666.095f,334.885f,87.612f),115f,5200);
        static readonly Room Mri=new Room("mri","MRI",new V(-661.332f,336.141f,87.95f),
            new V(-660.332f,336.141f,87.01f),new V(-664.208f,335.987f,88.065f),
            new V(-665.311f,336.740f,87.612f),225f,8000);
        static readonly Room[] Rooms={Xray,Mri};
        static readonly V Axis=new V(.087156f,.996195f,0);
        static readonly V Across=V.Cross(Axis,V.WorldUp);
        const string Dictionary=HospitalPopulation.LyingDictionary, Clip="body_search";
        readonly HospitalPopulation hospital;
        readonly Action<string> log;
        readonly Ped patient;
        readonly V origin, exit;
        readonly bool bed;
        internal readonly string Visit;
        Room room;
        Stage stage;
        int since, movedAt, nextRoute;
        V lastPosition, routeTarget, approach;
        bool disposed, requested, risingStarted;
        V? dismount;
        const string Chair="PROP_HUMAN_SEAT_CHAIR";
        Ped operatorPed;
        V standingPosition;
        float standingHeading;
        bool backHeld;
        string bedId;
        V bedGate, tableExitStart;
        internal string Kind => room?.Kind;
        internal bool Complete => stage==Stage.Complete;
        internal bool Escorting => stage==Stage.Rising || stage==Stage.Following || stage==Stage.Ready ||
            stage==Stage.LeavingTable || stage==Stage.Returning;

        readonly string name;
        readonly Interface.ImagingPanel panel;
        internal ImagingSession(HospitalPopulation hospital,string visit,Action<string> log,Interface.ImagingPanel panel)
        {
            this.panel=panel;
            this.hospital=hospital;
            this.log=log;
            Visit=visit;
            name=hospital.FullName(visit);
            patient=hospital.ImagingPatient(visit,out var gate,out bed);
            if(patient==null) throw new InvalidOperationException(name+" unavailable.");
            origin=patient.Position;
            exit=gate+V.WorldUp;
            if(bed && origin.DistanceTo(exit)>2.2f) throw new InvalidOperationException("Bed access blocked.");
            if(bed) dismount=exit;
            Enter(Stage.Rising);
        }

        void Enter(Stage next)
        {
            stage=next;
            since=Game.GameTime;
            log($"Imaging {Visit} {stage} {Kind}");
        }

        bool Cancel(string reason)
        {
            Enter(Stage.Cancelled);
            log("Imaging abort "+reason);
            Notification.PostTicker(reason.Contains(name) ? reason : name+" — "+reason,false,false);
            return false;
        }

        void Move(V p) => Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,patient.Handle,p.X,p.Y,p.Z,true,true,true);
        static float Ease(float t)
        {
            t=Math.Min(1f,Math.Max(0,t));
            return t*t*(3-2*t);
        }

        const float WalkingPace=1f;
        bool paceLimited;

        void Walk(V goal,float radius)
        {
            routeTarget=goal;
            nextRoute=Game.GameTime+1400;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD,patient.Handle,goal.X,goal.Y,goal.Z,
                WalkingPace,30000,radius,0,0f);
            Function.Call(Hash.SET_PED_MAX_MOVE_BLEND_RATIO,patient.Handle,WalkingPace);
            paceLimited=true;
        }

        static bool Prompt(string text)
        {
            Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ "+text+"~n~Backspace to cancel");
            return Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context);
        }

        internal void ResumeEscort()
        {
            if(!Complete) throw new InvalidOperationException("Scan still in progress.");
            LeaveConsole();
            tableExitStart=patient.Position;
            Function.Call(Hash.CLEAR_PED_TASKS,patient.Handle);
            room=null;
            Enter(Stage.LeavingTable);
        }

        void StartFollowing(int now)
        {
            patient.IsPositionFrozen=false;
            dismount=null;
            lastPosition=patient.Position;
            movedAt=nextRoute=now;
            routeTarget=V.Zero;
            Enter(Stage.Following);
        }

        bool AtConsole(V position)
        {
            // Both screens face the shared control booth between the two imaging rooms.
            var offset=position-room.Console;
            float depth=V.Dot(offset,Across)*(room==Xray ? 1 : -1);
            // The chair beside the MRI monitor narrows the accessible side of the desk.
            return depth>.20f && offset.Length()<(room==Mri ? 2f : 1.65f) &&
                offset.Length()<position.DistanceTo(room==Xray ? Mri.Console : Xray.Console);
        }

        void Sit(Ped player)
        {
            var seat=room.Seat;
            foreach(var other in World.GetNearbyPeds(seat,1.3f))
                if(other.Handle!=player.Handle && other.Position.DistanceTo2D(seat)<.5f)
                {
                    Notification.PostTicker("Chair occupied.",false,false);
                    return;
                }
            operatorPed=player;
            standingPosition=player.Position;
            standingHeading=player.Heading;
            panel.Close();
            // Place the operator at the seat without routing through the console furniture.
            const bool playIntro = true;
            const bool warp = true;
            Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION,player.Handle,Chair,
                seat.X,seat.Y,seat.Z,room.Heading,-1,playIntro,warp);
            Enter(Stage.Seating);
        }

        void LeaveConsole()
        {
            var player=operatorPed;
            operatorPed=null;
            if(player==null || !player.Exists() || player.IsDead || player.IsInVehicle()) return;
            if(player.Position.DistanceTo(room.Seat)>2.5f) return;
            Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,player.Handle);
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,player.Handle,
                standingPosition.X,standingPosition.Y,standingPosition.Z,true,true,true);
            player.Heading=standingHeading;
        }

        bool Operate(Ped player,int elapsed)
        {
            if(operatorPed?.Handle!=player.Handle) return Cancel("Operator unavailable.");
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS,0);
            bool usingChair=Function.Call<bool>(Hash.IS_PED_USING_SCENARIO,player.Handle,Chair);
            var pelvis=Function.Call<V>(Hash.GET_PED_BONE_COORDS,player.Handle,(int)Bone.SkelPelvis,0f,0f,0f);
            float seatDistance=pelvis.DistanceTo(room.Seat);
            bool seated=usingChair && seatDistance<.55f;
            if(stage==Stage.Seating)
            {
                if(seated && elapsed>=450) Enter(Stage.Panel);
                else if(elapsed>3500)
                {
                    log($"Imaging {Kind} seating timeout: usingChair={usingChair}, pelvisDistance={seatDistance:F3} m, elapsed={elapsed} ms");
                    return Cancel("Could not sit in the chair.");
                }
                return true;
            }
            if(!seated) return Cancel("You left the chair.");
            var mode=room==Xray ? Interface.ImagingMode.Xray : Interface.ImagingMode.Mri;
            if(panel.CancelSource != null)
            {
                log($"Imaging {Kind} cancelled by {panel.CancelSource} during {stage}");
                return Cancel("Scan cancelled.");
            }
            if(stage==Stage.Panel)
            {
                if(panel.Draw(name,mode,false,0)) Enter(Stage.Scanning);
                return true;
            }
            panel.Draw(name,mode,true,elapsed*100/room.Duration);
            Sweep(Math.Min(1f,elapsed/(float)room.Duration));
            if(elapsed>=room.Duration) Enter(Stage.Complete);
            return true;
        }

        bool Follow(Ped player,ClinicalCareer career,int now,bool phoneOpen)
        {
            var pos=player.Position;
            var p=patient.Position;
            var gap=pos.DistanceTo(p);
            if(gap<2.2f || p.DistanceTo(lastPosition)>.35f)
            {
                lastPosition=p;
                movedAt=now;
            }
            if(now-movedAt>15000) return Cancel(name+" lost the route. Referral cancelled.");
            if(gap>1.45f && now>=nextRoute && (pos.DistanceTo(routeTarget)>.65f || now>=nextRoute+2500))
                Walk(pos-V.WorldUp,.85f);

            // The phone owns input, but the escort still needs navigation and patient checks.
            if(phoneOpen) return true;
            if(hospital.FindReturnBed(Visit,pos,out bedId,out bedGate))
            {
                if(Prompt("Lay "+name+" in bed"))
                {
                    log($"Imaging {Visit} bed={bedId} patientDistance={p.DistanceTo(bedGate+V.WorldUp):F2}");
                    Walk(bedGate,.22f);
                    Enter(Stage.Returning);
                }
                return true;
            }
            Room near=null;
            foreach(var candidate in Rooms)
            {
                if(!career.CanImage(candidate.Kind,Visit)) continue;
                var gate=candidate.Gate+V.WorldUp;
                if(pos.DistanceTo(gate)<1.85f && p.DistanceTo(gate)<2.45f && gap<2.6f) near=candidate;
            }
            if(near==null)
            {
                if(stage==Stage.Ready) Enter(Stage.Following);
                Screen.ShowHelpTextThisFrame("Lead "+name+" to a free bed or an exam room.");
                return true;
            }
            if(stage!=Stage.Ready) Enter(Stage.Ready);
            if(!Prompt("Position "+name)) return true;
            room=near;
            if(!requested)
            {
                Function.Call(Hash.REQUEST_ANIM_DICT,Dictionary);
                requested=true;
            }
            Walk(room.Gate,.22f);
            Enter(Stage.Approaching);
            return true;
        }

        V BonePoint(Bone bone) => Function.Call<V>(Hash.GET_PED_BONE_COORDS,patient.Handle,(int)bone,0f,0f,0f);

        bool Position(int elapsed)
        {
            bool playing=Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM,patient.Handle,Dictionary,Clip,3);
            if(!playing) return elapsed<900 || Cancel("Could not position "+name+".");
            var pelvis=BonePoint(Bone.SkelPelvis);
            var direction=BonePoint(Bone.SkelHead)-pelvis;
            var delta=(float)(Math.Atan2(-direction.X,direction.Y)*180/Math.PI);
            float correction=(-5f-delta+540f)%360f-180f;
            if(elapsed>450 && direction.LengthSquared()>.04f)
                patient.Heading+=Math.Max(-8f,Math.Min(8f,correction));
            var target=patient.Position+room.Table-pelvis;
            if(target.DistanceTo(room.Table)>1.2f) return Cancel("Invalid table position.");
            Move(approach+(target-approach)*Ease(elapsed/1450f));
            if(elapsed>1700 && pelvis.DistanceTo(room.Table)<.07f && direction.LengthSquared()>.04f && Math.Abs(correction)<4)
                Enter(Stage.Console);
            else if(elapsed>3500) return Cancel("Could not align "+name+" on the table.");
            return true;
        }

        // The MLO has static rails and a carriage wider than the lower bore.
        // Draw the field and console feedback per frame without moving the map or the patient.
        void Sweep(float progress)
        {
            float travel=room==Xray ? Ease(progress) : Ease(1-Math.Abs(2*progress-1));
            var center=room.Table+Axis*(travel*1.48f-.78f)+V.WorldUp*.20f;
            int red=room==Xray ? 35 : 128;
            for(int i=0;i<5;i++)
            {
                var a=center+Axis*(i*.012f)-Across*.31f;
                var b=a+Across*.62f;
                Function.Call(Hash.DRAW_LINE,a.X,a.Y,a.Z,b.X,b.Y,b.Z,red,215,255,220);
            }
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE,center.X,center.Y,center.Z+.15f,red,190,255,.75f,2f);
            var monitor=room.Console;
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE,monitor.X,monitor.Y,monitor.Z,red,190,255,.55f,1.3f);
        }

        internal bool Update(Ped player,ClinicalCareer career,bool phoneOpen)
        {
            int now=Game.GameTime, elapsed=now-since;
            bool back=Game.IsKeyPressed(System.Windows.Forms.Keys.Back);
            if(!phoneOpen && back && !backHeld) return Cancel("Referral cancelled.");
            backHeld=back;
            if(career.Shift==null || !player.IsOnFoot || !hospital.Inside(player) ||
                hospital.ImagingPatient(Visit,out _,out _)?.Handle!=patient.Handle ||
                player.Position.DistanceTo(patient.Position)>24f || patient.IsInVehicle() || patient.IsRagdoll)
                return Cancel(name+" unavailable or too far away.");
            if(room!=null && (!career.CanImage(room.Kind,Visit) || player.Position.DistanceTo(room.Table)>8f ||
                Math.Abs(player.Position.Z-room.Table.Z)>1.6f ||
                patient.Position.DistanceTo(room.Table)>4f)) return Cancel("Scan interrupted. Check the room.");
            switch(stage)
            {
                case Stage.Rising:
                    if(!risingStarted)
                    {
                        Function.Call(Hash.CLEAR_PED_TASKS,patient.Handle);
                        risingStarted=true;
                    }
                    if(bed) Move(origin+(exit-origin)*Ease(elapsed/1200f));
                    if(elapsed<1200) return true;
                    StartFollowing(now);
                    return true;
                case Stage.LeavingTable:
                    Move(tableExitStart+(approach-tableExitStart)*Ease(elapsed/1100f));
                    if(elapsed>=1100) StartFollowing(now);
                    return true;
                case Stage.Returning:
                    if(elapsed>30000) return Cancel(name+" could not reach the bed.");
                    Screen.ShowHelpTextThisFrame("Keep the bedside clear for "+name+".");
                    if(patient.Position.DistanceTo(bedGate+V.WorldUp)>.50f) return true;
                    if(!hospital.SettleAtBed(Visit,bedId)) return true;
                    Enter(Stage.Resting);
                    return false;
                case Stage.Following:
                case Stage.Ready:
                    return Follow(player,career,now,phoneOpen);
                case Stage.Approaching:
                    Screen.ShowHelpTextThisFrame("Keep clear of the table for "+room.Title+".~n~Backspace to cancel");
                    if(!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,Dictionary))
                        return elapsed<5000 || Cancel("Could not load scan animation.");
                    if(elapsed>14000) return Cancel(name+" could not reach the table.");
                    if(patient.Position.DistanceTo(room.Gate+V.WorldUp)>.50f) return true;
                    approach=patient.Position;
                    dismount=approach;
                    Function.Call(Hash.CLEAR_PED_TASKS,patient.Handle);
                    patient.IsPositionFrozen=true;
                    Function.Call(Hash.TASK_PLAY_ANIM,patient.Handle,Dictionary,Clip,2f,-2f,-1,1,0f,false,false,false);
                    Enter(Stage.Positioning);
                    return true;
                case Stage.Positioning: return Position(elapsed);
                case Stage.Console:
                case Stage.Seating:
                case Stage.Panel:
                case Stage.Scanning:
                    if(!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM,patient.Handle,Dictionary,Clip,3) ||
                        BonePoint(Bone.SkelPelvis).DistanceTo(room.Table)>.15f)
                        return Cancel(name+" moved out of position.");
                    if(stage==Stage.Console)
                    {
                        if(AtConsole(player.Position) && Prompt("Sit down • "+room.Title)) Sit(player);
                        return true;
                    }
                    return Operate(player,elapsed);
                default: return false;
            }
        }

        public void Dispose()
        {
            panel.Close();
            if(disposed) return;
            disposed=true;
            try
            {
                if(stage==Stage.Resting) return;
                if(stage!=Stage.Complete && stage!=Stage.Cancelled) Enter(Stage.Cancelled);
                try { LeaveConsole(); }
                finally { hospital.ReturnFromImaging(Visit,dismount); }
            }
            finally
            {
                if(paceLimited && patient.Exists())
                    Function.Call(Hash.SET_PED_MAX_MOVE_BLEND_RATIO,patient.Handle,3f);
                if(requested && !hospital.UsesAnimation(Dictionary)) Function.Call(Hash.REMOVE_ANIM_DICT,Dictionary);
            }
        }
    }
}
