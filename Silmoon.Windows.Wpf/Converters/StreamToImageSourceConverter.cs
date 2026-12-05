using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Silmoon.Windows.Wpf.Converters
{
    public class StreamToImageSourceConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => ByteToImageSource(value as Stream);

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;

        public static ImageSource? ByteToImageSource(Stream? stream)
        {
            if (stream is null) return null;
            if (!stream.CanSeek)
            {
                using var buffered = new MemoryStream();
                stream.CopyTo(buffered);
                return ByteToImageSource(buffered);
            }
            if (stream.Length == 0) return null;

            long position = stream.Position;
            try
            {
                stream.Position = 0;
                var image = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                image.Freeze();
                return image;
            }
            finally
            {
                stream.Position = position;
            }
        }
    }
}
