using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Chrono;
using GTA.Math;
using GTA.Native;
using LumenSante.Interface;
using LumenSante.Persistence;
using Row = LumenSante.Interface.CharacterMenu.Row;

namespace LumenSante.Runtime
{
    internal sealed class ResidenceRuntime : IDisposable
    {
        readonly EstateService service;
        readonly StoryBlipVisibility visibility;
        readonly Dictionary<EstateOffer,(Blip Blip,EstateMarker Kind)> markers =
            new Dictionary<EstateOffer,(Blip,EstateMarker)>();
        readonly CharacterMenu alarm;
        readonly Action<string> log;
        readonly ResidenceEditor editor;
        readonly Dictionary<string,ResidencePreview> previews;
        ResidencePreview preview;
        readonly CharacterMenu previewMenu;
        readonly Action showLocation;
        bool previewOpen;
        float[] detectedBed;
        int nextBedCheck;
        int? lastPrivacyCheck;
        readonly HashSet<int> reportedGuests = new HashSet<int>();
        EstateOffer Visit => preview.Visit ?? service.Visit;
        readonly string dataRoot;
        string owner;
        DateTime wake;
        Ped actor;
        enum Phase { Idle, Enter, Exit, Alarm, Bed, Shower }
        ResidenceShower shower;
        readonly ShowerDoor showerDoor = new ShowerDoor();
        Phase phase;
        EstateOffer target;
        int start, hour, minute;
        StreamedInterior interior;
        string travelStage;
        bool focus, faded, moved, frozen;
        Vector3 origin;
        float heading;
        internal bool Busy => phase != Phase.Idle || editor.Open || previewOpen;
        internal bool Inside => Visit != null;
        internal CharacterLocation Exterior(string id,CharacterLocation position) => preview.Exterior(id,position);
        internal ResidenceRuntime(EstateService service, StoryBlipVisibility visibility, MenuHost host,
            string root, Action location, Action<string> log)
        {
            this.service=service;
            dataRoot=root;
            this.visibility=visibility;
            this.log=log;
            previews=service.Catalog.Layouts.Where(l=>l.IsPreviewLayout)
                .ToDictionary(l=>l.Id,l=>new ResidencePreview(root,l,log));
            preview=previews["high"];
            previewMenu=new CharacterMenu(host,"Residence preview");
            showLocation=location;
            editor=new ResidenceEditor(host,service.Catalog,root,location,log,StartPreview,ResetApartment);
            alarm=new CharacterMenu(host,"Wake up");
        }
        internal void Developer()
        {
            if (phase!=Phase.Idle) return;
            if (preview.Visit==null) { editor.Toggle(); return; }
            if (previewOpen) ClosePreviewMenu();
            else { previewMenu.Reset(); previewOpen=true; }
        }

        static float[] Point(Ped ped)
        {
            var p=ped.Position;
            return new[]{p.X,p.Y,p.Z,ped.Heading};
        }

        bool StartPreview(Ped ped,string id)
        {
            if (Inside || !ped.IsOnFoot || ped.IsPositionFrozen || !Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING) ||
                Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,ped.Handle)!=0 ||
                !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY,ped.Handle) ||
                Function.Call<bool>(Hash.IS_ENTITY_IN_AIR,ped.Handle))
            {
                Notify("Stand on foot outside before starting the preview.");
                return false;
            }
            preview=previews[id];
            if (!preview.Begin(owner,Point(ped))) return false;
            target=preview.Visit;
            Begin(ped,Phase.Enter);
            return true;
        }

        float[] FindBed(InteriorLayout layout,Vector3 position)
        {
            if (layout.Id!="high" || layout.Bed!=null) return layout.Bed;
            if (detectedBed!=null || (nextBedCheck!=0 && unchecked(Game.GameTime-nextBedCheck)<0)) return detectedBed;
            nextBedCheck=unchecked(Game.GameTime+750);
            int model=Function.Call<int>(Hash.GET_HASH_KEY,"v_16_bdr_mesh_bed");
            int bed=Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE,position.X,position.Y,position.Z,6f,model,false,false,false);
            if (bed==0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST,bed)) return null;
            int room=Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,bed);
            if (room!=0 && room!=interior.Handle) return null;
            var found=Function.Call<Vector3>(Hash.GET_ENTITY_COORDS,bed,true);
            detectedBed=new[]{found.X,found.Y,found.Z,0f};
            log($"High residence bed detected at {found}.");
            return detectedBed;
        }

        void ClosePreviewMenu()
        {
            previewOpen=false;
            previewMenu.Release();
        }

        void ResetApartment(string id)
        {
            previews[id].Reset();
            detectedBed=null;
            showerDoor.Reset();
            Notify("Original residence points restored.");
        }

        void PreviewMenu(Ped ped)
        {
            previewMenu.HandleInput(ClosePreviewMenu);
            if (!previewOpen) return;
            Row Record(string label,ResidencePreview.Point point) => new Row { Label=label, Select=()=>{
                if (!ped.IsOnFoot || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,ped.Handle)!=interior.Handle)
                { Notify("Stand inside the residence to record a point."); return; }
                preview.Record(point,Point(ped));
                ClosePreviewMenu();
                Notify("Residence point saved.");
            }};
            previewMenu.Show(preview.Visit.Home.Name,new List<Row> {
                new Row { Label="Return to street", Select=()=>{
                    ClosePreviewMenu();
                    target=preview.Visit;
                    Begin(ped,Phase.Exit);
                }},
                new Row { Label="Show coordinates", Select=showLocation },
                Record("Record arrival",ResidencePreview.Point.Entry),
                Record("Record exit",ResidencePreview.Point.Exit),
                Record("Record bedside",ResidencePreview.Point.Bed),
                Record("Record shower and facing",ResidencePreview.Point.Shower),
                new Row { Label="Reset residence points",Select=()=>{ResetApartment(preview.Layout.Id); ClosePreviewMenu();} },
                new Row { Label="Back",Select=ClosePreviewMenu }
            });
        }
        readonly ResidenceActivity activity = new ResidenceActivity();
        static Vector3 Pos(float[] p) => new Vector3(p[0],p[1],p[2]);
        static void Notify(string s) => GTA.UI.Notification.PostTicker(s,false,false);
        static bool Press(Control key) => Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)key);
        static void Hint(string text) => GTA.UI.Screen.ShowHelpTextThisFrame(text);

        void Blips(string id)
        {
            foreach(var o in service.Catalog.Offers)
            {
                var kind=service.Marker(id,o);
                markers.TryGetValue(o,out var marker);
                var b=marker.Blip;
                if (b!=null && (!b.Exists() || kind==EstateMarker.Hidden))
                {
                    visibility.Unregister(b);
                    if(b.Exists()) b.Delete();
                    markers.Remove(o);
                    b=null;
                }
                if (kind==EstateMarker.Hidden || (b!=null && marker.Kind==kind)) continue;
                if (b==null)
                {
                    b=World.CreateBlip(Pos(o.Home.Door));
                    if (b==null || !b.Exists()) continue;
                    visibility.Register(b);
                    markers[o]=(b,EstateMarker.Hidden);
                }
                bool sale=kind==EstateMarker.ForSale;
                b.Sprite=sale ? BlipSprite.SafehouseForSale : BlipSprite.Safehouse;
                b.DisplayType=sale ? BlipDisplayType.MainMapSelectable : BlipDisplayType.BothMapSelectable;
                b.IsShortRange=false;
                b.Name=sale ? "For sale: "+o.Home.Name : o.Home.Name;
                markers[o]=(b,kind);
            }
        }

        void CheckPrivacy(Ped player)
        {
            if (!Inside || interior==null || interior.Handle<=0) return;
            int now=Game.GameTime;
            if (lastPrivacyCheck.HasValue && unchecked((uint)(now-lastPrivacyCheck.Value))<1000u) return;
            lastPrivacyCheck=now;
            try
            {
                int room=interior.Handle;
                int current=Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,player.Handle);
                if (current!=room) return;
                // Query the apartment, never clear a radius that also covers the street.
                foreach (var guest in World.GetNearbyPeds(Pos(Visit.Layout.Probe),45f))
                {
                    if (!guest.Exists() || guest.Handle==player.Handle) continue;
                    int handle=guest.Handle;
                    int location=Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,handle);
                    if (location!=room) continue;
                    var population=guest.PopulationType;
                    bool ambient=population==EntityPopulationType.RandomAmbient ||
                        population==EntityPopulationType.RandomScenario;
                    bool remove=ResidencePrivacy.CanRemove(room,current,location,ambient,guest.IsPlayer,
                        guest.IsPersistent || guest.IsOwnedByAnyScript || guest.IsInGroup || guest.IsInVehicle());
                    if (!reportedGuests.Add(handle) && !remove) continue;
                    int model=guest.Model.Hash;
                    if (remove) guest.Delete();
                    // Delete can invalidate the managed wrapper. Check the original handle.
                    string result=!remove ? "protected" :
                        Function.Call<bool>(Hash.DOES_ENTITY_EXIST,handle) ? "still present" : "removed";
                    log($"Residence privacy {Visit.Id} interior={room} ped={handle} model={model:X8} population={population} {result}.");
                }
            }
            catch(Exception e) { log("Residence privacy check failed: "+e.Message); }
        }

        internal void Update(string doctor,bool active,bool available,bool working)
        {
            try
            {
                var ped=Game.Player.Character;
                if (doctor!=owner || ped==null || !ped.Exists() || ped.IsDead)
                {
                    Cancel(false);
                    Leave();
                    Blips(null);
                    owner=doctor;
                }
                if (!active || doctor==null || ped==null || !ped.Exists() || ped.IsDead)
                {
                    Cancel();
                    if (Inside && ped!=null && ped.Exists() && ped.Position.DistanceTo(Pos(Visit.Layout.Entry))>55f)
                        Leave();
                    return;
                }
                Blips(doctor);
                if (phase!=Phase.Enter && phase!=Phase.Exit) CheckPrivacy(ped);
                if (!available || (working && (phase==Phase.Alarm || phase==Phase.Bed))) { Cancel(); return; }
                if (editor.Open) { editor.Update(ped); return; }
                if (previewOpen) { PreviewMenu(ped); return; }
                if (phase!=Phase.Idle)
                {
                    if (actor?.Handle!=ped.Handle || Press(Control.FrontendCancel)) { Cancel(); return; }
                    if (phase==Phase.Alarm) Alarm();
                    else if (phase==Phase.Shower)
                    {
                        if (Visit!=target || (preview.Visit==null && !service.Active(owner)) || !shower.SameActor) { Cancel(); return; }
                        if (!shower.Calibrating && unchecked(Game.GameTime-start)>(shower.Started ? 45000 : 6500))
                            throw new TimeoutException("Shower timed out");
                        if (shower.Update(Press(Control.Context))) Cancel();
                    }
                    else if (!ped.IsOnFoot) Cancel();
                    else if (!activity.Tick(Game.GameTime,true,()=>{
                        if (phase==Phase.Enter || phase==Phase.Exit) Travel();
                        else Sleep();
                        return phase==Phase.Idle;
                    })) Notify(travelStage == null ? "Activity timed out. Please try again." :
                        "Residence timed out during " + travelStage + ". Please try again.");
                    return;
                }
                if (!ped.IsOnFoot || ped.IsPositionFrozen || !Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING)) return;
                Phase next=Phase.Idle;
                float nearest=2.25f;
                string label=null;
                void Near(EstateOffer o,float[] point,Phase action,string title)
                {
                    float distance=ped.Position.DistanceTo(Pos(point));
                    if (distance>nearest) return;
                    nearest=distance;
                    target=o;
                    next=action;
                    label=title;
                }
                if (Inside)
                {
                    if(ped.Position.DistanceTo(Pos(Visit.Layout.Entry))>55f) { Leave(); return; }
                    if (Visit.Layout.IsPreviewLayout && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,ped.Handle)!=interior.Handle)
                    {
                        Hint("Press F7 to return to the street.");
                        return;
                    }
                    var home=Visit;
                    if (!home.Layout.IsPreviewLayout || Math.Abs(ped.Position.Z-home.Layout.ExitPoint[2])<1.1f)
                        Near(home,home.Layout.ExitPoint,Phase.Exit,"leave "+home.Home.Name);
                    var position = ped.Position;
                    var bed=FindBed(home.Layout,position);
                    if (!working && InteriorLayout.NearBed(bed,position.X, position.Y, position.Z))
                        Near(home,bed,Phase.Alarm,"sleep");
                    if (home.Layout.Shower!=null ?
                        ResidencePreview.NearShower(home.Layout,position.X,position.Y,position.Z) :
                        showerDoor.Near(ped,home.Layout.Id,log))
                    {
                        target=home;
                        next=Phase.Shower;
                        label="take a shower";
                    }
                }
                else foreach(var marker in markers)
                    if (marker.Value.Kind==EstateMarker.Owned)
                        Near(marker.Key,marker.Key.Home.Door,Phase.Enter,"enter "+marker.Key.Home.Name);
                if (next==Phase.Idle) return;
                Hint("Press ~INPUT_CONTEXT~ to "+label+".");
                if (!Press(Control.Context)) return;
                Begin(ped,next);
            }
            catch(Exception e)
            {
                bool bathing=phase==Phase.Shower;
                log("Residence update failed: "+e);
                Cancel();
                if (bathing) Notify("Shower unavailable. Check startup.log.");
                else if (preview.Visit!=null) Notify("Residence action failed. Check startup.log.");
            }
        }

        void Begin(Ped ped,Phase next)
        {
            actor=ped;
            origin=ped.Position;
            heading=ped.Heading;
            phase=next;
            travelStage=null;
            log($"Residence {target.Id} {phase} started at {origin}, layout {target.Layout.Id}.");
            start=Game.GameTime;
            if (next==Phase.Shower)
            {
                shower=new ResidenceShower(actor,showerDoor.Handle,target.Layout.Id,target.Id,dataRoot,log,target.Layout.Shower);
                return;
            }
            frozen=true;
            actor.IsPositionFrozen=true;
            if(next==Phase.Alarm) { hour=8; minute=0; alarm.Reset(); }
            else
            {
                travelStage="fade";
                activity.Begin(start,()=>Cancel(),20000);
                Fade();
            }
        }

        void Fade() { faded=true; Function.Call(Hash.DO_SCREEN_FADE_OUT,350); }
        void Move(Vector3 point,float direction)
        {
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,actor.Handle,point.X,point.Y,point.Z,false,false,false);
            actor.Heading=direction;
        }
        void Travel()
        {
            bool entering=phase==Phase.Enter;
            var p=entering ? target.Layout.Entry : target.Home.Door;
            if (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT)) return;
            if(!focus)
            {
                focus=true;
                Function.Call(Hash.SET_FOCUS_POS_AND_VEL,p[0],p[1],p[2],0f,0f,0f);
            }
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD,p[0],p[1],p[2]);
            if(entering && !moved)
            {
                if(interior==null)
                {
                    var native=new NativeInteriorStreaming(target.Layout);
                    interior=new StreamedInterior(native,log,remote:true);
                }
                if(!interior.Update()) { travelStage=interior.Stage; return; }
            }
            travelStage="placement";
            if(!moved) { moved=true; Move(Pos(p),p[3]); return; }
            if(actor.Position.DistanceTo(Pos(p))>1.5f) return;
            travelStage="collision";
            if(!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY,actor.Handle)) return;
            if (entering && target.Layout.IsPreviewLayout)
            {
                travelStage="residence interior";
                if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY,actor.Handle)!=interior.Handle ||
                    Function.Call<bool>(Hash.IS_ENTITY_WAITING_FOR_WORLD_COLLISION,actor.Handle)) return;
                log($"Residence {target.Layout.Id} interior {interior.Handle}, room {Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY,actor.Handle)}, position {actor.Position}.");
                if (preview.Visit!=null) Notify("Residence preview. F7 to record points or return to the street.");
            }
            if(entering && preview.Visit==null && !service.Enter(owner,target)) { Cancel(); return; }
            if (entering) CheckPrivacy(actor);
            log($"Residence {target.Id} {phase} completed at {actor.Position}.");
            moved=false;
            travelStage=null;
            if(!entering) Leave();
            phase=Phase.Idle;
            Cancel();
        }

        void Alarm()
        {
            alarm.HandleInput(()=>Cancel());
            if(phase!=Phase.Alarm) return;
            Row Picker(string label,int n,int max,Action<int> apply) => new Row {
                Icon="watch", Label=label, Value=n.ToString("00"), Choices=Enumerable.Range(0,max).Select(i=>i.ToString("00")).ToArray(),
                Adjust=d=>apply((n+d+max)%max) };
            alarm.Show("Choose wake time",new List<Row> {
                Picker("Hour",hour,24,v=>hour=v), Picker("Minute",minute,60,v=>minute=v),
                new Row {Icon="check", Tone=MenuTone.Positive, Label="Sleep until "+ResidenceActivity.Wake(UniversityRuntime.Now(),hour,minute).ToString("ddd HH:mm",System.Globalization.CultureInfo.InvariantCulture),
                    Select=BeginSleep },
                new Row {Icon="close", Label="Cancel",Select=()=>Cancel()}
            });
        }
        void BeginSleep()
        {
            wake = ResidenceActivity.Wake(UniversityRuntime.Now(), hour, minute);
            alarm.Release();
            phase = Phase.Bed;
            start = Game.GameTime;
            activity.Begin(start, () => Cancel());
            log($"Residence {target.Id} sleeping until {wake:yyyy-MM-dd HH:mm} at {origin}.");
            Fade();
        }

        void Sleep()
        {
            if (unchecked(Game.GameTime - start) < 1800 || !Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT)) return;
            if (Visit != target || (preview.Visit==null && !service.Active(owner)) || actor.Position.DistanceTo(origin) > 1f)
            {
                Cancel();
                return;
            }
            GameClock.Now=GameClockDateTime.FromSystemDateTime(wake);
            var actual=UniversityRuntime.Now();
            log($"Residence {target.Id} woke at {actual:yyyy-MM-dd HH:mm}.");
            Cancel();
            if(actual.Date!=wake.Date || actual.Hour!=wake.Hour || actual.Minute!=wake.Minute) Notify("Could not set wake time.");
        }
        void Safe(Action release)
        {
            try { release(); } catch(Exception e) { log("Residence cleanup failed: "+e.Message); }
        }
        void Leave()
        {
            lastPrivacyCheck=null;
            reportedGuests.Clear();
            showerDoor.Reset();
            detectedBed=null;
            nextBedCheck=0;
            preview.End();
            service.Leave();
            if(interior!=null) Safe(interior.Dispose);
            interior=null;
        }
        internal void Cancel(bool restore=true)
        {
            if ((phase==Phase.Enter || phase==Phase.Exit) && travelStage!=null)
                Safe(()=>log($"Residence {target.Id} {phase} interrupted during {travelStage} after {unchecked(Game.GameTime-start)} ms, moved={moved}, {interior?.Status}."));
            activity.Finish();
            if(editor.Open) Safe(editor.Close);
            if(previewOpen) Safe(ClosePreviewMenu);
            if(phase==Phase.Alarm) Safe(alarm.Release);
            if(shower!=null)
            {
                moved=shower.Started && shower.SameActor;
                shower.Close(Safe);
                shower=null;
            }
            if(moved && restore) Safe(()=>{
                if(actor.Exists() && !actor.IsDead && Game.Player.Character.Handle==actor.Handle) Move(origin,heading);
            });
            if(frozen) Safe(()=>{if(actor.Exists()) actor.IsPositionFrozen=false;});
            if(focus) Safe(()=>Function.Call(Hash.CLEAR_FOCUS));
            if(faded) Safe(()=>Function.Call(Hash.DO_SCREEN_FADE_IN,350));
            if(phase==Phase.Enter && (preview.Visit!=null || !Inside)) Leave();
            phase=Phase.Idle;
            actor=null;
            moved=frozen=focus=faded=false;
        }
        public void Dispose()
        {
            Cancel();
            if (Inside) Safe(()=>{
                var ped=Game.Player.Character;
                var home=Visit;
                if (ped==null || !ped.Exists() || ped.IsDead || !ped.IsOnFoot || (preview.Visit==null && !service.Active(owner)) ||
                    ped.Position.DistanceTo(Pos(home.Layout.Entry))>55f) return;
                var door=home.Home.Door;
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD,door[0],door[1],door[2]);
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET,ped.Handle,door[0],door[1],door[2],false,false,false);
                ped.Heading=door[3];
            });
            Leave();
            Safe(editor.Close);
            Safe(()=>Blips(null));
        }
    }
}
