using Microsoft.UI.Xaml.Data;
using System;
using System.Collections;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class IsNullOrEmptyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => IsEmpty(value);

        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();

        internal static bool IsEmpty(object value) => value switch
        {
            string text => text.Length == 0,
            ICollection collection => collection.Count == 0,
            _ => true,
        };
    }
}
