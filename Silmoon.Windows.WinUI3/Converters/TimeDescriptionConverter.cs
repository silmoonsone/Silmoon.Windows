using Microsoft.UI.Xaml.Data;
using Silmoon.Extensions;
using System;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class TimeDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => value is DateTime dateTime ? dateTime.GetDescription() : value;

        public object ConvertBack(object value, Type targetType, object parameter, string language) => Convert(value, targetType, parameter, language);
    }
}
