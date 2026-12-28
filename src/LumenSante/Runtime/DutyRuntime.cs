using System;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using LumenSante.Academics;
using LumenSante.Apps;
using LumenSante.Characters;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal sealed class DutyRuntime
    {
        readonly Action<string> log;
        readonly IHealthSettings health;
        readonly HospitalPopulation hospital;
        readonly Staff staff;
        readonly DutySchedule schedule;
        readonly ClinicalRuntime clinic;
        internal Func<string,int,string,bool> Pay;
        readonly PhoneNotificationService phone;
        readonly DutyClothes clothes = new DutyClothes();
        readonly StoryBlipVisibility visibility;
        Blip lockerBlip;
        internal bool ComputerOpen => clinic.Computer.Open;
        internal bool Working => working;
        static readonly Vector3 Locker = new Vector3(-666.026f,322.859f,91.744f);
        long minute = -1;
        int retry;
        bool working;
        string owner;

        internal DutyRuntime(Interface.MenuHost menus, string directory, HealthSettings health, HospitalPopulation hospital, Action<StaffUniform> edit,
            LumenSante.Interface.PlayerPhoneScreen screen, PhoneNotificationService phone, StoryBlipVisibility visibility, Action<string> log)
        {
            this.log = log;
            this.visibility = visibility;
            this.health = health;
            this.hospital = hospital;
            this.phone = phone;
            schedule = new DutySchedule(directory);
            clinic = new ClinicalRuntime(menus, directory,hospital,log);
            screen.Duty = schedule;
            screen.CurrentShift = doctor => working && doctor == owner ? clinic.CurrentShift(doctor, schedule) : null;
            clinic.Computer = new AstraOsRuntime(hospital,directory,health,()=>screen.CurrentShift(owner),edit,log);
            try { staff = new DutyStore<Staff>(Path.Combine(directory,"duty","staff.json"),Staff.Create,Staff.Valid).Data; }
            catch (Exception ex) { log("Eclipse staff: " + ex.Message); }
        }

        internal void Stop()
        {
            clinic.Clear();
            try { clothes.Restore(); }
            catch (Exception e) { log("Duty restore: " + e.Message); }
            working = false;
            minute = -1;
            owner = null;
            schedule.Select(null);
            hospital.SetShift(null, default);
            RemoveBlip();
        }

        void RemoveBlip()
        {
            if (lockerBlip == null) return;
            visibility.Unregister(lockerBlip);
            if (lockerBlip.Exists()) lockerBlip.Delete();
            lockerBlip = null;
        }

        void ShowLocker()
        {
            if (lockerBlip != null && lockerBlip.Exists()) return;
            RemoveBlip();
            lockerBlip = World.CreateBlip(Locker);
            if (lockerBlip == null || !lockerBlip.Exists()) return;
            visibility.Register(lockerBlip);
            lockerBlip.Sprite = (BlipSprite)73;
            lockerBlip.Color = BlipColor.Green;
            lockerBlip.DisplayType = BlipDisplayType.BothMapSelectable;
            lockerBlip.IsShortRange = false;
            lockerBlip.Name = "Eclipse · Locker room (3rd floor)";
        }

        internal void Leave()
        {
            if (!working) return;
            try
            {
                clinic.CancelDraw();
                var message = schedule.Leave(UniversityRuntime.Now());
                working = false;
                clothes.Restore();
                minute = -1;
                clinic.Sync(schedule,Pay);
                Notification.PostTicker("Eclipse: " + message,false,false);
            }
            catch (Exception ex)
            {
                log("Duty exit: " + ex);
                Notification.PostTicker(working ? "Eclipse: could not end shift." :
                    "Clocked out. Settlement pending.",false,false);
            }
        }

        static void Marker(Vector3 point, Vector3 player)
        {
            if (point.DistanceTo(player) > 18f || Math.Abs(point.Z-player.Z) > 3f) return;
            Function.Call(Hash.DRAW_MARKER,1,point.X,point.Y,point.Z+.03f,
                0f,0f,0f,0f,0f,0f,1.4f,1.4f,.18f,28,184,151,155,false,false,2,false,0,0,false);
        }

        internal void Update(string doctor, University student, bool interact, bool phoneOpen)
        {
            if (owner != doctor) Stop();
            if (doctor == null) return;
            try
            {
                owner = doctor;
                var now = UniversityRuntime.Now();
                hospital.SetShift(staff,now);
                if (Game.GameTime < retry) return;
                long key = now.Ticks / TimeSpan.TicksPerMinute;
                if (minute != key)
                {
                    try { ShowLocker(); }
                    catch (Exception error) { log("Eclipse blip: " + error.Message); }
                    schedule.Select(doctor);
                    clinic.Sync(schedule,Pay);
                    var events = student == null ? Enumerable.Empty<AgendaEvent>() :
                        student.Schedule(doctor,now).Concat(student.OfficialEvents(doctor,now));
                    schedule.Update(now,events,phone);
                    clinic.Sync(schedule,Pay);
                    minute = key;
                }
                bool started = schedule.Working;
                if (working && !started)
                {
                    clothes.Restore();
                    Notification.PostTicker("Eclipse: shift ended.",false,false);
                }
                working = started;
                var ped = Game.Player.Character;
                if (working && !clothes.WornBy(ped)) clothes.Wear(ped,health);
                if(!ComputerOpen) clinic.UpdateDrops(ped);
                if (interact) clinic.Update(ped,now,phoneOpen);
                else clinic.CancelDraw();
                if (ComputerOpen || !interact || phoneOpen || !ped.IsOnFoot || !hospital.Available) return;
                Marker(Locker,ped.Position);
                if (ped.Position.DistanceTo(Locker) >= 2.5f) return;
                string action = working ? "End shift and change clothes" :
                    schedule.IsRegular(now) ? "Put on uniform and start shift" : "Put on uniform and start overtime";
                Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ " + action);
                if (!Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context)) return;
                if (working) { Leave(); return; }
                clothes.Wear(ped,health);
                var message = schedule.Enter(now,true);
                clinic.Sync(schedule,Pay);
                working = schedule.Working;
                Notification.PostTicker("Eclipse: " + message,false,false);
            }
            catch (Exception ex)
            {
                log("Duty: " + ex);
                clinic.Clear();
                try { clothes.Restore(); } catch (Exception error) { log("Duty restore: " + error.Message); }
                working = false;
                minute = -1;
                schedule.Select(null);
                retry = Game.GameTime + 5000;
                Notification.PostTicker("Eclipse: shift unavailable. Check startup.log.",false,false);
            }
        }
    }

    internal sealed class DutyClothes
    {
        readonly DutyOutfit outfit = new DutyOutfit();
        Ped actor;
        CharacterAppearance saved;
        static readonly int[] Props = {0,1,2,6,7};
        static readonly int[] Slots = {1,3,4,5,6,7,8,9,10,11};
        internal bool WornBy(Ped ped) => outfit.Equipped && actor.Exists() && actor.Handle == ped.Handle &&
            (uint)ped.Model.Hash == NativeCharacterAppearance.Model(saved.Female);

        static CharacterAppearance Capture(int id, bool female)
        {
            var result = CharacterAppearance.Create(female);
            foreach (var i in Slots)
            {
                result.Clothing[i] = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION,id,i);
                result.Textures[i] = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION,id,i);
                result.Palettes[i] = Function.Call<int>(Hash.GET_PED_PALETTE_VARIATION,id,i);
            }
            foreach (var i in Props)
            {
                result.Props[i] = Function.Call<int>(Hash.GET_PED_PROP_INDEX,id,i);
                result.PropTextures[i] = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX,id,i);
            }
            return result;
        }

        static void Apply(int id, CharacterAppearance outfit)
        {
            foreach (var i in Slots)
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION,id,i,outfit.Clothing[i],outfit.Textures[i],outfit.Palettes[i]);
            foreach (var i in Props)
                if (outfit.Props[i] < 0) Function.Call(Hash.CLEAR_PED_PROP,id,i);
                else Function.Call(Hash.SET_PED_PROP_INDEX,id,i,outfit.Props[i],outfit.PropTextures[i],true);
        }

        internal bool Matches(Ped ped, IHealthSettings settings)
        {
            if (!WornBy(ped)) return false;
            var current = Capture(ped.Handle,saved.Female);
            var expected = settings.Uniform(new StaffUniform(StaffRole.Doctor,saved.Female));
            return Slots.All(i => current.Clothing[i] == expected.Clothing[i] && current.Textures[i] == expected.Textures[i]) &&
                Props.All(i => current.Props[i] == expected.Props[i] &&
                    (current.Props[i] < 0 || current.PropTextures[i] == expected.PropTextures[i]));
        }

        internal void Wear(Ped ped, IHealthSettings settings)
        {
            Restore();
            bool female = (uint)ped.Model.Hash == NativeCharacterAppearance.Model(true);
            if (!settings.Available(new StaffUniform(StaffRole.Doctor,female))) throw new InvalidOperationException("Uniform missing");
            if ((uint)ped.Model.Hash != NativeCharacterAppearance.Model(female)) throw new InvalidOperationException("Incompatible model");
            actor = ped;
            saved = Capture(ped.Handle,female);
            outfit.Change(() =>
            {
                Apply(ped.Handle,settings.Uniform(new StaffUniform(StaffRole.Doctor,female)));
                if (!Matches(ped,settings)) throw new InvalidOperationException("Incompatible uniform");
            }, () => { if (WornBy(actor)) Apply(actor.Handle,saved); });
        }

        internal void Restore()
        {
            outfit.Restore();
            saved = null;
            actor = null;
        }
    }
}
