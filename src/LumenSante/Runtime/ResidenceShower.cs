using System;
using GTA;
using GTA.Math;
using GTA.Native;
using LumenSante.Characters;
using Keys = System.Windows.Forms.Keys;

namespace LumenSante.Runtime
{
    internal sealed class ShowerDoor
    {
        static readonly string[] Models = { "p_mp_showerdoor_s", "apa_p_mp_h_showerdoor_s", "ex_p_mp_h_showerdoor_s" };
        int lastSearch;
        bool searched;
        internal int Handle { get; private set; }
        internal void Reset() { searched=false; Handle=0; }

        internal bool Near(Ped ped, string layout, Action<string> log)
        {
            if (layout!="mid" && layout!="low" && layout!="high") return false;
            var position=ped.Position;
            if (Handle==0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST,Handle))
            {
                if (searched && unchecked(Game.GameTime-lastSearch)<600) return false;
                lastSearch=Game.GameTime;
                foreach (var model in Models)
                {
                    int hash=Function.Call<int>(Hash.GET_HASH_KEY,model);
                    Handle=Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE,position.X,position.Y,position.Z,
                        18f,hash,false,false,false);
                    if (Handle==0) continue;
                    log($"Shower {layout}: {model} found at {Function.Call<Vector3>(Hash.GET_ENTITY_COORDS,Handle,true)}.");
                    break;
                }
                if (!searched && Handle==0) log($"Shower {layout}: waiting for shower door at {position}.");
                searched=true;
                if (Handle==0) return false;
            }
            var door=Function.Call<Vector3>(Hash.GET_ENTITY_COORDS,Handle,true);
            if (!ShowerSequence.InReach(position.X-door.X,position.Y-door.Y,position.Z-door.Z)) return false;
            int room=Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY,Handle);
            int current=Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY,ped.Handle);
            return room==0 || current==0 || room==current;
        }
    }

    internal sealed class ResidenceShower
    {
        readonly Ped ped;
        readonly int door;
        readonly uint model;
        readonly bool female;
        readonly Action<string> log;
        readonly string dictionary, clip, layout, home, root;
        readonly float[] showerPoint;
        readonly ShowerCalibration calibration=new ShowerCalibration();
        static readonly int[] PadKeys={5,0,4,6,8,2,7,9};
        Vector3 right,forward,offset;
        internal bool Calibrating => calibration.Active;

        CharacterAppearance saved;
        Vector3 anchor, rotation, center, actorCenter;
        const string ShowerFx="scr_mp_house";
        float actorHeading;
        int camera=-1;
        bool rendering;
        int scene=-1, water, steam, sound=-1;
        bool requested;
        int sceneStart;
        internal bool Started => saved!=null;
        internal bool SameActor => ped.Exists() && (uint)ped.Model.Hash==model;

        internal ResidenceShower(Ped ped, int door, string layout, string home, string root, Action<string> log,float[] showerPoint)
        {
            this.showerPoint=showerPoint;
            this.home=home;
            this.root=root;
            this.layout=layout;
            this.ped=ped;
            this.door=door;
            this.log=log;
            model=(uint)ped.Model.Hash;
            female=model==NativeCharacterAppearance.Model(true);
            dictionary=female ? "mp_safehouseshower@female@" : "mp_safehouseshower@male@";
            clip=female ? "shower_idle_a" : "male_shower_idle_a";
        }

        void ChangeClothes()
        {
            var outfit=CharacterAppearance.Create(female);
            outfit.Clothing[3]=15;
            outfit.Clothing[4]=female ? 15 : 14;
            outfit.Clothing[6]=female ? 35 : 34;
            outfit.Clothing[8]=15;
            outfit.Clothing[11]=15;
            for (int i=1;i<=11;i++)
                if (i!=2 && !Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID,ped.Handle,i,outfit.Clothing[i],0))
                    throw new InvalidOperationException("Unavailable swimwear component "+i);
            saved=DutyClothes.Capture(ped.Handle,female);
            DutyClothes.Apply(ped.Handle,outfit);
        }

        void StartWash()
        {
            sceneStart=Game.GameTime;
            scene=Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE,anchor.X,anchor.Y,anchor.Z,0f,0f,actorHeading,2);
            if (scene<0) throw new InvalidOperationException("Cannot create shower scene");
            Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED,scene,true);
            Function.Call(Hash.TASK_SYNCHRONIZED_SCENE,ped.Handle,scene,dictionary,clip,1000f,-8f,1,0,1000f,0);
            log($"Shower {clip}, scene {scene}, anchor {anchor}, heading {actorHeading}.");
        }

        int Effect(string name, Vector3 p, float pitch)
        {
            Function.Call(Hash.USE_PARTICLE_FX_ASSET,ShowerFx);
            return Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD,name,p.X,p.Y,p.Z,pitch,0f,rotation.Z,
                1f,false,false,false,false);
        }

        void AlignScene()
        {
            if (layout=="high" || layout=="stilt")
            {
                AlignApartment();
                return;
            }
            var closedDoor=Function.Call<Vector3>(Hash.GET_ENTITY_COORDS,door,true);
            rotation=Function.Call<Vector3>(Hash.GET_ENTITY_ROTATION,door,2);
            center=Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION,dictionary,clip,
                closedDoor.X,closedDoor.Y,closedDoor.Z,0f,0f,rotation.Z,0f,2);
            if (center.DistanceTo(closedDoor)>3f) throw new InvalidOperationException("Invalid shower position");
            float correction=ShowerSequence.HeightCorrection(layout,center.Z);
            actorHeading=ShowerSequence.ActorHeading(layout,rotation.Z);
            var pivot=ShowerSequence.RotateAroundTray(layout,closedDoor.X,closedDoor.Y,center.X,center.Y);
            center.Z+=correction;
            // The particles stay at the original fixture while the camera frames the calibrated actor.
            var savedOffset=ShowerSequence.ActorOffset(layout,center.X,center.Y);
            var shift=new Vector3(savedOffset.X,savedOffset.Y,0f);
            actorCenter=center+shift;
            anchor=new Vector3(pivot.X,pivot.Y,closedDoor.Z+correction)+shift;
            log($"Shower {layout} door {closedDoor}, height correction {correction}, idle {actorCenter}.");
        }

        void AlignApartment()
        {
            // Reconstruct the scene origin from the standing point for each character's clip.
            if (showerPoint!=null)
            {
                center=new Vector3(showerPoint[0],showerPoint[1],showerPoint[2]);
                rotation=new Vector3(0f,0f,showerPoint[3]);
            }
            else
            {
                var hinge=Function.Call<Vector3>(Hash.GET_ENTITY_COORDS,door,true);
                var yaw=Function.Call<float>(Hash.GET_ENTITY_HEADING,door);
                center=Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION,dictionary,clip,
                    hinge.X,hinge.Y,hinge.Z,0f,0f,yaw,0f,2);
                center.Z=ped.Position.Z;
                if (center.DistanceTo(hinge)>2.5f) throw new InvalidOperationException("Invalid apartment shower position");
                rotation=new Vector3(0f,0f,yaw+180f);
            }
            actorCenter=center;
            var initial=Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION,dictionary,clip,
                0f,0f,0f,0f,0f,0f,0f,2);
            actorHeading=rotation.Z-initial.Z;
            var delta=Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION,dictionary,clip,
                0f,0f,0f,0f,0f,actorHeading,0f,2);
            if (delta.Length()>3f) throw new InvalidOperationException("Invalid shower animation offset");
            anchor=center-delta;
            log($"Residence {layout} shower center {center}, facing {rotation.Z}.");
        }

        void StartCamera()
        {
            if (!Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING)) throw new InvalidOperationException("Camera busy");
            camera=Function.Call<int>(Hash.CREATE_CAM,"DEFAULT_SCRIPTED_CAMERA",false);
            if (!Function.Call<bool>(Hash.DOES_CAM_EXIST,camera)) throw new InvalidOperationException("Shower camera unavailable");
            var target=actorCenter+Vector3.WorldUp*ShowerSequence.CameraHeight;
            var eye=layout=="mid" ? new Vector3(target.X,target.Y+1.35f,target.Z)
                                  : new Vector3(257.0706f,-999.8622f,target.Z);
            if (layout=="high" || layout=="stilt") eye=target-ShowerForward()*1.15f;
            forward=new Vector3(target.X-eye.X,target.Y-eye.Y,0f);
            forward.Normalize();
            right=new Vector3(forward.Y,-forward.X,0f);
            Function.Call(Hash.SET_CAM_COORD,camera,eye.X,eye.Y,eye.Z);
            Function.Call(Hash.POINT_CAM_AT_COORD,camera,target.X,target.Y,target.Z);
            Function.Call(Hash.SET_CAM_FOV,camera,ShowerSequence.WashFov(eye.DistanceTo(target)));
            Function.Call(Hash.SET_CAM_NEAR_CLIP,camera,.04f);
            Function.Call(Hash.SET_CAM_ACTIVE,camera,true);
            rendering=true;
            Function.Call(Hash.RENDER_SCRIPT_CAMS,true,false,0,true,false);
        }

        Vector3 ShowerForward() => Quaternion.RotationAxis(Vector3.WorldUp,rotation.Z*(float)Math.PI/180f)*Vector3.WorldNorth;

        void StartWater()
        {
            var nozzle=center-ShowerForward()*ShowerSequence.NozzleOffset(layout);
            nozzle.Z=center.Z+1.25f;
            water=Effect("ent_amb_shower",nozzle,-45f);
            steam=Effect("ent_amb_shower_steam",center-Vector3.WorldUp*.92f,0f);
            sound=Function.Call<int>(Hash.GET_SOUND_ID);
            if (sound>=0) Function.Call(Hash.PLAY_SOUND_FROM_ENTITY,sound,"MP_APARTMENT_SHOWER_MASTER",ped.Handle,0,false,0);
            log($"Shower water at {nozzle}, water={water}, steam={steam}, sound={sound}.");
        }

        void StopWater(Action<Action> safe)
        {
            if (water!=0) safe(()=>Function.Call(Hash.STOP_PARTICLE_FX_LOOPED,water,false));
            if (steam!=0) safe(()=>Function.Call(Hash.STOP_PARTICLE_FX_LOOPED,steam,false));
            if (sound>=0)
            {
                safe(()=>Function.Call(Hash.STOP_SOUND,sound));
                safe(()=>Function.Call(Hash.RELEASE_SOUND_ID,sound));
            }
            water=steam=0;
            sound=-1;
        }

        static string Coordinates(Vector3 p) => FormattableString.Invariant($"({p.X:F5},{p.Y:F5},{p.Z:F5})");

        void AdjustPosition()
        {
            int key=-1;
            foreach (int n in PadKeys)
                if (Game.IsKeyPressed((Keys)((int)Keys.NumPad0+n))) { key=n; break; }
            bool wasCalibrating=Calibrating;
            if (!calibration.Press(key,Game.GameTime)) return;
            // Calibration allows moving outside the fixed shoulder framing.
            if (!wasCalibrating && female)
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION,ped.Handle,11,18,0,0);
            if (key==5)
            {
                string record=FormattableString.Invariant($"{DateTime.UtcNow:O} home={home} layout={layout} clip={clip} offset={Coordinates(offset)} center={Coordinates(actorCenter+offset)} anchor={Coordinates(anchor+offset)} heading={actorHeading:F3} ped={Coordinates(ped.Position)}");
                log("Shower calibration "+record);
                try
                {
                    ShowerCalibration.Save(root,record);
                    GTA.UI.Notification.PostTicker("Saved shower-positions.txt",false,false);
                }
                catch (Exception e)
                {
                    log("Shower export failed: "+e.Message);
                    GTA.UI.Notification.PostTicker("Export failed. Coordinates in startup.log.",false,false);
                }
                return;
            }
            offset=(right*calibration.Right+forward*calibration.Forward+Vector3.WorldUp*calibration.Up)*.01f;
            var p=anchor+offset;
            Function.Call(Hash.SET_SYNCHRONIZED_SCENE_ORIGIN,scene,p.X,p.Y,p.Z,0f,0f,actorHeading,false);
        }

        internal bool Update(bool finish)
        {
            if (model!=NativeCharacterAppearance.Model(female) ||
                (showerPoint==null && !Function.Call<bool>(Hash.DOES_ENTITY_EXIST,door)))
                throw new InvalidOperationException("Missing shower door or incompatible character");
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS,0);
            Function.Call(Hash.ENABLE_CONTROL_ACTION,0,(int)Control.Context,true);
            Function.Call(Hash.ENABLE_CONTROL_ACTION,0,(int)Control.FrontendCancel,true);
            if (!requested)
            {
                requested=true;
                Function.Call(Hash.REQUEST_ANIM_DICT,dictionary);
                Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET,ShowerFx);
            }
            if (!Started)
            {
                if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED,dictionary) ||
                    !Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED,ShowerFx)) return false;
                AlignScene();
                StartCamera();
                ChangeClothes();
                StartWash();
                StartWater();
                return false;
            }
            int elapsed=unchecked(Game.GameTime-sceneStart);
            if (Function.Call<int>(Hash.GET_RENDERING_CAM)!=camera) return true;
            AdjustPosition();
            if (ShowerSequence.Finished(elapsed,finish,Calibrating)) return true;
            if (elapsed>1500 && !Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING,scene))
                throw new InvalidOperationException("Shower animation interrupted");
            GTA.UI.Screen.ShowHelpTextThisFrame(Calibrating
                ? $"Numpad 4/6 sideways, 8/2 depth, 7/9 height~n~Right {calibration.Right}  Forward {calibration.Forward}  Up {calibration.Up} cm~n~5 save, 0 reset, ~INPUT_CONTEXT~ finish"
                : "Press ~INPUT_CONTEXT~ to finish showering. Numpad 0 to adjust position.");
            return false;
        }

        internal void Close(Action<Action> safe)
        {
            StopWater(safe);
            if (Started && SameActor)
            {
                if (!ped.IsDead) safe(()=>Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY,ped.Handle));
                safe(()=>DutyClothes.Apply(ped.Handle,saved));
            }
            if (rendering) safe(()=>{
                if (Function.Call<int>(Hash.GET_RENDERING_CAM)==camera)
                    Function.Call(Hash.RENDER_SCRIPT_CAMS,false,false,0,true,false);
            });
            if (camera>=0) safe(()=>Function.Call(Hash.DESTROY_CAM,camera,false));
            if (requested)
            {
                safe(()=>Function.Call(Hash.REMOVE_ANIM_DICT,dictionary));
                safe(()=>Function.Call(Hash.REMOVE_NAMED_PTFX_ASSET,ShowerFx));
            }
            log("Shower closed.");
        }
    }
}
