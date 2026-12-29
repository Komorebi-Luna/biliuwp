using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class PlayerPreferences
    {
        internal static readonly double[] Defaults = { 4.0, 3.0, 2.5, 2.0, 1.5, 1.25, 1.0, 0.75, 0.5 };
        internal const int Limit = 24;

        internal static bool Parse(string text, out double rate)
        {
            const NumberStyles styles = NumberStyles.AllowDecimalPoint;
            text = text?.Trim();
            if (!double.TryParse(text, styles, CultureInfo.InvariantCulture, out rate)
                && !double.TryParse(text, styles, CultureInfo.CurrentCulture, out rate)) return false;
            if (!(rate >= .5 && rate <= 4)) return false;
            rate = Math.Round(rate, 2, MidpointRounding.AwayFromZero);
            return true;
        }

        internal static List<double> Custom(string stored)
        {
            var values = new HashSet<double>();
            foreach (var part in (stored ?? "").Split(';'))
            {
                if (Parse(part, out var speed) && !Defaults.Contains(speed)) values.Add(speed);
                if (values.Count == Limit) break;
            }
            return values.OrderByDescending(x => x).ToList();
        }

        internal static IEnumerable<double> All(string stored) =>
            Defaults.Concat(Custom(stored)).OrderByDescending(x => x);

        internal static string Serialize(IEnumerable<double> values) =>
            string.Join(";", values.Select(x => x.ToString("0.##", CultureInfo.InvariantCulture)));
    }
}
