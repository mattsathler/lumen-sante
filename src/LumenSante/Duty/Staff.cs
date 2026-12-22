using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LumenSante.Characters;
using LumenSante.Persistence;

namespace LumenSante
{
    internal sealed class Employee
    {
        public string Id, Name;
        public StaffRole Role;
        public bool Female;
        public int Hour, FirstOff;
        internal StaffUniform Uniform => new StaffUniform(Role, Female);
        internal bool Works(DateTime day) => ((int)day.DayOfWeek - FirstOff + 7) % 7 >= 2;
        internal string Occurrence(DateTime start) => Id + "/" + start.Ticks;

        // The same employee keeps the same look across shifts and plugin reloads.
        internal void Style(CharacterAppearance appearance, int[] cuts, int tints, int facialStyles)
        {
            int seed = 17;
            foreach (char c in Id) seed = unchecked(seed * 31 + c);
            var random = new Random(seed);
            int color = random.Next(Math.Max(1, Math.Min(tints, 18)));
            appearance.HairColor = appearance.HairHighlight = color;
            if (cuts.Length > 0) appearance.Hair = cuts[random.Next(cuts.Length)];

            // Facial hair is a single overlay, including moustaches and combined styles.
            const int facial = 1;
            appearance.Overlays[facial] = -1;
            if (Female || facialStyles <= 0 || random.Next(4) == 0) return;
            const int moustache = 9;
            appearance.Overlays[facial] = facialStyles > moustache && random.Next(4) == 0
                ? moustache : random.Next(facialStyles);
            appearance.OverlayColors[facial] = color;
            appearance.Opacity[facial] = random.Next(70, 101) / 100f;
        }
    }

    internal sealed class Staff
    {
        public int Version;
        public Employee[] Members;
        internal static string[] Names(string type)
        {
            using (var reader = new StreamReader(typeof(Staff).Assembly.GetManifestResourceStream("Duty." + type + ".txt")))
            {
                var names = reader.ReadToEnd().Trim().Split('\n').Select(n => n.Trim()).ToArray();
                if (names.Length != 100 || names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 100 ||
                    names.Any(n => n.Length < 2 || n.Length > 32 || !n.All(char.IsLetter))) throw new InvalidDataException(type);
                return names;
            }
        }

        internal static Staff Create()
        {
            var first = Names("First");
            var last = Names("Last");
            var list = new List<Employee>();
            foreach (int hour in new[] { 6,14,22 })
                foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
                {
                    bool surgeon = role == StaffRole.Surgeon;
                    // Seven staggered pairs of days off leave five people every day.
                    for (int i = 0; i < (surgeon ? 3 : 7); i++)
                    {
                        int n = list.Count;
                        list.Add(new Employee { Id = role + "/" + hour + "/" + i, Role = role,
                            Hour = hour, FirstOff = surgeon ? 2*i : i, Female = n%2 == 1,
                            Name = first[(n*17%50) + (n%2)*50] + " " + last[n*37%100] });
                    }
                }
            return new Staff { Version = 1, Members = list.ToArray() };
        }

        internal static bool Valid(Staff staff)
        {
            if (staff?.Version != 1 || staff.Members?.Length != 72 || staff.Members.Any(m => m == null)) return false;
            var expected = Create().Members.ToDictionary(m => m.Id);
            return staff.Members.Select(m => m.Id).Distinct().Count() == 72 &&
                staff.Members.Select(m => m.Name).Distinct().Count() == 72 &&
                staff.Members.All(m => m.Id != null && expected.TryGetValue(m.Id, out var row) &&
                    row.Hour == m.Hour && row.FirstOff == m.FirstOff && row.Role == m.Role &&
                    row.Female == m.Female && row.Name == m.Name);
        }

        internal static DateTime Start(DateTime now) => now.Date.AddHours(now.Hour < 6 ? -2 : now.Hour < 14 ? 6 : now.Hour < 22 ? 14 : 22);
        internal IEnumerable<Employee> Active(DateTime now)
        {
            var start = Start(now);
            return Members.Where(m => m.Hour == start.Hour && m.Works(start));
        }
    }
}
