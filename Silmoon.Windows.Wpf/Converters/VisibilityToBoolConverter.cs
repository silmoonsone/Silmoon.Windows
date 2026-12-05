using Silmoon.Extensions;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Silmoon.Windows.Wpf.Converters
{
    public class VisibilityToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool visible = value is true;
            bool invert = (parameter as string).ToBool();
            return visible != invert ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool visible = value is Visibility.Visible;
            bool invert = (parameter as string).ToBool();
            return visible != invert;
        }
    }
}
