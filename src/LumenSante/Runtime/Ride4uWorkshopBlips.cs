using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using LumenSante.Characters;

namespace LumenSante.Runtime
{
    internal sealed class Ride4uWorkshopBlips : IDisposable
    {
        private readonly StoryBlipVisibility visibility;
        private readonly Action<string> log;
        private readonly Dictionary<string, Blip> markers = new Dictionary<string, Blip>(StringComparer.Ordinal);

        internal Ride4uWorkshopBlips(StoryBlipVisibility visibility, Action<string> log)
        {
            this.visibility = visibility;
            this.log = log;
        }

        internal void Update(bool doctorActive)
        {
            if (!doctorActive)
            {
                RemoveAll();
                return;
            }

            foreach (var workshop in Ride4uService.Workshops)
                Ensure(workshop);
        }

        private void Ensure(Ride4uService.Workshop workshop)
        {
            if (markers.TryGetValue(workshop.Name, out var current) && current != null && current.Exists()) return;
            if (current != null) markers.Remove(workshop.Name);
            try
            {
                var point = workshop.Location;
                var marker = World.CreateBlip(new Vector3(point.X, point.Y, point.Z));
                if (marker == null || !marker.Exists()) throw new InvalidOperationException("Workshop map marker could not be created.");
                visibility.Register(marker);
                marker.Sprite = BlipSprite.Repair;
                marker.Color = BlipColor.Yellow;
                marker.DisplayType = BlipDisplayType.BothMapSelectable;
                marker.Name = "Ride4U · Oficina · " + workshop.Name;
                marker.IsShortRange = false;
                markers[workshop.Name] = marker;
            }
            catch (Exception error)
            {
                log?.Invoke("Ride4U workshop blip failed for " + workshop.Name + ": " + error.Message);
                Remove(workshop.Name);
            }
        }

        private void RemoveAll()
        {
            foreach (string name in new List<string>(markers.Keys)) Remove(name);
        }

        private void Remove(string name)
        {
            if (!markers.TryGetValue(name, out var marker)) return;
            markers.Remove(name);
            try
            {
                visibility.Unregister(marker);
                if (marker != null && marker.Exists()) marker.Delete();
            }
            catch (Exception error) { log?.Invoke("Ride4U workshop blip cleanup failed for " + name + ": " + error.Message); }
        }

        public void Dispose() => RemoveAll();
    }
}
