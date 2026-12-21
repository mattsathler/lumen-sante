using System;
using System.Collections.Generic;
using System.Globalization;

namespace LumenSante.Runtime
{
    internal static class PickerValueRules
    {
        internal static int[] Filter(int count, Func<int, bool> isValid, bool includeNone = false)
        {
            var values = new List<int>(Math.Max(0, count) + (includeNone ? 1 : 0));
            if (includeNone) values.Add(-1);
            if (count > 0)
                for (int value = 0; value < count; value++)
                    if (isValid == null || isValid(value)) values.Add(value);
            return values.ToArray();
        }

        internal static bool Contains(IReadOnlyList<int> values, int value)
        {
            if (values == null) return false;
            for (int i = 0; i < values.Count; i++)
                if (values[i] == value) return true;
            return false;
        }

        internal static int Step(IReadOnlyList<int> values, int current, int direction)
        {
            if (values == null || values.Count == 0) return current;
            int index = -1;
            for (int i = 0; i < values.Count; i++)
                if (values[i] == current) { index = i; break; }
            if (index < 0) return values[0];
            int next = (index + (direction < 0 ? -1 : 1) + values.Count) % values.Count;
            return values[next];
        }

        internal static bool TryParse(string text, int minimum, int maximum, Func<int, bool> isValid, out int value)
        {
            value = 0;
            return minimum <= maximum && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
                value >= minimum && value <= maximum && (isValid == null || isValid(value));
        }
    }
}
