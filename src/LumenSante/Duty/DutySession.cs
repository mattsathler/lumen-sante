using System;
using System.Collections.Generic;
using System.Linq;

namespace LumenSante
{
    // The restore action always targets the original ped, including a failed change.
    internal sealed class DutyOutfit
    {
        Action restore;
        internal bool Equipped => restore != null;
        internal void Change(Action wear, Action undo)
        {
            Restore();
            restore = undo;
            try { wear(); }
            catch { Restore(); throw; }
        }
        internal void Restore()
        {
            restore?.Invoke();
            restore = null;
        }
    }

    internal sealed class ShiftReservations
    {
        readonly Dictionary<string,Employee> assigned = new Dictionary<string,Employee>();
        internal Employee[] Team { get; private set; } = Array.Empty<Employee>();
        internal DateTime Start { get; private set; }
        internal bool Change(Staff staff, DateTime now)
        {
            var start = staff == null ? default : Staff.Start(now);
            if (start == Start) return false;
            Start = start;
            Team = staff?.Active(now).ToArray() ?? Array.Empty<Employee>();
            return true;
        }
        internal Employee Available(string role, Func<Persistence.StaffUniform,bool> available = null) =>
            Team.FirstOrDefault(m => m.Role.ToString() == role && (available == null || available(m.Uniform)) &&
                !assigned.Values.Any(a => a.Id == m.Id));
        internal void Take(string place, Employee member) => assigned.Add(place, member);
        internal void Release(string place) => assigned.Remove(place);
        internal void Clear() => assigned.Clear();
    }
}
