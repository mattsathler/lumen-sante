using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.Math;

namespace LumenSante.Runtime
{
    internal enum SyringePickupResult
    {
        Acquired,
        AlreadyOwned,
        Loading,
        Unavailable
    }

    /// <summary>Owns the player's single-use syringe and discarded props.</summary>
    internal sealed class SyringeSupply
    {
        const string ModelName = "prop_syringe_01";
        readonly Model model = new Model(ModelName);
        readonly Action<string> log;
        const int DropLifetimeMs = 60000;
        readonly Queue<(int Handle, int DroppedAt)> droppedProps = new Queue<(int, int)>();
        int propHandle;
        bool requested;
        bool owned;
        bool inUse;
        bool invalidModelLogged;

        internal SyringeSupply(Action<string> log)
        {
            this.log = log;
        }

        internal bool HasSyringe => owned;
        internal bool ModelAvailable => model.IsInCdImage;
        internal bool ModelLoaded => requested && model.IsLoaded;

        internal void RequestModel()
        {
            if (requested || !model.IsInCdImage)
            {
                if (!model.IsInCdImage && !invalidModelLogged)
                {
                    invalidModelLogged = true;
                    log("Syringe supply model is unavailable: " + ModelName);
                }
                return;
            }

            model.Request();
            requested = true;
            log("Syringe supply model requested: " + ModelName);
        }

        internal SyringePickupResult Acquire(Ped ped)
        {
            if (owned)
            {
                EnsureAttached(ped);
                return SyringePickupResult.AlreadyOwned;
            }

            if (!ModelAvailable) return SyringePickupResult.Unavailable;
            RequestModel();
            if (!ModelLoaded) return SyringePickupResult.Loading;

            owned = true;
            try
            {
                if (!CreateAndAttach(ped))
                {
                    owned = false;
                    return SyringePickupResult.Unavailable;
                }
                log("Syringe picked up model=" + ModelName);
                return SyringePickupResult.Acquired;
            }
            catch
            {
                owned = false;
                DeleteProp();
                throw;
            }
        }

        internal void BeginUse()
        {
            if (!owned || inUse) return;
            inUse = true;
            DeleteProp();
            log("Syringe supply hidden for blood collection.");
        }

        internal void Consume()
        {
            // BeginUse already removed the held prop. Do not recreate it on exit.
            owned = false;
            inUse = false;
            log("Syringe consumed after blood sample saved.");
        }

        internal void EndUse(Ped ped)
        {
            if (!inUse) return;
            inUse = false;
            if (owned && ped != null && ped.Exists() && !ped.IsDead)
            {
                try
                {
                    if (EnsureAttached(ped)) log("Syringe returned to player's hand after blood collection.");
                    else log("Syringe remains owned but could not be attached to the player's hand yet.");
                }
                catch (Exception error)
                {
                    log("Syringe hand restore " + error.Message);
                }
            }
        }

        internal void UpdateHeld(Ped ped)
        {
            if (!owned || inUse || ped == null || !ped.Exists() || ped.IsDead) return;
            try { EnsureAttached(ped); }
            catch (Exception error) { log("Syringe hand update " + error.Message); }
        }

        internal bool Drop(Ped ped)
        {
            if (!owned || inUse) return false;
            if (!EnsureAttached(ped)) return false;
            int handle = propHandle;
            Function.Call(Hash.DETACH_ENTITY, handle, true, true);
            if (Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, handle, ped.Handle))
                throw new InvalidOperationException("The syringe prop remained attached after the drop request.");
            Function.Call(Hash.SET_ENTITY_COLLISION, handle, true, true);
            Function.Call(Hash.SET_ENTITY_HAS_GRAVITY, handle, true);
            Function.Call(Hash.SET_ENTITY_DYNAMIC, handle, true);
            propHandle = 0;
            inUse = false;
            owned = false;
            droppedProps.Enqueue((handle, Game.GameTime));
            log("Syringe dropped to the ground; collection possession cleared.");
            return true;
        }

        internal void RemoveDropped(int now, bool all = false)
        {
            while (droppedProps.Count > 0)
            {
                var item = droppedProps.Peek();
                if (!all && unchecked(now - item.DroppedAt) < DropLifetimeMs) break;
                droppedProps.Dequeue();
                try
                {
                    if (item.Handle != propHandle && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, item.Handle) &&
                        Function.Call<int>(Hash.GET_ENTITY_MODEL, item.Handle) == model.Hash)
                        DeleteHandle(item.Handle);
                }
                catch (Exception error) { log("Dropped syringe cleanup " + error.Message); }
            }
        }

        bool EnsureAttached(Ped ped)
        {
            if (ped == null || !ped.Exists() || ped.IsDead) return false;
            if (propHandle != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, propHandle))
            {
                if (Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, propHandle, ped.Handle)) return true;
                AttachToHand(ped);
                return true;
            }

            propHandle = 0;
            RequestModel();
            if (!ModelLoaded) return false;
            return CreateAndAttach(ped);
        }

        bool CreateAndAttach(Ped ped)
        {
            if (ped == null || !ped.Exists() || ped.IsDead || !ModelLoaded) return false;
            Vector3 position = ped.Position;
            propHandle = Function.Call<int>(Hash.CREATE_OBJECT, model.Hash,
                position.X, position.Y, position.Z, false, true, false);
            if (propHandle == 0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, propHandle))
            {
                propHandle = 0;
                return false;
            }

            Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, propHandle, true, true);
            Function.Call(Hash.SET_ENTITY_COLLISION, propHandle, false, false);
            Function.Call(Hash.SET_ENTITY_HAS_GRAVITY, propHandle, false);
            AttachToHand(ped);
            return true;
        }

        void AttachToHand(Ped ped)
        {
            var hand = ped.Bones[Bone.PHLeftHand];
            if (!hand.IsValid) throw new InvalidOperationException("PH_L_Hand is unavailable.");

            var wrist = ped.Bones[Bone.SkelLeftHand];
            var index = ped.Bones[Bone.SkelLeftFinger10];
            var little = ped.Bones[Bone.SkelLeftFinger40];
            Vector3 offset, rotation;
            bool measured = false;
            if (wrist.IsValid && index.IsValid && little.IsValid &&
                TryGrip(hand.GetPositionOffset(wrist.Position), hand.GetPositionOffset(index.Position),
                    hand.GetPositionOffset(little.Position), out offset, out rotation))
            {
                measured = true;
            }
            else
            {
                offset = new Vector3(.095f, .0165f, .022f);
                rotation = new Vector3(-90f, 0f, 0f);
            }

            Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, propHandle, ped.Handle, hand.Index,
                offset.X, offset.Y, offset.Z, rotation.X, rotation.Y, rotation.Z,
                false, false, false, false, (int)EulerRotationOrder.YXZ, true);
            if (!Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, propHandle, ped.Handle))
                throw new InvalidOperationException("The syringe prop could not attach to PH_L_Hand.");
            log(FormattableString.Invariant($"Syringe grip bone=PH_L_Hand measured={measured} offset=({offset.X:F3},{offset.Y:F3},{offset.Z:F3}) rotation=({rotation.X:F1},{rotation.Y:F1},{rotation.Z:F1})"));
        }

        // All points are local to PH_L_Hand. Only sample the skeleton when attaching.
        static bool TryGrip(Vector3 wrist, Vector3 index, Vector3 little,
            out Vector3 offset, out Vector3 rotation)
        {
            offset = rotation = Vector3.Zero;
            var knuckles = (index + little) * .5f;
            var across = index - little;
            var distal = knuckles - wrist;
            var palm = Vector3.Cross(distal, across);
            if (!(across.Length() > .03f && across.Length() < .12f &&
                  distal.Length() > .04f && distal.Length() < .16f &&
                  palm.Length() > .001f && knuckles.Length() < .20f)) return false;

            across.Normalize();
            palm.Normalize();
            var fingers = Vector3.Cross(across, palm);
            // Left palm surface plus barrel radius. The barrel spans Z -64 to +31 mm.
            var grip = knuckles + fingers * .010f + palm * .022f;
            offset = grip + across * .0165f;

            // Aim local +Z (plunger) towards the index finger, -Z towards the little finger.
            const double degrees = 180 / Math.PI;
            rotation = new Vector3((float)(-Math.Acos(Math.Max(-1f, Math.Min(1f, across.Z))) * degrees),
                0f, (float)(Math.Atan2(-across.X, across.Y) * degrees));
            return true;
        }

        void DeleteProp()
        {
            int handle = propHandle;
            propHandle = 0;
            DeleteHandle(handle);
        }

        static void DeleteHandle(int handle)
        {
            if (handle == 0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, handle)) return;
            Entity prop = Entity.FromHandle(handle);
            if (prop != null && prop.Exists()) prop.Delete();
        }

        internal void Clear()
        {
            owned = false;
            inUse = false;
            try { DeleteProp(); }
            catch (Exception error) { log("Syringe supply cleanup " + error.Message); }
            RemoveDropped(0, all: true);
            if (requested)
            {
                try { model.MarkAsNoLongerNeeded(); }
                catch (Exception error) { log("Syringe model release " + error.Message); }
            }
            requested = false;
        }
    }
}
