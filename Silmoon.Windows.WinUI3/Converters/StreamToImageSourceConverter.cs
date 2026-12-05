using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using System;
using System.IO;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class StreamToImageSourceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => ByteToImageSource(value as Stream);

        public object ConvertBack(object value, Type targetType, object parameter, string language) => null;

        public static ImageSource ByteToImageSource(Stream stream)
        {
            if (stream == null) return null;

            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.Length == 0 ? null : ByteArrayToImageSourceConverter.FromBuffer(buffer);
        }
    }
}
