using System.Windows;
using System.Windows.Documents;

namespace Silmoon.Windows.Wpf
{
    public static class DragPreviewExtension
    {
        public static IDisposable? ShowDragPreview(this FrameworkElement source, FrameworkElement row, Point anchor)
        {
            if (row.ActualWidth <= 0 || row.ActualHeight <= 0 || AdornerLayer.GetAdornerLayer(source) is not { } layer) return null;
            return new DragPreviewAdorner(layer, source, [row], row, anchor, 1, row.ActualWidth);
        }
    }
}
