using System.Globalization;
using System.Windows.Data;

namespace Silmoon.Windows.Wpf.Converters
{
    public class IntegerPlusConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Offset(value, targetType, parameter, culture, subtract: false);

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Offset(value, targetType, parameter, culture, subtract: true);

        private static object? Offset(object? value, Type targetType, object? parameter, CultureInfo culture, bool subtract)
        {
            if (value is null) return null;

            try
            {
                decimal number = System.Convert.ToDecimal(value, culture);
                decimal offset = System.Convert.ToDecimal(parameter ?? 1m, culture);
                decimal result = subtract ? number - offset : number + offset;

                if (targetType == typeof(int)) return (int)result;
                if (targetType == typeof(uint)) return (uint)result;
                if (targetType == typeof(short)) return (short)result;
                if (targetType == typeof(ushort)) return (ushort)result;
                if (targetType == typeof(long)) return (long)result;
                if (targetType == typeof(ulong)) return (ulong)result;
                if (targetType == typeof(float)) return (float)result;
                if (targetType == typeof(double)) return (double)result;
                if (targetType == typeof(decimal)) return result;
                return result.ToString(culture);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                return value;
            }
        }
    }
}
