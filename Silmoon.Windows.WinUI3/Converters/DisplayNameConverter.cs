using Microsoft.UI.Xaml.Data;
using Silmoon.Extensions;
using System;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class DisplayNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => value is Enum enumValue ? enumValue.GetDisplayName() : value;

        public object ConvertBack(object value, Type targetType, object parameter, string language) => Convert(value, targetType, parameter, language);
    }
}
