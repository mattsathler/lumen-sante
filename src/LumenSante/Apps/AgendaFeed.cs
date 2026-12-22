using System;
using System.Collections.Generic;
using System.Linq;
using LumenSante.Apps.Ride4u;

namespace LumenSante.Apps
{
    internal enum AgendaStatus { Scheduled, Completed, Cancelled, Started, Declined, Closed, Waived, Missed }
    internal enum AgendaTarget { None, Schedule, Events, History, Workshop, Hospital }

    internal sealed class AgendaEvent
    {
        internal const int Version = 1;
        internal readonly string Doctor, Producer, Instance, Category, Title, Description, Location;
        internal readonly DateTime Start, End;
        internal readonly AgendaStatus Status;
        internal readonly AgendaTarget Target;
        internal readonly bool AllDay;
        internal (string Producer, string Instance) Key => (Producer, Instance);

        internal AgendaEvent(string doctor, string producer, string instance, string category, string title,
            DateTime start, DateTime end, string location = "", string description = "",
            AgendaStatus status = AgendaStatus.Scheduled, AgendaTarget target = AgendaTarget.None, bool allDay = false)
        {
            Doctor = doctor;
            Producer = producer;
            Instance = instance;
            Category = category;
            Title = title;
            Start = start;
            End = end;
            Location = location;
            Description = description;
            Status = status;
            Target = target;
            AllDay = allDay;
        }

        internal static bool ValidText(string value, int max) =>
            !string.IsNullOrWhiteSpace(value) && value.Length <= max && !value.Any(char.IsControl);

        internal bool Valid(string doctor, string producer) =>
            Doctor == doctor && Producer == producer && ValidText(Instance, 160) &&
            ValidText(Category, 32) && ValidText(Title, 180) &&
            (Description == "" || ValidText(Description, 1200)) && (Location == "" || ValidText(Location, 160)) &&
            Start != default && Start.Kind == DateTimeKind.Unspecified && End.Kind == Start.Kind &&
            (End > Start || (!AllDay && End == Start && producer != "career")) &&
            (!AllDay || (Start.TimeOfDay == TimeSpan.Zero && End.TimeOfDay == TimeSpan.Zero)) &&
            Enum.IsDefined(typeof(AgendaStatus), Status);

        internal bool Same(AgendaEvent other) => Key == other.Key && Doctor == other.Doctor &&
            Category == other.Category && Title == other.Title && Description == other.Description &&
            Location == other.Location && Start == other.Start && End == other.End &&
            Status == other.Status && Target == other.Target && AllDay == other.AllDay;

        internal bool On(DateTime date) => Start.Date <= date && (End > date || Start.Date == date);
    }

    // Each read replaces the whole snapshot. Never publish a partially enumerated source.
    internal sealed class AgendaFeed
    {
        private readonly Dictionary<string, Func<string, DateTime, IEnumerable<AgendaEvent>>> sources =
            new Dictionary<string, Func<string, DateTime, IEnumerable<AgendaEvent>>>();
        private readonly Action<string> log;
        private readonly HashSet<string> failures = new HashSet<string>();
        internal AgendaFeed(Action<string> log = null) => this.log = log;
        internal void Register(string id, Func<string, DateTime, IEnumerable<AgendaEvent>> read)
        {
            if (!AgendaEvent.ValidText(id, 48) || read == null) throw new ArgumentException(nameof(id));
            sources.Add(id, read);
        }

        internal AgendaEvent[] Read(string doctor, DateTime now, out string warning)
        {
            var result = new List<AgendaEvent>();
            var errors = new List<string>();
            if (!sources.ContainsKey("career")) errors.Add("Plantões indisponíveis");
            if (!AgendaEvent.ValidText(doctor, 128)) { warning = "Médico indisponível"; return result.ToArray(); }
            foreach (var source in sources)
            {
                try
                {
                    var rows = new Dictionary<string, AgendaEvent>();
                    foreach (var item in source.Value(doctor, now))
                        if (item != null && item.Valid(doctor, source.Key)) rows[item.Instance] = item;
                    result.AddRange(rows.Values);
                    failures.Remove(source.Key);
                }
                catch (Exception ex)
                {
                    errors.Add(source.Key + " indisponível");
                    if (failures.Add(source.Key)) log?.Invoke("Agenda " + source.Key + ": " + ex.Message);
                }
            }
            warning = string.Join(" · ", errors);
            return result.OrderBy(e => e.Start).ThenBy(e => e.Producer).ThenBy(e => e.Instance).ToArray();
        }

        internal void Revoke() => sources.Clear();

        internal static IEnumerable<AgendaEvent> Repairs(string doctor, Ride4uVehicle[] fleet)
        {
            foreach (var car in fleet.Where(c => c.InService && c.ServiceDueTicks <= DateTime.MaxValue.Ticks))
            {
                var due = new DateTime(car.ServiceDueTicks);
                yield return new AgendaEvent(doctor, "ride4u", car.ServiceCommandId ?? car.Id, "Oficina", "Oficina · " + car.Name,
                    due, due, description: "Previsão de término do serviço da Ride4U.", target: AgendaTarget.Workshop);
            }
        }
    }
}
