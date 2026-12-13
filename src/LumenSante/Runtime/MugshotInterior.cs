using System;
using System.Collections.Generic;

namespace LumenSante.Runtime
{
    internal interface IMugshotStreaming
    {
        int FindInterior();
        bool Disabled(int interior);
        bool Capped(int interior);
        void Disable(int interior, bool value);
        void Cap(int interior, bool value);
        void Pin(int interior);
        void Unpin(int interior);
        void Refresh(int interior);
        bool Ready(int interior);
        bool SceneActive { get; }
        bool Switching { get; }
        bool SceneLoaded { get; }
        bool StartScene();
        void StopScene();
    }

    // Own only the changes made by this editor; never stop another script's load scene.
    internal sealed class MugshotInterior : IDisposable
    {
        private readonly IMugshotStreaming native;
        private readonly Action<string> log;
        private int interior;
        private bool pin, restoreDisabled, restoreCapped, scene, prepared;
        internal string Status => "interior=" + interior + "; pinned=" + pin + "; sceneOwned=" + scene + "; ready=" + prepared;
        internal MugshotInterior(IMugshotStreaming native, Action<string> log)
        { this.native = native; this.log = log; }

        internal bool Update()
        {
            if (prepared) return true;
            if (interior == 0)
            {
                int found = native.FindInterior();
                if (found == 0) return false;
                interior = found;
                bool disabled = native.Disabled(interior), capped = native.Capped(interior);
                log("Mugshot acquired: " + interior + "; disabled=" + disabled + "; capped=" + capped);
                if (disabled) { restoreDisabled = true; native.Disable(interior, false); }
                if (capped) { restoreCapped = true; native.Cap(interior, false); }
                pin = true; native.Pin(interior);
                native.Refresh(interior);
            }
            if (!scene)
            {
                if (native.SceneActive || native.Switching) return false;
                scene = native.StartScene();
                if (!scene) return false;
                log("Mugshot load scene started.");
            }
            if (!native.Ready(interior) || !native.SceneLoaded) return false;
            native.StopScene(); scene = false;
            prepared = true;
            log("Mugshot interior and load scene ready.");
            return true;
        }

        public void Dispose()
        {
            var errors = new List<Exception>();
            void Release(Action action) { try { action(); } catch (Exception error) { errors.Add(error); } }
            if (scene) Release(() => { native.StopScene(); scene = false; });
            if (pin) Release(() => { native.Unpin(interior); pin = false; });
            if (restoreCapped) Release(() => { native.Cap(interior, true); restoreCapped = false; });
            if (restoreDisabled) Release(() => { native.Disable(interior, true); restoreDisabled = false; });
            prepared = false;
            if (errors.Count > 0) throw new AggregateException("Mugshot streaming cleanup failed.", errors);
        }
    }
}
