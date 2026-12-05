using Microsoft.UI.Xaml.Data;
using System;
using System.Globalization;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class IntegerPlusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => Offset(value, targetType, parameter, language, subtract: false);

        public object ConvertBack(object value, Type targetType, object parameter, string language) => Offset(value, targetType, parameter, language, subtract: true);

        private static object Offset(object value, Type targetType, object parameter, string language, bool subtract)
        {
            if (value == null) return null;

            try
            {
                var culture = string.IsNullOrEmpty(language) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(language);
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
