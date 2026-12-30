using System;
using System.Collections.Generic;

namespace LumenSante.Runtime
{
    internal interface IInteriorStreaming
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

    // Own only changes made by this transition, including the remote load scene.
    internal sealed class StreamedInterior : IDisposable
    {
        private readonly IInteriorStreaming native;
        private readonly bool remote;
        private readonly string label;
        private readonly Action<string> log;
        private int interior;
        internal int Handle => interior;
        private bool pin, restoreDisabled, restoreCapped, scene, prepared;
        internal string Stage { get; private set; } = "lookup";
        internal string Status => "stage=" + Stage + "; interior=" + interior + "; pinned=" + pin + "; sceneOwned=" + scene + "; ready=" + prepared;
        internal StreamedInterior(IInteriorStreaming native, Action<string> log, bool remote = false)
        {
            this.native = native;
            this.log = log;
            this.remote = remote;
            label = remote ? "Residence" : "Mugshot";
        }

        private bool StartScene()
        {
            if (scene) return true;
            Stage = "scene start";
            if (native.SceneActive || native.Switching) return false;
            scene = native.StartScene();
            if (scene) log(label + " load scene started.");
            return scene;
        }

        internal bool Update()
        {
            if (prepared) return true;
            // A distant apartment may not resolve at all until streaming has started.
            if (remote && !StartScene()) return false;
            if (interior == 0)
            {
                Stage = "lookup";
                int found = native.FindInterior();
                if (found == 0) return false;
                interior = found;
                bool disabled = native.Disabled(interior), capped = native.Capped(interior);
                log(label + " acquired: " + interior + "; disabled=" + disabled + "; capped=" + capped);
                if (disabled) { restoreDisabled = true; native.Disable(interior, false); }
                if (capped) { restoreCapped = true; native.Cap(interior, false); }
                pin = true; native.Pin(interior);
                native.Refresh(interior);
            }
            if (!StartScene()) return false;
            Stage = "interior readiness";
            if (!native.Ready(interior)) return false;
            Stage = "scene load";
            if (!native.SceneLoaded) return false;
            native.StopScene(); scene = false;
            prepared = true;
            Stage = "ready";
            log(label + " interior and load scene ready.");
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
            if (errors.Count > 0) throw new AggregateException(label + " streaming cleanup failed.", errors);
        }
    }
}
