using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace LumenSante.Academics
{
    internal sealed class UlsaEventVenue
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Region { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        internal bool Valid() => !string.IsNullOrWhiteSpace(Id) && !string.IsNullOrWhiteSpace(Name) &&
            !string.IsNullOrWhiteSpace(Region) && new[] { "hospital", "university-annex", "hotel", "auditorium" }.Contains(Category) &&
            !double.IsNaN(X) && !double.IsInfinity(X) && Math.Abs(X) <= 5000 &&
            !double.IsNaN(Y) && !double.IsInfinity(Y) && Math.Abs(Y) <= 10000 &&
            !double.IsNaN(Z) && !double.IsInfinity(Z) && Z >= -100 && Z <= 2000;
    }

    internal sealed class UlsaEventDefinition
    {
        public string Id { get; set; }
        public string CourseId { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string VenueId { get; set; }
    }

    internal sealed class UlsaEventCatalogDocument
    {
        public List<UlsaEventVenue> Venues { get; set; }
        public List<UlsaEventDefinition> Events { get; set; }
    }

    internal sealed class UlsaEventOffer
    {
        internal string OccurrenceId { get; }
        internal string EventId { get; }
        internal string CourseId { get; }
        internal string CourseTitle { get; }
        internal string Title { get; }
        internal string Summary { get; }
        internal string Venue { get; }
        internal string Region { get; }
        internal string VenueCategory { get; }
        internal double X { get; }
        internal double Y { get; }
        internal double Z { get; }
        internal DateTime StartsAt { get; }
        internal DateTime MapVisibleAt => StartsAt.AddDays(-1);
        internal int DurationHours { get; }
        internal int Price { get; }
        internal string State { get; }
        internal DateTime WindowOpens => StartsAt.AddMinutes(-30);
        internal DateTime WindowCloses => StartsAt.AddMinutes(30);

        internal UlsaEventOffer(string occurrenceId, UlsaEventDefinition definition, UlsaEventVenue venue,
            DateTime startsAt, int durationHours, int price, string state)
        {
            OccurrenceId = occurrenceId;
            EventId = definition.Id;
            CourseId = definition.CourseId;
            CourseTitle = Course.Find(definition.CourseId).Title;
            Title = definition.Title;
            Summary = definition.Summary;
            Venue = venue.Name;
            Region = venue.Region;
            VenueCategory = venue.Category;
            X = venue.X;
            Y = venue.Y;
            Z = venue.Z;
            StartsAt = startsAt;
            DurationHours = durationHours;
            Price = price;
            State = state;
        }

        internal bool IsAvailable(DateTime now) => now >= WindowOpens && now <= WindowCloses;
    }

    internal static class UlsaEventCatalog
    {
        private static readonly DateTime WeekEpoch = new DateTime(2026, 1, 5);
        private static readonly UlsaEventCatalogDocument Document = Load();
        private static readonly Dictionary<string, UlsaEventVenue> Venues = Document.Venues.ToDictionary(v => v.Id, StringComparer.Ordinal);
        private static readonly Dictionary<string, UlsaEventDefinition> Events = Document.Events.ToDictionary(e => e.Id, StringComparer.Ordinal);
        private static readonly Dictionary<string, UlsaEventDefinition[]> Courses = Course.Catalog.ToDictionary(
            c => c.Id, c => Document.Events.Where(e => e.CourseId == c.Id).OrderBy(e => e.Id, StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);

        internal static UlsaEventDefinition Find(string id) => id != null && Events.TryGetValue(id, out var item) ? item : null;

        internal static UlsaEventOffer ForWeek(string courseId, DateTime monday, string state = null)
        {
            if (!Courses.TryGetValue(courseId ?? string.Empty, out var choices) || choices.Length == 0) return null;
            monday = monday.Date.AddDays(-(((int)monday.DayOfWeek + 6) % 7));
            int week = (int)((monday - WeekEpoch).TotalDays / 7);
            int courseIndex = Array.FindIndex(Course.Catalog.ToArray(), c => c.Id == courseId);
            int eventIndex = Mod(week + courseIndex * 7, choices.Length);
            var definition = choices[eventIndex];
            var venue = Venues[definition.VenueId];
            int duration = 1 + Mod(week * 3 + courseIndex, 4);
            int startSpan = 6 - duration; // End by 23:00, including a four-hour event.
            int hour = 18 + Mod(week + courseIndex * 2 + eventIndex, startSpan);
            int day = Mod(week * 2 + courseIndex + eventIndex, 5);
            var startsAt = monday.AddDays(day).AddHours(hour);
            int price = Mod(eventIndex + courseIndex, 4) == 0 ? 0 :
                50 * (1 + Mod(eventIndex * 7 + courseIndex * 3, 10));
            string occurrenceId = courseId + "-" + monday.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            return new UlsaEventOffer(occurrenceId, definition, venue, startsAt, duration, price, state);
        }

        internal static IReadOnlyList<UlsaEventDefinition> ForCourse(string courseId) =>
            Courses.TryGetValue(courseId ?? string.Empty, out var events) ? events : Array.Empty<UlsaEventDefinition>();

        private static int Mod(int value, int divisor) => ((value % divisor) + divisor) % divisor;

        private static UlsaEventCatalogDocument Load()
        {
            using (var stream = typeof(UlsaEventCatalog).Assembly.GetManifestResourceStream("ULSA.Events.json"))
            {
                if (stream == null) throw new InvalidDataException("ULSA event catalog resource is missing.");
                using (var reader = new StreamReader(stream))
                {
                    var document = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                        .Deserialize<UlsaEventCatalogDocument>(reader.ReadToEnd());
                    Validate(document);
                    return document;
                }
            }
        }

        private static void Validate(UlsaEventCatalogDocument document)
        {
            if (document?.Venues == null || document.Events == null || document.Events.Count < Course.Catalog.Count * 20 ||
                document.Venues.Count < 8 || document.Venues.Any(v => v == null || !v.Valid()) ||
                document.Venues.Select(v => v.Id).Distinct(StringComparer.Ordinal).Count() != document.Venues.Count ||
                document.Events.Any(e => e == null || string.IsNullOrWhiteSpace(e.Id) || Course.Find(e.CourseId) == null ||
                    string.IsNullOrWhiteSpace(e.Title) || e.Title.Length > 100 || e.Title.Any(char.IsControl) ||
                    string.IsNullOrWhiteSpace(e.Summary) || e.Summary.Length > 300 || e.Summary.Any(char.IsControl) ||
                    !document.Venues.Any(v => v.Id == e.VenueId)) ||
                document.Events.Select(e => e.Id).Distinct(StringComparer.Ordinal).Count() != document.Events.Count ||
                document.Events.Select(e => e.Title).Distinct(StringComparer.Ordinal).Count() != document.Events.Count ||
                document.Events.Select(e => e.Summary).Distinct(StringComparer.Ordinal).Count() != document.Events.Count)
                throw new InvalidDataException("ULSA event catalog contains invalid or duplicate data.");

            var requiredCategories = new[] { "hospital", "university-annex", "hotel", "auditorium" };
            foreach (var course in Course.Catalog)
            {
                var events = document.Events.Where(e => e.CourseId == course.Id).ToArray();
                if (events.Length < 20 || requiredCategories.Any(category =>
                    !events.Any(e => document.Venues.Any(v => v.Id == e.VenueId && v.Category == category))))
                    throw new InvalidDataException("ULSA event catalog is incomplete for " + course.Id + ".");
            }
            if (!document.Events.Any(e => document.Venues.Any(v => v.Id == e.VenueId && v.Id == "sandy-shores")))
                throw new InvalidDataException("ULSA event catalog must include Sandy Shores Medical Center.");
        }
    }

    internal sealed class UlsaEventTransaction
    {
        public string OccurrenceId { get; set; }
        public string EventId { get; set; }
        public string CourseId { get; set; }
        public string State { get; set; }
        public long ScheduledTicks { get; set; }
        public long StartedTicks { get; set; }
        public int DurationHours { get; set; }
        public int Price { get; set; }

        internal bool Valid()
        {
            var definition = UlsaEventCatalog.Find(EventId);
            bool requiresStart = State == "Started" || State == "Completed";
            bool mayHaveStarted = requiresStart || State == "RefundPending" || State == "Refunded";
            if (string.IsNullOrWhiteSpace(OccurrenceId) || OccurrenceId.Length > 64 || definition == null ||
                definition.CourseId != CourseId || !OccurrenceId.StartsWith(CourseId + "-", StringComparison.Ordinal) ||
                !(State == "Debiting" || State == "Started" || State == "RefundPending" || State == "Completed" ||
                    State == "Refunded" || State == "Declined") ||
                ScheduledTicks <= DateTime.MinValue.Ticks || ScheduledTicks > DateTime.MaxValue.Ticks) return false;
            string date = OccurrenceId.Substring(CourseId.Length + 1);
            if (!DateTime.TryParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var monday) ||
                monday.DayOfWeek != DayOfWeek.Monday) return false;
            var expected = UlsaEventCatalog.ForWeek(CourseId, monday);
            return expected.OccurrenceId == OccurrenceId && expected.EventId == EventId &&
                expected.StartsAt.Ticks == ScheduledTicks && expected.DurationHours == DurationHours && expected.Price == Price &&
                (requiresStart ? StartedTicks > DateTime.MinValue.Ticks && StartedTicks <= DateTime.MaxValue.Ticks :
                    mayHaveStarted ? StartedTicks == 0 || (StartedTicks > DateTime.MinValue.Ticks && StartedTicks <= DateTime.MaxValue.Ticks) : StartedTicks == 0) &&
                DurationHours >= 1 && DurationHours <= 4 && Price >= 0 && Price <= 500 && Price % 50 == 0;
        }

        internal UlsaEventTransaction Copy() => new UlsaEventTransaction
        {
            OccurrenceId = OccurrenceId, EventId = EventId, CourseId = CourseId, State = State,
            ScheduledTicks = ScheduledTicks, StartedTicks = StartedTicks, DurationHours = DurationHours, Price = Price
        };
    }
}
