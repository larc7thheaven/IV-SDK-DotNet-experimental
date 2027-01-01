using System;
using System.Globalization;

namespace Manager.UI
{
    /// <summary>Converts between the numbers a slider works with and the type of a script's field.</summary>
    internal static class NumericFieldValue
    {
        /// <summary>
        /// Clamps <paramref name="value"/> into the range of the numeric <paramref name="type"/> and converts it, so a drag past
        /// the type's range (for example 300 on a byte) stores the limit instead of throwing <see cref="OverflowException"/>.
        /// </summary>
        public static object ConvertClamped(decimal value, Type type)
        {
            if (type == typeof(float) || type == typeof(double))
                return Convert.ChangeType(value, type, CultureInfo.InvariantCulture); // every decimal fits
            if (type == typeof(decimal))
                return value;

            decimal lowest = Convert.ToDecimal(type.GetField("MinValue").GetValue(null), CultureInfo.InvariantCulture);
            decimal highest = Convert.ToDecimal(type.GetField("MaxValue").GetValue(null), CultureInfo.InvariantCulture);

            return Convert.ChangeType(Math.Max(lowest, Math.Min(highest, Math.Round(value))), type, CultureInfo.InvariantCulture);
        }
        public static decimal ToDecimalClamped(float value)
        {
            if (float.IsNaN(value))
                return 0m;
            if (value >= (float)decimal.MaxValue)
                return decimal.MaxValue;
            if (value <= (float)decimal.MinValue)
                return decimal.MinValue;
            return (decimal)value;
        }
        public static int ToIntClamped(decimal value)
        {
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, value));
        }
    }
}