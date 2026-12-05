using Microsoft.UI.Xaml.Data;
using System;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class IsNotNullOrEmptyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => !IsNullOrEmptyConverter.IsEmpty(value);

        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }
}
