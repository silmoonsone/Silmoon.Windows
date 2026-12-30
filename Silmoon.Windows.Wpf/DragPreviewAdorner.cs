using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Silmoon.Windows.Wpf
{
    sealed class DragPreviewAdorner : Adorner, IDisposable
    {
        AdornerLayer Layer { get; }
        RenderTargetBitmap Image { get; }
        Point Anchor { get; }
        Point Position { get; set; }

        public DragPreviewAdorner(AdornerLayer layer, FrameworkElement source, FrameworkElement[] rows, FrameworkElement row, Point anchor, int count, double width) : base(source)
        {
            Layer = layer;
            IsHitTestVisible = false;
            Opacity = 0.9;
            var dpi = VisualTreeHelper.GetDpi(row);
            var badge = count > 1 ? new FormattedText($"{count} 项", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 12, row.TryFindResource("TextOnAccentFillColorPrimaryBrush") as Brush ?? SystemColors.HighlightTextBrush, dpi.PixelsPerDip) : null;
            width = anchor.X >= width ? row.ActualWidth : Math.Min(row.ActualWidth, width);
            var height = rows.Sum(x => x.ActualHeight);
            var y = rows.TakeWhile(x => x != row).Sum(x => x.ActualHeight);
            Anchor = new Point(anchor.X + 1, anchor.Y + y + 1);
            var size = new Size(width + 2 + (badge == null ? 0 : badge.Width + 22), height + 2);
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                var background = row.TryFindResource("SolidBackgroundFillColorTertiaryBrush") as Brush ?? SystemColors.WindowBrush;
                var border = row.TryFindResource("SurfaceStrokeColorFlyoutBrush") as Brush ?? SystemColors.ActiveBorderBrush;
                context.DrawRoundedRectangle(background, new Pen(border, 1), new Rect(0.5, 0.5, size.Width - 1, size.Height - 1), 4, 4);
                context.PushClip(new RectangleGeometry(new Rect(1, 1, width, height)));
                double top = 1;
                foreach (var item in rows)
                {
                    context.DrawRectangle(new VisualBrush(item), null, new Rect(new Point(1, top), item.RenderSize));
                    top += item.ActualHeight;
                }
                context.Pop();
                if (badge != null)
                {
                    var center = y + 1 + row.ActualHeight / 2;
                    var accent = row.TryFindResource("AccentFillColorDefaultBrush") as Brush ?? SystemColors.HighlightBrush;
                    context.DrawRoundedRectangle(accent, null, new Rect(width + 5, center - 10, badge.Width + 14, 20), 10, 10);
                    context.DrawText(badge, new Point(width + 12, center - badge.Height / 2));
                }
            }
            Image = new RenderTargetBitmap((int)Math.Ceiling(size.Width * dpi.DpiScaleX), (int)Math.Ceiling(size.Height * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            Image.Render(visual);
            Image.Freeze();
            Layer.Add(this);
            source.PreviewGiveFeedback += Source_PreviewGiveFeedback;
            Move(Mouse.GetPosition(Layer));
        }

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out System.Drawing.Point point);

        void Source_PreviewGiveFeedback(object sender, GiveFeedbackEventArgs e)
        {
            if (GetCursorPos(out var cursor)) Move(Layer.PointFromScreen(new Point(cursor.X, cursor.Y)));
        }
        void Move(Point point)
        {
            Visibility = new Rect(Layer.RenderSize).Contains(point) ? Visibility.Visible : Visibility.Hidden;
            Position = Layer.TranslatePoint(point, AdornedElement) - (Vector)Anchor;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawImage(Image, new Rect(Position, new Size(Image.Width, Image.Height)));
        public void Dispose()
        {
            AdornedElement.PreviewGiveFeedback -= Source_PreviewGiveFeedback;
            Layer.Remove(this);
        }
    }
}
