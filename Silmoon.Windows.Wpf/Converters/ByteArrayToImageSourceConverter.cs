using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;

namespace Silmoon.Windows.Wpf.Converters
{
    public class ByteArrayToImageSourceConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => ByteToImageSource(value as byte[]);

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;

        public static ImageSource? ByteToImageSource(byte[]? imageBytes)
        {
            if (imageBytes is null || imageBytes.Length == 0) return null;

            using var stream = new MemoryStream(imageBytes, writable: false);
            return StreamToImageSourceConverter.ByteToImageSource(stream);
        }
    }
}
