using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Silmoon.Windows.Wpf.Converters
{
    public class HasContentToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool hasContent = value switch
            {
                null => false,
                string text => text.Length > 0,
                ICollection collection => collection.Count > 0,
                IEnumerable items => items.Cast<object?>().Any(),
                _ => true,
            };
            return hasContent ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
