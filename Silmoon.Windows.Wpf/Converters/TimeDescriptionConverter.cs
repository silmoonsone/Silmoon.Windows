using Silmoon.Extensions;
using System.Globalization;
using System.Windows.Data;

namespace Silmoon.Windows.Wpf.Converters
{
    public class TimeDescriptionConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is DateTime dateTime ? dateTime.GetDescription() : value;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Convert(value, targetType, parameter, culture);
    }
}
