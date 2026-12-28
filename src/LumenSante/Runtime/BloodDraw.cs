using System;
using GTA;
using GTA.Native;
using GTA.UI;
using V = GTA.Math.Vector3;

namespace LumenSante.Runtime
{
    internal sealed class BloodDraw : IDisposable
    {
        const string Sit = "anim@amb@business@bgen@bgen_no_work@", Idle = "sit_phone_phoneputdown_idle_nowork";
        const string Rest = "anim@gangops@morgue@table@", Lie = "body_search";
        const string Edge="switch@michael@sitting", EdgeIdle="idle";
        const string Attend="amb@medic@standing@tendtodead@idle_a", AttendClip="idle_a";
        readonly HospitalPopulation hospital;
        readonly V side, home, seat, approach;
        readonly float heading, turn;
        readonly Ped doctor;
        internal readonly Ped Patient;
        internal readonly string Place;
        readonly Action<string> log;
        readonly bool lying;
        readonly int started;
        V support;
        bool supported;
        readonly Model syringeModel=new Model("ls_syringe"), pistonModel=new Model("ls_piston");
        readonly bool requested;
        Prop body, piston;
        V origin;
        uint previousWeapon;
        bool standing, holstered;
        readonly bool attendRequested;
        bool attendStarted, attendChecked;
        float doctorHeading, doctorTurn;
        int camera, seatedAt, lockedAt;
        bool changed, disposed;
        Syringe instrument;
        internal bool Complete => instrument?.Complete == true;

        static bool Playing(Ped p,string dict,string clip) =>
            Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM,p.Handle,dict,clip,3);
        V PatientBone(Bone bone) => Function.Call<V>(Hash.GET_PED_BONE_COORDS,Patient.Handle,(int)bone,0f,0f,0f);

        // Mirror only the reference for the camera and hand support, never the player or bed.
        static V LeftApproach(V player,V seat,V facing)
        {
            var right=V.Cross(facing,V.WorldUp);
            float lateral=V.Dot(player-seat,right);
            return player-right*(2f*Math.Max(0f,lateral));
        }

        // Estimate the exposed surface below the crease, outside both bent arm segments.
        static V PuncturePoint(V shoulder,V joint,V hand,V facing,out V outward)
        {
            var forearm=hand-joint;
            var along=forearm;
            along.Normalize();
            var view=facing+V.WorldUp*.55f;
            outward=view-along*V.Dot(view,along);
            if(outward.LengthSquared()<.01f)
                outward=V.WorldUp-along*along.Z;
            outward.Normalize();
            // Estimate bare skin near the crease, scaling the radius with the rig.
            float radius=Math.Max(.031f,Math.Min(.039f,forearm.Length()*.13f));
            var center=joint+forearm*.14f;
            var point=center+outward*radius;
            var upper=shoulder-joint;
            var nearest=joint+upper*Math.Max(0f,Math.Min(1f,
                V.Dot(point-joint,upper)/Math.Max(.0001f,upper.LengthSquared())));
            var clearance=point-nearest;
            float upperRadius=radius+.003f;
            if(clearance.LengthSquared()<upperRadius*upperRadius)
            {
                if(clearance.LengthSquared()<.0001f) clearance=facing;
                clearance.Normalize();
                point=nearest+clearance*upperRadius;
                outward=point-center;
                outward.Normalize();
            }
            return point;
        }

        internal static BloodDraw Start(Ped doctor,Ped patient,string scene,string place,Action<string> log,HospitalPopulation hospital)
        {
            if(patient==null || (scene!="Bed" && scene!="RaisedBed") ||
                !Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING) ||
                doctor.Position.DistanceTo(patient.Position)>1.6f) return null;
            bool lying=Playing(patient,Rest,Lie);
            if(!lying && !Playing(patient,Sit,Idle)) return null;
            return new BloodDraw(doctor,patient,lying,place,log,hospital);
        }

        BloodDraw(Ped player,Ped patient,bool bed,string place,Action<string> logger,HospitalPopulation hospital)
        {
            doctor=player;
            Patient=patient;
            Place=place;
            log=logger;
            lying=bed;
            started=Game.GameTime;
            origin=doctor.Position;
            this.hospital=hospital;
            home=patient.Position;
            side=hospital.BedSide(origin,out seat);
            heading=patient.Heading;
            turn=((float)(Math.Atan2(-side.X,side.Y)*180/Math.PI)-heading+540)%360-180;
            approach=LeftApproach(origin,seat,side);
            log($"Blood start {Place} lying={lying} arm=left model={patient.Model.Hash:X8}");
            bool barrel=syringeModel.IsInCdImage, plunger=pistonModel.IsInCdImage;
            log($"Blood models ls_syringe={barrel} ls_piston={plunger}");
            requested=barrel && plunger;
            if(requested)
            {
                pistonModel.Request();
                syringeModel.Request();
            }
            Function.Call(Hash.REQUEST_ANIM_DICT,Edge);
            if(Function.Call<bool>(Hash.DOES_ANIM_DICT_EXIST,Attend))
            {
                Function.Call(Hash.REQUEST_ANIM_DICT,Attend);
                attendRequested=true;
            }
        }

        void Pose(string dict,string clip) =>
            Function.Call(Hash.TASK_PLAY_ANIM,Patient.Handle,dict,clip,1.25f,-1.25f,-1,1,0f,false,false,false);

        void SetRoot(V root,float yaw)
        {
            Patient.Heading=yaw;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,Patient.Handle,root.X,root.Y,root.Z,true,true,true);
        }

        void Restore()
        {
            var root=Patient.Position;
            float yaw=Patient.Heading;
            int start=Game.GameTime;
            Pose(lying?Rest:Sit,lying?Lie:Idle);
            hospital.ReturnToBed(Patient,now=>
            {
                if(!Patient.Exists() || Patient.IsDead) return true;
                float t=Math.Min(1f,(now-start)/950f);
                float w=t*t*(3-2*t);
                SetRoot(root+(home-root)*w,yaw+((heading-yaw+540)%360-180)*w);
                return t>=1;
            });
        }

        void SupportLeftArm()
        {
            Function.Call(Hash.SET_PED_CAN_ARM_IK,Patient.Handle,true);
            Function.Call(Hash.SET_PED_CAN_TORSO_IK,Patient.Handle,true);
            Patient.SetIKTarget(IKPart.ArmLeft,support,IKTargetFlags.ArmTargetWrtHandBone,150,300);
        }

        void StandAtBed()
        {
            previousWeapon=Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON,doctor.Handle);
            if(previousWeapon!=0 && previousWeapon!=(uint)WeaponHash.Unarmed)
            {
                Function.Call(Hash.SET_CURRENT_PED_WEAPON,doctor.Handle,(uint)WeaponHash.Unarmed,true);
                holstered=true;
            }
            Function.Call(Hash.TASK_STAND_STILL,doctor.Handle,-1);
            standing=true;
            doctorHeading=doctor.Heading;
            var toward=seat-doctor.Position;
            if(toward.X*toward.X+toward.Y*toward.Y>.01f)
                doctorTurn=((float)(Math.Atan2(-toward.X,toward.Y)*180/Math.PI)-doctorHeading+540)%360-180;
        }

        void PrepareDoctor(int elapsed)
        {
            if(attendChecked) return;
            if(attendStarted)
            {
                bool playing=Playing(doctor,Attend,AttendClip);
                if(!playing && elapsed<1550) return;
                attendChecked=true;
                log($"Blood prep {Place} medic={Attend}/{AttendClip} playing={playing}");
                return;
            }
            float t=Math.Min(1f,elapsed/450f);
            doctor.Heading=doctorHeading+doctorTurn*t*t*(3-2*t);
            if(t<1) return;
            // Use the existing seating interval, even if the optional clip never loads.
            if(!attendRequested || elapsed>=1200)
            {
                attendChecked=true;
                log("Blood prep "+Place+" medic animation unavailable");
                return;
            }
            if(!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,Attend)) return;
            const int upperBodySecondary=16|32;
            Function.Call(Hash.TASK_PLAY_ANIM,doctor.Handle,Attend,AttendClip,4f,-4f,
                2250-elapsed,upperBodySecondary,0f,false,false,false);
            attendStarted=true;
        }

        internal bool Update(Ped player,string name)
        {
            int now=Game.GameTime;
            if(player.Handle!=doctor.Handle || (instrument!=null && origin.DistanceTo(player.Position)>.25f) ||
                Patient.Position.DistanceTo(home)>1.6f || Game.IsKeyPressed(System.Windows.Forms.Keys.Back)) return false;
            if(!changed)
            {
                if(now-started>4000) return Fail("sit streaming");
                if(!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,Edge)) return true;
                StandAtBed();
                Pose(Edge,EdgeIdle);
                changed=true;
            }
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS,0);
            if(!Playing(Patient,Edge,EdgeIdle))
                return seatedAt==0 && now-started<5500 || Fail("sit interrupted");
            if(seatedAt==0) seatedAt=now;
            PrepareDoctor(now-seatedAt);
            const int settle=1550;
            if(now-seatedAt<settle)
            {
                float t=Math.Min(1f,(now-seatedAt)/1250f);
                float w=t*t*(3-2*t);
                // Compensate for the clip's pelvis offset as it blends in.
                var target=Patient.Position+seat-PatientBone(Bone.SkelPelvis);
                SetRoot(home+(target-home)*w,heading+turn*w);
                return true;
            }
            if(!supported)
            {
                var shoulder=PatientBone(Bone.SkelLeftUpperArm);
                var toward=approach-shoulder;
                toward.Z=0;
                if(toward.LengthSquared()<.001f) toward=Patient.ForwardVector;
                toward.Normalize();
                support=shoulder+toward*.505f-V.WorldUp*.225f;
                log($"Blood edge {Place} pelvisError={PatientBone(Bone.SkelPelvis).DistanceTo(seat):F3} heading={Patient.Heading:F1}");
                supported=true;
            }
            SupportLeftArm();
            if(now-seatedAt<settle+850) return true;

            var joint=PatientBone(Bone.SkelLeftForearm);
            var hand=PatientBone(Bone.SkelLeftHand);
            var elbow=PuncturePoint(PatientBone(Bone.SkelLeftUpperArm),joint,hand,side,out var outward);
            if(instrument==null)
            {
                bool native=requested && syringeModel.IsLoaded && pistonModel.IsLoaded;
                if(requested && !native && now-started<5500) return true;
                origin=doctor.Position;
                var front=elbow-approach;
                front.Z=0;
                if(front.LengthSquared()<.001f) front=side*(-1f);
                front.Normalize();
                front=front*.4f-side*.6f;
                front.Normalize();
                var right=V.Cross(front,V.WorldUp);
                var look=front*Syringe.CosPitch-V.WorldUp*Syringe.SinPitch;
                var up=V.Cross(right,look);
                var eye=elbow-right*.085f-up*.034f-look*Syringe.Range;
                camera=Function.Call<int>(Hash.CREATE_CAM,"DEFAULT_SCRIPTED_CAMERA",true);
                if(!Function.Call<bool>(Hash.DOES_CAM_EXIST,camera)) return Fail("camera");
                Function.Call(Hash.SET_CAM_COORD,camera,eye.X,eye.Y,eye.Z);
                Function.Call(Hash.SET_CAM_ROT,camera,-Syringe.Pitch,0f,(float)(Math.Atan2(-front.X,front.Y)*180/Math.PI),2);
                Function.Call(Hash.SET_CAM_FOV,camera,Syringe.Fov);
                Function.Call(Hash.SET_CAM_NEAR_CLIP,camera,.015f);
                Function.Call(Hash.RENDER_SCRIPT_CAMS,true,true,450,true,false);
                if(native)
                {
                    body=CreatePart(syringeModel,elbow);
                    if(body==null) return Fail("syringe creation");
                    piston=CreatePart(pistonModel,elbow);
                    if(piston==null) return Fail("piston creation");
                }
                instrument=new Syringe(right,front,elbow,eye,body,piston,outward);
                log($"Blood syringe {Place} articulated=True renderer={(native?"YDR":"embedded")} control=mouse");
                lockedAt=now;
            }
            if(!Function.Call<bool>(Hash.DOES_CAM_EXIST,camera) || elbow.DistanceTo(instrument.InitialTarget)>.075f)
                return Fail("pose/camera lost");
            if(body!=null && (!body.Exists() || !piston.Exists())) return Fail("syringe lost");
            // Frame-local only: orbiting near the player must not obscure the needle.
            Function.Call(Hash.SET_ENTITY_LOCALLY_INVISIBLE,doctor.Handle);
            instrument.Align(elbow);
            if(now-lockedAt>=450)
            {
                instrument.Update(camera,name);
            }
            instrument.Render();
            return true;
        }

        static Prop CreatePart(Model model,V position)
        {
            var part=World.CreatePropNoOffset(model,position,false);
            if(part==null || !part.Exists()) return null;
            try
            {
                Function.Call(Hash.SET_ENTITY_COLLISION,part.Handle,false,false);
                Function.Call(Hash.FREEZE_ENTITY_POSITION,part.Handle,true);
                return part;
            }
            catch { part.Delete(); throw; }
        }

        bool Fail(string reason)
        {
            log("Blood abort "+Place+" "+reason);
            Notification.PostTicker("Collection interrupted. Try another position.",false,false);
            return false;
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            void Clean(Action action)
            {
                try { action(); } catch(Exception e) { log("Blood cleanup "+e.Message); }
            }
            if(piston!=null) Clean(()=>{ if(piston.Exists()) piston.Delete(); });
            if(body!=null) Clean(()=>{ if(body.Exists()) body.Delete(); });
            if(requested)
            {
                Clean(()=>pistonModel.MarkAsNoLongerNeeded());
                Clean(()=>syringeModel.MarkAsNoLongerNeeded());
            }
            if(camera!=0)
            {
                Clean(()=>Function.Call(Hash.RENDER_SCRIPT_CAMS,false,true,350,true,false));
                Clean(()=>Function.Call(Hash.DESTROY_CAM,camera,false));
            }
            if(doctor.Exists() && !doctor.IsDead)
            {
                if(attendStarted) Clean(()=>Function.Call(Hash.STOP_ANIM_TASK,doctor.Handle,Attend,AttendClip,4f));
                if(standing) Clean(()=>Function.Call(Hash.CLEAR_PED_TASKS,doctor.Handle));
                if(holstered) Clean(()=>
                {
                    if(Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON,doctor.Handle)==(uint)WeaponHash.Unarmed &&
                        Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON,doctor.Handle,previousWeapon,false))
                        Function.Call(Hash.SET_CURRENT_PED_WEAPON,doctor.Handle,previousWeapon,true);
                });
            }
            if(changed && Patient.Exists() && !Patient.IsDead) Clean(Restore);
            if(attendRequested) Clean(()=>Function.Call(Hash.REMOVE_ANIM_DICT,Attend));
            Clean(()=>Function.Call(Hash.REMOVE_ANIM_DICT,Edge));
            log($"Blood exit {Place} complete={Complete}");
        }
    }
}
