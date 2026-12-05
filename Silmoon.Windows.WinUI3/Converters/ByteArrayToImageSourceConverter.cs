using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.IO;

namespace Silmoon.Windows.WinUI3.Converters
{
    public class ByteArrayToImageSourceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => ByteToImageSource(value as byte[]);

        public object ConvertBack(object value, Type targetType, object parameter, string language) => null;

        public static ImageSource ByteToImageSource(byte[] imageBytes)
        {
            if (imageBytes == null || imageBytes.Length == 0) return null;

            using var buffer = new MemoryStream(imageBytes, writable: false);
            return FromBuffer(buffer);
        }

        internal static ImageSource FromBuffer(MemoryStream buffer)
        {
            buffer.Position = 0;
            using var source = buffer.AsRandomAccessStream();
            var image = new BitmapImage();
            image.SetSource(source);
            return image;
        }
    }
}
