using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace LumenSante.Runtime
{
    // All Lumen map markers must register ownership here when created.
    internal sealed class StoryBlipVisibility : IDisposable
    {
        private sealed class Snapshot
        {
            internal int Display;
        }
        private readonly Dictionary<int, Snapshot> hidden = new Dictionary<int, Snapshot>();
        private readonly HashSet<int> owned = new HashSet<int>();

        internal void Register(Blip blip)
        {
            if (blip == null || !blip.Exists()) throw new ArgumentException("A live blip is required.", nameof(blip));
            if (hidden.TryGetValue(blip.Handle, out var previous))
            {
                Function.Call(Hash.SET_BLIP_DISPLAY, blip.Handle, previous.Display);
                hidden.Remove(blip.Handle);
            }
            owned.Add(blip.Handle);
        }

        internal void Unregister(Blip blip)
        {
            if (blip != null) owned.Remove(blip.Handle);
        }

        internal bool IsOwned(Blip blip) => blip != null && owned.Contains(blip.Handle);

        internal void Update(bool doctorActive)
        {
            if (!doctorActive) { Restore(); return; }
            int playerBlip = Function.Call<int>(Hash.GET_MAIN_PLAYER_BLIP_ID);
            int waypoint = WaypointTeleporter.ActiveWaypoint();
            var existing = new HashSet<int>();
            foreach (var blip in World.GetAllBlips())
            {
                if (!blip.Exists()) continue;
                existing.Add(blip.Handle);
                if (blip.Handle == waypoint)
                {
                    if (hidden.TryGetValue(waypoint, out var original))
                    {
                        Function.Call(Hash.SET_BLIP_DISPLAY, waypoint, original.Display);
                        hidden.Remove(waypoint);
                    }
                    continue;
                }
                if (blip.Handle == playerBlip || owned.Contains(blip.Handle)) continue;
                if (!hidden.TryGetValue(blip.Handle, out var previous))
                {
                    previous = new Snapshot { Display = Function.Call<int>(Hash.GET_BLIP_INFO_ID_DISPLAY, blip.Handle) };
                    hidden.Add(blip.Handle, previous);
                }
                // Display zero removes the marker from both map and radar, including selection.
                Function.Call(Hash.SET_BLIP_DISPLAY, blip.Handle, 0);
            }
            var vanished = new List<int>();
            foreach (int handle in hidden.Keys) if (!existing.Contains(handle)) vanished.Add(handle);
            foreach (int handle in vanished) hidden.Remove(handle);
            owned.RemoveWhere(handle => !new Blip(handle).Exists());
        }

        private void Restore()
        {
            foreach (var entry in hidden)
            {
                var blip = new Blip(entry.Key);
                if (blip.Exists()) Function.Call(Hash.SET_BLIP_DISPLAY, entry.Key, entry.Value.Display);
            }
            hidden.Clear();
        }

        public void Dispose() { Restore(); owned.Clear(); }
    }
}
