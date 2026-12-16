using System;
using GTA;
using GTA.Native;

namespace LumenSante.Runtime
{
    /// <summary>Plays the game's phone-reading pose and owns its hand prop during the custom phone session.</summary>
    internal sealed class NativePlayerPhonePresentation : IDisposable
    {
        private const string PhoneModelName = "prop_amb_phone";
        private const string PhoneClip = "cellphone_text_read_base";
        private const int RightHandPropBone = 28422; // PH_R_Hand
        private const int UpperBodyLoopFlags = 49; // loop + upper body + secondary task
        private const int LoadTimeoutMilliseconds = 10000;
        private readonly Action<string> log;
        private int pedHandle;
        private int propHandle;
        private int phoneModelHash;
        private int femaleModelHash;
        private string animationDictionary;
        private bool animationDictionaryRequested;
        private bool modelRequested;
        private bool animationStarted;
        private DateTime sessionStartedAt;
        private DateTime lastAnimationAttemptAt;
        private bool failureLogged;
        private bool presentationLogged;

        internal NativePlayerPhonePresentation(Action<string> log)
        {
            this.log = log;
        }

        internal void Update(bool phoneActive)
        {
            if (!phoneActive)
            {
                Stop();
                failureLogged = false;
                return;
            }

            if (failureLogged) return;

            try
            {
                Ped ped = Game.Player.Character;
                if (ped == null || !ped.Exists() || ped.IsDead ||
                    Function.Call<bool>(Hash.IS_PED_RAGDOLL, ped.Handle))
                {
                    Stop();
                    return;
                }

                string targetDictionary = ResolveAnimationDictionary(ped);
                if (pedHandle != 0 && (pedHandle != ped.Handle || animationDictionary != targetDictionary))
                    Stop();

                if (pedHandle == 0)
                {
                    pedHandle = ped.Handle;
                    animationDictionary = targetDictionary;
                    sessionStartedAt = DateTime.UtcNow;
                }

                EnsurePhoneAssetsLoaded();
                if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, animationDictionary) ||
                    !Function.Call<bool>(Hash.HAS_MODEL_LOADED, phoneModelHash))
                {
                    if ((DateTime.UtcNow - sessionStartedAt).TotalMilliseconds > LoadTimeoutMilliseconds)
                        throw new TimeoutException("The built-in phone animation or prop did not stream in time.");
                    return;
                }

                EnsurePhonePropAttached(ped);
                EnsurePhoneAnimationPlaying(ped);
            }
            catch (Exception error)
            {
                Stop();
                failureLogged = true;
                try { log?.Invoke("Phone hand animation unavailable; the 2D phone remains usable: " + error); }
                catch { }
            }
        }

        private string ResolveAnimationDictionary(Ped ped)
        {
            if (!ped.IsInVehicle())
            {
                if (femaleModelHash == 0)
                    femaleModelHash = Function.Call<int>(Hash.GET_HASH_KEY, "mp_f_freemode_01");
                return ped.Model.Hash == femaleModelHash ? "cellphone@female" : "cellphone@";
            }

            var vehicle = ped.CurrentVehicle;
            bool driver = vehicle != null && vehicle.Exists() &&
                Function.Call<int>(Hash.GET_PED_IN_VEHICLE_SEAT, vehicle.Handle, -1, false) == ped.Handle;
            return driver ? "cellphone@in_car@ds" : "cellphone@in_car@ps";
        }

        private void EnsurePhoneAssetsLoaded()
        {
            if (!animationDictionaryRequested)
            {
                Function.Call(Hash.REQUEST_ANIM_DICT, animationDictionary);
                animationDictionaryRequested = true;
            }

            if (phoneModelHash == 0)
            {
                phoneModelHash = Function.Call<int>(Hash.GET_HASH_KEY, PhoneModelName);
                if (phoneModelHash == 0 || !Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE, phoneModelHash) ||
                    !Function.Call<bool>(Hash.IS_MODEL_VALID, phoneModelHash))
                    throw new InvalidOperationException("The built-in phone prop model is invalid.");
            }

            if (!modelRequested)
            {
                Function.Call(Hash.REQUEST_MODEL, phoneModelHash);
                modelRequested = true;
            }
        }

        private void EnsurePhonePropAttached(Ped ped)
        {
            if (propHandle != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, propHandle))
            {
                if (Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, propHandle, ped.Handle)) return;
                AttachPhoneProp(ped);
                return;
            }

            propHandle = 0;
            var position = ped.Position;
            propHandle = Function.Call<int>(Hash.CREATE_OBJECT, phoneModelHash,
                position.X, position.Y, position.Z, false, true, false);
            if (propHandle == 0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, propHandle))
                throw new InvalidOperationException("The game did not create the phone prop.");

            Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, propHandle, true, true);
            Function.Call(Hash.SET_ENTITY_COLLISION, propHandle, false, false);
            AttachPhoneProp(ped);

            Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, phoneModelHash);
            modelRequested = false;
        }

        private void AttachPhoneProp(Ped ped)
        {
            int handBone = Function.Call<int>(Hash.GET_PED_BONE_INDEX, ped.Handle, RightHandPropBone);
            Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, propHandle, ped.Handle, handBone,
                0f, 0f, 0f, 0f, 0f, 0f, false, false, false, false, 2, true);
        }

        private void EnsurePhoneAnimationPlaying(Ped ped)
        {
            bool playing = Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM,
                ped.Handle, animationDictionary, PhoneClip, 3);
            if (playing)
            {
                animationStarted = true;
                return;
            }

            if (animationStarted && (DateTime.UtcNow - lastAnimationAttemptAt).TotalMilliseconds < 900)
                return;

            Function.Call(Hash.TASK_PLAY_ANIM, ped.Handle, animationDictionary, PhoneClip,
                4f, -4f, -1, UpperBodyLoopFlags, 0f, false, false, false);
            animationStarted = true;
            lastAnimationAttemptAt = DateTime.UtcNow;
            if (!presentationLogged)
            {
                presentationLogged = true;
                try { log?.Invoke("Phone hand animation requested: dictionary=" + animationDictionary +
                    ", clip=" + PhoneClip + ", prop=" + PhoneModelName + ", bone=PH_R_Hand (28422)."); }
                catch { }
            }
        }

        private void Stop()
        {
            bool hadResources = pedHandle != 0 || propHandle != 0 || animationDictionaryRequested || modelRequested;
            if (hadResources) SafeLog("Phone presentation cleanup started.");

            if (pedHandle != 0 && !string.IsNullOrEmpty(animationDictionary))
            {
                try
                {
                    if (Function.Call<bool>(Hash.DOES_ENTITY_EXIST, pedHandle) && animationStarted)
                    {
                        SafeLog("Phone presentation cleanup: stopping ped animation.");
                        Function.Call(Hash.STOP_ANIM_TASK, pedHandle, animationDictionary, PhoneClip, 1f);
                    }
                }
                catch (Exception error) { SafeLog("Phone presentation animation cleanup failed: " + error.Message); }
            }

            if (propHandle != 0)
            {
                try
                {
                    if (Function.Call<bool>(Hash.DOES_ENTITY_EXIST, propHandle))
                    {
                        SafeLog("Phone presentation cleanup: deleting attached prop through SHVDN Entity.Delete.");
                        Entity prop = Entity.FromHandle(propHandle);
                        if (prop != null && prop.Exists()) prop.Delete();
                    }
                }
                catch (Exception error) { SafeLog("Phone presentation prop cleanup failed: " + error.Message); }
            }

            if (animationDictionaryRequested && !string.IsNullOrEmpty(animationDictionary))
            {
                try
                {
                    SafeLog("Phone presentation cleanup: releasing animation dictionary.");
                    Function.Call(Hash.REMOVE_ANIM_DICT, animationDictionary);
                }
                catch (Exception error) { SafeLog("Phone presentation dictionary cleanup failed: " + error.Message); }
            }

            if (modelRequested && phoneModelHash != 0)
            {
                try
                {
                    SafeLog("Phone presentation cleanup: releasing prop model.");
                    Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, phoneModelHash);
                }
                catch (Exception error) { SafeLog("Phone presentation model cleanup failed: " + error.Message); }
            }

            pedHandle = 0;
            propHandle = 0;
            animationDictionary = null;
            phoneModelHash = 0;
            animationDictionaryRequested = false;
            modelRequested = false;
            animationStarted = false;
            presentationLogged = false;
            sessionStartedAt = DateTime.MinValue;
            lastAnimationAttemptAt = DateTime.MinValue;
            if (hadResources) SafeLog("Phone presentation cleanup complete.");
        }

        private void SafeLog(string message)
        {
            try { log?.Invoke(message); }
            catch { }
        }

        public void Dispose()
        {
            Stop();
            failureLogged = false;
        }
    }
}
